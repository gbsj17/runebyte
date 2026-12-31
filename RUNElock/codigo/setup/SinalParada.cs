using System;
using System.IO;

namespace RUNElockSetup
{
    // Sinal de PARADA AUTORIZADA — o mesmo combinado dos outros dois
    // programas (app: src/SinalParada.cs; vigia: vigia/SinalParada.cs):
    // arquivo em C:\ProgramData\RUNEbyte\RUNElock com o instante (UTC, em
    // ticks) da parada autorizada com o PIN. Vale por 60 segundos.
    // O desinstalador grava o sinal depois do PIN: o app sai sozinho pelo
    // caminho limpo e o vigia não relança.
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
            Directory.CreateDirectory(Pasta);
            File.WriteAllText(Arquivo, DateTime.UtcNow.Ticks.ToString());
        }
    }
}
