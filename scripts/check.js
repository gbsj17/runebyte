// Checagem rápida do site antes de commitar/publicar: "npm run check".
// Sem dependências além das do projeto. Sai com código 1 se encontrar erro.
//
// Verifica em cada página HTML:
//   - links/imagens/scripts locais apontando para arquivos que não existem
//   - âncoras (#id) que não existem na página de destino
//   - ids duplicados, <img> sem alt ou sem width/height, target=_blank sem rel=noopener
//   - erros de sintaxe nos <script> inline
//   - ícones data-lucide ausentes em assets/js/icons.js
// E se assets/css/tailwind.css e assets/js/icons.js estão atualizados (iguais a um build novo).
const fs = require('fs');
const path = require('path');
const os = require('os');
const { execSync } = require('child_process');

const raiz = path.join(__dirname, '..');
const paginas = ['index.html', '404.html', 'privacidade.html', 'runelog/runelog.html', 'runefiscal/runefiscal.html', 'fab.software/detalhes-modulos.html']
  .filter(p => fs.existsSync(path.join(raiz, p)));

const erros = [];
const avisos = [];
const ler = p => fs.readFileSync(path.join(raiz, p), 'utf8');
const idsDe = html => [...html.matchAll(/\sid="([^"$]+)"/g)].map(m => m[1]);

for (const pagina of paginas) {
  const html = ler(pagina);
  const dir = path.dirname(pagina);
  const ids = idsDe(html);

  // ids duplicados
  const vistos = new Set();
  for (const id of ids) {
    if (vistos.has(id)) erros.push(`${pagina}: id duplicado "${id}"`);
    vistos.add(id);
  }

  // referências locais (o <base href> do 404.html não é link; os caminhos dele são relativos à raiz)
  for (const m of html.replace(/<base\b[^>]*>/g, '').matchAll(/\s(?:href|src)="([^"]+)"/g)) {
    const url = m[1];
    if (/^(https?:|mailto:|tel:|data:|javascript:)/.test(url) || url.includes('${')) continue;
    const [semHash, hash] = url.split('#');
    const caminho = semHash.split('?')[0];
    let alvo = pagina;
    if (caminho) {
      alvo = caminho.startsWith('/') ? caminho.slice(1) : path.posix.join(dir.replace(/\\/g, '/'), caminho);
      if (alvo === '' || alvo.endsWith('/')) alvo += 'index.html';
      if (!fs.existsSync(path.join(raiz, alvo))) {
        erros.push(`${pagina}: arquivo não encontrado -> ${url}`);
        continue;
      }
    }
    if (hash && alvo.endsWith('.html') && !idsDe(ler(alvo)).includes(hash)) {
      erros.push(`${pagina}: âncora inexistente -> ${url}`);
    }
  }

  // imagens
  for (const m of html.matchAll(/<img\b[^>]*>/g)) {
    const tag = m[0];
    if (!/\salt="/.test(tag)) erros.push(`${pagina}: <img> sem alt -> ${tag.slice(0, 80)}`);
    if (!/\swidth="/.test(tag) || !/\sheight="/.test(tag)) avisos.push(`${pagina}: <img> sem width/height -> ${tag.slice(0, 80)}`);
  }

  // links externos em nova aba
  for (const m of html.matchAll(/<a\b[^>]*target="_blank"[^>]*>/g)) {
    if (!/rel="[^"]*noopener/.test(m[0])) avisos.push(`${pagina}: target=_blank sem rel="noopener" -> ${m[0].slice(0, 80)}`);
  }

  // sintaxe dos scripts inline
  for (const m of html.matchAll(/<script>([\s\S]*?)<\/script>/g)) {
    try { new Function(m[1]); } catch (e) { erros.push(`${pagina}: erro de sintaxe em <script>: ${e.message}`); }
  }
}

// ícones
const iconsJs = ler('assets/js/icons.js');
const disponiveis = new Set(Object.keys(JSON.parse(iconsJs.match(/var ICONES = (\{[\s\S]*?\});\n/)[1])));
for (const pagina of paginas) {
  const html = ler(pagina);
  const nomes = [...html.matchAll(/data-lucide="([a-z0-9-]+)"/g), ...html.matchAll(/icone:\s*'([a-z0-9-]+)'/g)].map(m => m[1]);
  for (const n of new Set(nomes)) if (!disponiveis.has(n)) erros.push(`${pagina}: ícone "${n}" fora de icons.js (rode npm run build:icons)`);
}

// artefatos gerados atualizados?
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'runebyte-check-'));
try {
  const cssTmp = path.join(tmp, 'tailwind.css');
  execSync(`npx tailwindcss -i ./src/tailwind.css -o "${cssTmp}" --minify`, { cwd: raiz, stdio: 'ignore' });
  const normalizar = s => s.replace(/\r\n/g, '\n').trim();
  if (normalizar(fs.readFileSync(cssTmp, 'utf8')) !== normalizar(ler('assets/css/tailwind.css'))) {
    erros.push('assets/css/tailwind.css desatualizado — rode "npm run build:css"');
  }
} finally {
  fs.rmSync(tmp, { recursive: true, force: true });
}

for (const a of avisos) console.warn('⚠️  ' + a);
for (const e of erros) console.error('❌ ' + e);
console.log(`\n${paginas.length} páginas verificadas: ${erros.length} erro(s), ${avisos.length} aviso(s).`);
process.exit(erros.length ? 1 : 0);
