using System;
using System.Drawing;
using System.Windows.Forms;

namespace RUNElockSetup
{
    // Pedido de PIN nativo do instalador/desinstalador — a mesma ideia da
    // tela de bloqueio do app, numa janelinha simples nas cores do mockup
    // (o instalador não tem a página de bloqueio do app; esta é a adaptação
    // com o que o setup já tem). Só fecha com DialogResult.OK quando o PIN
    // confere; Cancelar ou fechar a janela = sem PIN, nada acontece.
    public class PinForm : Form
    {
        private static readonly Color Areia = Color.FromArgb(244, 241, 234);   // --areia
        private static readonly Color Azul = Color.FromArgb(21, 46, 80);       // --azul
        private static readonly Color Dourado = Color.FromArgb(250, 192, 67);  // --dourado
        private static readonly Color Tinta2 = Color.FromArgb(90, 102, 114);   // --tinta-2
        private static readonly Color Vermelho = Color.FromArgb(192, 57, 43);

        private readonly string pinEsperado;
        private TextBox txtPin;
        private Label lblErro;

        public PinForm(string pinEsperado, string motivo)
        {
            this.pinEsperado = pinEsperado ?? "";

            Text = "RUNElock — PIN necessário";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(380, 246);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Areia;
            Icon = SystemIcons.Shield;
            Font = new Font("Segoe UI", 10.5f);

            var lblTitulo = new Label
            {
                Text = "Desinstalação protegida",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Azul,
                Location = new Point(22, 16),
                Size = new Size(336, 26)
            };
            Controls.Add(lblTitulo);

            var lblTexto = new Label
            {
                Text = motivo,
                ForeColor = Tinta2,
                Location = new Point(22, 48),
                Size = new Size(336, 40)
            };
            Controls.Add(lblTexto);

            txtPin = new TextBox
            {
                PasswordChar = '●',
                TextAlign = HorizontalAlignment.Center,
                Font = new Font("Segoe UI", 16),
                Location = new Point(70, 96),
                Size = new Size(240, 38),
                MaxLength = 6
            };
            Controls.Add(txtPin);

            lblErro = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Vermelho,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(22, 140),
                Size = new Size(336, 20)
            };
            Controls.Add(lblErro);

            var btnCancelar = new Button
            {
                Text = "Cancelar",
                Location = new Point(128, 176),
                Size = new Size(110, 42),
                BackColor = Color.FromArgb(255, 253, 247),
                ForeColor = Azul,
                FlatStyle = FlatStyle.Flat
            };
            btnCancelar.FlatAppearance.BorderColor = Color.FromArgb(221, 211, 189);
            btnCancelar.DialogResult = DialogResult.Cancel;
            Controls.Add(btnCancelar);
            CancelButton = btnCancelar;

            var btnOk = new Button
            {
                Text = "Continuar",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(248, 176),
                Size = new Size(110, 42),
                BackColor = Dourado,
                ForeColor = Azul,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderColor = Dourado;
            btnOk.Click += (s, e) => Conferir();
            Controls.Add(btnOk);
            AcceptButton = btnOk;

            Shown += (s, e) => txtPin.Focus();
        }

        private void Conferir()
        {
            if (txtPin.Text == pinEsperado)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                lblErro.Text = "PIN incorreto. Tente de novo.";
                txtPin.Clear();
                txtPin.Focus();
            }
        }
    }
}
