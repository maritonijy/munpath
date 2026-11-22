(() => {
  const themeRoot = document.documentElement;
  const themeLocked = document.body.classList.contains('mp-theme-fixed');
  const serverAppearance = themeRoot.dataset.appearanceTheme;
  const systemQuery = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;
  const themeButtons = document.querySelectorAll('[data-theme-toggle]');
  const isDarkTheme = () => themeRoot.dataset.dashboardTheme === 'dark';
  const updateThemeButtons = () => {
    const dark = isDarkTheme();
    themeButtons.forEach(button => {
      button.setAttribute('aria-pressed', String(dark));
      button.setAttribute('aria-label', dark ? 'Switch to light mode' : 'Switch to dark mode');
      button.title = dark ? 'Switch to light mode' : 'Switch to dark mode';
      button.innerHTML = `<i class="bi ${dark ? 'bi-sun-fill' : 'bi-moon-stars-fill'}" aria-hidden="true"></i>`;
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

  window.addEventListener('storage', event => {
    if (themeLocked || serverAppearance || event.key !== 'munpath-dashboard-theme') return;
    themeRoot.dataset.appearanceTheme = event.newValue === 'dark' ? 'dark' : 'light';
    themeRoot.dataset.dashboardTheme = event.newValue === 'dark' ? 'dark' : 'light';
    updateThemeButtons();
  });
})();
