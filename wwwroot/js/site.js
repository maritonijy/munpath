(() => {
  const themeRoot = document.documentElement;
  const themeLocked = document.body.classList.contains('mp-theme-fixed');
  const serverAppearance = themeRoot.dataset.appearanceTheme;
  const systemQuery = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;
  const themeButtons = document.querySelectorAll('[data-theme-toggle]');
  const isDarkTheme = () => themeRoot.dataset.dashboardTheme === 'dark';
  // Both icons and labels are rendered server-side; CSS shows the one that
  // matches the active theme, so nothing in the header repaints after load.
  const updateThemeButtons = () => {
    const dark = isDarkTheme();
    const label = dark ? 'Light Theme' : 'Dark Theme';
    themeButtons.forEach(button => {
      button.setAttribute('aria-pressed', String(dark));
      button.setAttribute('aria-label', `Switch to ${label}`);
      button.title = `Switch to ${label}`;
    });
  };
  const applySystemTheme = () => {
    if (themeLocked || themeRoot.dataset.appearanceTheme !== 'system') return;
    if (systemQuery && systemQuery.matches) themeRoot.dataset.dashboardTheme = 'dark';
    else delete themeRoot.dataset.dashboardTheme;
    updateThemeButtons();
  };
  if (!themeLocked && !serverAppearance) {
    try {
      if (sessionStorage.getItem('munpath-dashboard-theme') === 'dark') {
        themeRoot.dataset.dashboardTheme = 'dark';
      }
    } catch { }
  }
  if (systemQuery) {
    const onSchemeChange = () => applySystemTheme();
    if (systemQuery.addEventListener) systemQuery.addEventListener('change', onSchemeChange);
    else if (systemQuery.addListener) systemQuery.addListener(onSchemeChange);
  }
  applySystemTheme();
  updateThemeButtons();
  const themePreferenceForm = document.getElementById('mp-theme-preference');
  themeButtons.forEach(button => button.addEventListener('click', () => {
    const dark = !isDarkTheme();
    if (!themeLocked) {
      themeRoot.dataset.appearanceTheme = dark ? 'dark' : 'light';
      themeRoot.dataset.dashboardTheme = dark ? 'dark' : 'light';
    }
    try { sessionStorage.setItem('munpath-dashboard-theme', dark ? 'dark' : 'light'); } catch { }
    updateThemeButtons();

    if (themePreferenceForm && !themeLocked) {
      const themeField = themePreferenceForm.querySelector('input[name="theme"]');
      const sizeField = themePreferenceForm.querySelector('input[name="fontSize"]');
      if (themeField) themeField.value = dark ? 'dark' : 'light';
      if (sizeField) sizeField.value = themeRoot.dataset.fontSize || 'default';
      fetch(themePreferenceForm.action, {
        method: 'POST',
        body: new FormData(themePreferenceForm),
        credentials: 'same-origin',
        keepalive: true
      }).catch(() => { });
    }
  }));

  document.querySelectorAll('[data-password-toggle]').forEach(button => {
    const input = document.getElementById(button.getAttribute('data-password-target') || '');
    if (!input) return;
    button.addEventListener('click', () => {
      const reveal = input.type === 'password';
      input.type = reveal ? 'text' : 'password';
      button.setAttribute('aria-pressed', String(reveal));
      button.setAttribute('aria-label', reveal ? 'Hide password' : 'Show password');
      button.innerHTML = `<i class="bi ${reveal ? 'bi-eye-slash' : 'bi-eye'}" aria-hidden="true"></i>`;
    });
  });

  document.querySelectorAll('[data-password-live-validation]').forEach(form => {
    const current = form.querySelector('#Password_CurrentPassword');
    const next = form.querySelector('#Password_NewPassword');
    const confirm = form.querySelector('#Password_ConfirmPassword');
    const currentError = form.querySelector('#Password_CurrentPassword-error');
    const confirmError = form.querySelector('#Password_ConfirmPassword-error');
    const token = form.querySelector('input[name="__RequestVerificationToken"]')?.value;
    if (!current || !next || !confirm || !currentError || !confirmError || !token) return;

    let currentTimer;
    let currentRequest = 0;
    let currentTouched = false;
    let confirmTouched = false;

    const setError = (input, target, message) => {
      target.textContent = message;
      input.setAttribute('aria-invalid', String(Boolean(message)));
    };

    const checkCurrentPassword = () => {
      window.clearTimeout(currentTimer);
      const value = current.value;
      const requestId = ++currentRequest;

      if (!value) {
        setError(current, currentError, currentTouched ? 'Enter your current password.' : '');
        return;
      }

      setError(current, currentError, '');
      currentTimer = window.setTimeout(async () => {
        try {
          const body = new URLSearchParams({ currentPassword: value });
          const response = await fetch(form.dataset.currentPasswordCheckUrl, {
            method: 'POST',
            credentials: 'same-origin',
            headers: {
              'Content-Type': 'application/x-www-form-urlencoded;charset=UTF-8',
              'RequestVerificationToken': token
            },
            body
          });
          if (!response.ok || requestId !== currentRequest) return;
          const result = await response.json();
          if (requestId === currentRequest) {
            setError(current, currentError, result.valid ? '' : result.message);
          }
        } catch {
          // Keep server-side validation available if the live check cannot reach the server.
        }
      }, 450);
    };

    const checkConfirmation = () => {
      if (!confirm.value) {
        setError(confirm, confirmError, confirmTouched ? 'Re-enter the new password.' : '');
      } else if (confirm.value !== next.value) {
        setError(confirm, confirmError, 'The new passwords do not match.');
      } else {
        setError(confirm, confirmError, '');
      }
    };

    current.addEventListener('input', () => {
      currentTouched = true;
      checkCurrentPassword();
    });
    current.addEventListener('blur', () => {
      currentTouched = true;
      checkCurrentPassword();
    });
    confirm.addEventListener('input', () => {
      confirmTouched = true;
      checkConfirmation();
    });
    confirm.addEventListener('blur', () => {
      confirmTouched = true;
      checkConfirmation();
    });
    next.addEventListener('input', () => {
      if (confirmTouched) checkConfirmation();
    });
  });

  if (window.__mpPageLoadingInitialized) return;
  window.__mpPageLoadingInitialized = true;

  let pendingNavigationStart = 0;
  try {
    const pendingLoading = sessionStorage.getItem('mp-page-loading-started') || '';
    const pendingMatch = pendingLoading.match(/^flow:(\d+)$/);
    pendingNavigationStart = pendingMatch ? Number(pendingMatch[1]) : 0;
    sessionStorage.removeItem('mp-page-loading-started');
  } catch { }

  const overlay = document.createElement('div');
  overlay.className = 'mp-page-loading';
  overlay.setAttribute('aria-hidden', 'true');
  overlay.setAttribute('role', 'status');
  overlay.setAttribute('aria-live', 'polite');
  overlay.innerHTML = `
    <span class="mp-page-loading__sr-only">Loading page</span>
    <div class="mp-page-loading__content">
      <div class="mp-page-loading__brand" aria-label="MunPath">
        <svg class="mp-page-loading__mark" viewBox="2 9 60 66" aria-hidden="true" focusable="false"><use href="#mp-mark"></use></svg>
        <div class="mp-page-loading__word" aria-hidden="true"><span>Mun</span><span>Path</span></div>
      </div>
      <p class="mp-page-loading__message" aria-live="polite" aria-atomic="true">Finding your path...</p>
      <div class="mp-page-loading__dots" aria-hidden="true"><span></span><span></span><span></span></div>
      <p class="mp-page-loading__note">Please wait while we prepare your experience.</p>
    </div>`;
  document.body.appendChild(overlay);

  let hideTimer;
  let slowMessageTimer;
  let longMessageTimer;
  let messageSwapTimer;
  let startedAt = 0;
  let visibleAt = 0;
  let navigating = false;
  const minimumLoadingDuration = 1500;
  const message = overlay.querySelector('.mp-page-loading__message');
  const loadingMotionQuery = window.matchMedia('(prefers-reduced-motion: reduce)');
  const setMessage = text => {
    window.clearTimeout(messageSwapTimer);
    if (loadingMotionQuery.matches) {
      message.textContent = text;
      return;
    }
    message.classList.add('is-changing');
    messageSwapTimer = window.setTimeout(() => {
      message.textContent = text;
      message.classList.remove('is-changing');
    }, 250);
  };
  const elapsedMessage = () => {
    const elapsed = Date.now() - startedAt;
    if (navigator.onLine === false) return 'No internet connection. Please check your network.';
    if (elapsed >= 12000) return 'Almost there! Thank you for your patience.';
    if (elapsed >= 5000) return 'Your connection is a little slow. Please wait...';
    return 'Finding your path...';
  };
  const clearLoadingTimers = () => {
    window.clearTimeout(slowMessageTimer);
    window.clearTimeout(longMessageTimer);
    window.clearTimeout(messageSwapTimer);
  };
  const beginLoading = (startTime = Date.now()) => {
    if (navigating) return;
    navigating = true;
    startedAt = startTime;
    message.textContent = elapsedMessage();
    clearLoadingTimers();
    slowMessageTimer = window.setTimeout(() => setMessage(elapsedMessage()), 5000);
    longMessageTimer = window.setTimeout(() => setMessage(elapsedMessage()), 12000);
    const reveal = () => {
      visibleAt = Date.now();
      overlay.classList.remove('is-exiting');
      overlay.classList.add('is-visible');
      overlay.setAttribute('aria-hidden', 'false');
    };
    reveal();
  };
  const show = () => {
    if (navigating) return;
    navigating = true;
    try { sessionStorage.setItem('mp-page-loading-started', `flow:${Date.now()}`); } catch { }
  };

  document.addEventListener('submit', event => {
    if (event.defaultPrevented || !event.target.matches('form[data-page-loading]')) return;
    show();
  });

  window.addEventListener('offline', () => {
    if (navigating) setMessage('No internet connection. Please check your network.');
  });
  window.addEventListener('online', () => {
    if (navigating) setMessage(elapsedMessage());
  });

  const navigationEntry = performance.getEntriesByType('navigation')[0];
  const destinationWasCached = navigationEntry?.transferSize === 0;
  if (pendingNavigationStart && !destinationWasCached && Date.now() - pendingNavigationStart >= 120 && Date.now() - pendingNavigationStart < 120000) {
    beginLoading(pendingNavigationStart);
  }

  window.addEventListener('pageshow', () => {
    try { sessionStorage.removeItem('mp-page-loading-started'); } catch { }
    if (!themeLocked && !serverAppearance) {
      try {
        const savedTheme = sessionStorage.getItem('munpath-dashboard-theme');
        if (savedTheme !== null) {
          themeRoot.dataset.dashboardTheme = savedTheme === 'dark' ? 'dark' : 'light';
          updateThemeButtons();
        }
      } catch { }
    }
    clearLoadingTimers();
    if (overlay.classList.contains('is-visible')) {
      const finishLoading = () => {
        navigating = false;
        overlay.classList.add('is-exiting');
        overlay.setAttribute('aria-hidden', 'true');
        window.setTimeout(() => overlay.classList.remove('is-visible', 'is-exiting'), loadingMotionQuery.matches ? 0 : 380);
      };
      const remainingDuration = Math.max(0, minimumLoadingDuration - (Date.now() - visibleAt));
      window.clearTimeout(hideTimer);
      if (remainingDuration > 0) hideTimer = window.setTimeout(finishLoading, remainingDuration);
      else finishLoading();
    } else {
      navigating = false;
      overlay.classList.remove('is-visible', 'is-exiting');
      overlay.setAttribute('aria-hidden', 'true');
    }
  });

  const dashboardSidebar = document.getElementById('mp-dash-sidebar');
  const dashboardSidebarToggle = document.querySelector('[data-sidebar-toggle]');
  if (dashboardSidebar && dashboardSidebarToggle) {
    const sidebarToggleIcon = dashboardSidebarToggle.querySelector('i');
    const syncSidebarToggle = () => {
      const collapsed = themeRoot.dataset.dashSidebar === 'collapsed';
      const label = collapsed ? 'Show sidebar menu' : 'Hide sidebar menu';
      dashboardSidebarToggle.setAttribute('aria-expanded', String(!collapsed));
      dashboardSidebarToggle.setAttribute('aria-label', label);
      dashboardSidebarToggle.title = label;
      if (sidebarToggleIcon) sidebarToggleIcon.className = 'bi ' + (collapsed ? 'bi-layout-sidebar' : 'bi-layout-sidebar-inset');
    };
    syncSidebarToggle();
    dashboardSidebarToggle.addEventListener('click', () => {
      const collapsed = themeRoot.dataset.dashSidebar !== 'collapsed';
      if (collapsed) themeRoot.dataset.dashSidebar = 'collapsed';
      else delete themeRoot.dataset.dashSidebar;
      try { localStorage.setItem('munpath-sidebar', collapsed ? 'collapsed' : 'expanded'); } catch { }
      syncSidebarToggle();
    });
  }

  // Public header menu opens as a dropdown card; clicking outside it, pressing
  // Escape, or following a link closes it again.
  document.querySelectorAll('.mp-navbar .navbar-collapse').forEach(menu => {
    const toggler = menu.id ? document.querySelector(`[data-bs-target="#${menu.id}"]`) : null;
    const hideMenu = () => {
      if (!menu.classList.contains('show')) return;
      const instance = window.bootstrap && window.bootstrap.Collapse
        ? window.bootstrap.Collapse.getInstance(menu)
        : null;
      if (instance) {
        instance.hide();
        return;
      }
      menu.classList.remove('show');
      if (toggler) {
        toggler.setAttribute('aria-expanded', 'false');
        toggler.classList.add('collapsed');
      }
    };
    document.addEventListener('click', event => {
      if (!menu.classList.contains('show')) return;
      if (menu.contains(event.target) || (toggler && toggler.contains(event.target))) return;
      hideMenu();
    });
    document.addEventListener('keydown', event => {
      if (event.key === 'Escape') hideMenu();
    });
    menu.addEventListener('click', event => {
      if (event.target.closest('a.nav-link, a.btn')) hideMenu();
    });
  });

  // Brand word: "MunPath" is coloured blue/red in page titles only — headings and
  // the logo lockup — never in running text or the footer.
  const brandWord = 'MunPath';
  const brandSkipSelector = 'script, style, noscript, textarea, input, select, option, code, pre, [contenteditable], .mp-logo__word, .mp-footer, .mp-accordion, .accordion-button';
  const brandHeadingSelector = 'h1, h2, h3, h4, h5, h6';
  const brandify = root => {
    if (!root || typeof document.createTreeWalker !== 'function') return;
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
      acceptNode(node) {
        if (!node.nodeValue || !node.nodeValue.includes(brandWord)) return NodeFilter.FILTER_REJECT;
        const parent = node.parentElement;
        if (!parent || parent.closest(brandSkipSelector)) return NodeFilter.FILTER_REJECT;
        if (!parent.closest(brandHeadingSelector)) return NodeFilter.FILTER_REJECT;
        return NodeFilter.FILTER_ACCEPT;
      }
    });
    const nodes = [];
    while (walker.nextNode()) nodes.push(walker.currentNode);
    nodes.forEach(node => {
      const text = node.nodeValue;
      const fragment = document.createDocumentFragment();
      let cursor = 0;
      let match = text.indexOf(brandWord);
      while (match !== -1) {
        if (match > cursor) fragment.appendChild(document.createTextNode(text.slice(cursor, match)));
        const word = document.createElement('span');
        word.className = 'mp-brand-word';
        const mun = document.createElement('span');
        mun.className = 'mp-brand-word__mun';
        mun.textContent = 'Mun';
        const path = document.createElement('span');
        path.className = 'mp-brand-word__path';
        path.textContent = 'Path';
        word.append(mun, path);
        fragment.appendChild(word);
        cursor = match + brandWord.length;
        match = text.indexOf(brandWord, cursor);
      }
      if (cursor < text.length) fragment.appendChild(document.createTextNode(text.slice(cursor)));
      node.parentNode.replaceChild(fragment, node);
    });
  };
  brandify(document.body);

  // Public navigation: the collapsed menu is an overlay on small screens, so a
  // tap outside it or the Escape key should close it.
  document.querySelectorAll('.mp-navbar .navbar-collapse[id]').forEach(menu => {
    const toggler = document.querySelector(`[data-bs-target="#${menu.id}"]`);
    const collapse = window.bootstrap ? window.bootstrap.Collapse.getOrCreateInstance(menu) : null;
    const isOpen = () => menu.classList.contains('show');
    const close = () => {
      if (collapse) collapse.hide();
      else menu.classList.remove('show');
    };
    document.addEventListener('pointerdown', event => {
      if (!isOpen() || !window.matchMedia('(max-width: 991.98px)').matches) return;
      const target = event.target;
      if (!(target instanceof Element)) return;
      if (toggler && toggler.contains(target)) return;
      // Links and buttons inside the panel keep it open; every other tap —
      // the bar around the hamburger, the panel padding, the page — closes it.
      if (menu.contains(target) && target.closest('a, button, input, select, textarea, label')) return;
      close();
    });
    document.addEventListener('keydown', event => {
      if (event.key !== 'Escape' || !isOpen()) return;
      close();
      if (toggler) toggler.focus();
    });
  });

  // Catalog directory search (Local Colleges / College Programs): filters the
  // server-rendered cards in place. Nothing is sent to the server.
  document.querySelectorAll('[data-catalog-search]').forEach(form => {
    const input = form.querySelector('[data-catalog-search-input]');
    const status = form.querySelector('[data-catalog-search-status]');
    const empty = form.querySelector('[data-catalog-search-empty]');
    const grid = document.querySelector('[data-catalog-search-results]');
    if (!input || !grid) return;
    const cards = Array.from(grid.querySelectorAll('.mp-catalog-card'));
    const normalize = value => String(value).toLocaleLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
    const cardText = cards.map(card => normalize(card.textContent));
    const apply = () => {
      const typed = input.value.trim();
      const query = normalize(typed);
      let matches = 0;
      cards.forEach((card, index) => {
        const hit = !query || cardText[index].includes(query);
        card.hidden = !hit;
        if (hit) matches += 1;
      });
      if (status) {
        status.textContent = query
          ? `${matches} of ${cards.length} ${cards.length === 1 ? 'result' : 'results'} match “${typed}”`
          : `Showing all ${cards.length} ${cards.length === 1 ? 'result' : 'results'}`;
      }
      if (empty) empty.hidden = !query || matches > 0;
      grid.hidden = Boolean(query) && matches === 0;
    };
    form.addEventListener('submit', event => {
      event.preventDefault();
      apply();
      input.focus();
    });
    input.addEventListener('input', apply);
    input.addEventListener('search', apply);
  });

  window.addEventListener('storage', event => {
    if (themeLocked || serverAppearance || event.key !== 'munpath-dashboard-theme') return;
    themeRoot.dataset.appearanceTheme = event.newValue === 'dark' ? 'dark' : 'light';
    themeRoot.dataset.dashboardTheme = event.newValue === 'dark' ? 'dark' : 'light';
    updateThemeButtons();
  });
})();
