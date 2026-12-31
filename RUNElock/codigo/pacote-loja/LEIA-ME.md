# Pacote da loja (MSIX) — RUNElock

Preparação do pacote da Microsoft Store da v0.5.0. **O `.msix` ainda não foi gerado** — esta pasta tem o manifesto e as instruções; a geração é etapa de Windows (ver abaixo).

## O que o pacote declara (`Package.appxmanifest`)

- **Identidade** `RUNEbyte.RUNElock`, versão do pacote `0.5.0.0`, publisher `CN=RUNEbyte` (placeholder — o valor final sai da conta de desenvolvedor da RUNEbyte no Partner Center; a Loja assina o pacote na publicação).
- **App** `RUNElock.exe` como aplicativo desktop completo (`Windows.FullTrustApplication`, capacidade `runFullTrust`).
- **Serviço empacotado** (`windows.service`): `RUNElockVigia.exe` registrado como serviço de início automático, conta LocalSystem. Instalando pela Loja, o Windows registra o serviço junto com o pacote — **sem prompt de UAC** — e ele sobe no boot, antes do login. É o mesmo vigia que o Setup solto instala pedindo elevação uma única vez.
- **Tarefa de inicialização** (`windows.startupTask`): o app abre sozinho no login do usuário, já protegido, sem clique.

Arquivos esperados na raiz do pacote: `RUNElock.exe`, `RUNElockVigia.exe` e `Assets\*.png` (logos nas medidas citadas no manifesto — ainda a gerar).

## O que falta pra gerar o `.msix`

1. **Máquina Windows** com o Windows SDK: `MakeAppx.exe` (empacotar) e `SignTool.exe` (assinar), ou a **MSIX Packaging Tool**. Nada disso roda nesta VM Linux — por isso o pacote não foi gerado aqui.
2. **Certificado/identidade da conta de desenvolvedor** da Microsoft (Partner Center): a identidade final do pacote (nome e publisher) é reservada lá, e a submissão à Loja dispensa certificado próprio (a Loja assina), mas builds de teste locais pedem um certificado de desenvolvimento instalado na máquina de teste.
3. **Logos** nas medidas do manifesto (`StoreLogo`, `Square150x150Logo`, `Square44x44Logo`, `Wide310x150Logo`, `SplashScreen`).

## O que a certificação vai pedir

Capacidades restritas exigem justificativa no Partner Center na submissão:

- **`runFullTrust`** — justificar que o RUNElock é um bloqueador de aplicativos: precisa observar a abertura de outros programas e exibir a tela de bloqueio sobre eles, o que um app em sandbox não faz.
- **Serviço empacotado (`windows.service`)** — justificar que a proteção contra fechamento depende de um vigia em nível de sistema que relança o app e impede o encerramento sem PIN (equivalente ao comportamento de antivírus).
