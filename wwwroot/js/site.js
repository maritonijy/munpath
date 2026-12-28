(() => {
  const themeRoot = document.documentElement;
  const themeLocked = document.body.classList.contains('mp-theme-fixed');
  const themeStorageKey = 'munpath-theme';
  const legacyThemeStorageKey = 'munpath-dashboard-theme';
  const readStoredTheme = () => {
    try {
      const theme = localStorage.getItem(themeStorageKey);
      if (theme === 'dark' || theme === 'light') return theme;
      const legacyTheme = sessionStorage.getItem(legacyThemeStorageKey);
      return legacyTheme === 'dark' || legacyTheme === 'light' ? legacyTheme : null;
    } catch {
      return null;
    }
  };
  const storeTheme = theme => {
    try { localStorage.setItem(themeStorageKey, theme); } catch { }
    try { sessionStorage.setItem(legacyThemeStorageKey, theme); } catch { }
  };
  const storedTheme = readStoredTheme();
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
  if (!themeLocked && storedTheme) {
    themeRoot.dataset.appearanceTheme = storedTheme;
    if (storedTheme === 'dark') themeRoot.dataset.dashboardTheme = 'dark';
    else delete themeRoot.dataset.dashboardTheme;
  }
  if (systemQuery) {
    const onSchemeChange = () => applySystemTheme();
    if (systemQuery.addEventListener) systemQuery.addEventListener('change', onSchemeChange);
    else if (systemQuery.addListener) systemQuery.addListener(onSchemeChange);
  }
  applySystemTheme();
  updateThemeButtons();
  document.querySelectorAll('[data-profile-avatar]').forEach(image => {
    const markPhoto = () => image.parentElement.classList.add('has-photo');
    // The picture can finish loading before this script runs (a cached page,
    // or a fast response), so 'load' may never fire for us. Otherwise the
    // fallback initial stays drawn on top of the photo.
    if (image.complete) {
      if (image.naturalWidth > 0) markPhoto();
      else image.remove();
    }
    image.addEventListener('load', markPhoto);
    image.addEventListener('error', () => image.remove());
  });
  document.querySelectorAll('[data-profile-picture-input]').forEach(input => {
    const form = input.closest('form');
    input.addEventListener('change', () => {
      const file = input.files && input.files[0];
      if (file) form.requestSubmit();
    });
  });
  themeButtons.forEach(button => button.addEventListener('click', () => {
    const dark = !isDarkTheme();
    if (!themeLocked) {
      themeRoot.dataset.appearanceTheme = dark ? 'dark' : 'light';
      themeRoot.dataset.dashboardTheme = dark ? 'dark' : 'light';
    }
    storeTheme(dark ? 'dark' : 'light');
    updateThemeButtons();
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

  const dashboardSidebar = document.getElementById('mp-dash-sidebar');
  const dashboardSidebarMenu = dashboardSidebar?.querySelector('.mp-dash-sidebar__menu');
  const dashboardSidebarToggle = document.querySelector('[data-sidebar-toggle]');
  const sidebarDivider = document.querySelector('[data-sidebar-resizer]');
  const sidebarScrollStorageKey = 'munpath-sidebar-scroll-top';
  const isMobileDashboard = () => window.matchMedia && window.matchMedia('(max-width: 991.98px)').matches;
  let rememberedSidebarScrollTop = 0;

  try {
    const storedScrollTop = Number.parseInt(localStorage.getItem(sidebarScrollStorageKey), 10);
    if (Number.isFinite(storedScrollTop)) rememberedSidebarScrollTop = Math.max(0, storedScrollTop);
  } catch { }

  const rememberSidebarScroll = () => {
    if (isMobileDashboard()) return;
    if (themeRoot.dataset.dashSidebar === 'collapsed') return;
    rememberedSidebarScrollTop = dashboardSidebarMenu ? dashboardSidebarMenu.scrollTop : 0;
    try { localStorage.setItem(sidebarScrollStorageKey, String(rememberedSidebarScrollTop)); } catch { }
  };

  const restoreSidebarScroll = () => {
    if (!dashboardSidebarMenu || isMobileDashboard()) return;
    const maxScrollTop = Math.max(0, dashboardSidebarMenu.scrollHeight - dashboardSidebarMenu.clientHeight);
    dashboardSidebarMenu.scrollTop = Math.min(rememberedSidebarScrollTop, maxScrollTop);
  };

  if (dashboardSidebar && dashboardSidebarToggle) {
    const sidebarToggleIcon = dashboardSidebarToggle.querySelector('i');
    const drawerButton = document.querySelector('[data-dash-menu]');
    const drawerScrim = document.querySelector('[data-dash-scrim]');
    const mobileSidebarQuery = window.matchMedia ? window.matchMedia('(max-width: 991.98px)') : null;
    const drawerIsOpen = () => dashboardSidebar.classList.contains('is-mobile-open');
    const syncSidebarDivider = (expanded, label) => {
      if (!sidebarDivider) return;
      sidebarDivider.setAttribute('aria-expanded', String(expanded));
      sidebarDivider.setAttribute('aria-label', label);
      sidebarDivider.title = 'Toggle sidebar';
    };
    const syncSidebarToggle = () => {
      if (mobileSidebarQuery && mobileSidebarQuery.matches) {
        const open = drawerIsOpen();
        const label = open ? 'Close navigation menu' : 'Open navigation menu';
        dashboardSidebarToggle.setAttribute('aria-expanded', String(open));
        dashboardSidebarToggle.setAttribute('aria-label', label);
        dashboardSidebarToggle.title = 'Toggle sidebar';
        syncSidebarDivider(open, label);
        if (sidebarToggleIcon) sidebarToggleIcon.className = 'bi ' + (open ? 'bi-x-lg' : 'bi-list');
        return;
      }
      const collapsed = themeRoot.dataset.dashSidebar === 'collapsed';
      const label = collapsed ? 'Show sidebar menu' : 'Hide sidebar menu';
      dashboardSidebarToggle.setAttribute('aria-expanded', String(!collapsed));
      dashboardSidebarToggle.setAttribute('aria-label', label);
      dashboardSidebarToggle.title = 'Toggle sidebar';
      syncSidebarDivider(!collapsed, label);
      if (sidebarToggleIcon) sidebarToggleIcon.className = 'bi ' + (collapsed ? 'bi-layout-sidebar' : 'bi-layout-sidebar-inset');
    };

    const openMobileSidebar = () => {
      dashboardSidebar.classList.add('is-mobile-open');
      if (drawerScrim) drawerScrim.classList.add('is-visible');
      document.body.classList.add('mp-dash-drawer-open');
      if (drawerButton) drawerButton.setAttribute('aria-expanded', 'true');
      syncSidebarToggle();
      const firstLink = dashboardSidebar.querySelector('.mp-dash-nav__link');
      // The drawer is hidden until it slides in, so wait for that before focusing.
      if (firstLink) window.setTimeout(() => firstLink.focus({ preventScroll: true }), 280);
    };

    const closeMobileSidebar = restoreFocus => {
      if (!drawerIsOpen()) return;
      dashboardSidebar.classList.remove('is-mobile-open');
      if (drawerScrim) drawerScrim.classList.remove('is-visible');
      document.body.classList.remove('mp-dash-drawer-open');
      if (drawerButton) drawerButton.setAttribute('aria-expanded', 'false');
      syncSidebarToggle();
      if (restoreFocus && drawerButton) drawerButton.focus({ preventScroll: true });
    };

    syncSidebarToggle();
    restoreSidebarScroll();

    dashboardSidebarMenu?.addEventListener('scroll', rememberSidebarScroll, { passive: true });

    if (drawerButton) {
      drawerButton.addEventListener('click', () => {
        if (drawerIsOpen()) closeMobileSidebar(true);
        else openMobileSidebar();
      });
    }

    if (drawerScrim) {
      drawerScrim.addEventListener('click', () => closeMobileSidebar(true));
    }

    dashboardSidebarToggle.addEventListener('click', () => {
      if (mobileSidebarQuery && mobileSidebarQuery.matches) {
        closeMobileSidebar(true);
        return;
      }
      rememberSidebarScroll();
      const collapsed = themeRoot.dataset.dashSidebar !== 'collapsed';
      if (collapsed) themeRoot.dataset.dashSidebar = 'collapsed';
      else delete themeRoot.dataset.dashSidebar;
      try { localStorage.setItem('munpath-sidebar', collapsed ? 'collapsed' : 'expanded'); } catch { }
      syncSidebarToggle();
      if (!collapsed) restoreSidebarScroll();
    });

    if (mobileSidebarQuery) {
      const onViewportChange = () => {
        if (!mobileSidebarQuery.matches) {
          dashboardSidebar.classList.remove('is-mobile-open');
          if (drawerScrim) drawerScrim.classList.remove('is-visible');
          document.body.classList.remove('mp-dash-drawer-open');
          if (drawerButton) drawerButton.setAttribute('aria-expanded', 'false');
        }
        syncSidebarToggle();
      };
      if (mobileSidebarQuery.addEventListener) mobileSidebarQuery.addEventListener('change', onViewportChange);
      else if (mobileSidebarQuery.addListener) mobileSidebarQuery.addListener(onViewportChange);
    }

    document.addEventListener('keydown', event => {
      if (event.key === 'Escape') closeMobileSidebar(true);
    });

    dashboardSidebar.querySelectorAll('.mp-dash-nav__link').forEach(link => {
      link.addEventListener('click', () => closeMobileSidebar(false));
    });
  }

  // The divider is a fixed click target, not a resize handle. It uses the same
  // collapse/open behavior as the sidebar button so the layout width never
  // changes independently of the menu state.
  if (sidebarDivider && dashboardSidebarToggle) {
    sidebarDivider.addEventListener('click', () => dashboardSidebarToggle.click());
  }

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

  // Public headers: hide them while moving down the page and show them again
  // while moving up, keeping the reading area clear on long mobile pages.
  const publicNav = document.querySelector('.mp-home-page .mp-navbar, .mp-public-catalog-page .mp-navbar');
  if (publicNav) {
    let previousScrollY = window.scrollY;
    let scrollFrame = 0;
    const updatePublicNav = () => {
      const currentScrollY = window.scrollY;
      if (currentScrollY <= 8 || currentScrollY < previousScrollY - 2) {
        publicNav.classList.remove('mp-navbar--hidden');
      } else if (currentScrollY > previousScrollY + 2) {
        publicNav.classList.add('mp-navbar--hidden');
      }
      previousScrollY = currentScrollY;
      scrollFrame = 0;
    };
    window.addEventListener('scroll', () => {
      if (scrollFrame) return;
      scrollFrame = window.requestAnimationFrame(updatePublicNav);
    }, { passive: true });
  }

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

  // Catalog directory search (Local Colleges / College Programs): typing only
  // provides suggestions. Results are committed when Search is submitted.
  document.querySelectorAll('[data-catalog-search]').forEach(form => {
    const input = form.querySelector('[data-catalog-search-input]');
    const clearButton = form.querySelector('[data-catalog-search-clear]');
    const status = form.querySelector('[data-catalog-search-status]')
      || document.querySelector('[data-catalog-search-status]');
    const empty = form.querySelector('[data-catalog-search-empty]');
    const suggestions = form.querySelector('[data-catalog-search-suggestions]');
    const grid = document.querySelector('[data-catalog-search-results]');
    if (!input || !grid) return;
    const cards = Array.from(grid.querySelectorAll('.mp-catalog-card'));
    const normalize = value => String(value).toLocaleLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
    const cardText = cards.map(card => normalize(card.textContent));
    const toolbar = document.querySelector('[data-catalog-toolbar]');
    const sectorButtons = toolbar ? Array.from(toolbar.querySelectorAll('[data-catalog-sector]')) : [];
    const sortSelect = toolbar?.querySelector('[data-catalog-sort]');
    let activeSector = 'all';
    if (suggestions) {
      const values = [...new Set(cards.flatMap(card =>
        Array.from(card.querySelectorAll('h2, a')).map(element => element.textContent.trim())
      ).filter(Boolean))].sort((a, b) => a.localeCompare(b));
      suggestions.replaceChildren(...values.map(value => {
        const option = document.createElement('option');
        option.value = value;
        return option;
      }));
    }
    const applySort = () => {
      if (!sortSelect) return;
      const direction = sortSelect.value === 'count' ? 'count' : 'name';
      [...cards]
        .sort((a, b) => {
          if (direction === 'count') {
            return Number(b.dataset.catalogCount || 0) - Number(a.dataset.catalogCount || 0);
          }
          return (a.dataset.catalogName || '').localeCompare(b.dataset.catalogName || '');
        })
        .forEach(card => grid.appendChild(card));
    };
    const apply = () => {
      const typed = input.value.trim();
      const query = normalize(typed);
      let matches = 0;
      cards.forEach((card, index) => {
        const sectors = normalize(card.dataset.catalogSector || '').split('|').filter(Boolean);
        const sectorHit = activeSector === 'all' || sectors.includes(activeSector);
        const hit = sectorHit && (!query || cardText[index].includes(query));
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
    sectorButtons.forEach(button => {
      button.addEventListener('click', () => {
        activeSector = normalize(button.dataset.catalogSector || 'all');
        sectorButtons.forEach(item => item.classList.toggle('is-active', item === button));
        apply();
      });
    });
    sortSelect?.addEventListener('change', () => {
      applySort();
      apply();
    });
    input.addEventListener('input', apply);
    clearButton?.addEventListener('click', () => {
      input.value = '';
      apply();
      input.focus();
    });
    form.addEventListener('submit', event => {
      event.preventDefault();
      apply();
      input.focus();
    });
    applySort();
  });

  window.addEventListener('storage', event => {
    if (themeLocked || (event.key !== themeStorageKey && event.key !== legacyThemeStorageKey)) return;
    if (event.newValue !== 'dark' && event.newValue !== 'light') return;
    themeRoot.dataset.appearanceTheme = event.newValue;
    if (event.newValue === 'dark') themeRoot.dataset.dashboardTheme = 'dark';
    else delete themeRoot.dataset.dashboardTheme;
    updateThemeButtons();
  });

  const dashboardLoading = document.querySelector('[data-dashboard-loading]');
  const dashboardLoadingContent = dashboardLoading?.querySelector('[data-dashboard-loading-content]');
  if (dashboardLoading && dashboardLoadingContent) {
    let loadingTimer;
    const loadingTemplates = new Map(
      Array.from(document.querySelectorAll('template[data-dashboard-skeleton-template]'))
        .map(template => [template.dataset.dashboardSkeletonTemplate, template])
    );
    // Every dashboard destination has its own skeleton, so the loading page
    // keeps the header, filters, cards and table rhythm of the page it becomes.
    const pageKindFor = value => {
      const path = new URL(value, window.location.href).pathname.toLowerCase().replace(/\/+$/, '');
      const endsWith = suffix => path.endsWith(suffix);
      if (path === '/admin' || path === '/admin/index' ||
          path === '/admin/dashboard' || path === '/admin/dashboard/index' ||
          path === '/admindashboard' || path === '/admindashboard/index') return 'admin-dashboard';
      if (path.startsWith('/adminanalytics')) return 'analytics';
      if (path.startsWith('/adminstudents')) return endsWith('/details') ? 'admin-detail' : 'admin-students';
      if (path.startsWith('/adminschools')) return endsWith('/create') || endsWith('/edit') ? 'admin-form' : 'admin-schools';
      if (path.startsWith('/adminprograms')) return endsWith('/edit') ? 'admin-form' : 'admin-programs';
      if (path.startsWith('/adminquestions')) {
        if (endsWith('/form')) return 'admin-form';
        return endsWith('/preview') ? 'admin-detail' : 'admin-questions';
      }
      if (path.startsWith('/adminrecords')) return endsWith('/details') || endsWith('/compare') ? 'admin-detail' : 'admin-records';
      if (path.startsWith('/adminlessons')) return endsWith('/preview') ? 'lesson' : 'admin-lessons';
      if (path.startsWith('/adminreports')) return 'admin-reports';
      if (path.startsWith('/adminlogs')) return 'admin-logs';
      if (path.startsWith('/adminsecurity')) return 'admin-security';
      if (path.startsWith('/adminevaluations')) {
        if (endsWith('/delete')) return 'delete';
        return endsWith('/details') ? 'admin-detail' : 'admin-evaluations';
      }
      if (path.startsWith('/admin')) return 'admin-students';
      if (path === '/dashboard' || path === '/dashboard/index') return 'dashboard';
      if (path === '/dashboard/confirmdeleteprofile') return 'delete';
      if (path === '/dashboard/settings') return 'settings';
      if (path === '/dashboard/roadmaps') return 'roadmaps';
      if (path === '/dashboard/study') return 'study';
      if (path.startsWith('/dashboard/lesson')) return 'lesson';
      if (path.startsWith('/assessmenthistory/results')) return 'history-results';
      if (path.startsWith('/assessmenthistory/compare')) return 'history-compare';
      if (path.startsWith('/assessmenthistory')) return 'history';
      if (path.startsWith('/recommendation/results')) return 'results';
      if (path.startsWith('/recommendation')) return 'assessment';
      if (path.startsWith('/evaluation/saved')) return 'evaluation-saved';
      if (path.startsWith('/evaluation/form')) return 'evaluation-form';
      if (path.startsWith('/evaluation')) return 'evaluation';
      return 'dashboard';
    };
    const isDashboardRoute = path =>
      /^\/(?:dashboard|admin(?:dashboard)?|assessmenthistory|recommendation|evaluation)(?:\/|$)/i.test(path);
    const isDownloadRoute = path => /(?:export|download|pdf)(?:\/|$)/i.test(path);
    const showDashboardLoading = value => {
      window.clearTimeout(loadingTimer);
      // Navigation can begin while the current page is scrolled near its
      // footer. Reset both surfaces before painting the destination skeleton
      // so old lower-page content never shows above the loading state.
      window.scrollTo(0, 0);
      dashboardLoading.scrollTop = 0;
      document.body.classList.add('mp-dashboard-is-loading');
      const template = loadingTemplates.get(pageKindFor(value)) || loadingTemplates.get('dashboard');
      loadingTimer = window.setTimeout(() => {
        dashboardLoadingContent.replaceChildren(template.content.cloneNode(true));
        dashboardLoading.hidden = false;
      }, 60);
    };
    const hideDashboardLoading = () => {
      window.clearTimeout(loadingTimer);
      dashboardLoading.hidden = true;
      document.body.classList.remove('mp-dashboard-is-loading');
    };

    // A completed page must never inherit the outgoing navigation skeleton.
    // This also covers browsers that restore a document without replaying the
    // pageshow event after a dashboard navigation.
    hideDashboardLoading();
    window.addEventListener('load', hideDashboardLoading, { once: true });

    document.addEventListener('click', event => {
      if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      const target = event.target;
      if (!(target instanceof Element)) return;
      const link = target.closest('a[href]');
      if (!link || !link.closest('.mp-dashboard') || link.hasAttribute('download') ||
          link.hasAttribute('data-dashboard-loading-ignore') || (link.target && link.target !== '_self')) return;

      const destination = new URL(link.href, window.location.href);
      if (destination.origin !== window.location.origin ||
          !isDashboardRoute(destination.pathname) || isDownloadRoute(destination.pathname)) return;
      if (destination.pathname === window.location.pathname && destination.search === window.location.search) return;

      showDashboardLoading(destination.href);
    });

    document.addEventListener('submit', event => {
      if (event.defaultPrevented) return;
      const form = event.target;
      if (!(form instanceof HTMLFormElement) || !form.closest('.mp-dashboard') ||
          form.hasAttribute('data-dashboard-loading-ignore') || form.method === 'dialog' ||
          (form.target && form.target !== '_self')) return;

      const destination = new URL(form.action || window.location.href, window.location.href);
      if (destination.origin !== window.location.origin || isDownloadRoute(destination.pathname)) return;
      showDashboardLoading(destination.href);
    });

    window.addEventListener('pageshow', hideDashboardLoading);
  }

  // Admin list/report filters apply as soon as a dropdown or date changes.
  // Dashboard and analytics filters have richer client-side behavior in
  // admin-charts.js, so this shared fallback intentionally handles the other
  // admin filter forms only.
  document.querySelectorAll('.mp-admin-filter:not([data-dashboard-base-url])').forEach(form => {
    const clearButton = form.querySelector('[data-admin-clear-filters]');
    if (clearButton) {
      clearButton.addEventListener('click', () => {
        const destination = new URL(form.action || window.location.href, window.location.href);
        destination.search = '';
        window.location.assign(destination.toString());
      });
    }

    form.addEventListener('change', event => {
      const field = event.target;
      if (!(field instanceof HTMLSelectElement) &&
          !(field instanceof HTMLInputElement && field.type === 'date')) return;
      if (typeof form.requestSubmit === 'function') form.requestSubmit();
      else form.submit();
    });
  });

  // Keep the school directory compact while still exposing the complete
  // offering list on demand.
  const programModals = [...document.querySelectorAll('[data-admin-program-modal]')];
  let lastProgramTrigger = null;
  const closeProgramModal = modal => {
    if (!modal) return;
    modal.hidden = true;
    document.body.classList.remove('mp-admin-program-modal-open');
    lastProgramTrigger?.focus();
    lastProgramTrigger = null;
  };

  document.querySelectorAll('[data-admin-programs-open]').forEach(trigger => {
    trigger.addEventListener('click', () => {
      const modal = document.getElementById(trigger.dataset.adminProgramsOpen);
      if (!modal) return;
      lastProgramTrigger = trigger;
      modal.hidden = false;
      document.body.classList.add('mp-admin-program-modal-open');
      modal.querySelector('[data-admin-programs-close]')?.focus();
    });
  });

  programModals.forEach(modal => {
    modal.querySelector('[data-admin-programs-close]')?.addEventListener('click', () => closeProgramModal(modal));
    modal.addEventListener('click', event => {
      if (event.target === modal) closeProgramModal(modal);
    });
  });

  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    const openModal = programModals.find(modal => !modal.hidden);
    if (openModal) closeProgramModal(openModal);
  });

  // Roadmap management workspace controls. The catalog is validated application
  // content, so these controls stage UI changes in the current page session;
  // persistence still belongs to a curriculum-release workflow.
  const roadmapModals = [...document.querySelectorAll('[data-roadmap-modal]')];
  const roadmapEditor = document.querySelector('[data-roadmap-editor-form]');
  const roadmapLessonRows = () => [...document.querySelectorAll('[data-roadmap-lesson-row]')];
  let lastRoadmapTrigger = null;
  let roadmapConfirmTarget = null;
  let roadmapConfirmAction = null;

  const roadmapModal = name => roadmapModals.find(modal => modal.dataset.roadmapModal === name);
  const closeRoadmapModal = modal => {
    if (!modal) return;
    modal.hidden = true;
    document.body.classList.remove('mp-roadmap-modal-open');
    lastRoadmapTrigger?.focus();
    lastRoadmapTrigger = null;
  };
  const openRoadmapModal = (name, trigger = null) => {
    const modal = roadmapModal(name);
    if (!modal) return null;
    lastRoadmapTrigger = trigger;
    modal.hidden = false;
    document.body.classList.add('mp-roadmap-modal-open');
    modal.querySelector('[data-roadmap-close]')?.focus();
    return modal;
  };
  const roadmapToast = message => {
    let toast = document.querySelector('[data-roadmap-toast]');
    if (!toast) {
      toast = document.createElement('div');
      toast.dataset.roadmapToast = 'true';
      toast.className = 'mp-roadmap-toast';
      toast.setAttribute('role', 'status');
      toast.setAttribute('aria-live', 'polite');
      document.body.append(toast);
    }
    toast.textContent = message;
    toast.hidden = false;
    window.clearTimeout(toast._hideTimer);
    toast._hideTimer = window.setTimeout(() => { toast.hidden = true; }, 3000);
  };

  document.querySelectorAll('[data-roadmap-open]').forEach(trigger => {
    trigger.addEventListener('click', () => {
      const modal = openRoadmapModal(trigger.dataset.roadmapOpen, trigger);
      if (trigger.dataset.roadmapOpen !== 'lesson-editor' || !roadmapEditor || !modal) return;
      roadmapEditor.reset();
      modal.querySelector('#lesson-editor-title').textContent = 'Add lesson';
      modal.querySelector('[data-editor-order]').value = String(roadmapLessonRows().length + 1);
      modal.querySelector('[data-editor-lesson-id]').value = '';
      modal.querySelector('[data-editor-template]').value = 'blank';
      modal.querySelector('[data-roadmap-form-error]').hidden = true;
    });
  });

  roadmapModals.forEach(modal => {
    modal.addEventListener('click', event => {
      if (event.target === modal) closeRoadmapModal(modal);
    });
    modal.querySelectorAll('[data-roadmap-close]').forEach(button => {
      button.addEventListener('click', () => closeRoadmapModal(modal));
    });
  });

  const fillRoadmapEditor = row => {
    if (!roadmapEditor || !row) return;
    const modal = roadmapModal('lesson-editor');
    roadmapEditor.reset();
    modal.querySelector('#lesson-editor-title').textContent = 'Edit lesson';
    modal.querySelector('[data-editor-lesson-id]').value = row.dataset.lessonId || '';
    modal.querySelector('[data-editor-title]').value = row.dataset.lessonTitle || '';
    modal.querySelector('[data-editor-focus]').value = row.dataset.lessonFocus || '';
    modal.querySelector('[data-editor-order]').value = row.dataset.lessonOrder || '';
    modal.querySelector('#lesson-units').value = row.dataset.lessonUnits || '0';
    modal.querySelector('#lesson-status').value = row.dataset.lessonStatus === 'archived' ? 'Archived' : 'Published';
    modal.querySelector('[data-editor-template]').value = 'blank';
    modal.querySelector('[data-roadmap-form-error]').hidden = true;
    openRoadmapModal('lesson-editor', row.querySelector('[data-roadmap-edit]'));
  };

  document.querySelectorAll('[data-roadmap-edit]').forEach(button => {
    button.addEventListener('click', () => fillRoadmapEditor(button.closest('[data-roadmap-lesson-row]')));
  });
  const roadmapTemplates = {
    blank: { title: '', description: '', content: '', questions: '', answers: '' },
    concept: {
      title: 'New concept lesson',
      description: 'Introduce the main concept and explain why it matters.',
      content: 'Overview\n\nKey concepts\n\nExamples and guided explanation',
      questions: 'What is the main concept?\nHow is it applied?',
      answers: 'Add the correct answer\nAdd the correct answer'
    },
    practice: {
      title: 'New practical activity',
      description: 'Guide students through a focused activity and expected output.',
      content: 'Activity objective\n\nSteps\n1. \n2. \n3. \n\nExpected output',
      questions: 'What is the first step?\nWhat should the student submit?',
      answers: 'Add the correct answer\nAdd the correct answer'
    },
    quiz: {
      title: 'New quiz lesson',
      description: 'Review the topic with a short set of questions.',
      content: 'Review notes\n\nKey reminders',
      questions: 'Question 1\nQuestion 2\nQuestion 3',
      answers: 'Answer 1\nAnswer 2\nAnswer 3'
    }
  };

  const applyRoadmapTemplate = templateName => {
    if (!roadmapEditor) return;
    const template = roadmapTemplates[templateName] || roadmapTemplates.blank;
    roadmapEditor.querySelector('[data-editor-title]').value = template.title;
    roadmapEditor.querySelector('[data-editor-focus]').value = template.description;
    roadmapEditor.querySelector('#lesson-content').value = template.content;
    roadmapEditor.querySelector('#lesson-quiz-question').value = template.questions;
    roadmapEditor.querySelector('#lesson-answer-key').value = template.answers;
  };

  roadmapEditor?.querySelector('[data-editor-template]')?.addEventListener('change', event => {
    if (!roadmapEditor.querySelector('[data-editor-lesson-id]').value) applyRoadmapTemplate(event.target.value);
  });

  const validateRoadmapEditor = (publishing = false) => {
    if (!roadmapEditor) return false;
    const title = roadmapEditor.querySelector('[data-editor-title]').value.trim();
    const order = Number(roadmapEditor.querySelector('[data-editor-order]').value);
    const currentId = roadmapEditor.querySelector('[data-editor-lesson-id]').value;
    const questions = roadmapEditor.querySelector('#lesson-quiz-question').value.split('\n').map(value => value.trim()).filter(Boolean);
    const answers = roadmapEditor.querySelector('#lesson-answer-key').value.split('\n').map(value => value.trim()).filter(Boolean);
    let error = '';
    if (!title) error = 'Add a lesson title before saving.';
    else if (!Number.isInteger(order) || order < 1) error = 'Order must be a whole number greater than zero.';
    else if (roadmapLessonRows().some(row => row.dataset.lessonId !== currentId && Number(row.dataset.lessonOrder) === order)) error = 'That order number is already used by another lesson.';
    else if (publishing && questions.length > 0 && answers.length < questions.length) error = 'Complete the answer key for every quiz question before publishing.';
    const errorBox = roadmapEditor.querySelector('[data-roadmap-form-error]');
    errorBox.textContent = error;
    errorBox.hidden = !error;
    return !error;
  };

  const stageEditor = publishing => {
    if (!validateRoadmapEditor(publishing)) return;
    const title = roadmapEditor.querySelector('[data-editor-title]').value.trim();
    const status = publishing ? 'published' : 'draft';
    const currentId = roadmapEditor.querySelector('[data-editor-lesson-id]').value;
    const row = roadmapLessonRows().find(item => item.dataset.lessonId === currentId);
    if (row) {
      row.dataset.lessonTitle = title;
      row.dataset.lessonStatus = status;
      row.dataset.lessonOrder = roadmapEditor.querySelector('[data-editor-order]').value;
      row.querySelector('td:nth-child(3) strong').textContent = title;
      const statusBadge = row.querySelector('.mp-roadmap-status');
      statusBadge.textContent = publishing ? 'Published' : 'Draft';
      statusBadge.className = `mp-roadmap-status mp-roadmap-status--${status}`;
    }
    closeRoadmapModal(roadmapModal('lesson-editor'));
    roadmapToast(`${publishing ? 'Published' : 'Draft'} changes staged for ${title}.`);
  };
  roadmapEditor?.querySelector('[data-roadmap-save-draft]')?.addEventListener('click', () => stageEditor(false));
  roadmapEditor?.querySelector('[data-roadmap-publish-lesson]')?.addEventListener('click', () => stageEditor(true));

  const openRoadmapConfirmation = (row, action, trigger) => {
    roadmapConfirmTarget = row;
    roadmapConfirmAction = action;
    const modal = openRoadmapModal('confirm', trigger);
    const started = Number(row?.dataset.lessonCompletions || 0) > 0;
    modal.querySelector('#roadmap-confirm-title').textContent = action === 'delete' ? 'Delete lesson?' : 'Archive lesson?';
    modal.querySelector('[data-roadmap-confirm-message]').textContent = started
      ? `${row.dataset.lessonTitle} has student progress. ${action === 'delete' ? 'Deleting it may break that history.' : 'Students who started it will keep access.'} Continue?`
      : `${action === 'delete' ? 'Delete' : 'Archive'} ${row.dataset.lessonTitle}? You can review this action before publishing.`;
    modal.querySelector('[data-roadmap-confirm-action]').textContent = action === 'delete' ? 'Delete' : 'Archive';
  };
  document.querySelectorAll('[data-roadmap-archive], [data-roadmap-delete]').forEach(button => {
    button.addEventListener('click', () => openRoadmapConfirmation(button.closest('[data-roadmap-lesson-row]'), button.hasAttribute('data-roadmap-delete') ? 'delete' : 'archive', button));
  });
  roadmapModal('confirm')?.querySelector('[data-roadmap-confirm-action]')?.addEventListener('click', () => {
    if (!roadmapConfirmTarget) return;
    if (roadmapConfirmAction === 'delete') roadmapConfirmTarget.remove();
    else {
      roadmapConfirmTarget.dataset.lessonStatus = 'archived';
      const badge = roadmapConfirmTarget.querySelector('.mp-roadmap-status');
      badge.textContent = 'Archived';
      badge.className = 'mp-roadmap-status mp-roadmap-status--archived';
    }
    closeRoadmapModal(roadmapModal('confirm'));
    roadmapToast(`${roadmapConfirmAction === 'delete' ? 'Deleted' : 'Archived'} lesson staged for this session.`);
    roadmapConfirmTarget = null;
  });

  document.querySelectorAll('[data-roadmap-tab]').forEach(tab => {
    tab.addEventListener('click', () => {
      document.querySelectorAll('[data-roadmap-tab]').forEach(item => { item.classList.toggle('is-active', item === tab); item.setAttribute('aria-selected', String(item === tab)); });
      document.querySelectorAll('[data-roadmap-tab-panel]').forEach(panel => { panel.hidden = panel.dataset.roadmapTabPanel !== tab.dataset.roadmapTab; panel.classList.toggle('is-active', panel.dataset.roadmapTabPanel === tab.dataset.roadmapTab); });
    });
  });

  const applyRoadmapFilters = () => {
    const query = document.querySelector('[data-roadmap-lesson-search]')?.value.toLowerCase().trim() || '';
    const status = document.querySelector('[data-roadmap-status-filter]')?.value || 'all';
    roadmapLessonRows().forEach(row => { row.hidden = Boolean((query && !row.dataset.lessonTitle.toLowerCase().includes(query)) || (status !== 'all' && row.dataset.lessonStatus !== status)); });
  };
  document.querySelector('[data-roadmap-lesson-search]')?.addEventListener('input', applyRoadmapFilters);
  document.querySelector('[data-roadmap-status-filter]')?.addEventListener('change', applyRoadmapFilters);
  const filterPrograms = (input, selector) => {
    const query = input.value.toLowerCase().trim();
    document.querySelectorAll(selector).forEach(option => { option.hidden = Boolean(query && !option.textContent.toLowerCase().includes(query)); });
  };
  document.querySelector('[data-roadmap-program-search]')?.addEventListener('input', event => filterPrograms(event.target, '[data-roadmap-program-select] option'));
  const programDirectoryItems = [...document.querySelectorAll('[data-roadmap-program-list] [data-program-name]')];
  const programDirectoryPageSize = 10;
  let programDirectoryPage = 1;
  const applyProgramDirectory = () => {
    const query = document.querySelector('[data-roadmap-program-list-search]')?.value.toLowerCase().trim() || '';
    const filteredItems = programDirectoryItems.filter(item => !query || item.dataset.programName.includes(query));
    const pageCount = Math.max(1, Math.ceil(filteredItems.length / programDirectoryPageSize));
    programDirectoryPage = Math.min(programDirectoryPage, pageCount);
    programDirectoryItems.forEach(item => { item.hidden = true; });
    filteredItems.slice((programDirectoryPage - 1) * programDirectoryPageSize, programDirectoryPage * programDirectoryPageSize)
      .forEach(item => { item.hidden = false; });

    const range = document.querySelector('[data-roadmap-program-range]');
    if (range) {
      const start = filteredItems.length === 0 ? 0 : (programDirectoryPage - 1) * programDirectoryPageSize + 1;
      const end = Math.min(programDirectoryPage * programDirectoryPageSize, filteredItems.length);
      range.textContent = `Showing ${start}–${end} of ${filteredItems.length}`;
    }
    const pageLinks = document.querySelector('[data-roadmap-program-pages]');
    if (pageLinks) {
      pageLinks.replaceChildren();
      for (let page = 1; page <= pageCount; page += 1) {
        const button = document.createElement('button');
        button.type = 'button';
        button.className = `btn btn-sm btn-outline-secondary${page === programDirectoryPage ? ' is-active' : ''}`;
        button.textContent = String(page);
        button.setAttribute('aria-label', `Program directory page ${page}`);
        button.setAttribute('aria-current', page === programDirectoryPage ? 'page' : 'false');
        button.addEventListener('click', () => { programDirectoryPage = page; applyProgramDirectory(); });
        pageLinks.append(button);
      }
    }
    const previous = document.querySelector('[data-roadmap-program-prev]');
    const next = document.querySelector('[data-roadmap-program-next]');
    if (previous) previous.disabled = programDirectoryPage <= 1;
    if (next) next.disabled = programDirectoryPage >= pageCount;
  };
  document.querySelector('[data-roadmap-program-list-search]')?.addEventListener('input', () => { programDirectoryPage = 1; applyProgramDirectory(); });
  document.querySelector('[data-roadmap-program-prev]')?.addEventListener('click', () => { programDirectoryPage -= 1; applyProgramDirectory(); });
  document.querySelector('[data-roadmap-program-next]')?.addEventListener('click', () => { programDirectoryPage += 1; applyProgramDirectory(); });
  applyProgramDirectory();

  let draggedRoadmapRow = null;
  document.querySelectorAll('[data-roadmap-lesson-row]').forEach(row => {
    row.addEventListener('dragstart', () => { draggedRoadmapRow = row; row.classList.add('is-dragging'); });
    row.addEventListener('dragend', () => { row.classList.remove('is-dragging'); document.querySelectorAll('.is-drop-target').forEach(item => item.classList.remove('is-drop-target')); draggedRoadmapRow = null; });
    row.addEventListener('dragover', event => { event.preventDefault(); if (draggedRoadmapRow && draggedRoadmapRow !== row) row.classList.add('is-drop-target'); });
    row.addEventListener('dragleave', () => row.classList.remove('is-drop-target'));
    row.addEventListener('drop', event => { event.preventDefault(); row.classList.remove('is-drop-target'); if (!draggedRoadmapRow || draggedRoadmapRow === row) return; row.parentNode.insertBefore(draggedRoadmapRow, row); roadmapLessonRows().forEach((item, index) => { item.dataset.lessonOrder = String(index + 1); item.querySelector('.mp-roadmap-order').textContent = String(index + 1); }); roadmapToast('Lesson order staged for this session.'); });
  });

  document.querySelector('[data-roadmap-publish-all]')?.addEventListener('click', () => { closeRoadmapModal(roadmapModal('publish-modal')); roadmapToast('Publish review staged for this session.'); });
  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    const openModal = roadmapModals.find(modal => !modal.hidden);
    if (openModal) closeRoadmapModal(openModal);
  });

  // Unified system-evaluation table: modal review, safe delete confirmation,
  // sorting, and compact client-side pagination over the filtered result set.
  const evaluationReviewModals = [...document.querySelectorAll('[data-evaluation-review-modal]')];
  const evaluationDeleteModal = document.querySelector('[data-evaluation-delete-modal]');
  let lastEvaluationTrigger = null;
  const evaluationOpenModal = modal => {
    if (!modal) return;
    modal.hidden = false;
    document.body.classList.add('mp-evaluation-modal-open');
    modal.querySelector('[data-evaluation-close]')?.focus();
  };
  const evaluationCloseModal = modal => {
    if (!modal) return;
    modal.hidden = true;
    document.body.classList.remove('mp-evaluation-modal-open');
    lastEvaluationTrigger?.focus();
    lastEvaluationTrigger = null;
  };
  document.querySelectorAll('[data-evaluation-review-open]').forEach(trigger => {
    trigger.addEventListener('click', () => {
      lastEvaluationTrigger = trigger;
      evaluationOpenModal(document.querySelector(`[data-evaluation-review-modal="${trigger.dataset.evaluationReviewOpen}"]`));
    });
  });
  document.querySelectorAll('[data-evaluation-delete]').forEach(trigger => {
    trigger.addEventListener('click', () => {
      lastEvaluationTrigger = trigger;
      if (!evaluationDeleteModal) return;
      evaluationDeleteModal.querySelector('[data-evaluation-delete-id]').value = trigger.dataset.evaluationDelete;
      evaluationDeleteModal.querySelector('[data-evaluation-delete-message]').textContent = `Delete the evaluation submitted by ${trigger.dataset.evaluationName}? This action cannot be undone.`;
      evaluationOpenModal(evaluationDeleteModal);
    });
  });
  [...evaluationReviewModals, evaluationDeleteModal].filter(Boolean).forEach(modal => {
    modal.addEventListener('click', event => { if (event.target === modal) evaluationCloseModal(modal); });
    modal.querySelectorAll('[data-evaluation-close]').forEach(button => button.addEventListener('click', () => evaluationCloseModal(modal)));
  });

  const evaluationRows = [...document.querySelectorAll('[data-evaluation-row]')];
  const evaluationPageSize = 10;
  let evaluationPage = 1;
  let evaluationSort = 'date';
  let evaluationDirection = 'desc';
  const applyEvaluationTable = () => {
    const sorted = [...evaluationRows].sort((a, b) => {
      let left = a.dataset.evaluationDate;
      let right = b.dataset.evaluationDate;
      if (evaluationSort === 'respondent') {
        left = a.dataset.respondent;
        right = b.dataset.respondent;
      } else if (evaluationSort === 'mean') {
        left = Number(a.dataset.overallMean);
        right = Number(b.dataset.overallMean);
      }
      const result = left < right ? -1 : left > right ? 1 : 0;
      return evaluationDirection === 'asc' ? result : -result;
    });
    const tbody = document.querySelector('[data-evaluation-rows]');
    if (tbody) tbody.replaceChildren(...sorted);
    const pageCount = Math.max(1, Math.ceil(sorted.length / evaluationPageSize));
    evaluationPage = Math.min(evaluationPage, pageCount);
    evaluationRows.forEach(row => { row.hidden = true; });
    sorted.slice((evaluationPage - 1) * evaluationPageSize, evaluationPage * evaluationPageSize).forEach(row => { row.hidden = false; });
    const range = document.querySelector('[data-evaluation-range]');
    if (range) {
      const start = sorted.length === 0 ? 0 : (evaluationPage - 1) * evaluationPageSize + 1;
      const end = Math.min(evaluationPage * evaluationPageSize, sorted.length);
      range.textContent = `Showing ${start}–${end} of ${sorted.length}`;
    }
    const pages = document.querySelector('[data-evaluation-pages]');
    if (pages) {
      pages.replaceChildren();
      for (let page = 1; page <= pageCount; page += 1) {
        const button = document.createElement('button');
        button.type = 'button';
        button.className = `btn btn-sm btn-outline-secondary${page === evaluationPage ? ' is-active' : ''}`;
        button.textContent = String(page);
        button.setAttribute('aria-label', `Evaluation page ${page}`);
        button.setAttribute('aria-current', page === evaluationPage ? 'page' : 'false');
        button.addEventListener('click', () => { evaluationPage = page; applyEvaluationTable(); });
        pages.append(button);
      }
    }
    const previous = document.querySelector('[data-evaluation-prev]');
    const next = document.querySelector('[data-evaluation-next]');
    if (previous) previous.disabled = evaluationPage <= 1;
    if (next) next.disabled = evaluationPage >= pageCount;
  };
  document.querySelectorAll('[data-evaluation-sort]').forEach(button => {
    button.addEventListener('click', () => {
      const key = button.dataset.evaluationSort;
      evaluationDirection = evaluationSort === key && evaluationDirection === 'asc' ? 'desc' : 'asc';
      evaluationSort = key;
      evaluationPage = 1;
      applyEvaluationTable();
    });
  });
  document.querySelector('[data-evaluation-prev]')?.addEventListener('click', () => { evaluationPage -= 1; applyEvaluationTable(); });
  document.querySelector('[data-evaluation-next]')?.addEventListener('click', () => { evaluationPage += 1; applyEvaluationTable(); });
  applyEvaluationTable();
  const evaluationFilterForm = document.querySelector('.mp-evaluation-filterbar');
  evaluationFilterForm?.querySelector('[data-admin-clear-filters]')?.addEventListener('click', () => {
    const destination = new URL(evaluationFilterForm.action || window.location.href, window.location.href);
    destination.search = '';
    window.location.assign(destination.toString());
  });
  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    const openModal = [...evaluationReviewModals, evaluationDeleteModal].find(modal => modal && !modal.hidden);
    if (openModal) evaluationCloseModal(openModal);
  });

  // Flash messages should confirm the action without remaining on screen.
  // Pages may opt out with data-persist-alert when a message must stay visible.
  document.querySelectorAll('.alert:not([data-persist-alert])').forEach(alert => {
    window.setTimeout(() => alert.remove(), 3000);
  });

  // Responsive tables: wrap any bare <table> in a horizontal-scroll container
  // so wide tables never force the whole page to scroll sideways on phones.
  document.querySelectorAll('table').forEach(table => {
    if (table.closest('.mp-table-scroll, .mp-tablewrap, .mp-admin-scroll, .table-responsive, .dataTables_wrapper')) return;
    const wrapper = document.createElement('div');
    wrapper.className = 'mp-table-scroll';
    if (table.parentNode) {
      table.parentNode.insertBefore(wrapper, table);
      wrapper.appendChild(table);
    }
  });


})();
