# 🚀 Quick Start — RUNEbyte Site

Abra e edite. O único build é o CSS do Tailwind (`npm run build:css`), necessário só quando você muda classes Tailwind ou a paleta.

---

## 1️⃣ Rodar localmente

Basta abrir `index.html` no navegador — funciona por `file://` direto.

Se precisar simular um servidor real (ex: pra testar caminhos relativos de imagem corretamente), use:

```bash
python -m http.server 8000
# Acesse http://localhost:8000
```

### Regerar o CSS do Tailwind

Sempre que adicionar/trocar uma classe Tailwind em qualquer `.html` (ou mudar `tailwind.config.js`):

```bash
npm install          # só na primeira vez
npm run build:css    # ou: npm run watch:css enquanto edita
```

Commite o `assets/css/tailwind.css` gerado junto com a mudança no HTML.

---

## 2️⃣ Onde mexer em cada coisa

| Quero mudar...              | Onde                                                              |
|------------------------------|--------------------------------------------------------------------|
| Cor da marca                 | `tailwind.config.js` + `npm run build:css`                          |
| Texto/conteúdo do hero        | `index.html`, seção `<!-- Ilustração Tech -->` e acima             |
| Cards de módulo (RUNEbot etc) | `index.html`, seção com `id="servicos"` (grid de cards)             |
| Módulo RUNElog                | `runelog/runelog.html`                                              |
| Módulo RUNEfiscal             | `runefiscal/runefiscal.html`                                        |
| Detalhes da Fábrica de Software | `fab.software/detalhes-modulos.html`                              |
| Imagens/mockups               | `assets/images/`                                                     |
| Favicon                       | `assets/images/favicon-32.png` + `apple-touch-icon.png` (linkados no `<head>` de cada página) |
| Tema / menu mobile (JS)       | `assets/js/site.js` (único para todas as páginas)                    |
| Política de Privacidade       | `privacidade.html`                                                  |
| Página de erro                | `404.html`                                                          |
| Imagem de compartilhamento    | `assets/images/og-image.png` (1200×630)                             |
| Domínio / URL pública         | `site.config.json` + `npm run build` (ver README > Trocar para o domínio próprio) |
| Deploy                        | `.github/workflows/deploy.yml` (automático a cada push na `main`)   |

⚠️ **Tailwind, ícones e JS de tema/menu são centrais; os overrides de modo claro (`<style>`) ainda ficam em cada página** — mudanças neles precisam ser repetidas — ver `README.md > Débito Técnico Conhecido`.

---

## 3️⃣ Trocar as cores da marca

Em `tailwind.config.js`:

```js
module.exports = {
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        brand: {
          dark: '#0a1424',
          base: '#152e50',
          light: '#2a4a7f',
          accent: '#f59e0b',
          accentHover: '#d97706',
        }
      }
    }
  }
}
```

Mude os valores hex e rode `npm run build:css`.

---

## 4️⃣ Adicionar uma imagem que troca com o tema (dark/light)

Padrão usado em todo o site (mockups do RUNEfiscal, ilustração do hero):

```html
<img src="caminho/imagem-escuro.webp" width="..." height="..." loading="lazy" alt="..." class="... dark:block hidden">
<img src="caminho/imagem-claro.webp"  width="..." height="..." loading="lazy" alt="..." class="... dark:hidden block">
```

O `dark:` só funciona porque o `tailwind.config.js` tem `darkMode: 'class'` e o script de tema adiciona/remove a classe `dark` no `<html>`.

---

## 5️⃣ Adicionar uma página nova

1. Copie a estrutura de `<head>` de uma página existente (`<link>` para `assets/css/tailwind.css` + `<script src="assets/js/icons.js">` + preload da fonte Inter + script inline de pré-carregamento de tema). `privacidade.html` é o modelo mais enxuto.
   Se a página ficar fora de `runelog/`, `runefiscal/`, `fab.software/` ou da raiz, adicione o caminho ao `content` do `tailwind.config.js`; depois rode `npm run build:css`.
2. No fim do `<body>`, inclua `<script src="../assets/js/site.js"></script>`. O botão de tema precisa de `data-theme-toggle` e dos ícones `data-theme-icon="sun"`/`"moon"`; o menu mobile usa `#menu-btn` + `#mobile-menu`.
3. Ajuste os caminhos relativos de `assets/` (a página nova provavelmente fica numa subpasta, então os caminhos levam `../assets/...`).
4. Adicione os favicons: `<link rel="icon" type="image/png" sizes="32x32" href="../assets/images/favicon-32.png">` e `<link rel="apple-touch-icon" sizes="180x180" href="../assets/images/apple-touch-icon.png">`. Imagens novas: prefira WebP, nomes sem espaço, sempre com `width`/`height`.

5. Adicione a página à lista `paginas` em `scripts/build-icons.js` e `scripts/check.js`; se ela deve ir para o Google, também em `scripts/build-seo.js` (e copie para `_site` no `deploy.yml` se ficar fora das pastas já publicadas). Rode `npm run build` e `npm run check`.

Não existe boilerplate/gerador automático — é copiar de uma página existente e adaptar.

---

## 6️⃣ Testar modo claro/escuro rapidamente

No console do navegador:

```javascript
document.documentElement.classList.toggle('light');
```

---

## 🐛 Troubleshooting

**Classe Tailwind nova sem efeito** → rode `npm run build:css` (o CSS é pré-gerado, não compila no navegador) e confira se a classe está escrita por inteiro no HTML, não montada com `${...}`.

**Ícone novo não aparece** → o `icons.js` só tem os ícones já usados: rode `npm run build:icons`. O console mostra `Ícone Lucide ausente em icons.js: nome`. Se o nome não existir no Lucide 0.460.0, o build avisa.

**Imagem não troca de tema** → confira se o `<html>` realmente ganha a classe `dark`/`light` (inspecione no DevTools) e se a imagem tem as duas variantes com `dark:block hidden` / `dark:hidden block`.

**Carrossel do RUNEfiscal (hero do index.html) não gira** → confira se os 3 `.rf-slide` existem dentro de `#runefiscal-carousel` e se não há erro de JS impedindo o `setInterval`. Ele também fica parado de propósito com o mouse em cima ou com "reduzir movimento" ativado no sistema.

**Tema não persiste entre páginas** → confira se a página está usando a chave `theme` no `localStorage` (as 4 páginas devem usar a mesma).

---

## 📚 Recursos

- **README.md** — visão geral, estrutura, débito técnico
- **CONTRIBUTING.md** — padrões de código e checklist de mudança
- **ARQUIVO-ESTRUTURA.txt** — árvore de arquivos e estatísticas

**Genival Júnior**
