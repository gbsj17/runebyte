using System;

namespace RUNElock
{
    // Camada "Loja": tudo que é compra e recompensa de anúncio passa por aqui.
    //
    // HOJE: simulado (nenhum pagamento real acontece nesta build de teste).
    // NA LOJA: cada método desta classe liga na API de compras da Microsoft Store
    // (StoreContext / StoreAppLicense) — compra de tema e "remover anúncios" são
    // produtos digitais da Loja; a recompensa do anúncio premiado continua sendo
    // concedida aqui, depois que o anúncio termina.
    //
    // Regra da Loja: função digital dentro do app NÃO pode ser paga por fora
    // (nada de Pix/cartão próprio para tema ou recurso). Por isso o Pix de
    // "Ajude o desenvolvedor" é só doação voluntária, sem contrapartida —
    // ponto a confirmar na certificação; se a Loja implicar, vira link externo.
    public static class Loja
    {
        public const string PrecoTema = "R$ 6,90";
        public const string PrecoRemoverAnuncios = "R$ 14,90";
        public const int DiasPorAnuncio = 3;

        // Compra simulada de tema: na Loja, vira a compra do add-on do tema.
        public static void RegistrarCompraTema(Config cfg, Tema tema)
        {
            if (!cfg.TemasComprados.Contains(tema.Id))
                cfg.TemasComprados.Add(tema.Id);
            cfg.Salvar();
        }

        // Anúncio premiado assistido até o fim: libera o tema por alguns dias.
        public static void ConcederTemaPorAnuncio(Config cfg, Tema tema)
        {
            cfg.TemasAte[tema.Id] = DateTime.Now.AddDays(DiasPorAnuncio).ToString("o");
            cfg.Salvar();
        }

        // Compra simulada de "Remover anúncios": na Loja, vira o add-on durável.
        public static void RegistrarCompraRemoverAnuncios(Config cfg)
        {
            cfg.CompraLojaAnuncios = true;
            cfg.AnunciosRemovidos = true;
            cfg.Salvar();
        }

        // "Restaurar compra": na Loja, consulta as licenças da conta Microsoft.
        public static bool RestaurarCompras(Config cfg)
        {
            if (cfg.CompraLojaAnuncios)
            {
                cfg.AnunciosRemovidos = true;
                cfg.Salvar();
                return true;
            }
            return false;
        }

        // Anúncio premiado do recurso extra: aplicativos ilimitados por alguns dias.
        public static void ConcederIlimitadoPorAnuncio(Config cfg)
        {
            cfg.IlimitadoAte = DateTime.Now.AddDays(DiasPorAnuncio).ToString("o");
            cfg.Salvar();
        }
    }
}
