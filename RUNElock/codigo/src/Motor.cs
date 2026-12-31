using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

namespace RUNElock
{
    // Motor de bloqueio do RUNElock — a lógica real, separada da interface:
    // vigia os processos a cada 1s, aplica os modos "toda vez" e "1x por
    // sessão", respeita a pausa com prazo e pede a tela de bloqueio por meio
    // do delegado MostrarBloqueio (quem mostra a tela é a janela principal).
    //
    // Correção de 30/12/2026 (Genival: "fica aparecendo pra desbloquear toda
    // hora"): a liberação passou a ser POR APLICATIVO (nome do processo), e
    // não mais por PID, e a tela só é pedida quando o aplicativo protegido
    // está EM FOCO. Antes, cada processo novo de um app de vários processos
    // (Edge, WhatsApp, Muse e outros de navegador/Electron criam processos
    // filhos o tempo todo, até sem janela) era tratado como um app que
    // acabou de abrir — e a tela de desbloqueio voltava sem parar, mesmo com
    // o app em segundo plano. App em segundo plano não pede PIN: o pedido
    // aparece na hora em que a pessoa volta para o app, que é quando ela
    // vai usar.
    public class Motor
    {
        // Liberado = PIN certo. Cancelado = usuário apertou Cancelar/Esc na
        // tela de bloqueio: fecha sem liberar e esse foco é dispensado (a
        // tela só volta quando o app sair de foco e retornar, ou no
        // "Bloquear tudo").
        public enum ResultadoBloqueio { Liberado, Cancelado }

        private readonly Config cfg;
        private readonly Func<AppProtegido, ResultadoBloqueio> mostrarBloqueio;
        private readonly Timer timer;
        private bool bloqueando = false;
        private bool pausadoNaUltimaVerificacao = false;

        // Liberações por APLICATIVO (nome do processo, sem .exe) — nunca por
        // PID: um app de vários processos é um app só para o usuário.
        private readonly HashSet<string> liberadosSessao = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> liberadosTodaVez = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> todaVezForaDeFoco = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // App dispensado pelo Cancelar (nome do processo): enquanto ele
        // continuar em foco, a tela não volta; trocou de app, a dispensa acaba.
        private string dispensado = null;

        public bool Protegendo { get; private set; } = false;
        public DateTime PausadoAte { get; private set; } = DateTime.MinValue;
        public bool Pausado { get { return DateTime.Now < PausadoAte; } }

        // Última liberação com PIN — base do "bloquear de novo após
        // inatividade" do cartão Geral (cfg.InatividadeMin; 0 = nunca).
        private DateTime ultimaLiberacao = DateTime.MinValue;

        // Avisado quando o estado muda (proteção, pausa) para a interface se redesenhar.
        public event Action EstadoMudou;

        public Motor(Config cfg, Func<AppProtegido, ResultadoBloqueio> mostrarBloqueio)
        {
            this.cfg = cfg;
            this.mostrarBloqueio = mostrarBloqueio;
            timer = new Timer { Interval = 1000 };
            timer.Tick += Tick;
        }

        private void Avisar()
        {
            pausadoNaUltimaVerificacao = Pausado;
            EstadoMudou?.Invoke();
        }

        public void Ligar()
        {
            if (Protegendo) return;
            Protegendo = true;
            liberadosSessao.Clear();
            liberadosTodaVez.Clear();
            todaVezForaDeFoco.Clear();
            dispensado = null;
            timer.Start();
            Avisar();
        }

        public void Parar()
        {
            if (!Protegendo) return;
            Protegendo = false;
            timer.Stop();
            Avisar();
        }

        public void Alternar()
        {
            if (Protegendo) Parar(); else Ligar();
        }

        // Pausa de verdade: o vigia para de bloquear e volta sozinho quando o
        // prazo vence (Pausado é calculado pelo relógio a cada verificação).
        public void Pausar(int minutos)
        {
            PausadoAte = DateTime.Now.AddMinutes(minutos);
            Avisar();
        }

        public void Reativar()
        {
            PausadoAte = DateTime.MinValue;
            Avisar();
        }

        public void BloquearTudo()
        {
            liberadosSessao.Clear();
            liberadosTodaVez.Clear();
            todaVezForaDeFoco.Clear();
            dispensado = null;
            if (!Protegendo) Ligar();
            Avisar();
        }

        // Aplicativo protegido pelo nome do processo ("" se não for protegido).
        private AppProtegido AppPorProcesso(string nomeProc)
        {
            if (string.IsNullOrEmpty(nomeProc)) return null;
            foreach (AppProtegido a in cfg.Apps)
            {
                if (a.Ativo && string.Equals(a.Processo, nomeProc, StringComparison.OrdinalIgnoreCase))
                    return a;
            }
            return null;
        }

        // Nome do processo que está com a janela em foco agora ("" se não der
        // para saber). É o processo DONO da janela em foco — não o "processo
        // principal" de cada app, que muda de janela para janela.
        private string ProcessoEmFoco()
        {
            try
            {
                IntPtr foco = GetForegroundWindow();
                if (foco == IntPtr.Zero) return "";
                GetWindowThreadProcessId(foco, out int pid);
                if (pid == 0 || pid == Process.GetCurrentProcess().Id) return "";
                using (Process p = Process.GetProcessById(pid))
                    return p.ProcessName;
            }
            catch { return ""; }
        }

        private void Tick(object sender, EventArgs e)
        {
            // A pausa venceu sozinha? Avisa a interface para atualizar o estado.
            if (pausadoNaUltimaVerificacao && !Pausado) Avisar();
            else pausadoNaUltimaVerificacao = Pausado;

            // Inatividade: passou do prazo desde a última liberação, as
            // liberações vencem e o PIN volta a ser pedido.
            if (cfg.InatividadeMin > 0 && ultimaLiberacao != DateTime.MinValue &&
                (liberadosSessao.Count > 0 || liberadosTodaVez.Count > 0) &&
                (DateTime.Now - ultimaLiberacao).TotalMinutes >= cfg.InatividadeMin)
            {
                liberadosSessao.Clear();
                liberadosTodaVez.Clear();
                todaVezForaDeFoco.Clear();
            }

            if (!Protegendo || bloqueando || Pausado) return;

            // Quais aplicativos protegidos estão abertos (basta um processo
            // com o nome — os filhos/helpers contam como o mesmo app).
            var vivos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (Process p in Process.GetProcesses())
                {
                    try
                    {
                        if (AppPorProcesso(p.ProcessName) != null) vivos.Add(p.ProcessName);
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { return; }

            // Esquece quem fechou por completo: abrir de novo pede o PIN de novo.
            liberadosSessao.RemoveWhere(nome => !vivos.Contains(nome));
            todaVezForaDeFoco.RemoveWhere(nome => !vivos.Contains(nome));
            var mortos = new List<string>();
            foreach (string nome in liberadosTodaVez.Keys) if (!vivos.Contains(nome)) mortos.Add(nome);
            foreach (string nome in mortos) liberadosTodaVez.Remove(nome);
            if (dispensado != null && !vivos.Contains(dispensado)) dispensado = null;

            // Só pede o PIN do aplicativo que está EM FOCO: é ele que a
            // pessoa vai usar agora. App protegido aberto em segundo plano
            // (ou processo filho sem janela) não chama a tela.
            string focoNome = ProcessoEmFoco();
            AppProtegido alvoApp = AppPorProcesso(focoNome);
            if (alvoApp == null)
            {
                // Foco em outro app: os liberados "toda vez" ficam marcados
                // como fora de foco (na volta, pedem de novo) e a dispensa do
                // Cancelar acaba (na volta do app dispensado, bloqueia).
                foreach (string nome in liberadosTodaVez.Keys) todaVezForaDeFoco.Add(nome);
                if (dispensado != null && !string.Equals(dispensado, focoNome, StringComparison.OrdinalIgnoreCase))
                    dispensado = null;
                return;
            }

            // Dispensado pelo Cancelar: enquanto esse app estiver em foco,
            // não mostra a tela de novo.
            if (dispensado != null && string.Equals(dispensado, focoNome, StringComparison.OrdinalIgnoreCase))
                return;

            bool pedir;
            if (alvoApp.Modo == "sessao")
            {
                pedir = !liberadosSessao.Contains(focoNome);
            }
            else // toda vez
            {
                if (liberadosTodaVez.TryGetValue(focoNome, out DateTime quando))
                {
                    // Liberado: só pede de novo se o app saiu de foco e
                    // voltou, passados alguns segundos da liberação.
                    pedir = todaVezForaDeFoco.Contains(focoNome) &&
                            (DateTime.Now - quando).TotalSeconds > 3;
                    if (pedir)
                    {
                        liberadosTodaVez.Remove(focoNome);
                        todaVezForaDeFoco.Remove(focoNome);
                    }
                }
                else pedir = true;
            }
            if (!pedir) return;

            bloqueando = true;
            try
            {
                ResultadoBloqueio resultado = mostrarBloqueio(alvoApp);
                if (resultado == ResultadoBloqueio.Liberado)
                {
                    ultimaLiberacao = DateTime.Now;
                    if (alvoApp.Modo == "sessao") liberadosSessao.Add(focoNome);
                    else
                    {
                        liberadosTodaVez[focoNome] = DateTime.Now;
                        todaVezForaDeFoco.Remove(focoNome);
                    }
                }
                else
                {
                    // Cancelou: dispensa este foco (a tela não fica em loop).
                    dispensado = focoNome;
                }
            }
            catch { /* processo pode ter fechado durante o bloqueio; ignora */ }
            finally { bloqueando = false; }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr hWnd, out int processoId);
    }
}
