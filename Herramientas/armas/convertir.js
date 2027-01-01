// Convierte los modelos de armas descargados (glTF) al formato del juego: una malla en metros con el cañón hacia +Z y la mano en el origen,
// partida en Cuerpo y Cargador, y tres fotos: color, metal (con el brillo en la cuarta cifra) y relieve.
// Uso: node convertir.js <carpeta con los modelos> <carpeta de salida> [claves]     El origen de cada uno está en Assets/Modelos/Armas/LEEME.txt.
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const { leer, caja } = require('./gltf.js'), { aligerar } = require('./aligerar.js');

const LADO = 1024;
const es = (...claves) => t => claves.some(c => t.nombre.split('/').some(n => n === c || n === c + '_low'));

// adelante: eje del modelo que mira a la boca. largo: en metros. mano: a qué distancia de la punta de la culata y de lo más bajo queda el
// origen. cargador: lo que sale al recargar. quitar: lo que no se usa. borrar: rótulos y marcas de la foto, en milésimas: [x0, y0, x1, y1].
const ARMAS = {
  vector: {
    liso: true, adelante: '+z', largo: 0.62, mano: [0.313, 0.26], caras: 8000, cargador: es('mag'),
    quitar: es('backSight', 'backScrew', 'frontSIght', 'backAim', 'frontClamp', 'backClamp'),
    borrar: { KSVR: [[525, 385, 546, 473], [810, 62, 878, 130], [594, 829, 650, 892], [9, 808, 73, 834], [290, 3, 309, 100], [294, 326, 317, 402], [879, 445, 948, 514], [362, 809, 411, 867], [831, 576, 879, 626], [931, 582, 979, 627]] }
  },
  mp5: { adelante: '+z', largo: 0.66, mano: [0.327, 0.145], caras: 7500, cargador: es('Mag'), sitio: { Maglow: [0.5, 0, 0.25, 0.5] }, borrar: { material: [[380, 790, 600, 808]] } },
  scar: {
    adelante: '-x', largo: 0.86, mano: [0.301, 0.139], caras: 8500, cargador: es('Cube.009'),
    quitar: es('Cylinder.013', 'Circle.001', 'Cube.019', 'Cube.020', 'Cylinder.014', 'Cylinder.015', 'Cube.021', 'Cylinder.016', 'Cylinder.017', 'Cube.022', 'Cylinder.018'),
    tinte: [[es('Cube', 'Cylinder.001', 'Plane', 'Plane.002', 'Plane.003', 'Cube.012', 'Cube.023', 'Cube.010', 'Cube.014', 'Cube.013'), [84, 68, 48]]],
    // El metal de este modelo tira a morado, y el bloque de gases a blanco.
    pixel: ([r, g, b]) => r > 150 ? [r * 0.3, g * 0.3, b * 0.3] : b > r * 1.06 ? [g * 0.72, g * 0.74, g * 0.78] : null,
    borrar: { Material: [[362, 58, 397, 88], [366, 178, 394, 222], [320, 428, 336, 442], [908, 486, 924, 504], [908, 866, 926, 884]] }
  },
  aug: {
    adelante: '+x', largo: 0.72, mano: [0.38, 0.156], caras: 9000, quitar: t => t.material === '02_-_Default', cargadorEn: (a, b) => a[1] < -0.12 && a[2] > -0.23 && b[2] < -0.11,
    pixel: ([r, g, b]) => r < b * 1.1 ? null : g < b * 1.14 ? [r * 0.2, g * 0.235, b * 0.26] : [r * 0.4, g * 0.475, b * 0.4],
    borrar: { '01_-_Default': [[450, 572, 484, 597], [20, 898, 56, 922], [552, 827, 646, 858]] }
  },
  silencioso: {
    adelante: '-x', largo: 0.74, mano: [0.227, 0.152], caras: 8000, cargador: es('mag'), sitio: { Gun2: [0.5, 0, 0.5, 1] },
    quitar: t => /laser light|glass_low|UHG/.test(t.nombre), tinte: [[es('upper main', 'hnadguard', 'holder right', 'back', 'close'), [78, 63, 49]]],
    borrar: {
      gun1: [[186, 96, 274, 168], [356, 381, 401, 436]],
      Gun2: [[634, 2, 718, 94], [496, 698, 602, 732], [652, 632, 712, 648], [368, 697, 414, 715], [532, 390, 582, 408], [160, 450, 186, 470], [98, 448, 116, 504], [72, 636, 94, 686], [392, 330, 428, 348], [88, 868, 114, 884], [886, 16, 906, 54], [872, 496, 890, 524], [482, 778, 520, 790], [692, 764, 738, 778]]
    }
  },
  awp: { adelante: '+z', largo: 1.18, mano: [0.327, 0.091], caras: 8000, cargador: t => /\/mag/.test(t.nombre) },
  pesado: { adelante: '+z', largo: 1.3, mano: [0.399, 0.207], caras: 8500, cargador: () => false, quitar: t => /Glass/.test(t.material), arreglar: recogerPatas, caja: { z: [0.062, 0.15], y: [-0.098, 0.03], x: 0.0165, uv: [0.36, 0.405, 0.46, 0.455] } },
  tactico: {
    adelante: '-z', largo: 1.06, mano: [0.357, 0.125], caras: 9000, cargador: es('Cube.054'), sitio: { Mat2: [0.5, 0, 0.5, 1] },
    // La correa estorba a la mano, y las tapas del catalejo, a la vista.
    quitar: t => /Bubble|Glass/.test(t.material) || es('Plane.009', 'Plane.010', 'Plane.011', 'Cylinder.086', 'Cylinder.087', 'Cylinder.098', 'Cylinder.099', 'Cube.060', 'Cylinder.095')(t),
    borrar: { Mat1: [[464, 160, 504, 244], [546, 566, 580, 668], [328, 550, 391, 594]], Mat2: [[556, 44, 596, 170], [216, 400, 244, 426], [312, 648, 408, 746], [564, 802, 634, 874], [324, 868, 360, 902], [668, 878, 726, 936], [104, 700, 168, 764]] }
  }
};
exports.ARMAS = ARMAS;

/** Gira el modelo para que la boca mire a +Z sin cambiar de mano (los rótulos no quedan del revés). */
const girar = (v, eje) => eje === '+z' ? v : eje === '-z' ? [-v[0], v[1], -v[2]] : eje === '-x' ? [v[2], v[1], -v[0]] : [-v[2], v[1], v[0]];

/** Las dos patas del fusil pesado vienen abiertas: se cierran y se pliegan hacia delante, bajo el cañón. */
function recogerPatas(trozos) {
  for (const t of trozos.filter(x => /Object_(20|22)$/.test(x.nombre))) {
    const [a, b] = caja(t), lado = Math.sign(a[0] + b[0]), eje = [lado * Math.min(Math.abs(a[0]), Math.abs(b[0])), b[1] - 2.2, (a[2] + b[2]) / 2];
    const abre = Math.atan2((lado > 0 ? b[0] : -a[0]) - Math.abs(eje[0]) - 3, b[1] - a[1]) * lado;
    for (const [lista, punto] of [[t.puntos, 1], [t.normales, 0]]) for (let k = 0; k < lista.length; k += 3) {
      let [x, y, z] = [0, 1, 2].map(f => lista[k + f] - punto * eje[f]);
      [x, y] = [x * Math.cos(abre) + y * Math.sin(abre), y * Math.cos(abre) - x * Math.sin(abre)];
      [y, z] = [z, -y];
      for (const [f, v] of [x, y, z].entries()) lista[k + f] = v + punto * eje[f];
    }
  }
  return trozos;
}

exports.cargar = (carpeta, clave) => {
  const c = ARMAS[clave], { trozos, g } = leer(path.join(carpeta, clave));
  let suyos = trozos.filter(t => !c.quitar?.(t));
  const entero = caja(trozos.filter(t => !/laser light/.test(t.nombre)).map(t => ({ puntos: Float64Array.from({ length: t.puntos.length }, (_, k) => girar([t.puntos[k - k % 3], t.puntos[k - k % 3 + 1], t.puntos[k - k % 3 + 2]], c.adelante)[k % 3]) })));
  for (const t of suyos) for (const lista of [t.puntos, t.normales]) for (let k = 0; k < lista.length; k += 3) { const v = girar([lista[k], lista[k + 1], lista[k + 2]], c.adelante); for (let f = 0; f < 3; f++) lista[k + f] = v[f]; }
  const e = c.largo / (entero[1][2] - entero[0][2]), cx = medioDe(suyos);
  if (c.arreglar) suyos = c.arreglar(suyos);
  for (const t of suyos) for (let k = 0; k < t.puntos.length; k += 3) { t.puntos[k] = (t.puntos[k] - cx) * e; t.puntos[k + 1] = (t.puntos[k + 1] - entero[0][1]) * e - c.mano[1]; t.puntos[k + 2] = (t.puntos[k + 2] - entero[0][2]) * e - c.mano[0]; }
  return { trozos: suyos, config: c, g, carpeta: path.join(carpeta, clave) };
};

/** Por dónde pasa el cañón: el centro de lo que asoma más adelante. */
function medioDe(trozos) {
  const punta = Math.max(...trozos.map(t => caja(t)[1][2])), largo = punta - Math.min(...trozos.map(t => caja(t)[0][2])), x = [];
  for (const t of trozos) for (let k = 0; k < t.puntos.length; k += 3) if (t.puntos[k + 2] > punta - largo * 0.02) x.push(t.puntos[k]);
  return (Math.min(...x) + Math.max(...x)) / 2;
}

const ff = (args, input) => execFileSync('ffmpeg', ['-v', 'error', '-y', ...args], { input, maxBuffer: 1 << 30 }), fotos = {};
/** Una foto en crudo, RGBA, del lado pedido. */
exports.foto = (archivo, lado) => fotos[archivo + lado] ??= ff(['-i', archivo, '-vf', `scale=${lado}:${lado}:flags=area`, '-f', 'rawvideo', '-pix_fmt', 'rgba', '-']);

/** Los grupos de caras que se tocan. */
function sueltas(t) {
  const sitio = new Map(), de = [], padre = [], raiz = x => { while (padre[x] !== x) x = padre[x] = padre[padre[x]]; return x; };
  for (let v = 0; v < t.puntos.length / 3; v++) { const k = [0, 1, 2].map(f => Math.round(t.puntos[v * 3 + f] * 20000)).join(); if (!sitio.has(k)) { sitio.set(k, padre.length); padre.push(padre.length); } de[v] = sitio.get(k); }
  for (let c = 0; c < t.caras.length; c += 3) for (const k of [1, 2]) padre[raiz(de[t.caras[c + k]])] = raiz(de[t.caras[c]]);
  const grupos = new Map();
  for (let c = 0; c < t.caras.length; c += 3) { const r = raiz(de[t.caras[c]]); if (!grupos.has(r)) grupos.set(r, { caras: [], a: [9, 9, 9], b: [-9, -9, -9] }); const g = grupos.get(r); g.caras.push(c); for (let k = 0; k < 3; k++) for (let f = 0; f < 3; f++) { const x = t.puntos[t.caras[c + k] * 3 + f]; g.a[f] = Math.min(g.a[f], x); g.b[f] = Math.max(g.b[f], x); } }
  return [...grupos.values()];
}
exports.sueltas = sueltas;

/** Las caras que se ven desde fuera, mirando desde muchos lados. Las de dentro solo pesan. */
function visibles(m) {
  const N = 420, ve = new Uint8Array(m.caras.length / 3), dirs = [];
  for (let i = 0; i < 46; i++) { const y = 1 - (i + 0.5) * 2 / 46, r = Math.sqrt(1 - y * y), a = i * 2.399963; dirs.push([r * Math.cos(a), y, r * Math.sin(a)]); }
  dirs.push([1, 0, 0], [-1, 0, 0], [0, 0, 1], [0, 0, -1], [0, 1, 0], [0, -1, 0]);
  const [a, b] = caja(m), radio = Math.hypot(...a.map((x, f) => b[f] - x)) / 2, centro = a.map((x, f) => (x + b[f]) / 2), e = (N - 2) / 2 / radio, z = new Float64Array(N * N), quien = new Int32Array(N * N);
  for (const d of dirs) {
    const u = Math.abs(d[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0], cruz = (p, q) => [p[1] * q[2] - p[2] * q[1], p[2] * q[0] - p[0] * q[2], p[0] * q[1] - p[1] * q[0]], uni = p => { const l = Math.hypot(...p); return p.map(x => x / l); };
    const X = uni(cruz(u, d)), Y = cruz(d, X), pr = new Float64Array(m.puntos.length);
    for (let k = 0; k < m.puntos.length; k += 3) { const q = [0, 1, 2].map(f => m.puntos[k + f] - centro[f]), s = v => v[0] * q[0] + v[1] * q[1] + v[2] * q[2]; pr[k] = s(X) * e + N / 2; pr[k + 1] = s(Y) * e + N / 2; pr[k + 2] = s(d); }
    z.fill(-1e9); quien.fill(-1);
    for (let c = 0; c < m.caras.length; c += 3) {
      const [i, j, l] = [m.caras[c] * 3, m.caras[c + 1] * 3, m.caras[c + 2] * 3], D = (pr[j] - pr[i]) * (pr[l + 1] - pr[i + 1]) - (pr[l] - pr[i]) * (pr[j + 1] - pr[i + 1]); if (Math.abs(D) < 1e-7) continue;
      const x0 = Math.max(0, Math.ceil(Math.min(pr[i], pr[j], pr[l]) - 0.5)), x1 = Math.min(N - 1, Math.floor(Math.max(pr[i], pr[j], pr[l]) + 0.5)), y0 = Math.max(0, Math.ceil(Math.min(pr[i + 1], pr[j + 1], pr[l + 1]) - 0.5)), y1 = Math.min(N - 1, Math.floor(Math.max(pr[i + 1], pr[j + 1], pr[l + 1]) + 0.5));
      for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
        const w1 = ((x - pr[i]) * (pr[l + 1] - pr[i + 1]) - (pr[l] - pr[i]) * (y - pr[i + 1])) / D, w2 = ((pr[j] - pr[i]) * (y - pr[i + 1]) - (x - pr[i]) * (pr[j + 1] - pr[i + 1])) / D;
        // Con medio punto de holgura, para que cuenten también las caras más finas.
        if (w1 < -0.12 || w2 < -0.12 || w1 + w2 > 1.12) continue;
        const h = pr[i + 2] + (pr[j + 2] - pr[i + 2]) * w1 + (pr[l + 2] - pr[i + 2]) * w2, n = y * N + x; if (h > z[n]) { z[n] = h; quien[n] = c / 3; }
      }
    }
    for (const q of quien) if (q >= 0) ve[q] = 1;
  }
  return ve;
}

/** Junta varios trozos en una malla sin puntos repetidos. */
function juntar(trozos) {
  const m = { puntos: [], normales: [], uv: [], caras: [] }, visto = new Map();
  for (const t of trozos) for (const v of t.caras) {
    const d = [t.puntos[v * 3], t.puntos[v * 3 + 1], t.puntos[v * 3 + 2], t.normales[v * 3], t.normales[v * 3 + 1], t.normales[v * 3 + 2], t.uv[v * 2], t.uv[v * 2 + 1]], k = d.map((x, i) => Math.round(x * (i < 3 ? 100000 : i < 6 ? 60 : 8192))).join();
    let n = visto.get(k); if (n === undefined) { visto.set(k, n = m.puntos.length / 3); m.puntos.push(...d.slice(0, 3)); m.normales.push(...d.slice(3, 6)); m.uv.push(d[6], d[7]); }
    m.caras.push(n);
  }
  return m;
}

/** Una caja con los cantos matados y nervios a los lados. */
function cargadorPropio({ z, y, x, uv }) {
  const t = { nombre: 'cargador propio', puntos: [], normales: [], uv: [], caras: [] };
  const cara = (...p) => { const a = p[1].map((v, f) => v - p[0][f]), b = p[2].map((v, f) => v - p[0][f]), n = [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], l = Math.hypot(...n), d = t.puntos.length / 3;
    p.forEach(q => { t.puntos.push(...q); t.normales.push(...n.map(v => v / l)); t.uv.push(uv[0] + (uv[2] - uv[0]) * (q[2] - z[0]) / (z[1] - z[0]), uv[1] + (uv[3] - uv[1]) * (q[1] - y[0]) / (y[1] - y[0])); }); for (let k = 2; k < p.length; k++) t.caras.push(d, d + k - 1, d + k); };
  const bloque = (x0, x1, y0, y1, z0, z1, c) => {
    const P = (X, Z, Y) => [X, Y, Z], borde = Y => [[x0 + c, z0], [x1 - c, z0], [x1, z0 + c], [x1, z1 - c], [x1 - c, z1], [x0 + c, z1], [x0, z1 - c], [x0, z0 + c]].map(([X, Z]) => P(X, Z, Y)), [a, b] = [borde(y0), borde(y1)];
    for (let i = 0; i < 8; i++) { const j = (i + 1) % 8; cara(a[i], b[i], b[j], a[j]); } cara(...a); cara(...b.slice().reverse());
  };
  bloque(-x, x, y[0] + 0.012, y[1], z[0], z[1], 0.004);
  bloque(-x - 0.0022, x + 0.0022, y[0], y[0] + 0.013, z[0] - 0.003, z[1] + 0.003, 0.005);
  for (const k of [0.25, 0.5, 0.75]) { const m = z[0] + (z[1] - z[0]) * k; bloque(-x - 0.0016, x + 0.0016, y[0] + 0.02, y[1], m - 0.0045, m + 0.0045, 0.0014); }
  return t;
}

/** Tapa un rectángulo con lo que hay a su alrededor. */
function tapar(im, ancho, [x0, y0, x1, y1], liso) {
  [x0, y0, x1, y1] = [x0, y0, x1, y1].map(v => Math.min(ancho - 2, Math.max(1, Math.round(v / 1000 * ancho))));
  if (liso) { for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) im.set([128, 128, 255, 255], (y * ancho + x) * 4); return; }
  const de = (x, y, k) => im[(y * ancho + x) * 4 + k];
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) for (let k = 0; k < 4; k++) {
    const w = [1 / (x - x0 + 1), 1 / (x1 - x + 1), 1 / (y - y0 + 1), 1 / (y1 - y + 1)], v = [de(x0 - 1, y, k), de(x1 + 1, y, k), de(x, y0 - 1, k), de(x, y1 + 1, k)];
    im[(y * ancho + x) * 4 + k] = v.reduce((s, q, i) => s + q * w[i], 0) / w.reduce((s, q) => s + q, 0);
  }
}

/** Qué puntos de la foto usan unos trozos, con un poco de borde. */
function huella(trozos, lado) {
  const m = new Uint8Array(lado * lado);
  for (const t of trozos) for (let c = 0; c < t.caras.length; c += 3) {
    const q = [0, 1, 2].map(k => [t.uv[t.caras[c + k] * 2] * lado - 0.5, t.uv[t.caras[c + k] * 2 + 1] * lado - 0.5]), D = (q[1][0] - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (q[1][1] - q[0][1]); if (Math.abs(D) < 1e-7) continue;
    for (let y = Math.max(0, Math.floor(Math.min(...q.map(p => p[1])))); y <= Math.min(lado - 1, Math.ceil(Math.max(...q.map(p => p[1])))); y++) for (let x = Math.max(0, Math.floor(Math.min(...q.map(p => p[0])))); x <= Math.min(lado - 1, Math.ceil(Math.max(...q.map(p => p[0])))); x++) {
      const w1 = ((x - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (y - q[0][1])) / D, w2 = ((q[1][0] - q[0][0]) * (y - q[0][1]) - (x - q[0][0]) * (q[1][1] - q[0][1])) / D;
      if (w1 > -0.05 && w2 > -0.05 && w1 + w2 < 1.05) m[y * lado + x] = 1;
    }
  }
  const r = m.slice(); for (let y = 2; y < lado - 2; y++) for (let x = 2; x < lado - 2; x++) if (!m[y * lado + x] && (m[y * lado + x - 2] || m[y * lado + x + 2] || m[(y - 2) * lado + x] || m[(y + 2) * lado + x])) r[y * lado + x] = 1;
  return r;
}

function pintar({ trozos, config: c, g, carpeta }, salida, clave) {
  const dos = !!c.sitio, W = dos ? LADO * 2 : LADO, hojas = { color: Buffer.alloc(W * LADO * 4, 90), metal: Buffer.alloc(W * LADO * 4, 90), relieve: Buffer.alloc(W * LADO * 4) };
  for (let k = 0; k < hojas.relieve.length; k += 4) hojas.relieve.set([128, 128, 255, 255], k);
  for (const nombre of new Set(trozos.map(t => t.material).filter(Boolean))) {
    const mat = trozos.find(t => t.material === nombre).mat, [u0, v0, du] = c.sitio?.[nombre] ?? [0, 0, dos ? 0.5 : 1], lado = Math.round(du * W), deAhi = (t, s = lado) => t && Buffer.from(exports.foto(path.join(carpeta, g.images[g.textures[t.index].source].uri), s));
    const p = mat.pbrMetallicRoughness, color = deAhi(p.baseColorTexture), mr = deAhi(p.metallicRoughnessTexture), rel = deAhi(mat.normalTexture);
    for (const im of [color, mr, rel]) if (im) for (const r of c.borrar?.[nombre] ?? []) tapar(im, lado, r, c.liso && im === rel);
    const tintado = new Uint8Array(lado * lado);
    for (const [cuales, tinte] of c.tinte ?? []) {
      const suyos = trozos.filter(t => t.material === nombre && cuales(t)); if (!suyos.length) continue;
      const m = huella(suyos, lado), luz = k => color[k] * 0.3 + color[k + 1] * 0.59 + color[k + 2] * 0.11, todas = []; for (let i = 0; i < m.length; i++) if (m[i]) todas.push(luz(i * 4)); const media = todas.sort((a, b) => a - b)[todas.length >> 1];
      for (let i = 0; i < m.length; i++) if (m[i]) { tintado[i] = 1; const f = Math.min(1.35, 0.5 + 0.5 * luz(i * 4) / media); for (let k = 0; k < 3; k++) color[i * 4 + k] = Math.min(255, tinte[k] * f); mr[i * 4 + 2] *= 0.35; }
    }
    for (let y = 0; y < lado; y++) for (let x = 0; x < lado; x++) {
      const k = (y * lado + x) * 4, n = ((y + Math.round(v0 * LADO)) * W + x + Math.round(u0 * W)) * 4, suyo = !tintado[y * lado + x] && c.pixel?.([color[k], color[k + 1], color[k + 2]]);
      for (let f = 0; f < 3; f++) { hojas.color[n + f] = suyo ? suyo[f] : color[k + f]; hojas.metal[n + f] = mr ? mr[k + 2] : 0; if (rel) hojas.relieve[n + f] = rel[k + f]; }
      hojas.color[n + 3] = 255; hojas.metal[n + 3] = 255 - (mr ? mr[k + 1] : 140);
    }
    // glTF cuenta la foto desde arriba, y el juego desde abajo.
    for (const t of trozos.filter(x => x.material === nombre)) for (let k = 0; k < t.uv.length; k += 2) { const [u, v] = [t.uv[k], t.uv[k + 1]]; if (u < -0.01 || u > 1.01 || v < -0.01 || v > 1.01) t.fuera = (t.fuera ?? 0) + 1; const e = x => x < 0 || x > 1 ? x - Math.floor(x) : x; t.uv[k] = u0 + e(u) * lado / W; t.uv[k + 1] = 1 - (v0 + e(v) * lado / LADO); }
  }
  for (const [cual, px] of Object.entries(hojas)) ff(['-f', 'rawvideo', '-pix_fmt', 'rgba', '-s', `${W}x${LADO}`, '-i', '-', ...(cual === 'metal' ? [] : ['-pix_fmt', 'rgb24']), path.join(salida, `${clave}_${cual}.png`)], px);
  const fuera = trozos.filter(t => t.fuera); if (fuera.length) console.log(clave, 'dibujo fuera de la foto en', fuera.map(t => `${t.nombre.split('/').pop()}:${t.fuera}`).join(' '));
}

exports.hacer = (carpeta, salida, clave) => {
  const arma = exports.cargar(carpeta, clave), { trozos, config: c } = arma;
  if (c.cargadorEn) for (const t of trozos.slice()) {
    const suyas = sueltas(t).filter(s => c.cargadorEn(s.a, s.b)).flatMap(s => s.caras), dentro = new Set(suyas);
    trozos.push({ ...t, uv: t.uv.slice(), nombre: 'cargador', deCargador: true, caras: suyas.flatMap(k => t.caras.slice(k, k + 3)) });
    t.caras = t.caras.filter((_, k) => !dentro.has(k - k % 3));
  }
  pintar(arma, salida, clave);
  if (c.caja) trozos.push({ ...cargadorPropio(c.caja), deCargador: true, material: '' });
  const partes = [['Cuerpo', trozos.filter(t => !(t.deCargador || c.cargador?.(t)))], ['Cargador', trozos.filter(t => t.deCargador || c.cargador?.(t))]].map(([n, l]) => {
    const m = juntar(l), ve = visibles(m), antes = m.caras.length / 3; m.caras = m.caras.filter((_, k) => ve[Math.floor(k / 3)]); return { n, m, antes, vistas: m.caras.length / 3 };
  });
  const total = partes.reduce((s, p) => s + p.vistas, 0), lineas = ['# Origen y licencia en LEEME.txt'];
  let base = [0, 0, 0];
  for (const p of partes) {
    p.m.caras = aligerar(p.m, Math.round(Math.max(p.n === 'Cargador' ? Math.min(p.vistas, 350) : 0, p.vistas * Math.min(1, c.caras / total))));
    const usa = new Map(), v = [], vt = [], vn = []; const caras = p.m.caras.map(i => { if (!usa.has(i)) { usa.set(i, usa.size); v.push(`v ${[0, 1, 2].map(f => p.m.puntos[i * 3 + f].toFixed(5)).join(' ')}`); vt.push(`vt ${p.m.uv[i * 2].toFixed(5)} ${p.m.uv[i * 2 + 1].toFixed(5)}`); vn.push(`vn ${[0, 1, 2].map(f => p.m.normales[i * 3 + f].toFixed(3)).join(' ')}`); } return usa.get(i) + 1 + base[0]; });
    lineas.push(`o ${p.n}`, `g ${p.n}`, ...v, ...vt, ...vn); for (let k = 0; k < caras.length; k += 3) lineas.push('f ' + [0, 1, 2].map(j => `${caras[k + j]}/${caras[k + j]}/${caras[k + j]}`).join(' '));
    base[0] += usa.size; p.quedan = caras.length / 3;
  }
  fs.writeFileSync(path.join(salida, clave + '.obj'), lineas.join('\n') + '\n');
  const [a, b] = caja(partes.map(p => p.m)), f = v => v.map(x => x.toFixed(3)).join(' ');
  console.log(clave, partes.map(p => `${p.n} ${p.antes}>${p.vistas}>${p.quedan}`).join('  '), 'caja', f(a), '|', f(b));
};

if (require.main === module) { const [, , carpeta, salida, claves] = process.argv; for (const k of claves?.split(',') ?? Object.keys(ARMAS)) exports.hacer(carpeta, salida, k); }
