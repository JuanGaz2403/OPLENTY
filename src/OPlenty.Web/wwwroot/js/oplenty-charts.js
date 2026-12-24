/* Gráfica histórica dual en SVG puro (Humedad % + Temperatura °C + Umbral) */
(function () {
  'use strict';

  function renderChart(container, readings, threshold) {
    if (!container) return;
    if (!readings || readings.length === 0) {
      container.innerHTML = '<p style="color:#5B6660;padding:24px;text-align:center;">Sin lecturas registradas para este lote en el periodo seleccionado.</p>';
      return;
    }

    var W = 720, H = 240, padL = 44, padR = 44, padT = 20, padB = 34;
    var plotW = W - padL - padR, plotH = H - padT - padB;
    var maxX = Math.max(1, readings.length - 1);

    var xAt = function (i) { return padL + (i / maxX) * plotW; };
    var yHum = function (v) { return padT + (1 - Math.min(100, Math.max(0, v)) / 100) * plotH; };
    var yTemp = function (v) { return padT + (1 - Math.min(45, Math.max(10, v) - 10) / 35) * plotH; };

    var humPoints = readings.map(function (r, i) { return xAt(i).toFixed(1) + ',' + yHum(r.soilMoisturePct).toFixed(1); }).join(' ');
    var tempPoints = readings.map(function (r, i) { return xAt(i).toFixed(1) + ',' + yTemp(r.temperatureC).toFixed(1); }).join(' ');

    var svg = [];
    svg.push('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ' + W + ' ' + H + '" style="width:100%;height:auto;display:block;">');

    // Líneas guía
    [0, 25, 50, 75, 100].forEach(function (tick) {
      var y = yHum(tick).toFixed(1);
      svg.push('<line x1="' + padL + '" y1="' + y + '" x2="' + (W - padR) + '" y2="' + y + '" stroke="#E6E8E3" stroke-width="1"/>');
      svg.push('<text x="' + (padL - 8) + '" y="' + (Number(y) + 4) + '" text-anchor="end" fill="#5B6660" font-size="11">' + tick + '%</text>');
    });
    [10, 20, 30, 45].forEach(function (t) {
      var y = yTemp(t).toFixed(1);
      svg.push('<text x="' + (W - padR + 8) + '" y="' + (Number(y) + 4) + '" text-anchor="start" fill="#B45309" font-size="11">' + t + '°</text>');
    });

    // Umbral de humedad
    var yt = yHum(threshold || 45).toFixed(1);
    svg.push('<line x1="' + padL + '" y1="' + yt + '" x2="' + (W - padR) + '" y2="' + yt + '" stroke="#EF4444" stroke-width="1.5" stroke-dasharray="5,5"/>');
    svg.push('<text x="' + (padL + 6) + '" y="' + (Number(yt) - 5) + '" fill="#B91C1C" font-size="10.5" font-weight="600">Umbral ' + threshold + '%</text>');

    // Series
    svg.push('<polyline fill="none" stroke="#1F6E43" stroke-width="2.5" stroke-linejoin="round" points="' + humPoints + '"/>');
    svg.push('<polyline fill="none" stroke="#D97706" stroke-width="2.2" stroke-linejoin="round" points="' + tempPoints + '"/>');

    readings.forEach(function (r, i) {
      var x = xAt(i).toFixed(1);
      svg.push('<circle cx="' + x + '" cy="' + yHum(r.soilMoisturePct).toFixed(1) + '" r="3.5" fill="#1F6E43"><title>Humedad: ' + r.soilMoisturePct + '%</title></circle>');
      svg.push('<circle cx="' + x + '" cy="' + yTemp(r.temperatureC).toFixed(1) + '" r="3" fill="#D97706"><title>Temperatura: ' + r.temperatureC + ' °C</title></circle>');
      if (i === 0 || i === readings.length - 1 || readings.length <= 8 || i % Math.ceil(readings.length / 6) === 0) {
        var d = new Date(r.recordedAt);
        var hh = String(d.getHours()).padStart(2, '0') + ':' + String(d.getMinutes()).padStart(2, '0');
        svg.push('<text x="' + x + '" y="' + (H - 10) + '" text-anchor="middle" fill="#5B6660" font-size="10.5">' + hh + '</text>');
      }
    });

    svg.push('</svg>');
    container.innerHTML = svg.join('');
  }

  document.addEventListener('DOMContentLoaded', function () {
    var chartEl = document.getElementById('telemetryChart');
    var selectEl = document.getElementById('telemetryLotSelect');
    var dataEl = document.getElementById('initialReadingsData');
    if (!chartEl || !dataEl) return;

    var init = JSON.parse(dataEl.textContent || '{}');
    renderChart(chartEl, init.readings || [], init.threshold || 45);

    if (selectEl) {
      selectEl.addEventListener('change', function () {
        var lotId = selectEl.value;
        var threshold = Number(selectEl.options[selectEl.selectedIndex].dataset.threshold || 45);
        fetch('/Nodes/Readings?lotId=' + encodeURIComponent(lotId) + '&hours=24')
          .then(function (r) { return r.json(); })
          .then(function (res) { renderChart(chartEl, res.readings || [], threshold); })
          .catch(function () { chartEl.innerHTML = '<p style="color:#B91C1C;padding:16px;">No se pudieron cargar las lecturas.</p>'; });
      });
    }
  });
})();
