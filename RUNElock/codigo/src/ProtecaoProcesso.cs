using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace RUNElock
{
    // Proteção contra fechamento forçado do RUNElock (pedido do Genival,
    // 30/12/2026): aplica no PRÓPRIO processo uma DACL que nega ao usuário
    // interativo atual os direitos de TERMINAR (PROCESS_TERMINATE) e de
    // SUSPENDER/RETOMAR (PROCESS_SUSPEND_RESUME). Com isso, o Gerenciador de
    // Tarefas da sessão do usuário recebe "Acesso negado" ao tentar finalizar
    // o RUNElock — o programa só sai pelo caminho legítimo (PIN), que antes
    // restaura a DACL original guardada aqui.
    //
    // SYSTEM (SY) e Administradores (BA) ganham acesso total explícito: é por
    // essas contas que o serviço vigia e ferramentas do sistema continuam
    // podendo agir. Limite honesto: isto barra o usuário comum e o
    // Gerenciador de Tarefas da própria sessão; um administrador determinado,
    // com tempo e conhecimento, ainda consegue remover qualquer programa em
    // modo usuário — nem antivírus sem driver de kernel é exceção.
    //
    // Se qualquer chamada falhar, o programa abre SEM a proteção (nunca
    // travar a abertura por causa dela) e o erro vai para o log
    // %LocalAppData%\RUNElock\protecao.log.
    public static class ProtecaoProcesso
    {
        private const int SE_KERNEL_OBJECT = 6;
        private const uint DACL_SECURITY_INFORMATION = 0x00000004;
        private const uint SDDL_REVISION_1 = 1;
        private const uint READ_CONTROL = 0x00020000;
        private const uint WRITE_DAC = 0x00040000;
        // PROCESS_TERMINATE (0x0001) | PROCESS_SUSPEND_RESUME (0x0800)
        private const string MASCARA_NEGADA = "0x0801";
        // PROCESS_ALL_ACCESS atual (STANDARD_RIGHTS_REQUIRED | SYNCHRONIZE | 0xFFF)
        private const string MASCARA_TOTAL = "0x1F0FFF";

        private static IntPtr handleProcesso = IntPtr.Zero; // handle real (OpenProcess)
        private static byte[] descritorOriginal = null;     // SD original, formato self-relative
        private static bool aplicado = false;

        public static void Aplicar()
        {
            if (aplicado) return;
            try
            {
                int pid = Process.GetCurrentProcess().Id;
                handleProcesso = OpenProcess(READ_CONTROL | WRITE_DAC, false, pid);
                if (handleProcesso == IntPtr.Zero)
                {
                    Registrar("OpenProcess falhou: erro " + Marshal.GetLastWin32Error());
                    return;
                }

                // 1) Guarda o descritor de segurança ORIGINAL (para restaurar
                //    na saída legítima, com PIN).
                IntPtr pDono, pGrupo, pDacl, pSacl, pSD;
                uint r = GetSecurityInfo(handleProcesso, SE_KERNEL_OBJECT, DACL_SECURITY_INFORMATION,
                    out pDono, out pGrupo, out pDacl, out pSacl, out pSD);
                if (r != 0 || pSD == IntPtr.Zero)
                {
                    Registrar("GetSecurityInfo falhou: código " + r);
                    return;
                }
                try
                {
                    uint tam = GetSecurityDescriptorLength(pSD);
                    descritorOriginal = new byte[tam];
                    Marshal.Copy(pSD, descritorOriginal, 0, (int)tam);
                }
                finally { LocalFree(pSD); }

                // 2) Monta a nova DACL em SDDL: nega terminar/suspender para o
                //    usuário interativo atual e garante acesso total a SYSTEM
                //    e Administradores, na frente das ACEs que já existiam.
                string sidUsuario;
                using (WindowsIdentity ident = WindowsIdentity.GetCurrent())
                    sidUsuario = ident.User.Value;

                string sddlOriginal = ParaSddl(descritorOriginal);
                if (string.IsNullOrEmpty(sddlOriginal)) { Registrar("Não consegui converter o SD original para SDDL."); return; }

                int abre = sddlOriginal.IndexOf('(');
                if (abre < 0) { Registrar("SDDL original sem DACL utilizável: " + sddlOriginal); return; }

                string novasAces =
                    "(D;;" + MASCARA_NEGADA + ";;;" + sidUsuario + ")" +
                    "(A;;" + MASCARA_TOTAL + ";;;SY)" +
                    "(A;;" + MASCARA_TOTAL + ";;;BA)";
                string sddlNovo = sddlOriginal.Substring(0, abre) + novasAces + sddlOriginal.Substring(abre);

                IntPtr pNovoSD;
                uint tamNovo;
                if (!ConvertStringSecurityDescriptorToSecurityDescriptor(
                        sddlNovo, SDDL_REVISION_1, out pNovoSD, out tamNovo) || pNovoSD == IntPtr.Zero)
                {
                    Registrar("ConvertStringSecurityDescriptor falhou: erro " + Marshal.GetLastWin32Error());
                    return;
                }
                try
                {
                    bool presente, padrao;
                    IntPtr pNovaDacl;
                    if (!GetSecurityDescriptorDacl(pNovoSD, out presente, out pNovaDacl, out padrao) || !presente)
                    {
                        Registrar("GetSecurityDescriptorDacl falhou no novo SD.");
                        return;
                    }

                    // 3) Aplica a nova DACL no processo.
                    uint r2 = SetSecurityInfo(handleProcesso, SE_KERNEL_OBJECT, DACL_SECURITY_INFORMATION,
                        IntPtr.Zero, IntPtr.Zero, pNovaDacl, IntPtr.Zero);
                    if (r2 != 0)
                    {
                        Registrar("SetSecurityInfo falhou: código " + r2);
                        return;
                    }
                }
                finally { LocalFree(pNovoSD); }

                aplicado = true;
            }
            catch (Exception ex)
            {
                // Nunca impedir a abertura do programa por causa da proteção.
                Registrar("Exceção ao aplicar a proteção: " + ex.Message);
            }
        }

        // Devolve a DACL original ao processo. Chamado SOMENTE no caminho de
        // saída legítima (PIN conferido), antes de fechar.
        public static void Restaurar()
        {
            if (!aplicado || descritorOriginal == null || handleProcesso == IntPtr.Zero) return;
            IntPtr pCopia = IntPtr.Zero;
            try
            {
                pCopia = Marshal.AllocHGlobal(descritorOriginal.Length);
                Marshal.Copy(descritorOriginal, 0, pCopia, descritorOriginal.Length);
                bool presente, padrao;
                IntPtr pDaclOriginal;
                if (GetSecurityDescriptorDacl(pCopia, out presente, out pDaclOriginal, out padrao) && presente)
                {
                    uint r = SetSecurityInfo(handleProcesso, SE_KERNEL_OBJECT, DACL_SECURITY_INFORMATION,
                        IntPtr.Zero, IntPtr.Zero, pDaclOriginal, IntPtr.Zero);
                    if (r != 0) Registrar("SetSecurityInfo (restaurar) falhou: código " + r);
                    else aplicado = false;
                }
            }
            catch (Exception ex)
            {
                Registrar("Exceção ao restaurar a DACL: " + ex.Message);
            }
            finally
            {
                if (pCopia != IntPtr.Zero) Marshal.FreeHGlobal(pCopia);
            }
        }

        private static string ParaSddl(byte[] sdSelfRelative)
        {
            IntPtr p = IntPtr.Zero;
            try
            {
                p = Marshal.AllocHGlobal(sdSelfRelative.Length);
                Marshal.Copy(sdSelfRelative, 0, p, sdSelfRelative.Length);
                IntPtr pTexto;
                uint tamTexto;
                if (!ConvertSecurityDescriptorToStringSecurityDescriptor(
                        p, SDDL_REVISION_1, DACL_SECURITY_INFORMATION, out pTexto, out tamTexto) ||
                    pTexto == IntPtr.Zero)
                    return null;
                try { return Marshal.PtrToStringUni(pTexto); }
                finally { LocalFree(pTexto); }
            }
            finally
            {
                if (p != IntPtr.Zero) Marshal.FreeHGlobal(p);
            }
        }

        private static void Registrar(string mensagem)
        {
            try
            {
                string pasta = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RUNElock");
                Directory.CreateDirectory(pasta);
                File.AppendAllText(Path.Combine(pasta, "protecao.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + mensagem + Environment.NewLine);
            }
            catch { /* log é cortesia: nunca derrubar o programa */ }
        }

        // ---------- advapi32 / kernel32 ----------

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint acesso, bool herdar, int processoId);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memoria);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern uint GetSecurityInfo(IntPtr handle, int tipoObjeto, uint informacao,
            out IntPtr dono, out IntPtr grupo, out IntPtr dacl, out IntPtr sacl, out IntPtr descritor);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern uint SetSecurityInfo(IntPtr handle, int tipoObjeto, uint informacao,
            IntPtr dono, IntPtr grupo, IntPtr dacl, IntPtr sacl);

        [DllImport("advapi32.dll")]
        private static extern uint GetSecurityDescriptorLength(IntPtr descritor);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool GetSecurityDescriptorDacl(IntPtr descritor,
            out bool presente, out IntPtr dacl, out bool padrao);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool ConvertSecurityDescriptorToStringSecurityDescriptor(
            IntPtr descritor, uint revisao, uint informacao, out IntPtr texto, out uint tamanho);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptor(
            string sddl, uint revisao, out IntPtr descritor, out uint tamanho);
    }
}
