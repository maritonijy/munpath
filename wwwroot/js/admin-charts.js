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

  var chartRecords = [];
  var activeFilter = null;
  var serverFilterState = null;

  function dashboardFilterField(name) {
    var form = document.querySelector('.mp-admin-filter');
    return form && form.querySelector('[name="' + name + '"]');
  }

  function setDashboardFilterField(name, value) {
    var field = dashboardFilterField(name);
    if (field) field.value = value || '';
  }

  function isServerFilteredSelection(name, value) {
    return !!serverFilterState &&
      serverFilterState.name === name &&
      String(serverFilterState.value) === String(value);
  }

  function dashboardBaseUrl() {
    var form = document.querySelector('.mp-admin-filter');
    return form && form.getAttribute('data-dashboard-base-url');
  }

  function cloneArray(value) {
    return Array.isArray(value) ? value.slice() : value;
  }

  function cloneDatasets(datasets) {
    return datasets.map(function (dataset) {
      return {
        data: cloneArray(dataset.data || []),
        backgroundColor: cloneArray(dataset.backgroundColor),
        borderColor: cloneArray(dataset.borderColor)
      };
    });
  }

  function colorWithAlpha(color, alpha) {
    if (typeof color !== 'string') return color;
    var match = color.match(/^#([0-9a-f]{6})$/i);
    if (!match) return color;
    var hex = match[1];
    return 'rgba(' + parseInt(hex.slice(0, 2), 16) + ',' +
      parseInt(hex.slice(2, 4), 16) + ',' +
      parseInt(hex.slice(4, 6), 16) + ',' + alpha + ')';
  }

  function selectedValue(record, index) {
    return record.filterValues[index] ?? record.chart.data.labels[index];
  }

  function findFilterRecord(name, value) {
    return chartRecords.find(function (record) {
      return record.filterName === name && record.filterValues.some(function (item) {
        return String(item) === String(value);
      });
    });
  }

  function filterIndex(record, value) {
    return record ? record.filterValues.findIndex(function (item) {
      return String(item) === String(value);
    }) : -1;
  }

  function crossFilterContext() {
    var record = chartRecords.find(function (item) { return item.crossFilter; });
    return record && record.crossFilter;
  }

  function matrixTotal(context, schoolId, strand, field) {
    if (!context || !Array.isArray(context.matrix)) return 0;
    return context.matrix
      .filter(function (item) {
        return (schoolId === undefined || String(item.schoolId) === String(schoolId)) &&
          (strand === undefined || String(item.strand) === String(strand));
      })
      .reduce(function (total, item) { return total + Number(item[field] || 0); }, 0);
  }

  function restoreRecord(record) {
    record.chart.data.datasets.forEach(function (dataset, datasetIndex) {
      var base = record.baseDatasets[datasetIndex];
      dataset.data = cloneArray(base.data);
      dataset.backgroundColor = cloneArray(base.backgroundColor);
      dataset.borderColor = cloneArray(base.borderColor);
    });
    record.chart.options.plugins.adminCenterText.text = record.centerText;
    record.chart.options.plugins.adminCenterText.label = record.centerLabel;
    record.chart.update('none');
  }

  function highlightRecord(record, selectedIndex) {
    record.chart.data.datasets.forEach(function (dataset, datasetIndex) {
      var base = record.baseDatasets[datasetIndex];
      var baseBackground = base.backgroundColor;
      var baseBorder = base.borderColor;
      var count = dataset.data.length;
      dataset.backgroundColor = Array.from({ length: count }, function (_, itemIndex) {
        var color = Array.isArray(baseBackground) ? baseBackground[itemIndex] : baseBackground;
        return itemIndex === selectedIndex ? color : colorWithAlpha(color, .22);
      });
      dataset.borderColor = Array.from({ length: count }, function (_, itemIndex) {
        var color = Array.isArray(baseBorder) ? baseBorder[itemIndex] : baseBorder;
        return itemIndex === selectedIndex ? color : colorWithAlpha(color, .28);
      });
    });
    if (record.type === 'doughnut' || record.type === 'pie') {
      record.chart.options.plugins.adminCenterText.text = String(record.chart.data.datasets[0].data[selectedIndex] ?? '');
      record.chart.options.plugins.adminCenterText.label = record.centerLabel;
    }
    record.chart.update('none');
  }

  function updateKpis(filterName, selectedIndex) {
    document.querySelectorAll('.mp-stat[data-kpi-default]').forEach(function (stat) {
      var values = readJson(stat, 'data-kpi-' + (filterName === 'schoolId' ? 'school' : filterName) + '-values', null);
      var value = values && values[selectedIndex] !== undefined
        ? values[selectedIndex]
        : stat.getAttribute('data-kpi-default');
      var output = stat.querySelector('[data-kpi-value]');
      if (output) output.textContent = value;
    });
  }

  function resetKpis() {
    document.querySelectorAll('.mp-stat[data-kpi-default]').forEach(function (stat) {
      var output = stat.querySelector('[data-kpi-value]');
      if (output) output.textContent = stat.getAttribute('data-kpi-default');
    });
  }

  function syncCrossFilteredCharts() {
    if (!activeFilter) return;
    var context = crossFilterContext();
    if (!context) return;

    var filterName = activeFilter.filterName;
    var value = activeFilter.value;
    var schoolId = filterName === 'schoolId' ? value : undefined;
    var strand = filterName === 'strand' ? value : undefined;

    chartRecords.forEach(function (record) {
      if (record.syncSchool) {
        var coverageCompleted = matrixTotal(context, schoolId, strand, 'completed');
        var coverageTotal = matrixTotal(context, schoolId, strand, 'students');
        record.chart.data.datasets[0].data = [coverageCompleted, Math.max(0, coverageTotal - coverageCompleted)];
        record.chart.options.plugins.adminCenterText.text = String(coverageTotal);
        record.chart.update('none');
        return;
      }

      if (record.filterName === 'strand' && filterName === 'schoolId') {
        var strandValues = record.chart.data.labels.map(function (label) {
          return matrixTotal(context, schoolId, label, 'students');
        });
        record.chart.data.datasets[0].data = strandValues;
        record.chart.options.plugins.adminCenterText.text = String(strandValues.reduce(function (sum, item) { return sum + item; }, 0));
        record.chart.update('none');
        return;
      }

      if (record.filterName === 'schoolId' && filterName === 'strand') {
        var schoolValues = record.filterValues.map(function (item) {
          return matrixTotal(context, item, strand, 'students');
        });
        if (record.chart.data.datasets.length === 1) {
          record.chart.data.datasets[0].data = schoolValues;
        } else {
          record.chart.data.datasets[0].data = record.filterValues.map(function (item) {
            return matrixTotal(context, item, strand, 'completed');
          });
          record.chart.data.datasets[1].data = record.filterValues.map(function (item, index) {
            return Math.max(0, schoolValues[index] - record.chart.data.datasets[0].data[index]);
          });
        }
        record.chart.update('none');
      }
    });
  }

  function applyVisualFilter(filterName, selectedIndex) {
    var record = chartRecords.find(function (item) {
      return item.filterName === filterName && item.filterValues[selectedIndex] !== undefined;
    });
    if (!record) return;

    var value = selectedValue(record, selectedIndex);
    var key = filterName + ':' + String(value);
    if (activeFilter && activeFilter.key === key) {
      clearVisualFilter();
      return;
    }

    activeFilter = {
      key: key,
      filterName: filterName,
      selectedIndex: selectedIndex,
      value: value
    };
    chartRecords.forEach(restoreRecord);
    updateKpis(filterName, selectedIndex);
    syncCrossFilteredCharts();
    chartRecords.forEach(function (item) {
      if (item.filterName !== filterName) return;
      var index = filterIndex(item, value);
      if (index >= 0) highlightRecord(item, index);
    });
    setDashboardFilterField(filterName, value);
    document.body.dataset.dashboardFilter = String(value);
  }

  function clearVisualFilter() {
    if (activeFilter && isServerFilteredSelection(activeFilter.filterName, activeFilter.value)) {
      var baseUrl = dashboardBaseUrl();
      if (baseUrl) {
        window.location.assign(baseUrl);
        return;
      }
    }

    if (activeFilter) setDashboardFilterField(activeFilter.filterName, '');
    activeFilter = null;
    chartRecords.forEach(restoreRecord);
    resetKpis();
    delete document.body.dataset.dashboardFilter;
  }

  function clearDashboardFilters() {
    var form = document.querySelector('.mp-admin-filter');
    if (!form) return;
    var hasServerScope = !!serverFilterState || ['program', 'from', 'to'].some(function (name) {
      var field = form.querySelector('[name="' + name + '"]');
      return field && field.value;
    });

    ['schoolId', 'strand', 'program', 'from', 'to'].forEach(function (name) {
      var field = form.querySelector('[name="' + name + '"]');
      if (field) field.value = '';
    });

    if (hasServerScope) {
      var baseUrl = dashboardBaseUrl();
      if (baseUrl) window.location.assign(baseUrl);
      return;
    }

    activeFilter = null;
    chartRecords.forEach(restoreRecord);
    resetKpis();
    delete document.body.dataset.dashboardFilter;
  }

  var centerTextPlugin = {
    id: 'adminCenterText',
    afterDraw: function (chart, args, options) {
      if (!options || !options.text || !chart.chartArea) return;
      var area = chart.chartArea;
      var context = chart.ctx;
      var x = (area.left + area.right) / 2;
      var y = (area.top + area.bottom) / 2;
      context.save();
      context.textAlign = 'center';
      context.textBaseline = 'middle';
      context.fillStyle = '#F4F8FF';
      context.font = '800 1.55rem Figtree, sans-serif';
      context.fillText(options.text, x, y - 8);
      if (options.label) {
        context.fillStyle = '#AFC4D8';
        context.font = '600 .62rem Figtree, sans-serif';
        context.fillText(options.label, x, y + 14);
      }
      context.restore();
    }
  };

  function build(canvas) {
    var type = canvas.getAttribute('data-chart-type') || 'bar';
    var labels = readJson(canvas, 'data-chart-labels', []);
    var datasets = readJson(canvas, 'data-chart-datasets', []);
    var colors = themeColors();
    var horizontal = canvas.hasAttribute('data-chart-horizontal');
    var stacked = canvas.hasAttribute('data-chart-stacked');
    var filterName = canvas.getAttribute('data-chart-filter');
    var filterValues = readJson(canvas, 'data-chart-filter-values', []);
    var uniformColor = canvas.getAttribute('data-chart-uniform-color');

    var prepared = datasets.map(function (dataset, index) {
      var base = palette[index % palette.length];
      var isLine = type === 'line';
      return {
        label: dataset.label || '',
        data: dataset.data || [],
        backgroundColor: isLine ? 'rgba(27,47,122,.12)' : (uniformColor
          ? uniformColor
          : (datasets.length === 1
            ? labels.map(function (_, labelIndex) { return palette[labelIndex % palette.length]; })
            : base)),
        borderColor: isLine ? base : (datasets.length === 1 ? palette[index % palette.length] : base),
        borderWidth: isLine ? 2 : 1,
        borderRadius: isLine ? 0 : 6,
        fill: isLine,
        tension: .3,
        pointRadius: isLine ? 3 : 0,
        maxBarThickness: 46
      };
    });

    var chart = new Chart(canvas.getContext('2d'), {
      type: type,
      data: { labels: labels, datasets: prepared },
      plugins: [centerTextPlugin],
      options: {
        responsive: true,
        maintainAspectRatio: false,
        indexAxis: horizontal ? 'y' : 'x',
        interaction: { mode: 'nearest', intersect: true },
        onClick: function (event, elements, chart) {
          if (!filterName) return;
          var hit = chart.getElementsAtEventForMode(
            event,
            'nearest',
            { intersect: true },
            true);
          var selected = hit && hit.length ? hit[0] : (elements && elements[0]);
          if (!selected) return;
          var index = selected.index;
          applyVisualFilter(filterName, index);
        },
        onHover: function (event, elements, chart) {
          chart.canvas.style.cursor = elements && elements.length ? 'pointer' : 'default';
        },
        plugins: {
          adminCenterText: {
            text: canvas.getAttribute('data-chart-center-text'),
            label: canvas.getAttribute('data-chart-center-label')
          },
          legend: {
            display: datasets.length > 1 || canvas.hasAttribute('data-chart-show-legend'),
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
                var value = type === 'doughnut' || type === 'pie'
                  ? context.raw
                  : context.parsed[horizontal ? 'x' : 'y'];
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

    chartRecords.push({
      canvas: canvas,
      chart: chart,
      type: type,
      filterName: filterName,
      filterValues: filterValues,
      baseDatasets: cloneDatasets(prepared),
      centerText: canvas.getAttribute('data-chart-center-text'),
      centerLabel: canvas.getAttribute('data-chart-center-label'),
      syncSchool: canvas.hasAttribute('data-chart-sync-school'),
      schoolCompleted: readJson(canvas, 'data-chart-school-completed', []),
      schoolTotal: readJson(canvas, 'data-chart-school-total', []),
      crossFilter: readJson(canvas, 'data-chart-cross-filter', null)
    });

    return chart;
  }

  function init() {
    if (typeof window.Chart === 'undefined') return;
    document.querySelectorAll('canvas[data-chart-type]').forEach(function (canvas) {
      if (canvas.dataset.chartReady === 'true') return;
      canvas.dataset.chartReady = 'true';
      build(canvas);
    });

    ['schoolId', 'strand', 'program'].some(function (filterName) {
      var field = dashboardFilterField(filterName);
      if (!field || !field.value) return false;
      var record = chartRecords.find(function (item) {
        return item.filterName === filterName && item.filterValues.some(function (value) {
          return String(value) === String(field.value);
        });
      });
      if (!record) return false;
      var selectedIndex = record.filterValues.findIndex(function (value) {
        return String(value) === String(field.value);
      });
      activeFilter = {
        key: filterName + ':' + String(field.value),
        filterName: filterName,
        selectedIndex: selectedIndex,
        value: field.value
      };
      serverFilterState = { name: filterName, value: field.value };
      return true;
    });

    ['schoolId', 'strand'].forEach(function (filterName) {
      var field = dashboardFilterField(filterName);
      if (!field) return;
      field.addEventListener('change', function () {
        if (!field.value) {
          clearVisualFilter();
          return;
        }
        if (serverFilterState && String(serverFilterState.value) !== String(field.value)) {
          var form = document.querySelector('.mp-admin-filter');
          if (form && typeof form.requestSubmit === 'function') form.requestSubmit();
          else if (form) form.submit();
          return;
        }
        var record = findFilterRecord(filterName, field.value);
        var index = filterIndex(record, field.value);
        if (record && index >= 0) applyVisualFilter(filterName, index);
      });
    });

    ['program', 'from', 'to'].forEach(function (filterName) {
      var field = dashboardFilterField(filterName);
      if (!field) return;
      field.addEventListener('change', function () {
        var form = document.querySelector('.mp-admin-filter');
        if (!form) return;
        if (typeof form.requestSubmit === 'function') form.requestSubmit();
        else form.submit();
      });
    });

    var clearButton = document.querySelector('[data-dashboard-clear-filters]');
    if (clearButton) clearButton.addEventListener('click', clearDashboardFilters);

  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
