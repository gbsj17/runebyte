# RUNElock — técnica e Microsoft Store

## Como funciona (desenho)

- Programa do Windows que roda em segundo plano na sessão do usuário, com ícone na bandeja.
- Observa a abertura dos aplicativos protegidos (janela/processo em primeiro plano) e, ao detectar um deles sem liberação válida, mostra a tela de senha por cima e só devolve o foco com a senha certa.
- Senha guardada só como resumo com sal (hash), nunca em texto puro. Tentativas erradas com espera crescente.
- Configuração local por usuário do Windows. Nada sai da máquina além de anúncio, compra e doação, que são dos serviços deles.
- Iniciar com o Windows opcional, pela inicialização do usuário.

## Limites técnicos honestos

- Administrador da máquina pode encerrar ou desinstalar. O produto protege contra uso casual na mesma sessão, não contra o dono do sistema.
- Aplicativo protegido já aberto antes do RUNElock iniciar: decidir se bloqueia ao focar ou só na abertura.
- Tela de senha precisa vencer sempre o foco do aplicativo protegido, sem travar o computador se algo falhar (saída segura: fechar o protegido).

## Microsoft Store

- Publicador: RUNEbyte, mesma conta do RUNEprinter (já publicado e ao vivo em 29/12/2026).
- A certificação olha com lupa aplicativo que observa a abertura de outros. Concorrentes de bloqueio de aplicativo existem na Loja, então há caminho; a descrição e as notas para a certificação precisam deixar claro: é o dono do computador protegendo os próprios aplicativos, sem leitura de conteúdo, sem coleta de dados.
- Política de privacidade própria, hospedada, declarando anúncios e compras.
- Compra de remover anúncios pela Loja (compra dentro do aplicativo). Doação Pix: confirmar a regra na certificação (ver MONETIZACAO.md).
- Classificação etária pelo questionário IARC, como no RUNEprinter.

## Ordem sugerida

1. Protótipo local: bandeja, lista de aplicativos, tela de senha, bloqueio de um aplicativo de teste.
2. Configurações completas e senha com hash.
3. Anúncios leves e premiado em ambiente de teste.
4. Compra de remover anúncios e restaurar.
5. Doação, política de privacidade, descrição da Loja e certificação.

## Decisões que faltam

- Linguagem/ferramenta de construção (o Claude constrói, como no RUNEprinter; decidir com ele).
- PIN numérico, senha completa ou os dois.
- Bloquear aplicativo já aberto ao focar, ou só na abertura.
- Preço, limite grátis e dias do premiado (ver MONETIZACAO.md).
