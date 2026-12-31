using System;
using System.IO;
using System.Text;

namespace RUNElockSetup
{
    // Cria atalhos .lnk do Windows escrevendo a estrutura ShellLink direto em
    // bytes (sem COM e sem bibliotecas externas — compila no Linux e roda no
    // Windows). O destino é resolvido pelo Windows pela LocalBasePath do
    // LinkInfo; a lista de IDs vai vazia (só o terminador), que o Explorer
    // aceita quando o LinkInfo está presente.
    public static class Atalho
    {
        private static readonly byte[] ClsidShellLink =
        {
            0x01, 0x14, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00,
            0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46
        };

        // Flags do cabeçalho
        private const uint HasLinkTargetIDList = 0x00000001;
        private const uint HasLinkInfo         = 0x00000002;
        private const uint HasWorkingDir       = 0x00000010;
        private const uint IsUnicode           = 0x00000080;

        public static void Criar(string caminhoLnk, string destinoExe, string pastaTrabalho)
        {
            byte[] caminhoAnsi = Encoding.Default.GetBytes(destinoExe);
            byte[] trabalhoUtf16 = Encoding.Unicode.GetBytes(pastaTrabalho);

            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                // ---- ShellLinkHeader (76 bytes) ----
                w.Write((uint)0x4C);                 // LinkSize
                w.Write(ClsidShellLink);             // LinkCLSID
                uint flags = HasLinkTargetIDList | HasLinkInfo | HasWorkingDir | IsUnicode;
                w.Write(flags);                      // LinkFlags
                w.Write((uint)0);                    // FileAttributes
                w.Write((long)0);                    // CreationTime
                w.Write((long)0);                    // AccessTime
                w.Write((long)0);                    // WriteTime
                w.Write((uint)0);                    // FileSize
                w.Write(0);                          // IconIndex
                w.Write((uint)1);                    // ShowCommand = SW_SHOWNORMAL
                w.Write((ushort)0);                  // HotKey
                w.Write((ushort)0);                  // Reserved1
                w.Write((uint)0);                    // Reserved2
                w.Write((uint)0);                    // Reserved3

                // ---- LinkTargetIDList: vazia (só IDListSize + terminador) ----
                w.Write((ushort)2);                  // IDListSize (só o terminador)
                w.Write((ushort)0);                  // ItemID terminador

                // ---- LinkInfo ----
                int volumeIdSize = 17;               // 16 bytes de campos + rótulo vazio (\0)
                int localBasePathOffset = 28 + volumeIdSize;
                int commonPathSuffixOffset = localBasePathOffset + caminhoAnsi.Length + 1;
                int linkInfoSize = commonPathSuffixOffset + 1;

                w.Write((uint)linkInfoSize);         // LinkInfoSize
                w.Write((uint)28);                   // LinkInfoHeaderSize
                w.Write((uint)1);                    // LinkInfoFlags = VolumeIDAndLocalBasePath
                w.Write((uint)28);                   // VolumeIDOffset
                w.Write((uint)localBasePathOffset);   // LocalBasePathOffset
                w.Write((uint)0);                    // CommonNetworkRelativeLinkOffset
                w.Write((uint)commonPathSuffixOffset); // CommonPathSuffixOffset

                // VolumeID (17 bytes)
                w.Write((uint)volumeIdSize);         // DriveLabelSize
                w.Write((uint)3);                    // DriveType = DRIVE_FIXED
                w.Write((uint)0);                    // DriveSerialNumber
                w.Write((uint)16);                   // VolumeLabelOffset
                w.Write((byte)0);                    // rótulo vazio

                // LocalBasePath (ANSI + \0)
                w.Write(caminhoAnsi);
                w.Write((byte)0);

                // CommonPathSuffix (vazio + \0)
                w.Write((byte)0);

                // ---- StringData: WORKING_DIR (Unicode, contagem em caracteres) ----
                w.Write((ushort)(trabalhoUtf16.Length / 2));
                w.Write(trabalhoUtf16);

                // ---- ExtraData: terminador ----
                w.Write((uint)0);

                Directory.CreateDirectory(Path.GetDirectoryName(caminhoLnk));
                File.WriteAllBytes(caminhoLnk, ms.ToArray());
            }
        }
    }
}
