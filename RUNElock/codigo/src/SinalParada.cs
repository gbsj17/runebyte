using System;
using System.IO;

namespace RUNElock
{
    // Sinal de PARADA AUTORIZADA, combinado entre o app, o serviço vigia e o
    // desinstalador: um arquivo em C:\ProgramData\RUNEbyte\RUNElock com o
    // instante (UTC, em ticks) em que a parada foi autorizada com o PIN.
    //
    // - Quem sai pelo caminho legítimo (PIN) grava o sinal ANTES de fechar,
    //   para o vigia não relançar o app achando que foi fechamento forçado.
    // - O desinstalador (depois do PIN) grava o sinal; o app, ao percebê-lo,
    //   sai sozinho pelo caminho limpo, e o vigia não relança.
    // - O sinal só vale por 60 segundos: sinal velho é ignorado por todos, e
    //   o app apaga qualquer sinal que encontrar ao abrir.
    public static class SinalParada
    {
        public static string Pasta
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "RUNEbyte", "RUNElock");
            }
        }

        public static string Arquivo
        {
            get { return Path.Combine(Pasta, "parada-autorizada.txt"); }
        }

        public static void Gravar()
        {
            try
            {
                Directory.CreateDirectory(Pasta);
                File.WriteAllText(Arquivo, DateTime.UtcNow.Ticks.ToString());
            }
            catch { /* sem o sinal, o vigia pode relançar uma vez — nunca travar a saída */ }
        }

        public static bool Valido()
        {
            try
            {
                if (!File.Exists(Arquivo)) return false;
                DateTime quando;
                string texto = File.ReadAllText(Arquivo).Trim();
                if (long.TryParse(texto, out long ticks))
                    quando = new DateTime(ticks, DateTimeKind.Utc);
                else
                    quando = File.GetLastWriteTimeUtc(Arquivo);
                double idade = (DateTime.UtcNow - quando).TotalSeconds;
                return idade >= -5 && idade <= 60;
            }
            catch { return false; }
        }

        public static void Apagar()
        {
            try { if (File.Exists(Arquivo)) File.Delete(Arquivo); }
            catch { }
        }
    }
}
