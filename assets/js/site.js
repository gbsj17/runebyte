// RUNEbyte — comportamento compartilhado por todas as páginas:
// ícones Lucide, alternância de tema claro/escuro e menu mobile.
//
// Marcação esperada:
//   <button data-theme-toggle> com <i data-theme-icon="sun"> e <i data-theme-icon="moon"> dentro
//   <button id="menu-btn" aria-controls="mobile-menu"> + <div id="mobile-menu" class="hidden">
//
// O tema inicial é aplicado antes do render pelo script inline no <head> de cada página
// (precisa ser síncrono para evitar flash); aqui só sincronizamos ícones e tratamos cliques.
// Carregue este arquivo no fim do <body>, depois do Lucide e antes dos scripts da página.
(function () {
  const html = document.documentElement;

  // 1. Ícones Lucide (páginas que geram HTML depois chamam lucide.createIcons() de novo)
  if (window.lucide) lucide.createIcons();

  // 2. Tema claro/escuro — chave 'theme' no localStorage, compartilhada entre as páginas
  function atualizarIconesTema(isDark) {
    // Mostra o sol no modo escuro (clique para clarear) e a lua no modo claro
    document.querySelectorAll('[data-theme-icon="sun"]').forEach(el => el.classList.toggle('hidden', !isDark));
    document.querySelectorAll('[data-theme-icon="moon"]').forEach(el => el.classList.toggle('hidden', isDark));
  }

  function aplicarTema(tema, salvar) {
    const isDark = tema === 'dark';
    html.classList.toggle('dark', isDark);
    html.classList.toggle('light', !isDark);
    atualizarIconesTema(isDark);
    if (salvar) {
      try { localStorage.setItem('theme', tema); } catch (e) {}
    }
  }

  // Não grava o tema inicial: sem escolha do usuário, continua seguindo o sistema
  aplicarTema(html.classList.contains('light') ? 'light' : 'dark', false);

  document.querySelectorAll('[data-theme-toggle]').forEach(btn => {
    btn.addEventListener('click', () => {
      aplicarTema(html.classList.contains('light') ? 'dark' : 'light', true);
    });
  });

  // 3. Menu mobile
  const menuBtn = document.getElementById('menu-btn');
  const mobileMenu = document.getElementById('mobile-menu');

  if (menuBtn && mobileMenu) {
    function definirMenu(aberto) {
      mobileMenu.classList.toggle('hidden', !aberto);
      menuBtn.setAttribute('aria-expanded', String(aberto));
      menuBtn.setAttribute('aria-label', aberto ? 'Fechar menu' : 'Abrir menu');
    }

    menuBtn.addEventListener('click', () => {
      definirMenu(mobileMenu.classList.contains('hidden'));
    });

    // Esc fecha o menu e devolve o foco ao botão
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && !mobileMenu.classList.contains('hidden')) {
        definirMenu(false);
        menuBtn.focus();
      }
    });

    mobileMenu.querySelectorAll('a').forEach(link => {
      link.addEventListener('click', () => definirMenu(false));
    });
  }
})();
