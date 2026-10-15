// Gera assets/js/icons.js só com os ícones Lucide usados nas páginas (em vez do pacote inteiro via CDN).
// Rode "npm run build:icons" depois de usar um ícone novo (data-lucide="..." ou icone: '...' no fab.software).
const fs = require('fs');
const path = require('path');
const { icons } = require('lucide');

const raiz = path.join(__dirname, '..');
const paginas = ['index.html', '404.html', 'privacidade.html', 'runelog/runelog.html', 'runefiscal/runefiscal.html', 'fab.software/detalhes-modulos.html']
  .filter(p => fs.existsSync(path.join(raiz, p)));

const nomes = new Set();
for (const p of paginas) {
  const html = fs.readFileSync(path.join(raiz, p), 'utf8');
  for (const m of html.matchAll(/data-lucide="([a-z0-9-]+)"/g)) nomes.add(m[1]);
  for (const m of html.matchAll(/icone:\s*'([a-z0-9-]+)'/g)) nomes.add(m[1]);
}

const pascal = n => n.replace(/(^|-)([a-z0-9])/g, (_, __, c) => c.toUpperCase());
const usados = {};
const faltando = [];
for (const n of [...nomes].sort()) {
  const icone = icons[pascal(n)];
  if (icone) usados[n] = icone[2]; // só os filhos; os atributos do <svg> são iguais em todos
  else faltando.push(n);
}
if (faltando.length) {
  console.error('Ícones não encontrados no Lucide:', faltando.join(', '));
  process.exit(1);
}

const versao = require('lucide/package.json').version;
const saida = `// GERADO por scripts/build-icons.js (lucide@${versao}) — não editar à mão. Rode "npm run build:icons".
// Implementa lucide.createIcons(): troca cada <i data-lucide="nome"> por um <svg> inline,
// mantendo os atributos do <i> (class, data-*, etc.).
(function () {
  var ICONES = ${JSON.stringify(usados)};
  var NS = 'http://www.w3.org/2000/svg';
  var BASE = { xmlns: NS, width: 24, height: 24, viewBox: '0 0 24 24', fill: 'none', stroke: 'currentColor', 'stroke-width': 2, 'stroke-linecap': 'round', 'stroke-linejoin': 'round' };

  function criar(tag, attrs) {
    var el = document.createElementNS(NS, tag);
    for (var k in attrs) el.setAttribute(k, attrs[k]);
    return el;
  }

  function createIcons() {
    document.querySelectorAll('i[data-lucide]').forEach(function (i) {
      var nome = i.getAttribute('data-lucide');
      var filhos = ICONES[nome];
      if (!filhos) { console.warn('Ícone Lucide ausente em icons.js:', nome); return; }
      var svg = criar('svg', BASE);
      for (var a = 0; a < i.attributes.length; a++) {
        var at = i.attributes[a];
        if (at.name !== 'class') svg.setAttribute(at.name, at.value);
      }
      svg.setAttribute('class', ('lucide lucide-' + nome + ' ' + (i.getAttribute('class') || '')).trim());
      if (!svg.hasAttribute('aria-hidden')) svg.setAttribute('aria-hidden', 'true');
      filhos.forEach(function (f) { svg.appendChild(criar(f[0], f[1])); });
      i.parentNode.replaceChild(svg, i);
    });
  }

  window.lucide = { createIcons: createIcons };
})();
`;
fs.writeFileSync(path.join(raiz, 'assets/js/icons.js'), saida);
console.log(`icons.js: ${Object.keys(usados).length} ícones, ${(Buffer.byteLength(saida) / 1024).toFixed(1)} KB`);
