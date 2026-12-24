/* O'Plenty Assistant — Drawer global y página completa (/Assistant) */
(function () {
  'use strict';

  function createAssistantController(rootEl) {
    if (!rootEl) return;

    var messagesEl = rootEl.querySelector('[data-assistant-messages]');
    var formEl = rootEl.querySelector('[data-assistant-form]');
    var inputEl = rootEl.querySelector('[data-assistant-input]');
    var fileEl = rootEl.querySelector('[data-assistant-file]');
    var attachPreview = rootEl.querySelector('[data-assistant-attach-preview]');
    var attachLabel = rootEl.querySelector('[data-assistant-attach-label]');
    var attachClear = rootEl.querySelector('[data-assistant-attach-clear]');
    var statusChip = rootEl.querySelector('[data-assistant-status]');

    var history = [];
    var attachedHsv = null;
    var attachedDataUrl = null;
    var busy = false;

    function scrollToBottom() {
      if (messagesEl) messagesEl.scrollTop = messagesEl.scrollHeight;
    }

    function appendMessage(role, text, meta, thumbUrl) {
      var div = document.createElement('div');
      div.className = 'chat-msg ' + (role === 'user' ? 'user' : 'assistant');
      if (thumbUrl) {
        var img = document.createElement('img');
        img.src = thumbUrl;
        img.alt = 'Foto adjunta';
        img.className = 'chat-thumb';
        div.appendChild(img);
      }
      var body = document.createElement('div');
      body.textContent = text;
      div.appendChild(body);
      if (meta) {
        var small = document.createElement('span');
        small.className = 'chat-msg-meta';
        small.textContent = meta;
        div.appendChild(small);
      }
      messagesEl.appendChild(div);
      scrollToBottom();
      return div;
    }

    function clearAttachment() {
      attachedHsv = null;
      attachedDataUrl = null;
      if (fileEl) fileEl.value = '';
      if (attachPreview) attachPreview.classList.remove('show');
    }

    if (fileEl) {
      fileEl.addEventListener('change', function () {
        var file = fileEl.files && fileEl.files[0];
        if (!file || !window.OPlentyHsv) return;
        window.OPlentyHsv.extractFromFile(file).then(function (res) {
          attachedHsv = res.hsv;
          attachedDataUrl = res.dataUrl;
          if (attachLabel) {
            attachLabel.textContent = file.name + ' · HSV (' + res.hsv.greenPct + '% verde, ' + res.hsv.yellowPct + '% amarillo)';
          }
          if (attachPreview) attachPreview.classList.add('show');
        }).catch(function () {
          clearAttachment();
        });
      });
    }

    if (attachClear) {
      attachClear.addEventListener('click', clearAttachment);
    }

    function send(message) {
      message = (message || '').trim();
      if (!message || busy) return;
      busy = true;

      var thumb = attachedDataUrl;
      var hsvPayload = attachedHsv;
      appendMessage('user', message, hsvPayload ? 'Con resumen HSV local' : 'Ahora', thumb);
      history.push({ role: 'user', content: message });
      if (inputEl) inputEl.value = '';
      clearAttachment();

      var typing = appendMessage('assistant', 'Analizando telemetría de tus lotes…', 'O\'Plenty IA (Groq + Análisis HSV)');

      fetch('/Assistant/SendMessage', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          message: message,
          history: history.slice(-8),
          hsv: hsvPayload
        })
      })
      .then(function (r) { return r.json(); })
      .then(function (data) {
        typing.remove();
        if (!data.success) {
          appendMessage('assistant', data.error || 'No se pudo consultar al asistente en este momento.', 'Sin conexión');
          return;
        }
        var reply = data.reply || 'Sin respuesta.';
        var m = data.metrics || {};
        var mode = m.usedFallback ? 'Motor local de respaldo' : 'Groq IA';
        var savings = m.estimatedTokenSavingsPct ? ' · -' + m.estimatedTokenSavingsPct + '% tokens HSV' : '';
        appendMessage('assistant', reply, mode + ' · ' + (m.latencyMs || 0) + ' ms' + savings);
        history.push({ role: 'assistant', content: reply });
        if (statusChip) {
          statusChip.textContent = m.usedFallback ? 'O\'Plenty IA · Respaldo local + HSV' : 'O\'Plenty IA · Groq + HSV';
        }
      })
      .catch(function () {
        typing.remove();
        appendMessage('assistant', 'No se pudo conectar con el servidor. Verifica que OPlenty.Api esté encendido.', 'Error de red');
      })
      .finally(function () {
        busy = false;
      });
    }

    if (formEl) {
      formEl.addEventListener('submit', function (e) {
        e.preventDefault();
        send(inputEl ? inputEl.value : '');
      });
    }

    rootEl.querySelectorAll('[data-assistant-chip]').forEach(function (chip) {
      chip.addEventListener('click', function () {
        send(chip.getAttribute('data-assistant-chip'));
      });
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    // Sidebar toggle móvil
    var menuBtn = document.querySelector('[data-sidebar-toggle]');
    var sidebar = document.querySelector('.sidebar');
    if (menuBtn && sidebar) {
      menuBtn.addEventListener('click', function () { sidebar.classList.toggle('open'); });
    }

    // Drawer global
    var drawer = document.getElementById('assistantDrawer');
    var backdrop = document.getElementById('assistantBackdrop');
    function openDrawer() {
      if (!drawer) return;
      drawer.classList.add('open');
      if (backdrop) backdrop.classList.add('open');
    }
    function closeDrawer() {
      if (!drawer) return;
      drawer.classList.remove('open');
      if (backdrop) backdrop.classList.remove('open');
    }

    document.querySelectorAll('[data-open-assistant]').forEach(function (btn) {
      btn.addEventListener('click', function (e) {
        e.preventDefault();
        openDrawer();
      });
    });
    document.querySelectorAll('[data-close-assistant]').forEach(function (btn) {
      btn.addEventListener('click', closeDrawer);
    });
    if (backdrop) backdrop.addEventListener('click', closeDrawer);

    document.querySelectorAll('[data-assistant-root]').forEach(createAssistantController);
  });
})();
