# RUNElock — Registro de versões

Registro oficial das versões do RUNElock a partir de 30/12/2026.
A numeração abaixo é retroativa: cobre as entregas reais já feitas antes de existir este controle.

**Regra:** toda entrega nova sobe a versão (nos três `.csproj` — app, setup e vigia) e ganha uma linha nesta tabela **antes** de ser postada. A versão exibida na tela Sobre do app vem do `<Version>` do `.csproj`, então os dois nunca desencontram.

| Versão | Data | O que mudou |
|---|---|---|
| 0.1.0 | 30/12/2026 | Primeira build funcional, em WinForms. Rejeitada pelo visual (nada a ver com o mockup). |
| 0.2.0 | 30/12/2026 | Interface refeita em WebView2 (HTML/CSS Fluent), executável único, estrutura pronta pra Microsoft Store. |
| 0.3.0 | 30/12/2026 | Build fiel ao mockup: janela 920×640 que abraça o conteúdo, Configurações em grade (4 temas lado a lado), tela de bloqueio sem cartão (PIN confere sozinho), PIN ao abrir o programa, re-bloqueio por inatividade. |
| 0.4.0 | 30/12/2026 | Correção do motor de bloqueio: liberação por aplicativo (não mais por processo) e PIN só pedido com o app protegido em foco — fim do "fica desbloqueando toda hora". |
| 0.5.0 | 30/12/2026 | Proteção contra fechamento: Sair só com PIN, processo nega o "Finalizar tarefa" do Gerenciador de Tarefas, serviço vigia `RUNElockVigia` relança o app se ele for morto, desinstalador pede PIN e o instalador roda elevado (UAC uma vez). Pacote da loja (MSIX) preparado em `pacote-loja/` (manifest com serviço empacotado e tarefa de inicialização). |
