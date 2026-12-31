using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RUNElockSetup
{
    // Desinstalação do RUNElock — mesma interface HTML/WebView2 do instalador
    // (janela clara do mockup, barra de título desenhada na página).
    // Modo confirmar: pergunta e remove tudo (atalhos, registro, inicialização,
    // configuração e pasta do programa).
    // Se o desinstalador estiver DENTRO da pasta do programa, ele se copia para
    // a pasta temporária e roda de lá (modo executar), para conseguir apagar a
    // própria pasta.
    public class DesinstalarForm : Form
    {
        private static readonly Color FundoAreia = Color.FromArgb(244, 241, 234); // --areia #f4f1ea

        private readonly string pasta;
        private readonly bool modoExecutar;
        private WebView2 web;
        private bool webPronto = false;
        private bool removendo = false;
        private bool remocaoFeita = false;
        private string textoResultado = "";

        // Proteção contra fechamento (Genival, 30/12/2026): desinstalar pede
        // o PIN do RUNElock. Sem PIN (ou Cancelar), NÃO desinstala.
        private bool pinLiberado = false;

        public DesinstalarForm(string pastaInstalada, bool executar)
        {
            pasta = pastaInstalada;
            modoExecutar = executar;

            Text = "Desinstalar o RUNElock";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(480, 300);
            FormBorderStyle = FormBorderStyle.None;
            BackColor = FundoAreia;
            Icon = SystemIcons.Shield;
            Font = new Font("Segoe UI", 10.5f);

            web = new WebView2 { Dock = DockStyle.Fill };
            Controls.Add(web);

            Load += async (s, e) => await IniciarWeb();
            Shown += async (s, e) =>
            {
                Pagina.AplicarCantos(this);
                Pagina.Fluent(this);
                if (modoExecutar) await RemoverTudoAsync();
                else if (!pinLiberado)
                {
                    // Modo confirmar: o PIN vem ANTES de qualquer remoção.
                    // (No modo executar, quem chamou já passou pelo PIN.)
                    if (!PedirPin()) { Close(); return; }
                    pinLiberado = true;
                }
            };
        }

        // ---------- WebView2 ----------

        private async Task IniciarWeb()
        {
            try
            {
                Pagina.Preparar();
                var env = await Pagina.Ambiente();
                await web.EnsureCoreWebView2Async(env);
                web.DefaultBackgroundColor = FundoAreia;
                CoreWebView2 cv = web.CoreWebView2;
                cv.Settings.AreDefaultContextMenusEnabled = false;
                cv.Settings.AreDevToolsEnabled = false;
                cv.Settings.IsStatusBarEnabled = false;
                cv.Settings.IsZoomControlEnabled = false;
                cv.WebMessageReceived += Web_Mensagem;
                webPronto = true;
                cv.NavigateToString(Pagina.LerHtml("RUNElockSetup.desinstalar.html"));
            }
            catch
            {
                // Reserva sem interface: o fluxo segue por caixas de mensagem
                // nativas — desinstalar nunca pode depender da página.
                web.Visible = false;
                BeginInvoke(new Action(FluxoNativo));
            }
        }

        private void EnviarJson(object obj)
        {
            if (!webPronto) return;
            try { web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(obj)); }
            catch { /* página ainda carregando ou fechando */ }
        }

        private void EnviarEstado(string modo, string texto = null)
        {
            EnviarJson(new { tipo = "estado", modo = modo, texto = texto ?? "" });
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
                            if (modoExecutar)
                                EnviarEstado(remocaoFeita ? "pronto" : "executando",
                                             remocaoFeita ? textoResultado : null);
                            else
                                EnviarEstado("confirmar");
                            break;

                        case "janela":
                            Pagina.AcaoJanela(this, Texto(raiz, "acao"),
                                () => !removendo || remocaoFeita);
                            break;

                        case "desinstalar":
                            ConfirmarRemocao();
                            break;

                        case "cancelar":
                            if (!removendo) Close();
                            break;

                        case "fechar":
                            if (!removendo || remocaoFeita) Close();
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

        // ---------- PIN e parada autorizada ----------

        private bool PedirPin()
        {
            string pin = Instalador.LerPin();
            using (var form = new PinForm(pin,
                "Para desinstalar o RUNElock, digite o PIN dele. Sem o PIN, a desinstalação não continua."))
            {
                return form.ShowDialog(this) == DialogResult.OK;
            }
        }

        // Depois do PIN, a parada é AUTORIZADA: grava o sinal (o app sai
        // sozinho pelo caminho limpo — ele é protegido contra Kill — e o
        // vigia não relança) e para/remove o serviço vigia.
        private static void ParadaAutorizada()
        {
            try { SinalParada.Gravar(); } catch { }
            for (int i = 0; i < 40; i++) // até ~10s esperando o app sair sozinho
            {
                var processos = System.Diagnostics.Process.GetProcessesByName("RUNElock");
                int n = processos.Length;
                foreach (var p in processos) p.Dispose();
                if (n == 0) break;
                System.Threading.Thread.Sleep(250);
            }
            ServicoVigia.PararERemover();
        }

        // ---------- Remoção ----------

        private void ConfirmarRemocao()
        {
            if (modoExecutar || removendo) return;

            string eu = Application.ExecutablePath;
            bool dentroDaPasta = !string.IsNullOrEmpty(pasta) &&
                eu.StartsWith(pasta.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);

            if (dentroDaPasta)
            {
                // Copia o desinstalador para a temporária e roda de lá, para
                // conseguir apagar a pasta onde o original está.
                string temp = Path.Combine(Path.GetTempPath(), "RUNElock-Desinstalar-Temp.exe");
                try
                {
                    File.Copy(eu, temp, true);
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(temp)
                    {
                        Arguments = "/desinstalar2",
                        UseShellExecute = true
                    });
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Não foi possível iniciar a remoção: " + ex.Message, "RUNElock",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    EnviarEstado("confirmar");
                }
                return;
            }

            _ = RemoverTudoAsync();
        }

        private async Task RemoverTudoAsync()
        {
            if (removendo) return;
            removendo = true;
            if (modoExecutar)
            {
                // Espera o processo original sair para liberar os arquivos.
                await Task.Delay(700);
            }
            string falhas = await Task.Run(() =>
            {
                ParadaAutorizada();
                return Instalador.Desinstalar(pasta, true);
            });
            textoResultado = TextoRemocao(falhas);
            remocaoFeita = true;
            removendo = false;
            EnviarEstado("pronto", textoResultado);
        }

        private static string TextoRemocao(string falhas)
        {
            if (string.IsNullOrEmpty(falhas)) return "O RUNElock foi removido deste computador.";
            return "O RUNElock foi removido, mas não foi possível apagar: " + falhas +
                   "\nApague essa pasta manualmente, se quiser.";
        }

        // ---------- Reserva nativa (sem WebView2) ----------

        private void FluxoNativo()
        {
            if (modoExecutar)
            {
                System.Threading.Thread.Sleep(700);
                ParadaAutorizada();
                string falhas = Instalador.Desinstalar(pasta, true);
                MessageBox.Show(TextoRemocao(falhas), "RUNElock",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
                return;
            }

            // Sem interface, o PIN também vem antes da confirmação.
            if (!pinLiberado)
            {
                if (!PedirPin()) { Close(); return; }
                pinLiberado = true;
            }

            DialogResult r = MessageBox.Show(
                "Remover o RUNElock deste computador?\n\nSerão apagados: o programa, os atalhos, " +
                "a entrada em Aplicativos instalados, a inicialização com o Windows e as " +
                "configurações salvas (aplicativos protegidos e PIN).",
                "RUNElock", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) { Close(); return; }
            ConfirmarRemocaoNativa();
        }

        private void ConfirmarRemocaoNativa()
        {
            string eu = Application.ExecutablePath;
            bool dentroDaPasta = !string.IsNullOrEmpty(pasta) &&
                eu.StartsWith(pasta.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
            if (dentroDaPasta)
            {
                string temp = Path.Combine(Path.GetTempPath(), "RUNElock-Desinstalar-Temp.exe");
                try
                {
                    File.Copy(eu, temp, true);
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(temp)
                    {
                        Arguments = "/desinstalar2",
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Não foi possível iniciar a remoção: " + ex.Message, "RUNElock",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                Close();
                return;
            }
            ParadaAutorizada();
            string falhas = Instalador.Desinstalar(pasta, true);
            MessageBox.Show(TextoRemocao(falhas), "RUNElock",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
    }
}
