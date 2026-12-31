using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace RUNElockVigia
{
    // RUNElock — Vigia: serviço do Windows (LocalSystem) que mantém o
    // RUNElock vivo. A cada 2 segundos ele confere se o app está rodando na
    // sessão interativa ativa; se não estiver — e não houver uma parada
    // AUTORIZADA com o PIN (arquivo-sinal em ProgramData) — ele relança o app
    // na sessão do usuário, como se o Windows tivesse acabado de ligar.
    //
    // Limite honesto: um administrador determinado, com tempo e conhecimento,
    // ainda consegue parar o serviço e remover o programa (é assim com todo
    // software em modo usuário, antivírus sem driver de kernel incluído).
    // O que o vigia garante é que fechar/matar o app NÃO basta: ele volta.
    //
    // O protocolo de serviço é P/Invoke puro (advapi32), sem pacotes NuGet.
    internal static class Program
    {
        private const string NomeServico = "RUNElockVigia";
        private const string ChaveRegistro = @"SOFTWARE\RUNEbyte\RUNElock";

        // Estados do serviço
        private const int SERVICE_STOPPED = 1;
        private const int SERVICE_START_PENDING = 2;
        private const int SERVICE_STOP_PENDING = 3;
        private const int SERVICE_RUNNING = 4;

        // Controles aceitos / recebidos
        private const int SERVICE_ACCEPT_STOP = 0x00000001;
        private const int SERVICE_ACCEPT_SHUTDOWN = 0x00000004;
        private const int SERVICE_CONTROL_STOP = 1;
        private const int SERVICE_CONTROL_INTERROGATE = 4;
        private const int SERVICE_CONTROL_SHUTDOWN = 5;
        private const int ERROR_CALL_NOT_IMPLEMENTED = 120;

        private static ServiceMainDelegate delegMain;
        private static ServiceCtrlHandlerExDelegate delegHandler;
        private static IntPtr handleStatus = IntPtr.Zero;
        private static readonly ManualResetEvent parar = new ManualResetEvent(false);
        private static Thread trabalhador;
        private static bool avisouSemApp = false;

        private static int Main()
        {
            delegMain = ServiceMain;
            delegHandler = ManipuladorControle;

            var tabela = new SERVICE_TABLE_ENTRY[2];
            tabela[0].lpServiceName = NomeServico;
            tabela[0].lpServiceProc = Marshal.GetFunctionPointerForDelegate(delegMain);
            tabela[1].lpServiceName = null;
            tabela[1].lpServiceProc = IntPtr.Zero;

            // Bloqueia até o serviço parar (é o ponto de entrada do SCM).
            if (!StartServiceCtrlDispatcher(tabela))
                return Marshal.GetLastWin32Error();
            return 0;
        }

        private static void ServiceMain(int argc, IntPtr argv)
        {
            handleStatus = RegisterServiceCtrlHandlerEx(NomeServico, delegHandler, IntPtr.Zero);
            if (handleStatus == IntPtr.Zero) return;

            DefinirEstado(SERVICE_START_PENDING, 0, 1, 30000);
            trabalhador = new Thread(Laco) { IsBackground = true, Name = "VigiaRUNElock" };
            trabalhador.Start();
            DefinirEstado(SERVICE_RUNNING, SERVICE_ACCEPT_STOP | SERVICE_ACCEPT_SHUTDOWN, 0, 0);
            Dados.Log("Serviço iniciado.");

            parar.WaitOne();

            DefinirEstado(SERVICE_STOP_PENDING, 0, 1, 10000);
            if (trabalhador != null) trabalhador.Join(5000);
            Dados.Log("Serviço parado.");
            DefinirEstado(SERVICE_STOPPED, 0, 0, 0);
        }

        private static int ManipuladorControle(int controle, int tipoEvento, IntPtr dadosEvento, IntPtr contexto)
        {
            switch (controle)
            {
                case SERVICE_CONTROL_STOP:
                case SERVICE_CONTROL_SHUTDOWN:
                    DefinirEstado(SERVICE_STOP_PENDING, 0, 1, 10000);
                    parar.Set();
                    return 0;
                case SERVICE_CONTROL_INTERROGATE:
                    return 0;
                default:
                    return ERROR_CALL_NOT_IMPLEMENTED;
            }
        }

        private static void DefinirEstado(int estado, int controlesAceitos, int checkpoint, int esperaMs)
        {
            var status = new SERVICE_STATUS
            {
                dwServiceType = 0x00000010, // SERVICE_WIN32_OWN_PROCESS
                dwCurrentState = estado,
                dwControlsAccepted = controlesAceitos,
                dwWin32ExitCode = 0,
                dwServiceSpecificExitCode = 0,
                dwCheckPoint = checkpoint,
                dwWaitHint = esperaMs
            };
            if (handleStatus != IntPtr.Zero) SetServiceStatus(handleStatus, ref status);
        }

        // ---------- O laço de vigilância (a cada 2s) ----------

        private static void Laco()
        {
            while (true)
            {
                try { Verificar(); }
                catch (Exception ex) { Dados.Log("Erro na verificação: " + ex.Message); }
                if (parar.WaitOne(2000)) break;
            }
        }

        private static void Verificar()
        {
            string appExe = LerCaminhoApp();
            if (string.IsNullOrEmpty(appExe) || !File.Exists(appExe))
            {
                if (!avisouSemApp)
                {
                    Dados.Log("AppExe não encontrado no registro (HKLM\\" + ChaveRegistro + "): " +
                              (appExe ?? "<vazio>") + " — aguardando a instalação.");
                    avisouSemApp = true;
                }
                return;
            }
            avisouSemApp = false;

            uint sessao = WTSGetActiveConsoleSessionId();
            if (sessao == 0xFFFFFFFF) return; // ninguém logado no console ainda

            bool rodando = false;
            string nomeProcesso = Path.GetFileNameWithoutExtension(appExe);
            foreach (Process p in Process.GetProcessesByName(nomeProcesso))
            {
                try { if (p.SessionId == (int)sessao) rodando = true; }
                catch { }
                finally { p.Dispose(); }
                if (rodando) break;
            }
            if (rodando) return;

            // App parado. Foi uma parada autorizada (PIN)?
            if (Dados.SinalValido())
            {
                Dados.ApagarSinal();
                Dados.Log("Parada autorizada detectada (sinal com PIN): o app NÃO será relançado.");
                return;
            }

            Relancar(appExe, sessao);
        }

        private static string LerCaminhoApp()
        {
            try
            {
                using (RegistryKey chave = Registry.LocalMachine.OpenSubKey(ChaveRegistro, false))
                {
                    object v = chave == null ? null : chave.GetValue("AppExe");
                    if (v != null && !string.IsNullOrWhiteSpace(v.ToString())) return v.ToString();
                }
            }
            catch { }
            return null;
        }

        // Lança o app na sessão interativa do usuário, com o token dele —
        // o processo nasce como se o próprio usuário tivesse aberto.
        private static void Relancar(string appExe, uint sessao)
        {
            IntPtr tokenUsuario = IntPtr.Zero;
            IntPtr tokenPrimario = IntPtr.Zero;
            IntPtr ambiente = IntPtr.Zero;
            try
            {
                if (!WTSQueryUserToken(sessao, out tokenUsuario))
                {
                    Dados.Log("WTSQueryUserToken falhou (sessão " + sessao + "): erro " + Marshal.GetLastWin32Error());
                    return;
                }
                if (!DuplicateTokenEx(tokenUsuario, 0x02000000 /* MAXIMUM_ALLOWED */, IntPtr.Zero,
                        2 /* SecurityImpersonation */, 1 /* TokenPrimary */, out tokenPrimario))
                {
                    Dados.Log("DuplicateTokenEx falhou: erro " + Marshal.GetLastWin32Error());
                    return;
                }

                CreateEnvironmentBlock(out ambiente, tokenPrimario, false);

                var si = new STARTUPINFO();
                si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
                si.lpDesktop = "winsta0\\default";

                var comando = new StringBuilder("\"" + appExe + "\" /bandeja");
                string pasta = Path.GetDirectoryName(appExe);
                if (!CreateProcessAsUser(tokenPrimario, appExe, comando, IntPtr.Zero, IntPtr.Zero, false,
                        0x00000400 /* CREATE_UNICODE_ENVIRONMENT */, ambiente, pasta, ref si, out PROCESS_INFORMATION pi))
                {
                    Dados.Log("CreateProcessAsUser falhou: erro " + Marshal.GetLastWin32Error());
                    return;
                }
                CloseHandle(pi.hProcess);
                CloseHandle(pi.hThread);
                Dados.Log("RUNElock relançado na sessão " + sessao + ": " + appExe);
            }
            catch (Exception ex)
            {
                Dados.Log("Exceção ao relançar: " + ex.Message);
            }
            finally
            {
                if (ambiente != IntPtr.Zero) DestroyEnvironmentBlock(ambiente);
                if (tokenPrimario != IntPtr.Zero) CloseHandle(tokenPrimario);
                if (tokenUsuario != IntPtr.Zero) CloseHandle(tokenUsuario);
            }
        }

        // ---------- Estruturas e P/Invoke ----------

        private delegate void ServiceMainDelegate(int argc, IntPtr argv);
        private delegate int ServiceCtrlHandlerExDelegate(int controle, int tipoEvento, IntPtr dadosEvento, IntPtr contexto);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SERVICE_TABLE_ENTRY
        {
            public string lpServiceName;
            public IntPtr lpServiceProc;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SERVICE_STATUS
        {
            public int dwServiceType;
            public int dwCurrentState;
            public int dwControlsAccepted;
            public int dwWin32ExitCode;
            public int dwServiceSpecificExitCode;
            public int dwCheckPoint;
            public int dwWaitHint;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFO
        {
            public int cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public int dwX;
            public int dwY;
            public int dwXSize;
            public int dwYSize;
            public int dwXCountChars;
            public int dwYCountChars;
            public int dwFillAttribute;
            public int dwFlags;
            public short wShowWindow;
            public short cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess;
            public IntPtr hThread;
            public int dwProcessId;
            public int dwThreadId;
        }

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool StartServiceCtrlDispatcher(SERVICE_TABLE_ENTRY[] tabela);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr RegisterServiceCtrlHandlerEx(string nomeServico, ServiceCtrlHandlerExDelegate manipulador, IntPtr contexto);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool SetServiceStatus(IntPtr handle, ref SERVICE_STATUS status);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSQueryUserToken(uint idSessao, out IntPtr token);

        [DllImport("kernel32.dll")]
        private static extern uint WTSGetActiveConsoleSessionId();

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool DuplicateTokenEx(IntPtr tokenExistente, uint acessoDesejado,
            IntPtr atributos, int nivelImpersonacao, int tipoToken, out IntPtr novoToken);

        [DllImport("userenv.dll", SetLastError = true)]
        private static extern bool CreateEnvironmentBlock(out IntPtr ambiente, IntPtr token, bool herdar);

        [DllImport("userenv.dll", SetLastError = true)]
        private static extern bool DestroyEnvironmentBlock(IntPtr ambiente);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcessAsUser(IntPtr token, string aplicativo, StringBuilder linhaComando,
            IntPtr atributosProcesso, IntPtr atributosThread, bool herdarHandles, uint flagsCriacao,
            IntPtr ambiente, string pastaAtual, ref STARTUPINFO info, out PROCESS_INFORMATION processo);
    }
}
