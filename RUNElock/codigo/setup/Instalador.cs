using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using System.Windows.Forms;

namespace RUNElockSetup
{
    // Lógica de instalação/desinstalação do RUNElock.
    // O aplicativo continua por usuário (HKCU e %LocalAppData%), mas o
    // INSTALADOR agora roda elevado (app.manifest) por causa da proteção
    // contra fechamento: registrar o serviço vigia e gravar o caminho do app
    // em HKLM pedem administrador — uma vez só, na instalação.
    public static class Instalador
    {
        public const string NomeApp = "RUNElock";
        public const string Versao = "0.5.0";
        public const string Editora = "RUNEbyte";
        private const string ChaveUninstall = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\RUNElock";
        private const string ChaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ChaveMaquina = @"SOFTWARE\RUNEbyte\RUNElock";

        // Aviso não-fatal da última instalação (ex.: o serviço vigia não
        // pôde ser registrado): a instalação termina, e o SetupForm mostra.
        public static string AvisoServico = "";

        public static string PastaPadrao
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "RUNElock");
            }
        }

        public static string AtalhoDesktop
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "RUNElock.lnk"); }
        }

        public static string AtalhoMenuIniciar
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "RUNElock.lnk"); }
        }

        public static string PastaConfig
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RUNElock");
            }
        }

        public static void Instalar(string pasta, bool atalhoDesktop, bool atalhoMenu, bool iniciarWindows,
                                    Action<int, string> progresso)
        {
            AvisoServico = "";
            string exe = Path.Combine(pasta, "RUNElock.exe");
            string vigia = Path.Combine(pasta, "RUNElockVigia.exe");

            // Atualização: para o vigia antigo ANTES de regravar o .exe dele
            // (serviço rodando = arquivo preso). Sem serviço antigo, é no-op.
            progresso(6, "Verificando o vigia anterior...");
            try { ServicoVigia.PararSeExistir(); } catch { }

            progresso(10, "Criando a pasta de instalação...");
            Directory.CreateDirectory(pasta);

            progresso(25, "Gravando o RUNElock.exe...");
            ExtrairRecurso("RUNElock.exe", exe);

            progresso(38, "Gravando o vigia do RUNElock...");
            ExtrairRecurso("RUNElockVigia.exe", vigia);

            progresso(50, "Preparando o desinstalador...");
            string desinst = Path.Combine(pasta, "RUNElock-Desinstalar.exe");
            if (!string.Equals(Application.ExecutablePath, desinst, StringComparison.OrdinalIgnoreCase))
                File.Copy(Application.ExecutablePath, desinst, true);

            progresso(62, "Criando os atalhos...");
            if (atalhoDesktop) Atalho.Criar(AtalhoDesktop, exe, pasta);
            if (atalhoMenu) Atalho.Criar(AtalhoMenuIniciar, exe, pasta);

            progresso(74, "Registrando em Aplicativos instalados...");
            using (RegistryKey chave = Registry.CurrentUser.CreateSubKey(ChaveUninstall))
            {
                chave.SetValue("DisplayName", NomeApp);
                chave.SetValue("DisplayVersion", Versao);
                chave.SetValue("Publisher", Editora);
                chave.SetValue("InstallLocation", pasta);
                chave.SetValue("DisplayIcon", exe);
                chave.SetValue("UninstallString", "\"" + desinst + "\" /desinstalar");
                chave.SetValue("NoModify", 1, RegistryValueKind.DWord);
                chave.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }

            // O vigia (SYSTEM) descobre o app por este valor em HKLM.
            progresso(82, "Registrando o caminho do aplicativo...");
            try
            {
                using (RegistryKey chave = Registry.LocalMachine.CreateSubKey(ChaveMaquina))
                    chave.SetValue("AppExe", exe);
            }
            catch (Exception ex) { AvisoServico = "Não consegui gravar o caminho do app em HKLM: " + ex.Message; }

            // Pasta comum (ProgramData) do sinal de parada e dos logs, com
            // escrita liberada para os usuários — o app roda sem elevação e
            // precisa conseguir gravar o sinal de parada autorizada nela.
            PrepararPastaComum();

            progresso(90, "Registrando o serviço vigia...");
            try { ServicoVigia.InstalarOuAtualizar(vigia); }
            catch (Exception ex)
            {
                AvisoServico = (AvisoServico.Length > 0 ? AvisoServico + "\n" : "") +
                    "O serviço vigia não foi registrado: " + ex.Message +
                    "\nSem ele, se o RUNElock for fechado à força ele não volta sozinho.";
            }

            progresso(96, iniciarWindows ? "Ativando iniciar com o Windows..." : "Ajustando a inicialização...");
            using (RegistryKey run = Registry.CurrentUser.OpenSubKey(ChaveRun, true))
            {
                if (run != null)
                {
                    if (iniciarWindows) run.SetValue("RUNElock", "\"" + exe + "\" /bandeja");
                    else run.DeleteValue("RUNElock", false);
                }
            }

            progresso(100, "Instalação concluída.");
        }

        private static void ExtrairRecurso(string recurso, string destino)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream entrada = asm.GetManifestResourceStream(recurso))
            {
                if (entrada == null)
                    throw new InvalidOperationException("O recurso " + recurso + " não foi encontrado dentro do instalador.");
                using (FileStream saida = new FileStream(destino, FileMode.Create, FileAccess.Write))
                {
                    entrada.CopyTo(saida);
                }
            }
        }

        // Cria C:\ProgramData\RUNEbyte\RUNElock e garante que os usuários
        // possam escrever nela (o app grava o sinal de parada; o serviço,
        // como SYSTEM, escreve o log e lê o sinal).
        private static void PrepararPastaComum()
        {
            try
            {
                Directory.CreateDirectory(SinalParada.Pasta);
                var info = new DirectoryInfo(SinalParada.Pasta);
                DirectorySecurity seg = info.GetAccessControl();
                var usuarios = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
                seg.AddAccessRule(new FileSystemAccessRule(
                    usuarios, FileSystemRights.Modify,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Allow));
                info.SetAccessControl(seg);
            }
            catch { /* sem a ACL, o sinal pode falhar — a instalação não trava por isso */ }
        }

        // PIN atual do RUNElock, lido da configuração do usuário
        // (%LocalAppData%\RUNElock\config.json). Sem arquivo legível, vale o
        // PIN padrão do app ("1234"), que é o que o app usaria também.
        public static string LerPin()
        {
            try
            {
                string arquivo = Path.Combine(PastaConfig, "config.json");
                if (File.Exists(arquivo))
                {
                    using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(arquivo)))
                    {
                        if (doc.RootElement.TryGetProperty("PinTexto", out JsonElement v) &&
                            v.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(v.GetString()))
                            return v.GetString();
                    }
                }
            }
            catch { }
            return "1234";
        }

        public static string LerPastaInstalada()
        {
            try
            {
                using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(ChaveUninstall, false))
                {
                    object v = chave == null ? null : chave.GetValue("InstallLocation");
                    if (v != null && !string.IsNullOrWhiteSpace(v.ToString())) return v.ToString();
                }
            }
            catch { }
            return PastaPadrao;
        }

        // Remove tudo: processos, atalhos, registro, inicialização, configuração e pasta.
        // Retorna o que não conseguiu apagar (normalmente nada; a pasta do app é
        // apagada pelo processo temporário quando o desinstalador mora dentro dela).
        public static string Desinstalar(string pasta, bool apagarPasta)
        {
            string falhas = "";

            try
            {
                foreach (Process p in Process.GetProcessesByName("RUNElock"))
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }
            }
            catch { }

            ApagarArquivo(AtalhoDesktop);
            ApagarArquivo(AtalhoMenuIniciar);

            try
            {
                using (RegistryKey run = Registry.CurrentUser.OpenSubKey(ChaveRun, true))
                {
                    if (run != null) run.DeleteValue("RUNElock", false);
                }
                Registry.CurrentUser.DeleteSubKeyTree(ChaveUninstall, false);
            }
            catch { }

            // Chave da máquina (AppExe do vigia): some junto. Pede elevação;
            // sem ela, fica para trás sem efeito (o serviço já foi removido).
            try { Registry.LocalMachine.DeleteSubKeyTree(ChaveMaquina, false); }
            catch { }

            // Configuração do app (%LocalAppData%\RUNElock): some junto.
            ApagarPasta(PastaConfig, ref falhas);

            // Pasta comum (ProgramData: sinal de parada e logs): some junto.
            // O serviço vigia já foi parado/removido antes desta chamada.
            ApagarPasta(SinalParada.Pasta, ref falhas);

            if (apagarPasta) ApagarPasta(pasta, ref falhas);

            return falhas;
        }

        private static void ApagarArquivo(string caminho)
        {
            try { if (File.Exists(caminho)) File.Delete(caminho); } catch { }
        }

        private static void ApagarPasta(string pasta, ref string falhas)
        {
            if (string.IsNullOrEmpty(pasta)) return;
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
                    return;
                }
                catch
                {
                    System.Threading.Thread.Sleep(400);
                }
            }
            if (Directory.Exists(pasta))
                falhas += (falhas.Length > 0 ? "; " : "") + pasta;
        }
    }
}
