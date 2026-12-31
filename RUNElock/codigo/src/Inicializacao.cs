using Microsoft.Win32;
using System.Windows.Forms;

namespace RUNElock
{
    // "Iniciar com o Windows" DE VERDADE: grava/remove o valor RUNElock na chave
    // Run do usuário atual (HKCU), que é como os programas comuns fazem.
    // Não pede administrador e é por usuário, igual à instalação.
    public static class Inicializacao
    {
        private const string ChaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string NomeValor = "RUNElock";

        // ativar=true grava a entrada (abrindo minimizado na bandeja, com /bandeja);
        // ativar=false remove a entrada.
        public static void Aplicar(bool ativar)
        {
            try
            {
                using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(ChaveRun, true))
                {
                    if (chave == null) return;
                    if (ativar)
                    {
                        string comando = "\"" + Application.ExecutablePath + "\" /bandeja";
                        chave.SetValue(NomeValor, comando, RegistryValueKind.String);
                    }
                    else
                    {
                        chave.DeleteValue(NomeValor, false);
                    }
                }
            }
            catch { /* sem permissão de registro: a opção fica só na configuração */ }
        }

        public static bool EstaAtiva()
        {
            try
            {
                using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(ChaveRun, false))
                {
                    return chave != null && chave.GetValue(NomeValor) != null;
                }
            }
            catch { return false; }
        }
    }
}
