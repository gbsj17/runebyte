namespace RUNElock
{
    // FLAG DE COMPILAÇÃO — MODO_TESTE_COMPLETO
    //
    // Completo = true  -> build de TESTE do Genival: todas as funções ativadas
    //                     (4 temas liberados, aplicativos ilimitados, sem anúncios,
    //                     sem compra e sem anúncio premiado). Nada fica bloqueado.
    // Completo = false -> comportamento de Loja (mockup): temas/recursos pagos
    //                     ou liberados por anúncio, limite do plano grátis etc.
    //
    // Para gerar a versão de Loja, basta trocar para false e recompilar.
    public static class ModoTeste
    {
        public const bool Completo = true;
    }
}
