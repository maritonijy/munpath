(function () {
    const page = document.querySelector('.mp-security-page');
    if (!page) return;

    const rows = Array.from(page.querySelectorAll('[data-security-detail]'));
    const kpis = Array.from(page.querySelectorAll('[data-security-kpi-filter]'));
    const dialog = document.getElementById('security-event-dialog');
    const closeButton = dialog?.querySelector('[data-security-dialog-close]');

    function openDetails(row) {
        if (!dialog) return;
        dialog.querySelector('[data-security-dialog-signal]').textContent = row.dataset.signal || 'Security signal';
        dialog.querySelector('[data-security-dialog-category]').textContent = row.dataset.category || '—';
        dialog.querySelector('[data-security-dialog-time]').textContent = row.dataset.time || '—';
        dialog.querySelector('[data-security-dialog-account]').textContent = row.dataset.account || 'Unknown / unauthenticated';
        dialog.querySelector('[data-security-dialog-result]').textContent = row.dataset.result || '—';
        dialog.querySelector('[data-security-dialog-feature]').textContent = row.dataset.feature || 'Not recorded';
        dialog.querySelector('[data-security-dialog-location]').textContent = row.dataset.location || 'Not recorded';
        const unavailable = dialog.querySelector('[data-security-dialog-unavailable]');
        unavailable.hidden = row.dataset.detailsAvailable === 'true';
        if (typeof dialog.showModal === 'function') dialog.showModal();
        else dialog.setAttribute('open', '');
    }

    rows.forEach((row) => {
        row.addEventListener('click', () => openDetails(row));
        row.addEventListener('keydown', (event) => {
            if (event.key === 'Enter' || event.key === ' ') {
                event.preventDefault();
                openDetails(row);
            }
        });
    });

    kpis.forEach((kpi) => {
        kpi.addEventListener('click', () => {
            const current = page.dataset.activeSignal || '';
            const next = current === kpi.dataset.securityKpiFilter
                ? ''
                : kpi.dataset.securityKpiFilter || '';
            page.dataset.activeSignal = next;
            kpis.forEach((item) => item.classList.toggle('is-selected', item === kpi && next !== ''));
            rows.forEach((row) => {
                row.hidden = next !== '' && row.dataset.signal !== next;
            });
        });
    });

    closeButton?.addEventListener('click', () => dialog.close());
    dialog?.addEventListener('click', (event) => {
        if (event.target === dialog) dialog.close();
    });
})();
