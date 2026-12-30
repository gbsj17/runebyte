# RUNElock — Fazer e não fazer

Anotações permanentes do projeto, no estilo das regras que o Claude segue no RUNElog (LISTA-NEGRA, DECISOES). Criadas em 30/12/2026, depois da entrega da interface em WinForms que o Genival reprovou. Valem para o RUNElock e, no que couber, para todos os programas Windows da RUNEbyte.

## FAZER

- **Interface igual ao mockup aprovado.** O mockup é a referência: antes de entregar qualquer tela, gerar a imagem da interface nova no mesmo tamanho e comparar com o mockup item por item (cabeçalho, abas, cartões, interruptor, botões, rodapé). Diferença encontrada volta pra correção e compara de novo. Só entrega quando a comparação passa.
- **Tecnologia atual da Microsoft.** Programas baseados na interface atual do Windows 10/11 (linguagem Fluent: Segoe UI, cantos arredondados, cartões, interruptores do sistema) e distribuídos pela Microsoft Store (pacote MSIX). Interface web só com WebView2 (runtime do Edge, atual).
- **Função mostrada é função que funciona.** Tudo que a tela exibe funciona de verdade: iniciar com o Windows registra, pausa pausa e volta, bandeja encerra, desinstalação limpa tudo. Simulação só onde o Genival pediu simulação (compra e anúncio nas telas de monetização) e sempre marcada como simulação.
- **Testar antes de dizer que está pronto.** Compilar, rodar o que dá pra rodar, conferir com print. O que não foi testado em máquina real é dito na entrega, item por item.
- **Qualidade antes de velocidade.** Se acertar exige mais uma rodada de comparação e correção, faz a rodada. O Genival autorizou demorar mais.
- **Aprender com o erro e registrar aqui.** Todo erro que o Genival apontar vira uma linha neste documento, pra não se repetir.
- **Tudo em português**, identidade RUNEbyte (azul-marinho e dourado no tema Clássico), PIN de teste visível no Sobre pra nunca prender a máquina de ninguém.

## NÃO FAZER

- **Nada de tecnologia antiga.** WinForms e controles com cara de Windows antigo estão proibidos — foi o erro da v0.1/v0.2: o motor funcionava, mas a cara saiu "horrível" (palavra do Genival) e nada parecida com o mockup.
- **Não entregar "parecido".** Sem comparação com o mockup, não há entrega de interface. "Quase igual" é não.
- **Não chutar.** Medida, cor, texto e comportamento vêm do mockup, do cadastro ou do Genival — nunca de invenção na hora. Na dúvida, conferir a referência ou perguntar.
- **Não esconder limitação.** Atalho não testado, função simplificada, arquivo sem assinatura: tudo é dito na entrega, sem maquiagem.
- **Não apresentar simulação como função real**, nem função visual/decorativa como se funcionasse.
- **Não embutir o que o PC já tem** nas builds de teste do Genival (runtime .NET vai fora; a entrega de teste é o app, arquivo único) — a build da Loja é outra, empacotada em MSIX.
- **Não travar a máquina do usuário.** Toda tela de bloqueio tem saída pelo PIN, e o PIN atual fica visível no Sobre enquanto for build de teste.

## Erros já aprendidos (não repetir)

1. **30/12/2026 — Interface em WinForms.** Entregue com controles nativos antigos, área vazia gigante e botão "Cancelar" do instalador cortado. Lição: a tecnologia da tela define o visual; mockup em HTML pede tela em tecnologia atual (WebView2/WinUI), e layout se confere em print antes de entregar.
2. **30/12/2026 — Entregar sem comparar.** A v0.2 foi entregue como "igual ao mockup" sem nenhuma comparação lado a lado. Lição: comparar é etapa obrigatória, não opinião.
3. **30/12/2026 — Comparar só a tela principal e chutar a geometria.** A rodada seguinte mediu cores e componentes da aba Aplicativos, mas o instalador ficou com o visual antigo, a janela abriu estreita (~520px) com um vão vazio embaixo, a aba Configurações saiu em pilha vertical em vez da grade do mockup (temas 4 lado a lado; Senha e Geral lado a lado) e a tela de bloqueio foi desenhada de memória — o mockup não tem cartão central nem tecla OK: é overlay solto sobre o gradiente, com conferência automática do PIN ao completar os dígitos. Lições: comparar TODAS as telas (programa, bloqueio, instalador, desinstalador); medir também a GEOMETRIA (largura da janela, posição e tamanho de cada elemento, colunas da grade), não só cores; e ler a especificação real de cada tela antes de reproduzi-la, nunca de memória.
