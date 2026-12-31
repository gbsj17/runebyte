using System;
using System.IO;

namespace RUNElockVigia
{
    // Arquivos combinados em C:\ProgramData\RUNEbyte\RUNElock — a mesma pasta
    // que o app (src/SinalParada.cs) e o instalador (setup/SinalParada.cs)
    // usam. O vigia roda como SYSTEM; a pasta é criada pelo instalador com
    // permissão de escrita para os usuários, para o app conseguir gravar o
    // sinal de parada autorizada.
    public static class Dados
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

        public static string ArquivoSinal
        {
            get { return Path.Combine(Pasta, "parada-autorizada.txt"); }
        }

        // O sinal vale por 60 segundos a partir do instante gravado nele
        // (UTC, em ticks). Sinal velho é ignorado.
        public static bool SinalValido()
        {
            try
            {
                if (!File.Exists(ArquivoSinal)) return false;
                DateTime quando;
                string texto = File.ReadAllText(ArquivoSinal).Trim();
                if (long.TryParse(texto, out long ticks))
                    quando = new DateTime(ticks, DateTimeKind.Utc);
                else
                    quando = File.GetLastWriteTimeUtc(ArquivoSinal);
                double idade = (DateTime.UtcNow - quando).TotalSeconds;
                return idade >= -5 && idade <= 60;
            }
            catch { return false; }
        }

        public static void ApagarSinal()
        {
            try { if (File.Exists(ArquivoSinal)) File.Delete(ArquivoSinal); }
            catch { }
        }

        // Log simples do vigia, com rotação grosseira por tamanho (512 KB).
        public static void Log(string mensagem)
        {
            try
            {
                Directory.CreateDirectory(Pasta);
                string arquivo = Path.Combine(Pasta, "vigia.log");
                var info = new FileInfo(arquivo);
                if (info.Exists && info.Length > 512 * 1024)
                    File.WriteAllText(arquivo, "");
                File.AppendAllText(arquivo,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + mensagem + Environment.NewLine);
            }
            catch { /* log nunca pode derrubar o serviço */ }
        }
    }
}
