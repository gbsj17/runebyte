using System.Drawing;

namespace RUNElock
{
    // Temas de cor do RUNElock — as 4 paletas do mockup aprovado.
    // Fundo/Painel/Cartao/Texto/Destaque são as cores da CASCA (fundo da janela
    // atrás do WebView2, tela de reserva, diálogos): seguem as variáveis do
    // mockup — Fundo = --areia, Painel = --areia-2, Cartao = --branco,
    // Texto = --tinta, TextoFraco = --tinta-2, Destaque = --dourado.
    // A página HTML tem as variáveis completas de cada tema.
    public class Tema
    {
        public string Id;
        public string Nome;
        public string NomeCurto;
        public Color Azul;      // --azul (1ª faixa da amostra do tema no mockup)
        public Color Fundo;
        public Color Painel;
        public Color Cartao;
        public Color Texto;
        public Color TextoFraco;
        public Color Destaque;

        public static Tema[] Todos = new Tema[]
        {
            new Tema
            {
                Id = "classico",
                Nome = "Clássico (azul-marinho e dourado)",
                NomeCurto = "Clássico",
                Azul = Color.FromArgb(21, 46, 80),       // --azul #152e50
                Fundo = Color.FromArgb(244, 241, 234),   // --areia #f4f1ea
                Painel = Color.FromArgb(236, 229, 213),  // --areia-2 #ece5d5
                Cartao = Color.FromArgb(255, 255, 255),  // --branco #ffffff
                Texto = Color.FromArgb(28, 39, 51),      // --tinta #1c2733
                TextoFraco = Color.FromArgb(90, 102, 114), // --tinta-2 #5a6672
                Destaque = Color.FromArgb(250, 192, 67)  // --dourado #fac043
            },
            new Tema
            {
                Id = "noturno",
                Nome = "Noturno (grafite)",
                NomeCurto = "Noturno",
                Azul = Color.FromArgb(74, 127, 181),     // --azul #4a7fb5
                Fundo = Color.FromArgb(21, 24, 30),      // --areia #15181e
                Painel = Color.FromArgb(27, 31, 39),     // --areia-2 #1b1f27
                Cartao = Color.FromArgb(35, 40, 51),     // --branco #232833
                Texto = Color.FromArgb(232, 235, 240),   // --tinta #e8ebf0
                TextoFraco = Color.FromArgb(154, 163, 175), // --tinta-2 #9aa3af
                Destaque = Color.FromArgb(245, 185, 63)  // --dourado #f5b93f
            },
            new Tema
            {
                Id = "oceano",
                Nome = "Oceano (verde-azulado e menta)",
                NomeCurto = "Oceano",
                Azul = Color.FromArgb(11, 79, 92),       // --azul #0b4f5c
                Fundo = Color.FromArgb(237, 246, 243),   // --areia #edf6f3
                Painel = Color.FromArgb(220, 239, 233),  // --areia-2 #dcefe9
                Cartao = Color.FromArgb(255, 255, 255),  // --branco #ffffff
                Texto = Color.FromArgb(28, 39, 51),      // --tinta #1c2733
                TextoFraco = Color.FromArgb(90, 102, 114), // --tinta-2 #5a6672
                Destaque = Color.FromArgb(63, 208, 192)  // --dourado #3fd0c0
            },
            new Tema
            {
                Id = "ametista",
                Nome = "Ametista (roxo e rosa)",
                NomeCurto = "Ametista",
                Azul = Color.FromArgb(61, 42, 110),      // --azul #3d2a6e
                Fundo = Color.FromArgb(243, 238, 251),   // --areia #f3eefb
                Painel = Color.FromArgb(233, 224, 247),  // --areia-2 #e9e0f7
                Cartao = Color.FromArgb(255, 255, 255),  // --branco #ffffff
                Texto = Color.FromArgb(36, 28, 51),      // --tinta #241c33
                TextoFraco = Color.FromArgb(106, 95, 122), // --tinta-2 #6a5f7a
                Destaque = Color.FromArgb(242, 167, 216) // --dourado #f2a7d8
            }
        };

        public static Tema PorId(string id)
        {
            foreach (Tema t in Todos)
                if (t.Id == id) return t;
            return Todos[0];
        }
    }
}
