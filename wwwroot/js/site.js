(() => {
  const overlay = document.createElement('div');
  overlay.className = 'mp-page-loading';
  overlay.setAttribute('aria-hidden', 'true');
  overlay.setAttribute('role', 'status');
  overlay.innerHTML = `
    <span class="mp-page-loading__sr-only">Loading page</span>
    <div class="mp-page-loading__content" aria-hidden="true">
      <div class="mp-skeleton mp-skeleton--title"></div>
      <div class="mp-skeleton mp-skeleton--line"></div>
      <div class="mp-skeleton mp-skeleton--line mp-skeleton--short"></div>
      <div class="mp-skeleton__cards">
        <div class="mp-skeleton mp-skeleton--card"></div>
        <div class="mp-skeleton mp-skeleton--card"></div>
        <div class="mp-skeleton mp-skeleton--card"></div>
      </div>
    </div>`;
  document.body.appendChild(overlay);

  let showTimer;
  let navigating = false;
  const show = () => {
    if (navigating) return;
    navigating = true;
    showTimer = window.setTimeout(() => {
      overlay.classList.add('is-visible');
      overlay.setAttribute('aria-hidden', 'false');
    }, 120);
  };

  document.addEventListener('click', event => {
    const link = event.target.closest('a[href]');
    if (!link || event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    if (link.target && link.target !== '_self' || link.hasAttribute('download')) return;

    const destination = new URL(link.href, window.location.href);
    if (destination.origin !== window.location.origin) return;
    if (destination.pathname === window.location.pathname && destination.search === window.location.search && destination.hash) return;
    if (destination.href === window.location.href) return;
    show();
  });

  document.addEventListener('submit', event => {
    if (event.defaultPrevented || event.target.matches('[data-no-page-loading]')) return;
    show();
  });

  window.addEventListener('pageshow', () => {
    window.clearTimeout(showTimer);
    navigating = false;
    overlay.classList.remove('is-visible');
    overlay.setAttribute('aria-hidden', 'true');
  });
})();
