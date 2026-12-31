using System;
using System.Windows.Forms;

namespace RUNElock
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Proteção contra fechamento (DACL do processo) logo na abertura:
            // se ela falhar, o programa abre mesmo assim (erro vai pro log).
            ProtecaoProcesso.Aplicar();
            // Sinal de parada autorizada de uma execução anterior não vale
            // mais: esta abertura é uma sessão nova.
            SinalParada.Apagar();
            Pagina.Preparar(); // resolve o WebView2Loader.dll do pacote de arquivo único
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool oculto = false;
            foreach (string a in args)
                if (string.Equals(a, "/bandeja", StringComparison.OrdinalIgnoreCase)) oculto = true;
            Application.Run(new MainForm(oculto));
        }
    }
}
