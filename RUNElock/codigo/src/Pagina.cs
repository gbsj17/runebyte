using Microsoft.Web.WebView2.Core;
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RUNElock
{
    // Infraestrutura da interface WebView2:
    // - as páginas HTML/CSS (Fluent, iguais ao mockup) vão embutidas no .exe;
    // - o ambiente WebView2 é compartilhado entre a janela principal e a tela
    //   de bloqueio, com os dados em %LocalAppData%\RUNElock\WebView2;
    // - o runtime é o do Microsoft Edge, que já vem no Windows 10/11 — nada é
    //   embutido no executável além das páginas e da ponte.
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
                string pasta = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "RUNElock", "WebView2");
                Directory.CreateDirectory(pasta);
                ambiente = CoreWebView2Environment.CreateAsync(null, pasta);
            }
            return ambiente;
        }

        // Tenta deixar o WebView2Loader.dll resolvido já na abertura (no pacote
        // de arquivo único ele é extraído pelo próprio .NET; carregar aqui fixa
        // o módulo e evita surpresa na primeira tela).
        public static void Preparar()
        {
            try { NativeLibrary.TryLoad("WebView2Loader.dll", out _); }
            catch { /* se não carregar, a inicialização da página avisa */ }
        }

        // Acabamento da janela sem borda (a barra de título é desenhada na
        // página, igual ao mockup): sombra do DWM ao redor da janela. Os cantos
        // arredondados de 18px do mockup são aplicados pela Region da janela
        // (ver MainForm), não pelo DWM.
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
    }
}
