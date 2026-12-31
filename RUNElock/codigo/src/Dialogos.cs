using System;
using System.Drawing;
using System.Windows.Forms;

namespace RUNElock
{
    // Anúncio premiado simulado: 15 segundos cronometrados, com barra de progresso.
    // Não fecha antes do fim (botão desabilitado e FormClosing cancelado).
    public class AnuncioForm : Form
    {
        private readonly Tema tema;
        private readonly string objetivo;
        private int decorridoMs = 0;
        private const int TotalMs = 15000;
        private bool concluido = false;

        private Label lblTempo;
        private ProgressBar barra;
        private Button btnFechar;
        private Timer timer;

        public AnuncioForm(Tema tema, string objetivo)
        {
            this.tema = tema;
            this.objetivo = objetivo;

            Text = "Anúncio";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(430, 330);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = tema.Fundo;
            ForeColor = tema.Texto;

            var lblAnuncio = new Label
            {
                Text = "ANÚNCIO (simulação)",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = tema.TextoFraco,
                Location = new Point(20, 14),
                Size = new Size(390, 18)
            };
            Controls.Add(lblAnuncio);

            var painelAd = new Panel
            {
                BackColor = tema.Painel,
                Location = new Point(20, 40),
                Size = new Size(390, 150)
            };
            Controls.Add(painelAd);

            var lblMarca = new Label
            {
                Text = "Sua marca aqui",
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = tema.Destaque,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 35),
                Size = new Size(390, 40)
            };
            painelAd.Controls.Add(lblMarca);

            var lblAd = new Label
            {
                Text = "Espaço do anúncio premiado.\nNa versão da Loja, aqui entra o vídeo do anunciante.",
                Font = new Font("Segoe UI", 10),
                ForeColor = tema.Texto,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 82),
                Size = new Size(390, 44)
            };
            painelAd.Controls.Add(lblAd);

            var lblObjetivo = new Label
            {
                Text = objetivo,
                Font = new Font("Segoe UI", 10),
                ForeColor = tema.Texto,
                Location = new Point(20, 202),
                Size = new Size(390, 22)
            };
            Controls.Add(lblObjetivo);

            lblTempo = new Label
            {
                Text = "Aguarde 15s…",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = tema.Destaque,
                Location = new Point(20, 228),
                Size = new Size(390, 22)
            };
            Controls.Add(lblTempo);

            barra = new ProgressBar
            {
                Minimum = 0,
                Maximum = TotalMs,
                Value = 0,
                Location = new Point(20, 254),
                Size = new Size(390, 14)
            };
            Controls.Add(barra);

            btnFechar = new Button
            {
                Text = "Aguarde o fim do anúncio…",
                Enabled = false,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(20, 280),
                Size = new Size(390, 38),
                BackColor = tema.Painel,
                ForeColor = tema.Texto,
                FlatStyle = FlatStyle.Flat
            };
            btnFechar.FlatAppearance.BorderColor = tema.Destaque;
            btnFechar.Click += (s, e) =>
            {
                if (!concluido) return;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnFechar);

            timer = new Timer { Interval = 200 };
            timer.Tick += (s, e) =>
            {
                decorridoMs += 200;
                if (decorridoMs >= TotalMs)
                {
                    decorridoMs = TotalMs;
                    timer.Stop();
                    concluido = true;
                    barra.Value = TotalMs;
                    lblTempo.Text = "Anúncio concluído!";
                    btnFechar.Text = "Fechar e liberar";
                    btnFechar.Enabled = true;
                    btnFechar.Focus();
                }
                else
                {
                    barra.Value = decorridoMs;
                    int restam = (int)Math.Ceiling((TotalMs - decorridoMs) / 1000.0);
                    lblTempo.Text = "Aguarde " + restam + "s…";
                }
            };
            Shown += (s, e) => timer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!concluido)
            {
                e.Cancel = true; // não fecha antes do fim, igual ao mockup
                return;
            }
            base.OnFormClosing(e);
        }
    }

    // Janelinha de desbloqueio de tema: comprar (permanente) ou assistir ao anúncio (3 dias).
    public class DesbloquearTemaForm : Form
    {
        public enum Resultado { Nenhum, Comprar, Assistir }
        public Resultado Escolha { get; private set; } = Resultado.Nenhum;

        public DesbloquearTemaForm(Tema temaAlvo, Tema temaAtual)
        {
            Text = "Desbloquear tema";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(430, 300);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = temaAtual.Fundo;
            ForeColor = temaAtual.Texto;

            var amostra = new Panel
            {
                BackColor = temaAlvo.Fundo,
                Location = new Point(20, 18),
                Size = new Size(390, 64)
            };
            Controls.Add(amostra);
            var lblAmostra = new Label
            {
                Text = "Tema " + temaAlvo.NomeCurto,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = temaAlvo.Destaque,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 0),
                Size = new Size(390, 64)
            };
            amostra.Controls.Add(lblAmostra);

            var lbl = new Label
            {
                Text = "Este tema está bloqueado. Escolha como desbloquear:",
                Font = new Font("Segoe UI", 11),
                ForeColor = temaAtual.Texto,
                Location = new Point(20, 96),
                Size = new Size(390, 24)
            };
            Controls.Add(lbl);

            var btnComprar = new Button
            {
                Text = "Comprar tema — R$ 6,90 (pra sempre)",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(20, 132),
                Size = new Size(390, 46),
                BackColor = temaAtual.Destaque,
                ForeColor = temaAtual.Fundo,
                FlatStyle = FlatStyle.Flat
            };
            btnComprar.FlatAppearance.BorderColor = temaAtual.Destaque;
            btnComprar.Click += (s, e) =>
            {
                var r = MessageBox.Show(
                    "Compra simulada da Microsoft Store.\n\nTema " + temaAlvo.NomeCurto + " — R$ 6,90\nConfirmar a compra (simulação)?",
                    "Microsoft Store (simulação)",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
                if (r == DialogResult.OK)
                {
                    Escolha = Resultado.Comprar;
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };
            Controls.Add(btnComprar);

            var btnAssistir = new Button
            {
                Text = "Assistir ao anúncio (libera por 3 dias)",
                Font = new Font("Segoe UI", 11),
                Location = new Point(20, 188),
                Size = new Size(390, 46),
                BackColor = temaAtual.Painel,
                ForeColor = temaAtual.Texto,
                FlatStyle = FlatStyle.Flat
            };
            btnAssistir.FlatAppearance.BorderColor = temaAtual.Destaque;
            btnAssistir.Click += (s, e) =>
            {
                Escolha = Resultado.Assistir;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnAssistir);

            var btnCancelar = new Button
            {
                Text = "Agora não",
                Location = new Point(20, 244),
                Size = new Size(390, 34),
                BackColor = temaAtual.Painel,
                ForeColor = temaAtual.TextoFraco,
                FlatStyle = FlatStyle.Flat
            };
            btnCancelar.FlatAppearance.BorderColor = temaAtual.Painel;
            btnCancelar.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancelar);
        }
    }

    // Ajude o desenvolvedor: Pix fictício, só visual — não libera nada.
    // PONTO A CONFIRMAR NA CERTIFICAÇÃO DA MICROSOFT STORE: doação voluntária
    // sem contrapartida costuma ser aceita; se a Loja implicar, este botão vira
    // um link para a página da RUNEbyte fora do app. Nenhuma função digital do
    // app é paga por aqui — compras de função são só pela Loja (classe Loja).
    public class PixForm : Form
    {
        public PixForm(Tema tema)
        {
            Text = "Ajude o desenvolvedor";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(430, 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = tema.Fundo;
            ForeColor = tema.Texto;

            var lbl = new Label
            {
                Text = "Se o RUNElock te ajuda, você pode fazer uma doação voluntária.\nÉ só um agradecimento: não libera nenhum recurso.",
                Font = new Font("Segoe UI", 10),
                ForeColor = tema.Texto,
                Location = new Point(20, 16),
                Size = new Size(390, 44)
            };
            Controls.Add(lbl);

            var lblValor = new Label
            {
                Text = "Valor:",
                Font = new Font("Segoe UI", 10),
                ForeColor = tema.Texto,
                Location = new Point(20, 68),
                Size = new Size(50, 30)
            };
            Controls.Add(lblValor);

            var txtValor = new TextBox
            {
                Text = "10",
                Font = new Font("Segoe UI", 11),
                Location = new Point(160, 68),
                Size = new Size(110, 28),
                BackColor = tema.Painel,
                ForeColor = tema.Texto
            };

            int[] valores = { 5, 10, 20 };
            for (int i = 0; i < valores.Length; i++)
            {
                int v = valores[i];
                var b = new Button
                {
                    Text = "R$ " + v,
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    Location = new Point(20 + i * 48, 68),
                    Size = new Size(44, 30),
                    BackColor = tema.Painel,
                    ForeColor = tema.Texto,
                    FlatStyle = FlatStyle.Flat
                };
                b.FlatAppearance.BorderColor = tema.Destaque;
                b.Click += (s, e) => txtValor.Text = v.ToString();
                Controls.Add(b);
            }
            Controls.Add(txtValor);

            var lblChave = new Label
            {
                Text = "Pix copia e cola (fictício, só para o teste):",
                Font = new Font("Segoe UI", 10),
                ForeColor = tema.Texto,
                Location = new Point(20, 112),
                Size = new Size(390, 22)
            };
            Controls.Add(lblChave);

            var txtChave = new TextBox
            {
                Text = "00020126580014BR.GOV.BCB.PIX0136runelock-exemplo-ficticio-1234567890abcdef5204000053039865802BR5913RUNEbyte TESTE6009JEQUIE62070503***6304ABCD",
                ReadOnly = true,
                Multiline = true,
                Font = new Font("Consolas", 9),
                Location = new Point(20, 138),
                Size = new Size(390, 90),
                BackColor = tema.Painel,
                ForeColor = tema.Texto
            };
            Controls.Add(txtChave);

            var btnCopiar = new Button
            {
                Text = "Copiar código Pix",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(20, 240),
                Size = new Size(390, 42),
                BackColor = tema.Destaque,
                ForeColor = tema.Fundo,
                FlatStyle = FlatStyle.Flat
            };
            btnCopiar.FlatAppearance.BorderColor = tema.Destaque;
            btnCopiar.Click += (s, e) =>
            {
                try { Clipboard.SetText(txtChave.Text); } catch { }
                MessageBox.Show("Código Pix (fictício) copiado. Obrigado pelo apoio!",
                    "Ajude o desenvolvedor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            Controls.Add(btnCopiar);

            var btnFechar = new Button
            {
                Text = "Fechar",
                Location = new Point(20, 292),
                Size = new Size(390, 34),
                BackColor = tema.Painel,
                ForeColor = tema.Texto,
                FlatStyle = FlatStyle.Flat
            };
            btnFechar.FlatAppearance.BorderColor = tema.Painel;
            btnFechar.Click += (s, e) => Close();
            Controls.Add(btnFechar);
        }
    }
}
