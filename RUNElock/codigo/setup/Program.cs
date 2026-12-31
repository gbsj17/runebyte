using System;
using System.Windows.Forms;

namespace RUNElockSetup
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Pagina.Preparar(); // resolve o WebView2Loader.dll do pacote de arquivo único
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool desinstalar = false;
            bool executar = false;
            foreach (string a in args)
            {
                if (string.Equals(a, "/desinstalar", StringComparison.OrdinalIgnoreCase)) desinstalar = true;
                if (string.Equals(a, "/desinstalar2", StringComparison.OrdinalIgnoreCase)) { desinstalar = true; executar = true; }
            }

            if (desinstalar)
            {
                string pasta = Instalador.LerPastaInstalada();
                Application.Run(new DesinstalarForm(pasta, executar));
            }
            else
            {
                Application.Run(new SetupForm());
            }
        }
    }
}
