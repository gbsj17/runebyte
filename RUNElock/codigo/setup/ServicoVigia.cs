using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace RUNElockSetup
{
    // Registro do serviço "RUNElockVigia" pelo instalador (P/Invoke puro na
    // advapi32, sem pacotes novos). O instalador roda elevado (app.manifest),
    // que é o que o Gerenciador de Serviços exige.
    //
    // O serviço: nome RUNElockVigia, exibição "RUNElock — Vigia", conta
    // LocalSystem, início automático, e recuperação configurada para
    // reiniciar em 5 segundos nas três primeiras falhas.
    public static class ServicoVigia
    {
        public const string Nome = "RUNElockVigia";
        private const string Exibicao = "RUNElock — Vigia";
        private const string Descricao = "Mantém o RUNElock aberto: relança o aplicativo se ele for fechado sem a parada autorizada (PIN).";

        private const uint SC_MANAGER_CONNECT = 0x0001;
        private const uint SC_MANAGER_CREATE_SERVICE = 0x0002;
        private const uint SERVICE_QUERY_STATUS = 0x0004;
        private const uint SERVICE_START = 0x0010;
        private const uint SERVICE_STOP = 0x0020;
        private const uint SERVICE_CHANGE_CONFIG = 0x0002;
        private const uint DELETE = 0x00010000;
        private const uint SERVICE_ALL_ACCESS = 0xF01FF;

        private const uint SERVICE_WIN32_OWN_PROCESS = 0x00000010;
        private const uint SERVICE_AUTO_START = 0x00000002;
        private const uint SERVICE_ERROR_NORMAL = 0x00000001;
        private const uint SERVICE_NO_CHANGE = 0xFFFFFFFF;

        private const int SERVICE_CONFIG_DESCRIPTION = 1;
        private const int SERVICE_CONFIG_FAILURE_ACTIONS = 2;

        private const int SERVICE_STOPPED = 1;
        private const int SERVICE_CONTROL_STOP = 1;
        private const int ERROR_SERVICE_DOES_NOT_EXIST = 1060;
        private const int ERROR_SERVICE_ALREADY_RUNNING = 1056;
        private const int ERROR_SERVICE_NOT_ACTIVE = 1062;

        // Para o serviço se ele estiver registrado e rodando (usado antes de
        // regravar o .exe dele numa atualização, senão o arquivo fica preso).
        public static void PararSeExistir()
        {
            IntPtr scm = AbrirScm();
            if (scm == IntPtr.Zero) return;
            try
            {
                IntPtr svc = OpenService(scm, Nome, SERVICE_STOP | SERVICE_QUERY_STATUS);
                if (svc == IntPtr.Zero) return;
                try { PararEAguardar(svc); }
                finally { CloseServiceHandle(svc); }
            }
            finally { CloseServiceHandle(scm); }
        }

        // Cria o serviço (ou atualiza o caminho do binário, se já existir),
        // ajusta descrição e recuperação, e já inicia.
        public static void InstalarOuAtualizar(string caminhoVigia)
        {
            IntPtr scm = AbrirScm();
            if (scm == IntPtr.Zero)
                throw new InvalidOperationException("Não foi possível abrir o Gerenciador de Serviços (erro " +
                    Marshal.GetLastWin32Error() + "). A instalação precisa de administrador.");
            try
            {
                string binario = "\"" + caminhoVigia + "\"";
                IntPtr svc = OpenService(scm, Nome, SERVICE_ALL_ACCESS);
                if (svc == IntPtr.Zero)
                {
                    if (Marshal.GetLastWin32Error() != ERROR_SERVICE_DOES_NOT_EXIST)
                        throw new InvalidOperationException("OpenService falhou: erro " + Marshal.GetLastWin32Error());
                    svc = CreateService(scm, Nome, Exibicao, SERVICE_ALL_ACCESS,
                        SERVICE_WIN32_OWN_PROCESS, SERVICE_AUTO_START, SERVICE_ERROR_NORMAL,
                        binario, null, IntPtr.Zero, null, null, null);
                    if (svc == IntPtr.Zero)
                        throw new InvalidOperationException("CreateService falhou: erro " + Marshal.GetLastWin32Error());
                }
                else
                {
                    // Já existia (instalação anterior): aponta para o binário
                    // novo e garante início automático.
                    ChangeServiceConfig(svc, SERVICE_NO_CHANGE, SERVICE_AUTO_START, SERVICE_ERROR_NORMAL,
                        binario, null, IntPtr.Zero, null, null, null, null);
                }

                try
                {
                    DefinirDescricao(svc);
                    DefinirRecuperacao(svc);
                    if (!StartService(svc, 0, IntPtr.Zero))
                    {
                        int erro = Marshal.GetLastWin32Error();
                        if (erro != ERROR_SERVICE_ALREADY_RUNNING)
                            throw new InvalidOperationException("StartService falhou: erro " + erro);
                    }
                }
                finally { CloseServiceHandle(svc); }
            }
            finally { CloseServiceHandle(scm); }
        }

        // Para e REMOVE o serviço (fluxo de desinstalação, depois do PIN).
        public static void PararERemover()
        {
            IntPtr scm = AbrirScm();
            if (scm == IntPtr.Zero) return;
            try
            {
                IntPtr svc = OpenService(scm, Nome, SERVICE_STOP | SERVICE_QUERY_STATUS | DELETE);
                if (svc == IntPtr.Zero) return;
                try
                {
                    PararEAguardar(svc);
                    DeleteService(svc);
                }
                finally { CloseServiceHandle(svc); }
            }
            catch { /* remoção é melhor-esforço: a desinstalação não trava aqui */ }
            finally { CloseServiceHandle(scm); }
        }

        private static IntPtr AbrirScm()
        {
            return OpenSCManager(null, null, SC_MANAGER_CONNECT | SC_MANAGER_CREATE_SERVICE);
        }

        private static void PararEAguardar(IntPtr svc)
        {
            var status = new SERVICE_STATUS();
            if (!ControlService(svc, SERVICE_CONTROL_STOP, ref status))
            {
                int erro = Marshal.GetLastWin32Error();
                if (erro == ERROR_SERVICE_NOT_ACTIVE) return;
            }
            for (int i = 0; i < 60; i++) // até ~15s
            {
                if (!QueryServiceStatus(svc, ref status)) return;
                if (status.dwCurrentState == SERVICE_STOPPED) return;
                Thread.Sleep(250);
            }
        }

        private static void DefinirDescricao(IntPtr svc)
        {
            IntPtr texto = Marshal.StringToHGlobalUni(Descricao);
            try
            {
                var desc = new SERVICE_DESCRIPTION { lpDescription = texto };
                IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SERVICE_DESCRIPTION)));
                try
                {
                    Marshal.StructureToPtr(desc, p, false);
                    ChangeServiceConfig2(svc, SERVICE_CONFIG_DESCRIPTION, p);
                }
                finally { Marshal.FreeHGlobal(p); }
            }
            finally { Marshal.FreeHGlobal(texto); }
        }

        private static void DefinirRecuperacao(IntPtr svc)
        {
            // Reiniciar em 5s na 1ª, 2ª e 3ª falhas; a contagem zera a cada 24h.
            int tamanhoAcao = Marshal.SizeOf(typeof(SC_ACTION));
            IntPtr acoes = Marshal.AllocHGlobal(tamanhoAcao * 3);
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    var acao = new SC_ACTION { Type = 1 /* SC_ACTION_RESTART */, Delay = 5000 };
                    Marshal.StructureToPtr(acao, acoes + i * tamanhoAcao, false);
                }
                var fa = new SERVICE_FAILURE_ACTIONS
                {
                    dwResetPeriod = 86400,
                    lpRebootMsg = null,
                    lpCommand = null,
                    cActions = 3,
                    lpsaActions = acoes
                };
                IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SERVICE_FAILURE_ACTIONS)));
                try
                {
                    Marshal.StructureToPtr(fa, p, false);
                    ChangeServiceConfig2(svc, SERVICE_CONFIG_FAILURE_ACTIONS, p);
                }
                finally { Marshal.FreeHGlobal(p); }
            }
            finally { Marshal.FreeHGlobal(acoes); }
        }

        // ---------- Estruturas e P/Invoke ----------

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

        [StructLayout(LayoutKind.Sequential)]
        private struct SERVICE_DESCRIPTION
        {
            public IntPtr lpDescription;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SC_ACTION
        {
            public int Type;
            public uint Delay;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SERVICE_FAILURE_ACTIONS
        {
            public int dwResetPeriod;
            public string lpRebootMsg;
            public string lpCommand;
            public int cActions;
            public IntPtr lpsaActions;
        }

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr OpenSCManager(string maquina, string banco, uint acesso);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr OpenService(IntPtr scm, string nome, uint acesso);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateService(IntPtr scm, string nome, string exibicao, uint acesso,
            uint tipo, uint inicio, uint erro, string binario, string grupo, IntPtr tag,
            string dependencias, string conta, string senha);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool ChangeServiceConfig(IntPtr svc, uint tipo, uint inicio, uint erro,
            string binario, string grupo, IntPtr tag, string dependencias, string conta, string senha, string exibicao);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool ChangeServiceConfig2(IntPtr svc, int nivel, IntPtr info);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool StartService(IntPtr svc, int argc, IntPtr argv);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool ControlService(IntPtr svc, int controle, ref SERVICE_STATUS status);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool QueryServiceStatus(IntPtr svc, ref SERVICE_STATUS status);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool DeleteService(IntPtr svc);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool CloseServiceHandle(IntPtr handle);
    }
}
