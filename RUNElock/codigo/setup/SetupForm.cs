using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RUNElockSetup
{
    // Assistente de instalação do RUNElock — 5 telas.
    // A interface é HTML/CSS de verdade (a mesma do mockup e do aplicativo)
    // hospedada no WebView2; o WinForms é só a casca: janela sem borda e a
    // ponte com a lógica de instalação (Instalador.cs). Nada de controles
    // nativos antigos nem fundo escuro: a janela é clara (#f4f1ea), com a
    // barra de título em gradiente desenhada na página.
    public class SetupForm : Form
    {
        private static readonly Color FundoAreia = Color.FromArgb(244, 241, 234); // --areia #f4f1ea

        private WebView2 web;
        private bool webPronto = false;
        private bool instalando = false;
        private bool instalou = false;
        private string pastaEscolhida = "";

        public SetupForm()
        {
            Text = "Instalação do RUNElock";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(640, 560);
            FormBorderStyle = FormBorderStyle.None;
            BackColor = FundoAreia;
            Icon = SystemIcons.Shield;
            Font = new Font("Segoe UI", 10);

            web = new WebView2 { Dock = DockStyle.Fill };
            Controls.Add(web);

            Load += async (s, e) => await IniciarWeb();
            Shown += (s, e) =>
            {
                Pagina.AplicarCantos(this);
                Pagina.Fluent(this);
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
                cv.NavigateToString(Pagina.LerHtml("RUNElockSetup.setup.html"));
            }
            catch (Exception ex)
            {
                // Reserva: sem o runtime do Edge não há interface — avisa e
                // deixa fechar (a instalação não acontece no escuro).
                web.Visible = false;
                var lbl = new Label
                {
                    Text = "O instalador do RUNElock usa o runtime do Microsoft Edge (WebView2) " +
                           "para a interface, que já vem no Windows 10/11.\n\nNão foi possível iniciar: " +
                           ex.Message + "\n\nReinstale o Microsoft Edge e tente de novo.",
                    Font = new Font("Segoe UI", 11),
                    ForeColor = Color.FromArgb(28, 39, 51),
                    Location = new Point(24, 24),
                    Size = new Size(512, 200)
                };
                Controls.Add(lbl);
                lbl.BringToFront();
                var btn = new Button
                {
                    Text = "Fechar",
                    Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                    Location = new Point(426, 460),
                    Size = new Size(110, 40)
                };
                btn.Click += (s, e) => Close();
                Controls.Add(btn);
                btn.BringToFront();
            }
        }

        private void EnviarJson(object obj)
        {
            if (!webPronto) return;
            try { web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(obj)); }
            catch { /* página ainda carregando ou fechando */ }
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
                    string tipo = Texto(raiz, "tipo");

                    switch (tipo)
                    {
                        case "pronto":
                            EnviarJson(new { tipo = "estado", pasta = Instalador.PastaPadrao, versao = Instalador.Versao });
                            break;

                        case "janela":
                            Pagina.AcaoJanela(this, Texto(raiz, "acao"), () => !instalando);
                            break;

                        case "procurar":
                            ProcurarPasta(Texto(raiz, "pasta"));
                            break;

                        case "instalar":
                            _ = InstalarAsync(
                                Texto(raiz, "pasta"),
                                Bool(raiz, "desktop"), Bool(raiz, "menu"), Bool(raiz, "windows"));
                            break;

                        case "concluir":
                            if (instalou && Bool(raiz, "abrirAgora"))
                            {
                                string exe = Path.Combine(pastaEscolhida, "RUNElock.exe");
                                try
                                {
                                    Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
                                }
                                catch { /* se não abrir, o usuário tem os atalhos */ }
                            }
                            Close();
                            break;

                        case "cancelar":
                            if (!instalando) Close();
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

        private static bool Bool(JsonElement raiz, string nome)
        {
            return raiz.TryGetProperty(nome, out JsonElement v) &&
                   (v.ValueKind == JsonValueKind.True);
        }

        private void ProcurarPasta(string atual)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Escolha a pasta de instalação do RUNElock";
                if (!string.IsNullOrWhiteSpace(atual)) dlg.SelectedPath = atual;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    EnviarJson(new { tipo = "pastaDefinida", valor = dlg.SelectedPath });
            }
        }

        private async Task InstalarAsync(string pasta, bool desktop, bool menu, bool windows)
        {
            pastaEscolhida = (pasta ?? "").Trim();
            if (pastaEscolhida.Length == 0)
            {
                MessageBox.Show("Escolha a pasta de instalação.", "RUNElock",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                EnviarJson(new { tipo = "erro" });
                return;
            }

            instalando = true;
            try
            {
                await Task.Run(() =>
                {
                    Instalador.Instalar(pastaEscolhida, desktop, menu, windows,
                        (pct, msg) =>
                        {
                            try
                            {
                                BeginInvoke(new Action(() =>
                                    EnviarJson(new { tipo = "progresso", pct = pct, msg = msg })));
                            }
                            catch { /* janela fechando */ }
                        });
                });
                instalou = true;
                EnviarJson(new { tipo = "instalado" });
                if (!string.IsNullOrEmpty(Instalador.AvisoServico))
                {
                    MessageBox.Show(Instalador.AvisoServico, "RUNElock",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("A instalação falhou: " + ex.Message, "RUNElock",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                EnviarJson(new { tipo = "erro" });
            }
            finally
            {
                instalando = false;
            }
        }
    }
}
