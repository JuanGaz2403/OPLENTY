/* Extracción real cromática HSV en cliente usando HTML5 Canvas.
   Evita subir imágenes pesadas base64 a la IA (~92% ahorro de tokens). */
(function (global) {
  'use strict';

  function rgbToHsv(r, g, b) {
    r /= 255; g /= 255; b /= 255;
    var max = Math.max(r, g, b), min = Math.min(r, g, b);
    var d = max - min;
    var h = 0;
    if (d !== 0) {
      if (max === r) h = ((g - b) / d + (g < b ? 6 : 0)) * 60;
      else if (max === g) h = ((b - r) / d + 2) * 60;
      else h = ((r - g) / d + 4) * 60;
    }
    var s = max === 0 ? 0 : (d / max) * 100;
    var v = max * 100;
    return [h, s, v];
  }

  function extractFromImageElement(imgEl) {
    var maxSide = 256;
    var w = imgEl.naturalWidth || imgEl.width || 256;
    var h = imgEl.naturalHeight || imgEl.height || 180;
    var scale = Math.min(1, maxSide / Math.max(w, h));
    var cw = Math.max(16, Math.round(w * scale));
    var ch = Math.max(16, Math.round(h * scale));

    var canvas = document.createElement('canvas');
    canvas.width = cw;
    canvas.height = ch;
    var ctx = canvas.getContext('2d');
    ctx.drawImage(imgEl, 0, 0, cw, ch);

    var data = ctx.getImageData(0, 0, cw, ch).data;
    var step = Math.max(1, Math.floor((cw * ch) / 4096));
    var total = 0, sumSin = 0, sumCos = 0, sumS = 0, sumV = 0;
    var green = 0, yellow = 0, brown = 0, dark = 0;
    var hist = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

    for (var i = 0; i < data.length; i += 4 * step) {
      if (data[i + 3] < 128) continue;
      var hsv = rgbToHsv(data[i], data[i + 1], data[i + 2]);
      var hue = hsv[0], sat = hsv[1], val = hsv[2];
      var rad = hue * Math.PI / 180;
      sumSin += Math.sin(rad);
      sumCos += Math.cos(rad);
      sumS += sat;
      sumV += val;
      total++;

      var bin = Math.min(11, Math.floor(hue / 30));
      hist[bin]++;

      if (val < 25) {
        dark++;
      } else if (hue >= 70 && hue <= 170 && sat >= 15) {
        green++;
      } else if (hue >= 40 && hue < 70 && sat >= 18) {
        yellow++;
      } else if (hue >= 10 && hue < 40 && sat >= 18) {
        brown++;
      }
    }

    if (total === 0) return null;

    var meanHue = (Math.atan2(sumSin, sumCos) * 180 / Math.PI + 360) % 360;
    var round1 = function (n) { return Math.round(n * 10) / 10; };

    return {
      meanHue: round1(meanHue),
      meanSaturation: round1(sumS / total),
      meanValue: round1(sumV / total),
      greenPct: round1((green / total) * 100),
      yellowPct: round1((yellow / total) * 100),
      brownPct: round1((brown / total) * 100),
      darkSpotsPct: round1((dark / total) * 100),
      hueHistogram: hist,
      sampledPixels: total
    };
  }

  function extractFromFile(file) {
    return new Promise(function (resolve, reject) {
      var reader = new FileReader();
      reader.onload = function (e) {
        var img = new Image();
        img.onload = function () {
          try {
            resolve({ dataUrl: e.target.result, hsv: extractFromImageElement(img) });
          } catch (err) {
            reject(err);
          }
        };
        img.onerror = reject;
        img.src = e.target.result;
      };
      reader.onerror = reject;
      reader.readAsDataURL(file);
    });
  }

  global.OPlentyHsv = {
    extractFromImageElement: extractFromImageElement,
    extractFromFile: extractFromFile
  };
})(window);
