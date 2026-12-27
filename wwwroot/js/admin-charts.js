// Administrative analytics charts.
// Each canvas carries its own labels and series as JSON attributes, so a page can
// render several charts without inline scripts and the data always comes from the
// server-rendered model.
(function () {
  'use strict';

  var isAdminDashboard = document.body && document.body.classList.contains('mp-dashboard--admin');
  var palette = isAdminDashboard
    ? ['#4D7CFF', '#FFC530', '#FF5268', '#54C2A0', '#78A9FF', '#C7A3FF', '#6BD089', '#FF8A5B']
    : ['#1B2F7A', '#F4B63F', '#C2122B', '#2E7D6F', '#6B7CB8', '#8C5E2A', '#3F8F3F', '#9E1B25'];

  function readJson(element, name, fallback) {
    var raw = element.getAttribute(name);
    if (!raw) return fallback;
    try {
      return JSON.parse(raw);
    } catch (error) {
      return fallback;
    }
  }

  function themeColors() {
    var styles = getComputedStyle(document.documentElement);
    return {
      ink: styles.getPropertyValue('--mp-admin-ink').trim() || '#14295a',
      muted: styles.getPropertyValue('--mp-admin-muted').trim() || '#5e677c',
      grid: styles.getPropertyValue('--mp-admin-grid').trim() || 'rgba(20,41,90,.09)'
    };
  }

  function submitDashboardFilter(name, value) {
    if (!name || value === undefined || value === null || value === '') return;
    var form = document.querySelector('.mp-admin-filter');
    var field = form && form.querySelector('[name="' + name + '"]');
    if (!field) return;
    field.value = value;
    if (typeof form.requestSubmit === 'function') form.requestSubmit();
    else form.submit();
  }

  function build(canvas) {
    var type = canvas.getAttribute('data-chart-type') || 'bar';
    var labels = readJson(canvas, 'data-chart-labels', []);
    var datasets = readJson(canvas, 'data-chart-datasets', []);
    var colors = themeColors();
    var horizontal = canvas.hasAttribute('data-chart-horizontal');
    var stacked = canvas.hasAttribute('data-chart-stacked');
    var filterName = canvas.getAttribute('data-chart-filter');
    var filterValues = readJson(canvas, 'data-chart-filter-values', []);

    var prepared = datasets.map(function (dataset, index) {
      var base = palette[index % palette.length];
      var isLine = type === 'line';
      return {
        label: dataset.label || '',
        data: dataset.data || [],
        backgroundColor: isLine ? 'rgba(27,47,122,.12)' : (datasets.length === 1
          ? labels.map(function (_, labelIndex) { return palette[labelIndex % palette.length]; })
          : base),
        borderColor: isLine ? base : (datasets.length === 1 ? palette[index % palette.length] : base),
        borderWidth: isLine ? 2 : 1,
        borderRadius: isLine ? 0 : 6,
        fill: isLine,
        tension: .3,
        pointRadius: isLine ? 3 : 0,
        maxBarThickness: 46
      };
    });

    return new Chart(canvas.getContext('2d'), {
      type: type,
      data: { labels: labels, datasets: prepared },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        indexAxis: horizontal ? 'y' : 'x',
        interaction: { mode: 'index', intersect: false },
        onClick: function (event, elements) {
          if (!filterName || !elements || !elements.length) return;
          var index = elements[0].index;
          submitDashboardFilter(filterName, filterValues[index] ?? labels[index]);
        },
        plugins: {
          legend: {
            display: datasets.length > 1,
            position: 'bottom',
            labels: {
              color: colors.muted,
              boxWidth: 10,
              boxHeight: 10,
              usePointStyle: true,
              font: { size: 11 }
            }
          },
          tooltip: {
            backgroundColor: '#14295a',
            titleColor: '#ffffff',
            bodyColor: '#e9ebf7',
            padding: 10,
            displayColors: datasets.length > 1,
            callbacks: {
              label: function (context) {
                var label = context.dataset.label ? context.dataset.label + ': ' : '';
                var value = context.parsed[horizontal ? 'x' : 'y'];
                return label + value;
              }
            }
          }
        },
        scales: type === 'doughnut' || type === 'pie' ? undefined : {
          x: {
            stacked: stacked,
            grid: { display: type === 'bar' && horizontal, color: colors.grid, drawBorder: false },
            ticks: { color: colors.muted, font: { size: 11 }, maxRotation: 45, minRotation: 0 }
          },
          y: {
            stacked: stacked,
            beginAtZero: true,
            grid: { display: type === 'bar' && !horizontal, color: colors.grid, drawBorder: false },
            ticks: { color: colors.muted, font: { size: 11 }, precision: 0 }
          }
        }
      }
    });
  }

  function init() {
    if (typeof window.Chart === 'undefined') return;
    document.querySelectorAll('canvas[data-chart-type]').forEach(function (canvas) {
      if (canvas.dataset.chartReady === 'true') return;
      canvas.dataset.chartReady = 'true';
      build(canvas);
    });

    document.querySelectorAll('[data-dashboard-filter][data-dashboard-filter-value]').forEach(function (item) {
      var activate = function () {
        submitDashboardFilter(item.dataset.dashboardFilter, item.dataset.dashboardFilterValue);
      };
      item.addEventListener('click', activate);
      item.addEventListener('keydown', function (event) {
        if (event.key === 'Enter' || event.key === ' ') {
          event.preventDefault();
          activate();
        }
      });
    });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
