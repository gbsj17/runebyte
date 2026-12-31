using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System;
using System.Drawing;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RUNElock
{
    // Tela de bloqueio: página HTML igual à do mockup (overlay de tela cheia
    // sobre o gradiente do tema, SEM cartão: escudo grande, pill do aplicativo,
    // bolinhas de PIN, teclado 3×76 sem tecla OK — a conferência é automática
    // ao completar os dígitos —, botão Cancelar e banner leve no rodapé),
    // hospedada no WebView2. A conferência do PIN é feita aqui no C#.
    // Alt+F4 é ignorado (FormClosing cancelado); Cancelar/Esc fecham SEM liberar.
    // Se o WebView2 não iniciar, entra um teclado nativo mínimo de reserva:
    // a tela de bloqueio nunca pode prender o usuário sem saída.
    public class LockForm : Form
    {
        private readonly string nomeApp;
        private readonly string processo; // sem .exe; "" no portão do próprio RUNElock
        private readonly string pinEsperado;
        private readonly Tema tema;
        private readonly bool mostrarAnuncio;
        private bool liberado = false;
        private bool cancelado = false;
        private int tentativas = 0;

        private WebView2 web;

        // Reserva nativa (só aparece se o WebView2 falhar)
        private Panel painelReserva;
        private TextBox txtReserva;
        private Label lblErroReserva;

        public LockForm(string nomeApp, string pin, Tema tema, bool mostrarAnuncio, string processo = "")
        {
            this.nomeApp = nomeApp;
            this.processo = processo ?? "";
            pinEsperado = pin;
            this.tema = tema;
            this.mostrarAnuncio = mostrarAnuncio;

            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = tema.Fundo;

            web = new WebView2 { Dock = DockStyle.Fill };
            Controls.Add(web);

            Load += async (s, e) => await IniciarWeb();
        }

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
                cv.NavigateToString(Pagina.LerHtml("RUNElock.bloqueio.html"));
            }
            catch
            {
                MontarReserva();
            }
        }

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

                    if (tipo == "pronto")
                    {
                        EnviarJson(new
                        {
                            tipo = "dados",
                            app = nomeApp,
                            processo = processo,
                            exe = processo.Length > 0 ? processo + ".exe" : "",
                            pinLen = pinEsperado.Length,
                            tema = tema.Id,
                            anuncios = mostrarAnuncio
                        });
                    }
                    else if (tipo == "pin")
                    {
                        string tentativa = raiz.TryGetProperty("pin", out JsonElement pv) && pv.ValueKind == JsonValueKind.String
                            ? pv.GetString() : "";
                        _ = ConferirAsync(tentativa);
                    }
                    else if (tipo == "cancelar")
                    {
                        // Botão Cancelar (e Esc) da tela do mockup: fecha SEM
                        // liberar. Quem chamou decide o que fazer (o Motor
                        // dispensa esse foco; o portão fica na bandeja).
                        cancelado = true;
                        DialogResult = DialogResult.Cancel;
                        Close();
                    }
                }
            }
            catch { /* mensagem malformada: ignora */ }
        }

        private void EnviarJson(object obj)
        {
            try { web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(obj)); }
            catch { /* página fechando */ }
        }

        private async Task ConferirAsync(string tentativa)
        {
            if (tentativa == pinEsperado)
            {
                if (painelReserva == null)
                {
                    // A página mostra "Senha correta. Liberando…" (bolinhas
                    // verdes) por ~700ms antes de fechar, igual ao mockup.
                    EnviarJson(new { tipo = "ok" });
                    await Task.Delay(750);
                }
                liberado = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            else if (painelReserva != null)
            {
                lblErroReserva.Text = "PIN incorreto. Tente de novo.";
                txtReserva.Clear();
                txtReserva.Focus();
            }
            else
            {
                tentativas++;
                EnviarJson(new { tipo = "erro", tentativas = tentativas });
            }
        }

        // ---------- Reserva nativa mínima (WebView2 indisponível) ----------

        private void MontarReserva()
        {
            web.Visible = false;

            painelReserva = new Panel
            {
                Size = new Size(380, 300),
                BackColor = tema.Fundo
            };
            Controls.Add(painelReserva);
            painelReserva.BringToFront();

            var lblMarca = new Label
            {
                Text = "RUNElock",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = tema.Destaque,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 8),
                Size = new Size(380, 36)
            };
            painelReserva.Controls.Add(lblMarca);

            var lblApp = new Label
            {
                Text = nomeApp + " está protegido.\nDigite o PIN para liberar o aplicativo.",
                Font = new Font("Segoe UI", 11),
                ForeColor = tema.Texto,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 52),
                Size = new Size(380, 48)
            };
            painelReserva.Controls.Add(lblApp);

            txtReserva = new TextBox
            {
                PasswordChar = '●',
                TextAlign = HorizontalAlignment.Center,
                Font = new Font("Segoe UI", 18),
                Location = new Point(70, 112),
                Size = new Size(240, 40),
                BackColor = tema.Painel,
                ForeColor = tema.Texto
            };
            painelReserva.Controls.Add(txtReserva);

            lblErroReserva = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 154, 154),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 160),
                Size = new Size(380, 22)
            };
            painelReserva.Controls.Add(lblErroReserva);

            var btnOk = new Button
            {
                Text = "OK",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(130, 196),
                Size = new Size(120, 44),
                BackColor = tema.Destaque,
                ForeColor = Color.FromArgb(21, 46, 80), // texto escuro sobre o dourado
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderColor = tema.Destaque;
            btnOk.Click += (s, e) => _ = ConferirAsync(txtReserva.Text);
            painelReserva.Controls.Add(btnOk);
            AcceptButton = btnOk;

            CentralizarReserva();
            Resize += (s, e) => CentralizarReserva();
            txtReserva.Focus();
        }

        private void CentralizarReserva()
        {
            if (painelReserva == null) return;
            painelReserva.Location = new Point(
                Math.Max(0, (ClientSize.Width - painelReserva.Width) / 2),
                Math.Max(0, (ClientSize.Height - painelReserva.Height) / 2));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Alt+F4 e fechar pela janela: cancelados. As saídas legítimas são
            // o PIN certo (liberado) e o botão Cancelar da própria tela
            // (cancelado) — que fecha sem liberar nada.
            if (!liberado && !cancelado)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
