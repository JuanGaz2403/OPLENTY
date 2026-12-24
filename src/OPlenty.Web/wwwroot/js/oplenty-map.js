/* Mapa Interactivo O'Plenty:
   Usa Leaflet.js satelital cuando hay internet; si falla o no carga,
   activa automáticamente el mapa geoespacial SVG interactivo local. */
(function () {
  'use strict';

  var STATUS_META = {
    Optimo:  { label: 'Óptimo',  color: '#22C55E', badge: 'badge-optimo',  fill: 'rgba(34,197,94,0.22)' },
    Alerta:  { label: 'Alerta',  color: '#EAB308', badge: 'badge-alerta',  fill: 'rgba(234,179,8,0.22)' },
    Critico: { label: 'Crítico', color: '#EF4444', badge: 'badge-critico', fill: 'rgba(239,68,68,0.24)' }
  };

  function parseRing(geoJson) {
    if (!geoJson) return null;
    try {
      var obj = typeof geoJson === 'string' ? JSON.parse(geoJson) : geoJson;
      if (obj && obj.coordinates && obj.coordinates[0] && obj.coordinates[0].length >= 3) {
        return obj.coordinates[0]; // [[lon, lat], ...]
      }
    } catch (e) { }
    return null;
  }

  function statusOf(lot) {
    return STATUS_META[lot.healthStatus] || STATUS_META.Optimo;
  }

  function fmt(v) {
    return (v === null || v === undefined) ? 's/d' : String(v).replace('.', ',');
  }

  document.addEventListener('DOMContentLoaded', function () {
    var payloadEl = document.getElementById('oplenty-map-data');
    if (!payloadEl) return;

    var data = JSON.parse(payloadEl.textContent || '{}');
    var lots = data.lots || [];
    var nodes = data.nodes || [];
    var initialLotId = data.selectedLotId || (lots[0] ? lots[0].id : null);

    var leafletEl = document.getElementById('oplenty-leaflet-map');
    var svgEl = document.getElementById('oplenty-svg-map');
    var cardEl = document.getElementById('mapFloatingCard');
    var toggleNodesBtn = document.getElementById('toggleNodesBtn');
    var closeCardBtn = document.getElementById('closeFloatingCard');
    var modeBadge = document.getElementById('mapModeBadge');

    var showNodes = true;
    var nodeLayer = null;
    var leafletMap = null;
    var leafletPolys = {};

    function showLotCard(lot) {
      if (!lot || !cardEl) return;
      var meta = statusOf(lot);
      document.getElementById('fcImg').src = lot.imageUrl || '/images/lote-1-maiz.svg';
      document.getElementById('fcName').textContent = lot.name;
      var badge = document.getElementById('fcBadge');
      badge.className = 'badge ' + meta.badge;
      badge.textContent = meta.label;
      document.getElementById('fcMeta').textContent =
        lot.cropName + ' · ' + fmt(lot.areaHectares) + ' ha' + (lot.cameraCode ? ' · ' + lot.cameraCode : '');
      var hum = document.getElementById('fcMoisture');
      hum.textContent = fmt(lot.moisturePct) + ' %';
      hum.style.color = lot.healthStatus === 'Critico' ? '#B91C1C' : (lot.healthStatus === 'Alerta' ? '#B45309' : '#1B6E43');
      document.getElementById('fcTemp').textContent = fmt(lot.temperatureC) + ' °C';
      document.getElementById('fcAction').textContent = lot.recommendedAction || 'Monitoreo activo.';
      document.getElementById('fcDiagnose').href = '/Diagnostic?lotId=' + lot.id;
      cardEl.classList.remove('hidden');

      document.querySelectorAll('.lot-list-item').forEach(function (btn) {
        btn.classList.toggle('selected', Number(btn.dataset.lotId) === lot.id);
      });
    }

    if (closeCardBtn) {
      closeCardBtn.addEventListener('click', function () {
        cardEl.classList.add('hidden');
      });
    }

    function selectLot(lotId) {
      var lot = lots.find(function (l) { return l.id === Number(lotId); });
      if (!lot) return;
      showLotCard(lot);
      if (leafletMap && leafletPolys[lot.id]) {
        leafletMap.fitBounds(leafletPolys[lot.id].getBounds(), { padding: [50, 50], maxZoom: 18 });
      }
    }

    document.querySelectorAll('.lot-list-item').forEach(function (btn) {
      btn.addEventListener('click', function () {
        selectLot(btn.dataset.lotId);
      });
    });

    function renderSvgFallback() {
      if (leafletEl) leafletEl.style.display = 'none';
      if (!svgEl) return;
      svgEl.style.display = 'block';
      if (modeBadge) modeBadge.textContent = 'Mapa vectorial local';

      var minLon = Infinity, maxLon = -Infinity, minLat = Infinity, maxLat = -Infinity;
      var parsed = lots.map(function (l) {
        var ring = parseRing(l.boundaryGeoJson);
        if (ring) {
          ring.forEach(function (p) {
            minLon = Math.min(minLon, p[0]); maxLon = Math.max(maxLon, p[0]);
            minLat = Math.min(minLat, p[1]); maxLat = Math.max(maxLat, p[1]);
          });
        }
        return { lot: l, ring: ring };
      });
      if (!isFinite(minLon)) { minLon = -79.201; maxLon = -79.189; minLat = -0.251; maxLat = -0.246; }
      var padLon = (maxLon - minLon) * 0.16 || 0.002;
      var padLat = (maxLat - minLat) * 0.25 || 0.002;
      minLon -= padLon; maxLon += padLon; minLat -= padLat; maxLat += padLat;

      var W = 900, H = 580;
      var px = function (lon) { return ((lon - minLon) / (maxLon - minLon)) * W; };
      var py = function (lat) { return H - ((lat - minLat) / (maxLat - minLat)) * H; };

      var parts = [];
      parts.push('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ' + W + ' ' + H + '" width="100%" height="100%" preserveAspectRatio="xMidYMid slice">');
      parts.push('<defs><pattern id="agriGrid" width="46" height="46" patternUnits="userSpaceOnUse"><path d="M 46 0 L 0 0 0 46" fill="none" stroke="rgba(255,255,255,0.08)" stroke-width="1"/></pattern></defs>');
      parts.push('<rect width="' + W + '" height="' + H + '" fill="#4E6146"/>');
      parts.push('<path d="M0 0 L340 0 L280 580 L0 580 Z" fill="#46583E"/>');
      parts.push('<path d="M340 0 L620 0 L590 580 L280 580 Z" fill="#5A6648"/>');
      parts.push('<path d="M620 0 L900 0 L900 580 L590 580 Z" fill="#5D5944"/>');
      parts.push('<rect width="' + W + '" height="' + H + '" fill="url(#agriGrid)"/>');

      parsed.forEach(function (item, idx) {
        var lot = item.lot;
        var meta = statusOf(lot);
        var pts;
        var cx, cy;
        if (item.ring) {
          pts = item.ring.map(function (p) { return px(p[0]).toFixed(1) + ',' + py(p[1]).toFixed(1); }).join(' ');
          cx = item.ring.reduce(function (s, p) { return s + px(p[0]); }, 0) / item.ring.length;
          cy = item.ring.reduce(function (s, p) { return s + py(p[1]); }, 0) / item.ring.length;
        } else {
          var x0 = 90 + idx * 250, y0 = 160;
          pts = x0 + ',' + y0 + ' ' + (x0 + 210) + ',' + y0 + ' ' + (x0 + 210) + ',' + (y0 + 250) + ' ' + x0 + ',' + (y0 + 250);
          cx = x0 + 105; cy = y0 + 125;
        }
        parts.push('<g class="svg-lot" data-lot-id="' + lot.id + '" style="cursor:pointer;">');
        parts.push('<polygon points="' + pts + '" fill="' + meta.fill + '" stroke="' + meta.color + '" stroke-width="3.5" />');
        parts.push('<rect x="' + (cx - 64) + '" y="' + (cy - 14) + '" width="128" height="28" rx="14" fill="rgba(18,43,32,0.88)"/>');
        parts.push('<text x="' + cx + '" y="' + (cy + 5) + '" text-anchor="middle" fill="#FFFFFF" font-size="12" font-weight="600" font-family="system-ui,sans-serif">' + lot.name + ' · ' + meta.label + '</text>');
        parts.push('</g>');
      });

      if (showNodes) {
        nodes.forEach(function (n) {
          var x = px(n.longitude), y = py(n.latitude);
          var lot = lots.find(function (l) { return l.id === n.landLotId; });
          var meta = lot ? statusOf(lot) : STATUS_META.Optimo;
          var label = n.type === 'CamaraCultivo' ? 'C' : 'S';
          parts.push('<g transform="translate(' + x.toFixed(1) + ',' + y.toFixed(1) + ')" style="cursor:pointer;" data-lot-id="' + n.landLotId + '">');
          parts.push('<circle r="15" fill="' + meta.color + '" stroke="#FFFFFF" stroke-width="2.5"/>');
          parts.push('<text y="4" text-anchor="middle" fill="#FFFFFF" font-size="11" font-weight="700" font-family="system-ui,sans-serif">' + label + '</text>');
          parts.push('<rect x="-24" y="18" width="48" height="16" rx="4" fill="rgba(18,43,32,0.82)"/>');
          parts.push('<text y="29" text-anchor="middle" fill="#FFFFFF" font-size="9.5" font-weight="600" font-family="system-ui,sans-serif">' + n.code + '</text>');
          parts.push('</g>');
        });
      }
      parts.push('</svg>');
      svgEl.innerHTML = parts.join('');

      svgEl.querySelectorAll('[data-lot-id]').forEach(function (el) {
        el.addEventListener('click', function () {
          selectLot(el.getAttribute('data-lot-id'));
        });
      });
    }

    function initLeaflet() {
      if (typeof window.L === 'undefined' || !leafletEl) {
        renderSvgFallback();
        return;
      }

      try {
        leafletMap = L.map(leafletEl, { zoomControl: true }).setView([-0.2487, -79.195], 16);
        var tiles = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}', {
          attribution: 'Tiles © Esri',
          maxZoom: 19
        });
        var tileErrors = 0;
        tiles.on('tileerror', function () {
          tileErrors++;
          if (tileErrors >= 4) {
            leafletMap.remove();
            leafletMap = null;
            renderSvgFallback();
          }
        });
        tiles.addTo(leafletMap);

        var allBounds = [];
        lots.forEach(function (lot) {
          var ring = parseRing(lot.boundaryGeoJson);
          if (!ring) return;
          var latLngs = ring.map(function (p) { return [p[1], p[0]]; });
          var meta = statusOf(lot);
          var poly = L.polygon(latLngs, {
            color: meta.color,
            weight: 3,
            fillColor: meta.color,
            fillOpacity: 0.24
          }).addTo(leafletMap);
          poly.bindTooltip(lot.name + ' · ' + meta.label, { sticky: true });
          poly.on('click', function () { selectLot(lot.id); });
          leafletPolys[lot.id] = poly;
          allBounds.push(poly.getBounds());
        });

        nodeLayer = L.layerGroup().addTo(leafletMap);
        nodes.forEach(function (n) {
          var lot = lots.find(function (l) { return l.id === n.landLotId; });
          var meta = lot ? statusOf(lot) : STATUS_META.Optimo;
          var icon = L.divIcon({
            className: '',
            html: '<div style="width:28px;height:28px;border-radius:50%;background:' + meta.color + ';border:2.5px solid #fff;color:#fff;display:flex;align-items:center;justify-content:center;font-weight:700;font-size:11px;box-shadow:0 3px 10px rgba(0,0,0,0.3);">' + (n.type === 'CamaraCultivo' ? 'C' : 'S') + '</div>',
            iconSize: [28, 28],
            iconAnchor: [14, 14]
          });
          L.marker([n.latitude, n.longitude], { icon: icon })
            .bindTooltip(n.code + ' · ' + (n.type === 'CamaraCultivo' ? 'Cámara' : 'Sensor'))
            .on('click', function () { selectLot(n.landLotId); })
            .addTo(nodeLayer);
        });

        if (allBounds.length > 0) {
          var group = L.featureGroup(Object.values(leafletPolys));
          leafletMap.fitBounds(group.getBounds(), { padding: [36, 36] });
        }
        if (modeBadge) modeBadge.textContent = 'Satélite';
      } catch (e) {
        renderSvgFallback();
      }
    }

    if (toggleNodesBtn) {
      toggleNodesBtn.addEventListener('click', function () {
        showNodes = !showNodes;
        toggleNodesBtn.classList.toggle('active', showNodes);
        if (leafletMap && nodeLayer) {
          if (showNodes) nodeLayer.addTo(leafletMap);
          else leafletMap.removeLayer(nodeLayer);
        } else {
          renderSvgFallback();
        }
      });
    }

    initLeaflet();
    if (initialLotId) {
      var initialLot = lots.find(function (l) { return l.id === Number(initialLotId); });
      if (initialLot) showLotCard(initialLot);
    }
  });
})();
