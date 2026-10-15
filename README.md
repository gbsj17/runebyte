# RUNEbyte — Site Institucional

## 📋 Sobre este Projeto

Site institucional da RUNEbyte: landing page principal + três micro-sites de produto (RUNElog, RUNEfiscal, Fábrica de Software), política de privacidade e página 404. HTML estático, sem framework — cada página roda direto no navegador. O build só gera o CSS do Tailwind e o pacote de ícones, e os dois resultados ficam versionados. **Nenhum recurso vem de CDN ou serviço de terceiros** (CSS, JS, ícones e fonte são servidos pelo próprio site).

- ✅ **Abre o `.html` direto** — `npm install` só é necessário para regerar CSS/ícones ou rodar o check
- ✅ **Tailwind CSS 3 compilado pelo CLI** — config única em `tailwind.config.js`, saída minificada em `assets/css/tailwind.css`
- ✅ **Dark/Light mode** persistido em `localStorage` (1ª visita segue `prefers-color-scheme` do sistema)
- ✅ **Ícones Lucide** locais: `assets/js/icons.js` contém só os ícones usados (gerado de `lucide@0.460.0`)
- ✅ **Fonte Inter** local (variável, `assets/fonts/`)
- ✅ **JS compartilhado** em `assets/js/site.js` (ícones, tema, menu mobile)
- ✅ **Mobile responsivo**
- ⚠️ **Overrides de modo claro ainda por página** — ver "Débito Técnico Conhecido"

---

## 🗂️ Estrutura Real do Projeto

```
runebyte-site/
├── index.html                        # Página principal (hero, ecossistema, contato)
├── runelog/
│   └── runelog.html                  # Micro-site do módulo RUNElog
├── runefiscal/
│   └── runefiscal.html               # Micro-site do módulo RUNEfiscal
├── fab.software/
│   └── detalhes-modulos.html         # Fábrica de Software (RUNEbot, RUNEauto, RUNEdocs, RUNEdash...)
├── privacidade.html                  # Política de Privacidade (LGPD), linkada no formulário e nos rodapés
├── 404.html                          # Página de erro (usa caminhos absolutos /assets/...)
│
├── sitemap.xml, robots.txt           # GERADOS por `npm run build:seo`
├── CNAME                             # GERADO só quando site.config.json usa domínio próprio
├── site.config.json                  # URL pública do site (fonte de canonical, og:image, sitemap, CNAME)
├── .github/workflows/deploy.yml      # Deploy no GitHub Pages a cada push na main
├── package.json                      # Scripts npm build / build:css / build:icons / build:seo / check
├── scripts/
│   ├── build-icons.js                # Gera assets/js/icons.js com os ícones Lucide usados
│   ├── build-seo.js                  # Gera bloco SEO das páginas, sitemap, robots, CNAME, <base> do 404
│   └── check.js                      # npm run check: links, âncoras, imagens, builds desatualizados
├── tailwind.config.js                # Config única do Tailwind: paleta brand, darkMode 'class', content
├── src/
│   └── tailwind.css                  # Entrada do Tailwind + @font-face Inter, âncoras, reduced-motion
│
└── assets/
    ├── images/
    │   ├── icon.png                  # Logo original 512px (fonte para gerar logo-96.webp / favicons)
    │   ├── logo-96.webp              # Logo do header/footer
    │   ├── favicon-32.png, apple-touch-icon.png  # Favicons
    │   ├── hero/
    │   │   ├── runebyte-hero-dark.webp   # Ilustração do hero (modo escuro, WebP com alpha)
    │   │   └── runebyte-hero-light.webp  # Ilustração do hero (modo claro, WebP com alpha)
    │   ├── mockup-{cte,mdfe,ciot}-{claro,escuro}.webp  # Screenshots dos painéis RUNEfiscal
    │   └── og-image.png              # Imagem de compartilhamento 1200×630 (WhatsApp/LinkedIn)
    ├── fonts/
    │   ├── inter-latin(-ext)-wght-normal.woff2  # Inter variável (100–900)
    │   └── Inter-LICENSE.txt         # SIL OFL
    ├── js/
    │   ├── site.js                   # Compartilhado: lucide.createIcons(), tema, menu mobile
    │   └── icons.js                  # GERADO por `npm run build:icons` — não editar à mão
    └── css/
        └── tailwind.css              # GERADO por `npm run build:css` — não editar à mão; versionado
```

Todas as páginas carregam os mesmos `assets/css/tailwind.css`, `assets/js/icons.js` (no `<head>`) e `assets/js/site.js` (fim do `<body>`, antes dos scripts próprios da página). Cada `.html` ainda tem seu próprio `<style>` com os overrides de modo claro e um pequeno script inline no `<head>` que aplica o tema antes do render.

### 🛠️ Build e checagem

```bash
npm install          # uma vez
npm run build        # build:icons + build:css + build:seo
npm run build:css    # só o CSS (assets/css/tailwind.css, minificado)
npm run build:icons  # só os ícones (assets/js/icons.js)
npm run build:seo    # canonical/og:image/sitemap/robots/CNAME a partir de site.config.json
npm run watch:css    # regenera o CSS a cada alteração enquanto você edita
npm run check        # links/imagens/âncoras quebrados, ids duplicados, builds desatualizados
```

**Rode `npm run check` antes de cada push.** Ele sai com erro se algum arquivo referenciado não existir ou se o `tailwind.css` estiver desatualizado.

O Tailwind só gera as classes que encontra escritas por inteiro nos `.html` (o `content` do `tailwind.config.js` varre as 4 páginas, incluindo strings dentro dos `<script>`). **Sempre que adicionar/trocar uma classe Tailwind, rode `npm run build:css` e commite o `tailwind.css` junto.** Nunca monte classes por concatenação (`hover:border-${cor}`) — escreva a classe completa (ex.: campo `corHover: 'hover:border-cyan-500'` em `detalhes-modulos.html`).

---

## 🎨 Paleta de Cores

Definida em `tailwind.config.js` → `theme.extend.colors.brand`:

```js
brand: {
  dark:        '#0a1424',  // Fundo escuro
  base:        '#152e50',  // Azul corporativo
  light:       '#2a4a7f',  // Azul bordas/hover
  accent:      '#f59e0b',  // Dourado/âmbar — destaque
  accentHover: '#d97706',
}
```

Cores extras usadas pontualmente nos cards de módulo: `emerald` (RUNEbot/RUNEfiscal), `rose` (RUNEdocs), `indigo` (RUNEdash), `purple`, `cyan`.

Para mudar uma cor da marca, edite `tailwind.config.js` e rode `npm run build:css`.

---

## 🌗 Modo Claro/Escuro

Mecanismo:

1. Um `<script>` inline no `<head>` lê o `localStorage` (ou, sem escolha salva, `prefers-color-scheme`) e adiciona a classe `dark` **ou** `light` no `<html>` **antes** do resto renderizar (evita "flash" de tema e de imagem `dark:`/`dark:hidden` errada).
2. `assets/js/site.js` liga todo botão `[data-theme-toggle]`: alterna as classes `dark`/`light` e salva no `localStorage` — só quando o usuário clica; o tema inicial não é gravado. Dentro do botão, `<i data-theme-icon="sun">` aparece no modo escuro e `<i data-theme-icon="moon">` no claro.
3. Um bloco `<style>` no `<head>` com seletores `html.light .minha-classe { ... !important }` sobrescreve as cores para o modo claro (Tailwind `dark:`/`dark:hidden` cuida do resto via `darkMode: 'class'`).

As 4 páginas usam a mesma chave de `localStorage` (**`theme`**), então a preferência de modo claro/escuro persiste ao navegar entre elas. *(Corrigido em 2026-09-24 — `runefiscal.html` usava `runebyte-theme`; ver histórico do Git.)*

---

## 🧩 Padrão de Imagem Dark/Light

Sempre que uma imagem muda entre os dois temas (mockups do RUNEfiscal, ilustração do hero), o padrão é dois `<img>` no mesmo lugar, um visível por vez via Tailwind:

```html
<img src="imagem-escuro.webp" width="..." height="..." loading="lazy" class="... dark:block hidden">
<img src="imagem-claro.webp"  width="..." height="..." loading="lazy" class="... dark:hidden block">
```

Use esse padrão para qualquer imagem nova que precise variar por tema.

---

## 🎠 Carrossel do RUNEfiscal (hero do index.html)

Na hero da página principal, a prévia do RUNEfiscal (`#runefiscal-carousel`) é um carrossel customizado (JS puro, sem lib):

- **Desktop (≥1024px):** mostra 2 mockups empilhados na vertical ao mesmo tempo; a cada 4s troca um dos dois pelo que não está em tela (nunca repete).
- **Tablet/Mobile:** mostra 1 mockup por vez, revezando entre os 3.
- Pausa no hover/foco, com a aba em segundo plano, e não gira com `prefers-reduced-motion`.
- Indicador: os 3 pontinhos no canto (`#runefiscal-dots`) acendem em verde-esmeralda indicando qual(is) mockup(s) está(ão) em exibição.
- Responsivo via `window.matchMedia('(min-width: 1024px)')`, sem CSS Grid — posicionamento via `style.top/height/opacity` direto em JS.

Lógica em `index.html`, procure por `// 3.1 Carrossel automático dos mockups do RUNEfiscal`.

---

## 📄 As 4 Páginas

1. **`index.html`** — Hero com ilustração + CTA, seção "Conhecer Ecossistema", preview do RUNElog, preview/carrossel do RUNEfiscal, grid de módulos da Fábrica de Software (RUNEweb, RUNEbot, RUNEauto, RUNEdocs, RUNEdash, RUNEtrack), formulário de contato (envia pra Google Sheets via `fetch` em modo `no-cors` — a resposta é opaca, então o sucesso não é confirmável; tem honeypot anti-spam no campo `site` e aviso LGPD), footer.
2. **`runelog/runelog.html`** — Apresentação do módulo RUNElog (roteirização/logística), seção "sobre o desenvolvedor" com avatar de iniciais (sem foto ainda), CTA de demonstração via WhatsApp, CTAs de WhatsApp/LinkedIn. Ainda não há screenshot/vídeo real do RUNElog.
3. **`runefiscal/runefiscal.html`** — Apresentação do módulo RUNEfiscal, com galerias reais dos 3 sub-módulos (CT-e, MDF-e, CIOT), cada um com hover (`group-hover:scale-105`, borda emerald).
4. **`fab.software/detalhes-modulos.html`** — Detalhes dos módulos avulsos da fábrica de software (automação, chatbot, docs, dashboards). Cada card é um link `?modulo=...`; o CTA leva ao formulário do index com o assunto pré-selecionado (`?assunto=...#contato`).
5. **`privacidade.html`** — Política de Privacidade (LGPD). Atualize a data e o conteúdo se o formulário passar a coletar outros dados ou usar outro serviço.
6. **`404.html`** — Página de erro. Os caminhos são relativos a um `<base href>` que o `build:seo` ajusta (`/` com domínio próprio, `/runebyte/` no endereço github.io).

---

## ⚠️ Débito Técnico Conhecido

Coisas que funcionam, mas que valem revisão se o site crescer:

1. **Overrides de modo claro por página.** O JS de tema já é único (`site.js`), mas cada página tem seu bloco `<style>` com `html.light ... !important`, com variações entre elas. Unificar exige revisão visual página a página.
2. **Modo claro:** cores de destaque (âmbar, esmeralda, etc.) são remapeadas para tons 700 via `html.light .text-*-400 { ... !important }` em cada página, para manter contraste WCAG AA. Ao usar uma cor nova de destaque, adicione o override.
3. `assets/css/tailwind.css` e `assets/js/icons.js` são gerados e versionados à mão: esquecer o `npm run build` depois de usar uma classe/ícone novo faz ela não aparecer em produção. O `npm run check` detecta os dois casos.
4. **Enquanto não houver domínio próprio**, o site fica em `gbsj17.github.io/runebyte/` (subcaminho). Nesse endereço o `robots.txt` não é lido pelos buscadores (eles só leem o da raiz do domínio); envie o `sitemap.xml` direto no Google Search Console. Com domínio próprio isso se resolve.

Nenhum desses é urgente, mas documentar evita "descobrir de novo" no futuro.

---

## 🚀 Deploy / Versionamento

- Repositório: [github.com/gbsj17/runebyte](https://github.com/gbsj17/runebyte), branch `main`.
- Fluxo de trabalho: cada mudança concluída vira um commit (granular, não em lote); `push` só acontece quando pedido explicitamente.
- **GitHub Pages via GitHub Actions** (`.github/workflows/deploy.yml`): a cada push na `main` o workflow roda `npm ci`, `npm run build` e `npm run check`, e publica só os arquivos do site. Se o check falhar, nada é publicado. Acompanhe em *Actions* no GitHub.
- **Ativação (uma vez):** no GitHub, *Settings → Pages → Build and deployment → Source: GitHub Actions*.

### 🌐 Trocar para o domínio próprio

1. Em `site.config.json`, troque a `url` (ex.: `"https://runebyte.com.br"`, sem barra no fim).
2. Rode `npm run build` e `npm run check`. Isso reescreve canonical, `og:url`/`og:image`, `sitemap.xml`, `robots.txt`, o `<base>` do 404 e cria o `CNAME`.
3. Commit + push.
4. No GitHub, *Settings → Pages → Custom domain*: informe o domínio e marque *Enforce HTTPS* quando liberar.
5. No provedor do domínio (DNS): para domínio raiz, registros **A** para `185.199.108.153`, `185.199.109.153`, `185.199.110.153`, `185.199.111.153` (e **AAAA** `2606:50c0:8000::153` … `8003::153`, opcional); para `www`, um **CNAME** apontando para `gbsj17.github.io`.

---

## 📄 Licença

© 2026 RUNEbyte. Desenvolvido por Genival Júnior.
