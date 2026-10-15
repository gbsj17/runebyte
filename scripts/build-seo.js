// Gera tudo que depende do endereço público do site, a partir de site.config.json:
//   - <link rel="canonical">, og:url e og:image absolutos no <head> de cada página
//     (bloco entre <!-- seo:start --> e <!-- seo:end -->, reescrito a cada execução)
//   - <base href> do 404.html (servido em qualquer URL inexistente, em qualquer profundidade)
//   - sitemap.xml, robots.txt e CNAME (este só para domínio próprio)
// Rode "npm run build:seo" (ou "npm run build") depois de trocar a "url" em site.config.json.
const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');

const raiz = path.join(__dirname, '..');
const { url } = JSON.parse(fs.readFileSync(path.join(raiz, 'site.config.json'), 'utf8'));
const base = new URL(url.endsWith('/') ? url : url + '/');
const origem = base.href.replace(/\/$/, ''); // ex: https://runebyte.com.br  ou  https://gbsj17.github.io/runebyte

// Páginas indexáveis: arquivo -> caminho público
const paginas = {
  'index.html': '/',
  'runelog/runelog.html': '/runelog/runelog.html',
  'runefiscal/runefiscal.html': '/runefiscal/runefiscal.html',
  'fab.software/detalhes-modulos.html': '/fab.software/detalhes-modulos.html',
  'privacidade.html': '/privacidade.html',
};

const ler = p => fs.readFileSync(path.join(raiz, p), 'utf8');
const gravar = (p, s) => fs.writeFileSync(path.join(raiz, p), s);
const absoluta = caminho => origem + caminho;

// 1. Bloco SEO no <head>
for (const [arquivo, caminho] of Object.entries(paginas)) {
  let html = ler(arquivo);
  // remove o bloco anterior e o og:image relativo antigo (antes deste script existir)
  html = html.replace(/\n[ \t]*<!-- seo:start[\s\S]*?<!-- seo:end -->/, '');
  html = html.replace(/\n[ \t]*<!-- og:image relativo[^\n]*-->/, '');
  html = html.replace(/\n[ \t]*<meta property="og:image(:width|:height|:alt)?" content="[^"]*">/g, '');

  const ancora = html.match(/\n([ \t]*)<meta name="twitter:card"[^>]*>/) || html.match(/\n([ \t]*)<meta name="robots"[^>]*>/);
  if (!ancora) throw new Error(`${arquivo}: não achei onde inserir o bloco SEO`);
  const ind = ancora[1];
  const bloco = [
    `<!-- seo:start — GERADO por scripts/build-seo.js a partir de site.config.json; não editar à mão -->`,
    `<link rel="canonical" href="${absoluta(caminho)}">`,
    `<meta property="og:url" content="${absoluta(caminho)}">`,
    `<meta property="og:image" content="${absoluta('/assets/images/og-image.png')}">`,
    `<meta property="og:image:width" content="1200">`,
    `<meta property="og:image:height" content="630">`,
    `<meta property="og:image:alt" content="RUNEbyte — RUNElog, RUNEfiscal, sites e automações">`,
    `<!-- seo:end -->`,
  ].map(l => '\n' + ind + l).join('');
  const fim = ancora.index + ancora[0].length;
  html = html.slice(0, fim) + bloco + html.slice(fim);
  gravar(arquivo, html);
}

// 2. <base href> do 404.html: "/" com domínio próprio, "/runebyte/" no github.io/runebyte
let pagina404 = ler('404.html');
const baseTag = `<base href="${base.pathname}">`;
if (!/<base href="[^"]*">/.test(pagina404)) throw new Error('404.html: <base href> não encontrado');
gravar('404.html', pagina404.replace(/<base href="[^"]*">/, baseTag));

// 3. sitemap.xml (lastmod = data do último commit de cada página)
const ultimaData = arquivo => {
  try {
    return execSync(`git log -1 --format=%cs -- "${arquivo}"`, { cwd: raiz, encoding: 'utf8' }).trim() || hoje();
  } catch (e) { return hoje(); }
};
function hoje() { return new Date().toISOString().slice(0, 10); }
const urls = Object.entries(paginas).map(([arquivo, caminho]) =>
  `  <url>\n    <loc>${absoluta(caminho)}</loc>\n    <lastmod>${ultimaData(arquivo)}</lastmod>\n  </url>`).join('\n');
gravar('sitemap.xml', `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n${urls}\n</urlset>\n`);

// 4. robots.txt
gravar('robots.txt', `User-agent: *\nAllow: /\n\nSitemap: ${absoluta('/sitemap.xml')}\n`);

// 5. CNAME: só existe com domínio próprio (no github.io o GitHub Pages dispensa)
const cname = path.join(raiz, 'CNAME');
if (base.hostname.endsWith('.github.io')) {
  if (fs.existsSync(cname)) fs.unlinkSync(cname);
} else {
  fs.writeFileSync(cname, base.hostname + '\n');
}

console.log(`SEO gerado para ${origem} (${Object.keys(paginas).length} páginas no sitemap, base do 404: ${base.pathname})`);
