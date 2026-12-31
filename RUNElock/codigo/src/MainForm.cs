using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RUNElock
{
    // Janela principal do RUNElock.
    // A interface é HTML/CSS de verdade (Fluent, igual ao mockup) hospedada no
    // WebView2 — o WinForms é só a casca: janela, bandeja e a ponte com o
    // Motor. Toda a lógica real (vigia, modos, pausa) fica no Motor.
    public class MainForm : Form
    {
        private const int LimiteGratis = 4;

        private Config cfg;
        private Tema tema;
        private Motor motor;
        private WebView2 web;
        private bool webPronto = false;

        // Bandeja
        private NotifyIcon bandeja;
        private ToolStripMenuItem miPausar;
        private bool saindo = false;

        // "Pedir senha ao abrir o RUNElock" (cartão Geral): depois de liberado
        // uma vez, não pede de novo até "Bloquear tudo" ou reiniciar o programa.
        private bool desbloqueadoSessao = false;
        private bool comecarNaBandeja = false;

        // Vigia do sinal de parada autorizada (desinstalador, depois do PIN):
        // confere a cada 2s e, se o sinal estiver válido, sai pelo caminho
        // limpo — é o que permite desinstalar/parar um processo protegido.
        private Timer vigiaSinal;

        private readonly bool iniciarOculto;

        public MainForm(bool oculto = false)
        {
            iniciarOculto = oculto;
            cfg = Config.Carregar();
            tema = Tema.PorId(cfg.TemaId);

            Text = "RUNElock";
            StartPosition = FormStartPosition.CenterScreen;
            // Janela LARGA como a do mockup (max-width 920px): nada de
            // retângulo estreito de celular. A altura se ajusta ao conteúdo
            // (mensagem "altura" da página, limitada à área útil da tela).
            ClientSize = new Size(920, 640);
            MinimumSize = new Size(700, 460);
            // Sem borda: a barra de título (gradiente, selo, pill e botões da
            // janela) é desenhada pela página, igual ao mockup. Os cantos de
            // 18px vêm da Region (AplicarRegiao) e a sombra, do DWM
            // (Pagina.Fluent).
            FormBorderStyle = FormBorderStyle.None;
            Icon = SystemIcons.Shield;
            BackColor = tema.Fundo;
            Resize += (s, e) => AplicarRegiao();

            motor = new Motor(cfg, MostrarBloqueio);
            motor.EstadoMudou += AoMudarEstado;

            MontarBandeja();

            web = new WebView2 { Dock = DockStyle.Fill };
            Controls.Add(web);

            Load += async (s, e) =>
            {
                // Portão de PIN ao abrir (cartão Geral): pede ANTES de a
                // janela aparecer; se não liberar, o programa fica na bandeja.
                if (!iniciarOculto && cfg.PedirSenhaAoAbrir && !desbloqueadoSessao)
                {
                    if (PedirPin()) desbloqueadoSessao = true;
                    else comecarNaBandeja = true;
                }
                await IniciarWeb();
            };
            Shown += (s, e) =>
            {
                AplicarRegiao();
                Pagina.Fluent(this);
                // Aberto pelo Windows (/bandeja) ou PIN não liberado no portão:
                // começa escondido na bandeja.
                if (iniciarOculto || comecarNaBandeja) Hide();
            };

            // Se a opção está marcada, garante a entrada de inicialização com o
            // caminho atual do executável (cobre troca de pasta do programa).
            if (cfg.IniciarComWindows) Inicializacao.Aplicar(true);

            vigiaSinal = new Timer { Interval = 2000 };
            vigiaSinal.Tick += (s, e) =>
            {
                if (saindo) return;
                if (SinalParada.Valido())
                {
                    // Parada autorizada por fora (desinstalador, com PIN):
                    // devolve a DACL original e fecha sem pedir nada.
                    ProtecaoProcesso.Restaurar();
                    saindo = true;
                    Close();
                }
            };
            vigiaSinal.Start();

            // Programa de verdade: já abre com a proteção LIGADA e os apps salvos.
            motor.Ligar();
        }

        // ---------- WebView2 ----------

        private async Task IniciarWeb()
        {
            try
            {
                var env = await Pagina.Ambiente();
                await web.EnsureCoreWebView2Async(env);
                web.DefaultBackgroundColor = tema.Fundo;
                CoreWebView2 cv = web.CoreWebView2;
                cv.Settings.AreDefaultContextMenusEnabled = false;
                cv.Settings.AreDevToolsEnabled = false;
                cv.Settings.IsStatusBarEnabled = false;
                cv.Settings.IsZoomControlEnabled = false;
                cv.WebMessageReceived += Web_Mensagem;
                webPronto = true;
                cv.NavigateToString(Pagina.LerHtml("RUNElock.ui.html"));
            }
            catch (Exception ex)
            {
                web.Visible = false;
                var lbl = new Label
                {
                    Text = "O RUNElock usa o runtime do Microsoft Edge (WebView2) para a interface, " +
                           "que já vem no Windows 10/11.\n\nNão foi possível iniciar: " + ex.Message +
                           "\n\nA proteção continua ativa e a tela de bloqueio funciona. " +
                           "Reinstale o Microsoft Edge para recuperar esta janela.",
                    Font = new Font("Segoe UI", 11),
                    ForeColor = tema.Texto,
                    Location = new Point(24, 24),
                    Size = new Size(472, 220)
                };
                Controls.Add(lbl);
                lbl.BringToFront();
            }
        }

        private void EnviarJson(object obj)
        {
            if (!webPronto) return;
            try { web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(obj)); }
            catch { /* página ainda carregando ou fechando */ }
        }

        private void EnviarEstado()
        {
            var temas = new object[Tema.Todos.Length];
            for (int i = 0; i < Tema.Todos.Length; i++)
            {
                Tema t = Tema.Todos[i];
                temas[i] = new
                {
                    id = t.Id,
                    nome = t.NomeCurto,
                    liberado = cfg.TemaLiberado(t),
                    estado = cfg.EstadoTema(t),
                    atual = cfg.TemaId == t.Id,
                    fundo = Hex(t.Fundo),
                    painel = Hex(t.Painel),
                    destaque = Hex(t.Destaque),
                    // Faixa-amostra do cartãozinho de tema: azul / dourado / areia
                    amostra1 = Hex(t.Azul),
                    amostra2 = Hex(t.Destaque),
                    amostra3 = Hex(t.Fundo)
                };
            }

            var apps = new object[cfg.Apps.Count];
            for (int i = 0; i < cfg.Apps.Count; i++)
            {
                AppProtegido a = cfg.Apps[i];
                apps[i] = new { processo = a.Processo, nome = a.Nome, modo = a.Modo, ativo = a.Ativo };
            }

            EnviarJson(new
            {
                tipo = "estado",
                apps = apps,
                temas = temas,
                tema = cfg.TemaId,
                pin = cfg.PinTexto,
                protegendo = motor.Protegendo,
                pausado = motor.Pausado,
                pausadoAte = motor.Pausado ? motor.PausadoAte.ToString("HH:mm") : "",
                anunciosRemovidos = cfg.AnunciosRemovidos,
                modoTeste = ModoTeste.Completo,
                ilimitado = cfg.IlimitadoAtivo,
                limite = LimiteGratis,
                iniciarComWindows = cfg.IniciarComWindows,
                pedirSenhaAoAbrir = cfg.PedirSenhaAoAbrir,
                mostrarBandeja = cfg.MostrarBandeja,
                inatividade = cfg.InatividadeMin,
                versao = Versao
            });
        }

        // Versão exibida no Sobre e no rodapé: vem do <Version> do .csproj
        // (metadado do assembly), pra nunca desencontrar de VERSOES.md.
        private static string Versao
        {
            get
            {
                Version v = typeof(MainForm).Assembly.GetName().Version;
                return v == null ? "0.5.0" : v.Major + "." + v.Minor + "." + v.Build;
            }
        }

        private static string Hex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        private void AoMudarEstado()
        {
            if (miPausar != null) miPausar.Text = motor.Pausado ? "Reativar proteção" : "Pausar proteção";
            EnviarEstado();
        }

        // ---------- Ponte: mensagens da página ----------

        private void Web_Mensagem(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string bruto;
            try { bruto = e.TryGetWebMessageAsString(); }
            catch { return; }
            if (string.IsNullOrEmpty(bruto)) return;

            try
            {
                using (JsonDocument doc = JsonDocument.Parse(bruto))
                {
                    JsonElement raiz = doc.RootElement;
                    string tipo = raiz.TryGetProperty("tipo", out JsonElement tp) ? tp.GetString() : "";

                    switch (tipo)
                    {
                        case "pronto":
                            EnviarEstado();
                            break;

                        case "altura":
                            // A página mede o conteúdo e pede a altura que
                            // abraça o conteúdo (sem deserto embaixo).
                            if (WindowState == FormWindowState.Normal &&
                                raiz.TryGetProperty("px", out JsonElement pxv) && pxv.TryGetInt32(out int px))
                            {
                                int maximo = Screen.FromControl(this).WorkingArea.Height - 12;
                                int alvo = Math.Max(460, Math.Min(px, maximo));
                                if (Math.Abs(alvo - ClientSize.Height) >= 2)
                                    ClientSize = new Size(ClientSize.Width, alvo);
                            }
                            break;

                        case "geralSenha":
                            {
                                bool ativo = raiz.TryGetProperty("ativo", out JsonElement gs) && gs.GetBoolean();
                                cfg.PedirSenhaAoAbrir = ativo;
                                if (!ativo) desbloqueadoSessao = true; // desligou: não pede mais
                                cfg.Salvar();
                                break;
                            }

                        case "geralBandeja":
                            {
                                bool ativo = raiz.TryGetProperty("ativo", out JsonElement gb) && gb.GetBoolean();
                                cfg.MostrarBandeja = ativo;
                                cfg.Salvar();
                                if (bandeja != null) bandeja.Visible = ativo;
                                break;
                            }

                        case "inatividade":
                            {
                                if (raiz.TryGetProperty("minutos", out JsonElement im) && im.TryGetInt32(out int mins))
                                {
                                    cfg.InatividadeMin = mins;
                                    cfg.Salvar();
                                }
                                break;
                            }

                        case "janela":
                            AcaoJanela(Texto(raiz, "acao"));
                            break;

                        case "abrir":
                            AbrirApp(Texto(raiz, "processo"));
                            break;

                        case "adicionar":
                            AdicionarApp();
                            break;

                        case "remover":
                            {
                                string proc = Texto(raiz, "processo");
                                cfg.Apps.RemoveAll(a => string.Equals(a.Processo, proc, StringComparison.OrdinalIgnoreCase));
                                cfg.Salvar();
                                EnviarEstado();
                                break;
                            }

                        case "modo":
                            {
                                AppProtegido a = Achar(Texto(raiz, "processo"));
                                if (a != null) { a.Modo = Texto(raiz, "modo") == "sessao" ? "sessao" : "todavez"; cfg.Salvar(); }
                                break;
                            }

                        case "ativo":
                            {
                                AppProtegido a = Achar(Texto(raiz, "processo"));
                                if (a != null && raiz.TryGetProperty("ativo", out JsonElement at))
                                {
                                    a.Ativo = at.GetBoolean();
                                    cfg.Salvar();
                                }
                                break;
                            }

                        case "tema":
                            {
                                Tema alvo = Tema.PorId(Texto(raiz, "id"));
                                if (cfg.TemaLiberado(alvo))
                                {
                                    cfg.TemaId = alvo.Id;
                                    cfg.Salvar();
                                    tema = alvo;
                                    if (webPronto) web.DefaultBackgroundColor = tema.Fundo;
                                    EnviarEstado();
                                }
                                break;
                            }

                        case "pin":
                            {
                                string novo = (Texto(raiz, "novo") ?? "").Trim();
                                bool soDigitos = novo.Length > 0;
                                foreach (char ch in novo) if (!char.IsDigit(ch)) soDigitos = false;
                                if (!soDigitos || novo.Length < 4 || novo.Length > 6)
                                {
                                    EnviarJson(new { tipo = "pinResultado", ok = false, msg = "O PIN precisa de 4 a 6 números." });
                                }
                                else
                                {
                                    cfg.PinTexto = novo;
                                    cfg.Salvar();
                                    EnviarJson(new { tipo = "pinResultado", ok = true, msg = "PIN trocado. O PIN atual aparece no Sobre." });
                                    EnviarEstado();
                                }
                                break;
                            }

                        case "pausar":
                            {
                                int min = 10;
                                if (raiz.TryGetProperty("minutos", out JsonElement mm)) mm.TryGetInt32(out min);
                                if (min <= 0) min = 10;
                                motor.Pausar(min);
                                break;
                            }

                        case "reativar":
                            motor.Reativar();
                            break;

                        case "protecao":
                            motor.Alternar();
                            break;

                        case "iniciarWindows":
                            {
                                bool ativo = raiz.TryGetProperty("ativo", out JsonElement iw) && iw.GetBoolean();
                                cfg.IniciarComWindows = ativo;
                                cfg.Salvar();
                                Inicializacao.Aplicar(ativo); // grava/remove no registro de verdade
                                break;
                            }

                        case "privacidade":
                            MessageBox.Show(
                                "A política de privacidade do RUNElock será publicada no site da RUNEbyte\n" +
                                "antes do envio para a Microsoft Store (a Loja exige o link público).",
                                "Política de privacidade", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            break;

                        case "sair":
                            SairDeVerdade();
                            break;
                    }
                }
            }
            catch { /* mensagem malformada: ignora */ }
        }

        private static string Texto(JsonElement raiz, string nome)
        {
            return raiz.TryGetProperty(nome, out JsonElement v) && v.ValueKind == JsonValueKind.String
                ? v.GetString() : "";
        }

        private AppProtegido Achar(string processo)
        {
            foreach (AppProtegido a in cfg.Apps)
                if (string.Equals(a.Processo, processo, StringComparison.OrdinalIgnoreCase)) return a;
            return null;
        }

        private void AdicionarApp()
        {
            if (!cfg.IlimitadoAtivo && cfg.Apps.Count >= LimiteGratis)
            {
                EnviarJson(new
                {
                    tipo = "aviso",
                    msg = "O plano grátis protege até " + LimiteGratis + " aplicativos. " +
                          "Libere os aplicativos ilimitados no Recurso extra, na aba Configurações."
                });
                return;
            }

            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Escolha o aplicativo (.exe)";
                dlg.Filter = "Aplicativos (*.exe)|*.exe";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string processo = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName).ToLowerInvariant();
                if (Achar(processo) != null)
                {
                    MessageBox.Show("Esse aplicativo já está na lista.", "RUNElock",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string nome = processo;
                try
                {
                    FileVersionInfo info = FileVersionInfo.GetVersionInfo(dlg.FileName);
                    if (!string.IsNullOrWhiteSpace(info.FileDescription)) nome = info.FileDescription;
                    else if (!string.IsNullOrWhiteSpace(info.ProductName)) nome = info.ProductName;
                }
                catch { }

                cfg.Apps.Add(new AppProtegido { Processo = processo, Nome = nome, Caminho = dlg.FileName, Modo = "todavez", Ativo = true });
                cfg.Salvar();
                EnviarEstado();
            }
        }

        // ---------- Janela sem borda: cantos, arrastar e botões da página ----------

        // Cantos arredondados de 18px do mockup, recortados na própria janela.
        private void AplicarRegiao()
        {
            if (WindowState != FormWindowState.Normal)
            {
                Region = null;
                return;
            }
            const int r = 18;
            int w = Width, h = Height, d = r * 2;
            if (w <= d || h <= d) return;
            var caminho = new GraphicsPath();
            caminho.AddArc(0, 0, d, d, 180, 90);
            caminho.AddArc(w - d, 0, d, d, 270, 90);
            caminho.AddArc(w - d, h - d, d, d, 0, 90);
            caminho.AddArc(0, h - d, d, d, 90, 90);
            caminho.CloseFigure();
            Region = new Region(caminho);
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private void AcaoJanela(string acao)
        {
            switch (acao)
            {
                case "arrastar":
                    // Arrastar a janela pela barra de título desenhada na página.
                    ReleaseCapture();
                    SendMessage(Handle, 0xA1, 0x2, 0); // WM_NCLBUTTONDOWN + HTCAPTION
                    break;
                case "minimizar":
                    WindowState = FormWindowState.Minimized;
                    break;
                case "maximizar":
                    WindowState = WindowState == FormWindowState.Maximized
                        ? FormWindowState.Normal : FormWindowState.Maximized;
                    break;
                case "fechar":
                    Close(); // o fechamento manda para a bandeja (OnFormClosing)
                    break;
            }
        }

        // Botão "Abrir" da lista: abre o aplicativo de verdade, pelo caminho
        // guardado no cadastro (ou pelo nome do processo, nos cadastros antigos).
        private void AbrirApp(string processo)
        {
            AppProtegido a = Achar(processo);
            if (a == null) return;
            string alvo = !string.IsNullOrWhiteSpace(a.Caminho) ? a.Caminho : a.Processo + ".exe";
            try
            {
                Process.Start(new ProcessStartInfo(alvo) { UseShellExecute = true });
            }
            catch
            {
                EnviarJson(new
                {
                    tipo = "aviso",
                    msg = "Não encontrei \"" + alvo + "\" para abrir. Remova o aplicativo da lista e adicione de novo pelo botão Adicionar aplicativo."
                });
            }
        }

        // ---------- Tela de bloqueio (chamada pelo Motor) ----------

        // Tela de bloqueio pedindo o PIN para um nome qualquer (o portão de
        // abertura do próprio RUNElock usa o mesmo caminho da tela dos apps).
        private bool PedirPin()
        {
            try
            {
                using (var tela = new LockForm("RUNElock", cfg.PinTexto, Tema.PorId(cfg.TemaId), !cfg.AnunciosRemovidos))
                {
                    return tela.ShowDialog() == DialogResult.OK;
                }
            }
            catch { return false; }
        }

        private Motor.ResultadoBloqueio MostrarBloqueio(AppProtegido app)
        {
            try
            {
                using (var tela = new LockForm(app.Nome, cfg.PinTexto, Tema.PorId(cfg.TemaId), !cfg.AnunciosRemovidos, app.Processo))
                {
                    DialogResult r = Visible ? tela.ShowDialog(this) : tela.ShowDialog();
                    return r == DialogResult.OK ? Motor.ResultadoBloqueio.Liberado
                                                 : Motor.ResultadoBloqueio.Cancelado;
                }
            }
            catch { return Motor.ResultadoBloqueio.Cancelado; }
        }

        // ---------- Bandeja ----------

        private void MontarBandeja()
        {
            var menu = new ContextMenuStrip();
            miPausar = new ToolStripMenuItem("Pausar proteção");
            miPausar.Click += (s, e) => { if (motor.Pausado) motor.Reativar(); else motor.Pausar(15); };
            menu.Items.Add(miPausar);
            var miBloquear = new ToolStripMenuItem("Bloquear tudo");
            miBloquear.Click += (s, e) => { desbloqueadoSessao = false; motor.BloquearTudo(); MostrarJanela(); };
            menu.Items.Add(miBloquear);
            menu.Items.Add(new ToolStripSeparator());
            var miAbrir = new ToolStripMenuItem("Abrir RUNElock");
            miAbrir.Click += (s, e) => MostrarJanela();
            menu.Items.Add(miAbrir);
            var miSair = new ToolStripMenuItem("Sair");
            miSair.Click += (s, e) => SairDeVerdade();
            menu.Items.Add(miSair);

            bandeja = new NotifyIcon
            {
                Icon = SystemIcons.Shield,
                Text = "RUNElock",
                ContextMenuStrip = menu,
                Visible = cfg.MostrarBandeja // cartão Geral: "Ícone na bandeja do sistema"
            };
            bandeja.DoubleClick += (s, e) => MostrarJanela();
        }

        private void MostrarJanela()
        {
            // Portão de PIN ao abrir (cartão Geral): sem liberar, não mostra.
            if (cfg.PedirSenhaAoAbrir && !desbloqueadoSessao)
            {
                if (!PedirPin()) return;
                desbloqueadoSessao = true;
            }
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void SairDeVerdade()
        {
            if (saindo) return;
            // Proteção contra fechamento (Genival, 30/12/2026): sair de
            // verdade pede o PIN. PIN errado ou Cancelar = NÃO sai — o
            // programa continua na bandeja, protegendo.
            if (!PedirPin()) return;
            // Parada autorizada: avisa o serviço vigia (para ele não relançar
            // o app) e devolve a DACL original do processo para fechar limpo.
            SinalParada.Gravar();
            ProtecaoProcesso.Restaurar();
            saindo = true;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!saindo)
            {
                // Fechar a janela manda o RUNElock para a bandeja, como no mockup.
                e.Cancel = true;
                Hide();
                return;
            }
            motor.Parar();
            if (bandeja != null) bandeja.Dispose();
            base.OnFormClosing(e);
        }
    }
}
