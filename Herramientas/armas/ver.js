// Dibuja un arma de lado, con una regla en centímetros, para medir dónde van las manos. Uso: node ver.js <modelos> <salida.png> <clave> [lado: izq|der|arriba] [z0 z1 y0 y1]
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const { cargar, foto } = require('./convertir.js'), { caja } = require('./gltf.js');
const [, , carpeta, salida, clave, lado = 'izq', ...zona] = process.argv;
const { trozos } = cargar(carpeta, clave), [a, b] = caja(trozos), g = JSON.parse(fs.readFileSync(path.join(carpeta, clave, 'scene.gltf'), 'utf8'));
const V = lado === 'arriba' ? 0 : 1, [z0, z1, y0, y1] = zona.length === 4 ? zona.map(Number) : [a[2] - 0.02, b[2] + 0.02, a[V] - 0.02, b[V] + 0.02];
const W = 1500, e = W / (z1 - z0), H = Math.round((y1 - y0) * e), px = Buffer.alloc(W * H * 3, 236), hondo = new Float32Array(W * H).fill(-1e9);
const L = 1024, quien = new Int16Array(W * H).fill(-1);
trozos.forEach((t, i) => {
  const im = t.mat?.pbrMetallicRoughness?.baseColorTexture, tx = im && foto(path.join(carpeta, clave, g.images[g.textures[im.index].source].uri), L), fijo = (t.mat?.pbrMetallicRoughness?.baseColorFactor ?? [1, 1, 1]).map(x => x * 255);
  for (let c = 0; c < t.caras.length; c += 3) {
    const q = [0, 1, 2].map(k => { const v = t.caras[c + k]; const [x, y, z] = [t.puntos[v * 3], t.puntos[v * 3 + 1], t.puntos[v * 3 + 2]]; return [(lado === 'der' ? z1 - z : z - z0) * e, H - ((V ? y : x) - y0) * e, lado === 'der' ? -x : lado === 'arriba' ? y : x, t.uv[v * 2], t.uv[v * 2 + 1], lado === 'der' ? -t.normales[v * 3] : lado === 'arriba' ? t.normales[v * 3 + 1] : t.normales[v * 3], t.normales[v * 3 + 1]]; });
    const d = (q[1][0] - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (q[1][1] - q[0][1]); if (Math.abs(d) < 1e-9) continue;
    for (let y = Math.max(0, Math.floor(Math.min(...q.map(p => p[1])))); y <= Math.min(H - 1, Math.ceil(Math.max(...q.map(p => p[1])))); y++) for (let x = Math.max(0, Math.floor(Math.min(...q.map(p => p[0])))); x <= Math.min(W - 1, Math.ceil(Math.max(...q.map(p => p[0])))); x++) {
      const w1 = ((x - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (y - q[0][1])) / d, w2 = ((q[1][0] - q[0][0]) * (y - q[0][1]) - (x - q[0][0]) * (q[1][1] - q[0][1])) / d, w0 = 1 - w1 - w2; if (w0 < 0 || w1 < 0 || w2 < 0) continue;
      const m = k => q[0][k] * w0 + q[1][k] * w1 + q[2][k] * w2, h = m(2), n = y * W + x; if (h <= hondo[n]) continue; hondo[n] = h; quien[n] = i;
      const u = ((m(3) % 1) + 1) % 1, v = ((m(4) % 1) + 1) % 1, p = (Math.min(L - 1, Math.floor(v * L)) * L + Math.min(L - 1, Math.floor(u * L))) * 4, luz = 0.45 + 0.75 * Math.max(0, m(5) * 0.8 + m(6) * 0.5);
      for (let k = 0; k < 3; k++) px[n * 3 + k] = Math.min(255, Math.pow((tx ? tx[p + k] : fijo[k]) / 255, 0.7) * 255 * luz * 1.3);
    }
  }
});
// Regla: una raya por centímetro y una más fuerte cada cinco.
const raya = (x, y, f) => { if (x < 0 || y < 0 || x >= W || y >= H) return; const n = (y * W + x) * 3; for (let k = 0; k < 3; k++) px[n + k] = px[n + k] * (1 - f) + [255, 40, 40][k] * f; };
for (let c = Math.ceil(z0 * 100); c <= z1 * 100; c++) { const x = Math.round(lado === 'der' ? (z1 - c / 100) * e : (c / 100 - z0) * e); for (let y = 0; y < H; y++) raya(x, y, c === 0 ? 0.95 : c % 5 ? 0.1 : 0.45); }
for (let c = Math.ceil(y0 * 100); c <= y1 * 100; c++) { const y = Math.round(H - (c / 100 - y0) * e); for (let x = 0; x < W; x++) raya(x, y, c === 0 ? 0.95 : c % 5 ? 0.1 : 0.45); }
execFileSync('ffmpeg', ['-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${W}x${H}`, '-i', '-', salida], { input: px });
console.log(clave, lado, 'z', z0.toFixed(3), z1.toFixed(3), 'y', y0.toFixed(3), y1.toFixed(3), `${W}x${H}`);
