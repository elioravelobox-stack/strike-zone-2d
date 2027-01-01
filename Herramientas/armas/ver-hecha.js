// Dibuja un arma ya convertida por los dos lados, con una regla en centímetros desde la mano. Uso: node ver-hecha.js <carpeta> <salida.png> <clave>
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const [, , carpeta, salida, clave] = process.argv, v = [], vt = [], vn = [], caras = []; let parte = '';
for (const l of fs.readFileSync(path.join(carpeta, clave + '.obj'), 'utf8').split('\n')) { const p = l.split(' '); if (p[0] === 'v') v.push(p.slice(1).map(Number)); else if (p[0] === 'vt') vt.push(p.slice(1).map(Number)); else if (p[0] === 'vn') vn.push(p.slice(1).map(Number)); else if (p[0] === 'g') parte = p[1]; else if (p[0] === 'f') caras.push([...p.slice(1).map(x => +x.split('/')[0] - 1), parte]); }
const foto = (c, pf) => { const info = execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'stream=width,height', '-of', 'csv=p=0', c]).toString().trim().split(',').map(Number); return { w: info[0], h: info[1], px: execFileSync('ffmpeg', ['-v', 'error', '-i', c, '-f', 'rawvideo', '-pix_fmt', pf, '-'], { maxBuffer: 1 << 30 }) }; };
const color = foto(path.join(carpeta, clave + '_color.png'), 'rgb24'), rel = foto(path.join(carpeta, clave + '_relieve.png'), 'rgb24');
const W = 1500, z0 = Math.min(...v.map(p => p[2])) - 0.01, z1 = Math.max(...v.map(p => p[2])) + 0.01, y0 = Math.min(...v.map(p => p[1])) - 0.01, y1 = Math.max(...v.map(p => p[1])) + 0.01, e = W / (z1 - z0), H = Math.round((y1 - y0) * e), px = Buffer.alloc(W * H * 2 * 3, 150);
for (const lado of [0, 1]) {
  const hondo = new Float32Array(W * H).fill(-9), S = lado ? -1 : 1;
  for (const c of caras) {
    const q = c.slice(0, 3).map(i => [S > 0 ? (z1 - v[i][2]) * e : (v[i][2] - z0) * e, (y1 - v[i][1]) * e, v[i][0] * S, ...vt[i], vn[i][0] * S, vn[i][1], vn[i][2]]), D = (q[1][0] - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (q[1][1] - q[0][1]); if (Math.abs(D) < 1e-9) continue;
    for (let y = Math.max(0, Math.floor(Math.min(...q.map(p => p[1])))); y <= Math.min(H - 1, Math.ceil(Math.max(...q.map(p => p[1])))); y++) for (let x = Math.max(0, Math.floor(Math.min(...q.map(p => p[0])))); x <= Math.min(W - 1, Math.ceil(Math.max(...q.map(p => p[0])))); x++) {
      const a = ((x - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (y - q[0][1])) / D, b = ((q[1][0] - q[0][0]) * (y - q[0][1]) - (x - q[0][0]) * (q[1][1] - q[0][1])) / D; if (a < 0 || b < 0 || a + b > 1) continue;
      const m = k => q[0][k] * (1 - a - b) + q[1][k] * a + q[2][k] * b, h = m(2), n = y * W + x; if (h <= hondo[n]) continue; hondo[n] = h;
      const t = f => { const X = Math.min(f.w - 1, Math.max(0, Math.floor(m(3) * f.w))), Y = Math.min(f.h - 1, Math.max(0, Math.floor((1 - m(4)) * f.h))); return (Y * f.w + X) * 3; }, k = t(color), r = t(rel), luz = 0.35 + 0.8 * Math.max(0, m(5) * 0.75 + m(6) * 0.5) + (rel.px[r + 1] - 128) / 260 + (rel.px[r] - 128) / 400;
      for (let f = 0; f < 3; f++) px[((H * lado + y) * W + x) * 3 + f] = Math.min(255, Math.pow(color.px[k + f] / 255, 0.75) * 255 * Math.max(0.1, luz) * 1.35 + (c[3] === 'Cargador' && f === 2 ? 25 : 0));
    }
  }
  for (let c = Math.ceil(z0 * 20); c <= z1 * 20; c++) { const x = Math.round(S > 0 ? (z1 - c / 20) * e : (c / 20 - z0) * e); for (let y = 0; y < H; y += c ? 3 : 1) px[((H * lado + y) * W + x) * 3] = 255; }
  for (let c = Math.ceil(y0 * 20); c <= y1 * 20; c++) { const y = Math.round((y1 - c / 20) * e); if (y < H) for (let x = 0; x < W; x += c ? 3 : 1) px[((H * lado + y) * W + x) * 3] = 255; }
}
execFileSync('ffmpeg', ['-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${W}x${H * 2}`, '-i', '-', salida], { input: px });
// Con más datos, "lado:x0,y0,x1,y1" sobre una imagen de 1000 puntos de ancho, dice qué trozo de la foto original se ve ahí, en milésimas.
for (const caja of process.argv.slice(5)) {
  const [lado, resto] = caja.split(':'), [X0, Y0, X1, Y1] = resto.split(',').map(x => x * W / 1000), S = +lado ? -1 : 1, hondo = new Map();
  for (const c of caras) {
    const q = c.slice(0, 3).map(i => [S > 0 ? (z1 - v[i][2]) * e : (v[i][2] - z0) * e, (y1 - v[i][1]) * e, v[i][0] * S, ...vt[i]]), D = (q[1][0] - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (q[1][1] - q[0][1]); if (Math.abs(D) < 1e-9) continue;
    for (let y = Math.round(Y0); y <= Y1; y += 2) for (let x = Math.round(X0); x <= X1; x += 2) {
      const a = ((x - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (y - q[0][1])) / D, b = ((q[1][0] - q[0][0]) * (y - q[0][1]) - (x - q[0][0]) * (q[1][1] - q[0][1])) / D; if (a < 0 || b < 0 || a + b > 1) continue;
      const m = k => q[0][k] * (1 - a - b) + q[1][k] * a + q[2][k] * b, n = y * W + x; if (!hondo.has(n) || hondo.get(n)[0] < m(2)) hondo.set(n, [m(2), m(3) * color.w / 1024 * 1000, (1 - m(4)) * 1000]);
    }
  }
  // Por trozos separados: los puntos de la foto que están juntos.
  const grupos = []; for (const [, u, w] of hondo.values()) { const g = grupos.find(g => u > g[0] - 12 && u < g[2] + 12 && w > g[1] - 12 && w < g[3] + 12); if (g) { g[0] = Math.min(g[0], u); g[1] = Math.min(g[1], w); g[2] = Math.max(g[2], u); g[3] = Math.max(g[3], w); g[4]++; } else grupos.push([u, w, u, w, 1]); }
  console.log(clave, caja, grupos.sort((a, b) => b[4] - a[4]).slice(0, 4).map(g => `[${g.slice(0, 4).map(Math.round)}]x${g[4]}`).join(' '));
}
