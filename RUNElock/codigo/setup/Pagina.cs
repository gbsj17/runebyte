using Microsoft.Web.WebView2.Core;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RUNElockSetup
{
    // Infraestrutura da interface WebView2 do instalador — o mesmo padrão do
    // aplicativo: as páginas HTML/CSS (iguais ao mockup) vão embutidas no .exe
    // e o WinForms é só a casca (janela sem borda e ponte JS↔C#).
    // O ambiente do WebView2 do instalador fica na pasta temporária (e não em
    // %LocalAppData%\RUNElock) para a desinstalação conseguir apagar a pasta
    // de configurações do app sem arquivo travado pelo próprio desinstalador.
    public static class Pagina
    {
        private static Task<CoreWebView2Environment> ambiente;

        public static string LerHtml(string recurso)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(recurso))
            {
                if (s == null) return "<html><body></body></html>";
                using (var leitor = new StreamReader(s))
                    return leitor.ReadToEnd();
            }
        }

        public static Task<CoreWebView2Environment> Ambiente()
        {
            if (ambiente == null)
            {
                string pasta = Path.Combine(Path.GetTempPath(), "RUNElockSetup", "WebView2");
                Directory.CreateDirectory(pasta);
                ambiente = CoreWebView2Environment.CreateAsync(null, pasta);
            }
            return ambiente;
        }

        // Tenta deixar o WebView2Loader.dll resolvido já na abertura (no pacote
        // de arquivo único ele é extraído pelo próprio .NET).
        public static void Preparar()
        {
            try { NativeLibrary.TryLoad("WebView2Loader.dll", out _); }
            catch { /* se não carregar, a inicialização da página avisa */ }
        }

        // Acabamento da janela sem borda (a barra de título é desenhada na
        // página, igual ao mockup): sombra do DWM ao redor da janela.
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int atributo, ref int valor, int tamanho);

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int Esq;
            public int Dir;
            public int Cima;
            public int Baixo;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margens);

        public static void Fluent(Form janela)
        {
            try
            {
                int escuro = 1;
                DwmSetWindowAttribute(janela.Handle, 20, ref escuro, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
                // Estender a moldura 1px para dentro é o que faz o DWM desenhar
                // a sombra numa janela sem borda.
                var m = new MARGINS { Esq = 1, Dir = 1, Cima = 1, Baixo = 1 };
                DwmExtendFrameIntoClientArea(janela.Handle, ref m);
            }
            catch { /* Windows antigo sem o atributo: a janela segue normal */ }
        }

        // Cantos arredondados de 18px do mockup, recortados na própria janela.
        public static void AplicarCantos(Form janela)
        {
            void Recalcular()
            {
                if (janela.WindowState != FormWindowState.Normal)
                {
                    janela.Region = null;
                    return;
                }
                const int r = 18;
                int w = janela.Width, h = janela.Height, d = r * 2;
                if (w <= d || h <= d) return;
                var caminho = new GraphicsPath();
                caminho.AddArc(0, 0, d, d, 180, 90);
                caminho.AddArc(w - d, 0, d, d, 270, 90);
                caminho.AddArc(w - d, h - d, d, d, 0, 90);
                caminho.AddArc(0, h - d, d, d, 90, 90);
                caminho.CloseFigure();
                janela.Region = new Region(caminho);
            }
            janela.Resize += (s, e) => Recalcular();
            Recalcular();
        }

        // Arrastar a janela pela barra de título desenhada na página.
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        public static void Arrastar(Form janela)
        {
            ReleaseCapture();
            SendMessage(janela.Handle, 0xA1, 0x2, 0); // WM_NCLBUTTONDOWN + HTCAPTION
        }

        // Ações dos botões de janela desenhados na página.
        // Retorna true se a ação foi tratada aqui.
        public static bool AcaoJanela(Form janela, string acao, Func<bool> podeFechar)
        {
            switch (acao)
            {
                case "arrastar":
                    Arrastar(janela);
                    return true;
                case "minimizar":
                    janela.WindowState = FormWindowState.Minimized;
                    return true;
                case "fechar":
                    if (podeFechar == null || podeFechar()) janela.Close();
                    return true;
            }
            return false;
        }
    }
}
