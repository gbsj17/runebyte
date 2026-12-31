using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace RUNElock
{
    public class AppProtegido
    {
        public string Processo { get; set; } = "";   // nome do processo, sem .exe
        public string Nome { get; set; } = "";       // nome de exibição
        public string Caminho { get; set; } = "";    // caminho do .exe (botão Abrir); "" em cadastros antigos
        public string Modo { get; set; } = "todavez"; // "todavez" ou "sessao"
        public bool Ativo { get; set; } = true;
    }

    // Configuração local do RUNElock.
    // Fica em %LocalAppData%\RUNElock\config.json — pasta do usuário, sem pedir
    // administrador e sem gravar ao lado do .exe, como o pacote da Loja exige.
    // OBS: nesta build de teste o PIN fica em texto simples no arquivo local,
    // porque a tela Sobre precisa exibir o PIN atual (rede de segurança do teste).
    public class Config
    {
        // Versão do formato/estado da configuração. Ao subir esta versão, o
        // Carregar aplica as migrações (hoje: o tema volta ao Clássico, que é
        // o padrão de fábrica e o tema do mockup aprovado — apps e PIN ficam).
        public const int VersaoAtual = 1;

        public int VersaoConfig { get; set; } = 0;
        public List<AppProtegido> Apps { get; set; } = new List<AppProtegido>();
        public string PinTexto { get; set; } = "1234";
        public string TemaId { get; set; } = "classico";
        public bool IniciarComWindows { get; set; } = true; // estado inicial do mockup: ligado

        // Cartão GERAL da aba Configurações (estados iniciais = os do mockup)
        public bool PedirSenhaAoAbrir { get; set; } = true;   // PIN para abrir o próprio RUNElock
        public bool MostrarBandeja { get; set; } = true;      // ícone na bandeja do sistema
        public int InatividadeMin { get; set; } = 15;         // bloquear de novo após inatividade (0 = nunca)

        // Monetização simulada (igual ao mockup)
        public bool AnunciosRemovidos { get; set; } = false;   // estado atual
        public bool CompraLojaAnuncios { get; set; } = false;  // "recibo" da Loja p/ Restaurar compra
        public List<string> TemasComprados { get; set; } = new List<string>();
        public Dictionary<string, string> TemasAte { get; set; } = new Dictionary<string, string>(); // temaId -> ISO
        public string IlimitadoAte { get; set; } = ""; // ISO ou ""

        public static string Caminho
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RUNElock");
                return Path.Combine(dir, "config.json");
            }
        }

        public static Config Carregar()
        {
            try
            {
                if (File.Exists(Caminho))
                {
                    string json = File.ReadAllText(Caminho);
                    Config c = JsonSerializer.Deserialize<Config>(json);
                    if (c != null && c.Apps != null)
                    {
                        if (ModoTeste.Completo) c.AnunciosRemovidos = true; // teste: sem anúncios
                        // Migração: configuração de versão anterior abre no
                        // Clássico (padrão de fábrica = tema do mockup).
                        // Apps e PIN do usuário são preservados; só o tema reseta.
                        if (c.VersaoConfig < VersaoAtual)
                        {
                            c.TemaId = "classico";
                            c.VersaoConfig = VersaoAtual;
                            c.Salvar();
                        }
                        return c;
                    }
                }
            }
            catch { /* arquivo corrompido: volta ao padrão */ }

            var padrao = new Config();
            padrao.VersaoConfig = VersaoAtual; // instalação nova já nasce na versão atual (Clássico)
            if (ModoTeste.Completo) padrao.AnunciosRemovidos = true; // teste: sem anúncios
            padrao.Apps.Add(new AppProtegido
            {
                Processo = "notepad",
                Nome = "Bloco de Notas",
                Modo = "todavez",
                Ativo = true
            });
            return padrao;
        }

        public void Salvar()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Caminho));
                var op = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(Caminho, JsonSerializer.Serialize(this, op));
            }
            catch { /* sem permissão de escrita: segue sem salvar */ }
        }

        public bool IlimitadoAtivo
        {
            get
            {
                if (ModoTeste.Completo) return true; // teste: aplicativos ilimitados
                return !string.IsNullOrEmpty(IlimitadoAte) && DateTime.TryParse(IlimitadoAte, out DateTime d) && d > DateTime.Now;
            }
        }

        public bool TemaLiberado(Tema t)
        {
            if (ModoTeste.Completo) return true; // teste: todos os temas liberados
            if (t.Id == "classico") return true;
            if (TemasComprados.Contains(t.Id)) return true;
            if (TemasAte.TryGetValue(t.Id, out string iso) && DateTime.TryParse(iso, out DateTime d) && d > DateTime.Now)
                return true;
            return false;
        }

        public string EstadoTema(Tema t)
        {
            if (ModoTeste.Completo) return "Liberado (versão de teste)";
            if (t.Id == "classico") return "Liberado";
            if (TemasComprados.Contains(t.Id)) return "Comprado";
            if (TemasAte.TryGetValue(t.Id, out string iso) && DateTime.TryParse(iso, out DateTime d))
            {
                if (d > DateTime.Now) return "Liberado até " + d.ToString("dd/MM/yyyy");
                return "Bloqueado (expirou)";
            }
            return "Bloqueado";
        }

        public int QuantosTemasLiberados()
        {
            int n = 0;
            foreach (Tema t in Tema.Todos) if (TemaLiberado(t)) n++;
            return n;
        }
    }
}
