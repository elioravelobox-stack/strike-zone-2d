// Crea la música del lobby: marcha épica original en re menor, que se repite sin cortes.
// Uso: node Herramientas/musica-lobby.js salida.wav   (luego se pasa a .ogg con ffmpeg)
const fs = require('fs');
const FS = 44100, BPM = 84, COMPASES = 24, TIEMPO = 60 / BPM, N = Math.round(COMPASES * 4 * TIEMPO * FS);
const seco = [new Float64Array(N), new Float64Array(N)], envio = [new Float64Array(N), new Float64Array(N)];

let semilla = 77;
const azar = () => (semilla = (semilla * 16807) % 2147483647) / 2147483647;
const ruido = () => azar() * 2 - 1;
const NOTAS = { C: 0, 'C#': 1, D: 2, Eb: 3, E: 4, F: 5, 'F#': 6, G: 7, 'G#': 8, A: 9, Bb: 10, B: 11 };
const hz = nota => { const [, n, o] = nota.match(/^([A-G][b#]?)(\d)$/); return 440 * 2 ** ((NOTAS[n] + (+o + 1) * 12 - 69) / 12); };

// Suma una muestra; lo que pasa del final vuelve al principio, para que el bucle no se note.
function poner(i, v, pan, eco) {
  i %= N;
  const d = v * Math.sqrt((1 + pan) / 2), z = v * Math.sqrt((1 - pan) / 2);
  seco[0][i] += z; seco[1][i] += d; envio[0][i] += z * eco; envio[1][i] += d * eco;
}
// Diente de sierra sin aspereza digital.
const sierra = (fase, paso) => {
  let v = 2 * fase - 1;
  if (fase < paso) { const t = fase / paso; v -= t + t - t * t - 1; } else if (fase > 1 - paso) { const t = (fase - 1) / paso; v -= t * t + t + t + 1; }
  return v;
};

// Sección de instrumentos: varias voces algo desafinadas y un filtro que se abre con la fuerza.
function seccion(tiempo, dura, f, o) {
  const inicio = Math.round(tiempo * TIEMPO * FS), sostenido = dura * TIEMPO, total = Math.floor((sostenido + o.cae) * FS);
  for (let voz = 0; voz < o.voces; voz++) {
    const des = 2 ** (((voz - (o.voces - 1) / 2) * o.desafina + ruido() * 2) / 1200), pan = o.pan + (o.voces > 1 ? (voz / (o.voces - 1) - 0.5) * o.ancho : 0);
    const retraso = Math.floor(azar() * o.humano * FS), fv = 4.8 + azar(), pv = azar() * 6.28;
    let fase = azar(), a1 = 0, a2 = 0;
    for (let n = 0; n < total; n++) {
      const s = n / FS, env = s < o.sube ? s / o.sube : s < sostenido ? 1 - (1 - o.queda) * Math.min(1, (s - o.sube) / o.baja) : 0;
      const e = s < sostenido ? env : (o.queda + (1 - o.queda) * Math.max(0, 1 - (sostenido - o.sube) / o.baja)) * Math.exp(-(s - sostenido) / (o.cae * 0.25));
      const paso = f * des * (1 + o.vibrato * Math.min(1, s / 0.5) * Math.sin(6.2832 * fv * s + pv)) / FS;
      fase += paso; if (fase >= 1) fase -= 1;
      const k = 1 - Math.exp(-6.2832 * (o.filtro[0] + (o.filtro[1] - o.filtro[0]) * e * e) / FS);
      a1 += k * (sierra(fase, paso) - a1); a2 += k * (a1 - a2);
      poner(inicio + retraso + n, a2 * e * o.vol / Math.sqrt(o.voces), pan, o.eco);
    }
  }
}
const CUERDAS = { voces: 5, desafina: 7, pan: 0, ancho: 1.1, humano: 0.02, sube: 0.7, baja: 1, queda: 0.9, cae: 1.4, vibrato: 0.0025, filtro: [350, 1500], vol: 0.085, eco: 0.55 };
const GOLPE_CUERDA = { voces: 3, desafina: 6, pan: -0.25, ancho: 0.5, humano: 0.008, sube: 0.008, baja: 0.14, queda: 0.15, cae: 0.12, vibrato: 0, filtro: [300, 2300], vol: 0.17, eco: 0.3 };
const TROMPA = { voces: 3, desafina: 5, pan: 0.2, ancho: 0.35, humano: 0.015, sube: 0.07, baja: 0.5, queda: 0.8, cae: 0.35, vibrato: 0.003, filtro: [250, 1900], vol: 0.2, eco: 0.6 };
const TROMPETA = { ...TROMPA, voces: 2, pan: -0.15, filtro: [500, 3600], vol: 0.085, sube: 0.045 };
const BAJO = { voces: 2, desafina: 4, pan: 0, ancho: 0.1, humano: 0.005, sube: 0.05, baja: 1.5, queda: 0.75, cae: 0.3, vibrato: 0, filtro: [120, 420], vol: 0.24, eco: 0.12 };

function tambor(tiempo, vol, grave = 1) {
  const inicio = Math.round(tiempo * TIEMPO * FS); let fase = 0, lp = 0;
  for (let n = 0; n < FS * 1.1; n++) {
    const s = n / FS, f = (52 + 75 * Math.exp(-s / 0.035)) * grave; fase += 6.2832 * f / FS; lp += 0.16 * (ruido() - lp);
    poner(inicio + n, (Math.sin(fase) * Math.exp(-s / 0.26) + Math.sin(fase * 1.62) * 0.35 * Math.exp(-s / 0.1) + lp * 1.6 * Math.exp(-s / 0.022)) * vol, (grave - 1) * 0.8, 0.45);
  }
}
function caja(tiempo, vol) {
  const inicio = Math.round(tiempo * TIEMPO * FS); let ant = 0;
  for (let n = 0; n < FS * 0.22; n++) { const s = n / FS, r = ruido(), alto = r - ant; ant = r; poner(inicio + n, (alto * 0.55 * Math.exp(-s / 0.045) + Math.sin(6.2832 * 195 * s) * 0.5 * Math.exp(-s / 0.03)) * vol, 0.15, 0.35); }
}
function platillo(tiempo, vol, creciendo) {
  const dura = creciendo ? 4 * TIEMPO : 2.6, inicio = Math.round((creciendo ? tiempo - 4 : tiempo) * TIEMPO * FS + N); let a = 0, b = 0;
  for (let n = 0; n < dura * FS; n++) { const s = n / FS, r = ruido(); a += 0.45 * (r - a); const alto = r - a; b += 0.6 * (alto - b); poner(inicio + n, b * vol * (creciendo ? (s / dura) ** 3 : Math.exp(-s / 0.75)), 0.1 - 0.2 * (n % 2), 0.4); }
}

const ACORDES = [
  ['D2', ['D3', 'A3', 'D4', 'F4']], ['Bb1', ['Bb2', 'F3', 'D4', 'F4']], ['F2', ['F3', 'A3', 'C4', 'F4']], ['C2', ['C3', 'G3', 'C4', 'E4']],
  ['D2', ['D3', 'A3', 'D4', 'F4']], ['Bb1', ['Bb2', 'F3', 'D4', 'F4']], ['G1', ['G2', 'D3', 'Bb3', 'D4']], ['A1', ['A2', 'E3', 'A3', 'C#4']]];
const TEMA = [
  [['A3', 2], ['D4', 1.5], ['E4', 0.5]], [['F4', 3], ['E4', 0.5], ['D4', 0.5]], [['C4', 2], ['A3', 1], ['C4', 1]], [['E4', 1.5], ['D4', 0.5], ['C4', 2]],
  [['D4', 2], ['F4', 1], ['A4', 1]], [['Bb4', 2], ['A4', 1], ['F4', 1]], [['G4', 1.5], ['A4', 0.5], ['Bb4', 1], ['G4', 1]], [['A4', 2], ['E4', 1], ['C#4', 1]]];
const octava = (nota, k) => nota.replace(/\d$/, d => +d + k);

for (let c = 0; c < COMPASES; c++) {
  const parte = Math.floor(c / 8), t = c * 4, [bajo, notas] = ACORDES[c % 8], raiz = octava(bajo, 1);
  for (const n of notas) seccion(t, 4, hz(n), { ...CUERDAS, vol: CUERDAS.vol * [0.85, 0.9, 1.1][parte] });
  seccion(t, 3.9, hz(bajo), BAJO);
  // Cuerdas marcando el paso: raíz, raíz, quinta... en corcheas; en la última parte, también una octava arriba.
  const quinta = hz(raiz) * 1.5;
  [1, 1, 1.5, 1, 1, 2, 1.5, 1].forEach((g, k) => {
    const f = g === 1.5 ? quinta : hz(raiz) * g, fuerza = k % 4 === 0 ? 1.15 : 0.8;
    seccion(t + k / 2, 0.3, f, { ...GOLPE_CUERDA, vol: GOLPE_CUERDA.vol * fuerza * [0.75, 1, 1][parte] });
    if (parte === 2) seccion(t + k / 2, 0.25, f * 2, { ...GOLPE_CUERDA, pan: 0.35, vol: GOLPE_CUERDA.vol * fuerza * 0.55 });
  });
  if (parte > 0) {
    let x = t;
    for (const [n, d] of TEMA[c % 8]) {
      seccion(x, d * 0.95, hz(n), TROMPA);
      if (parte === 2) { seccion(x, d * 0.95, hz(octava(n, 1)), TROMPETA); seccion(x, d * 0.95, hz(octava(n, -1)), { ...TROMPA, pan: -0.3, vol: 0.13 }); }
      x += d;
    }
  }
  // Tambores: pocos al principio, marcha completa al final.
  tambor(t, 0.55); if (parte > 0 || c % 2) tambor(t + 2, 0.42, 1.12);
  if (parte > 0) { tambor(t + 1.5, 0.26, 1.25); tambor(t + 3, 0.34, 1.12); tambor(t + 3.5, 0.3, 1.25); }
  if (parte === 2) { tambor(t + 1, 0.3, 1.12); tambor(t + 2.75, 0.24, 1.4); }
  if (parte > 0) for (const [x, v] of [[0, 0.5], [0.75, 0.2], [1, 0.42], [1.5, 0.2], [1.75, 0.2], [2, 0.5], [2.75, 0.2], [3, 0.42], [3.25, 0.22], [3.5, 0.28], [3.75, 0.34]]) caja(t + x, v * [0, 0.2, 0.28][parte]);
  if (c % 8 === 7) { for (let k = 0; k < 8; k++) tambor(t + 2 + k / 4, 0.14 + k * 0.03, 1.4 - k * 0.04); platillo(t + 4, 0.5, true); }
}
platillo(32, 0.4, false); platillo(64, 0.5, false);

// Sala grande: ocho ecos cruzados. Se da una vuelta en vacío para que el final suene ya al empezar.
const largos = [1557, 1693, 1861, 2053, 2251, 2423, 2647, 2857], lineas = largos.map(l => new Float64Array(l)), pos = largos.map(() => 0), suave = largos.map(() => 0);
const salida = [new Float64Array(N), new Float64Array(N)];
for (let vuelta = 0; vuelta < 2; vuelta++) for (let i = 0; i < N; i++) {
  const y = lineas.map((l, k) => l[pos[k]]), media = y.reduce((a, b) => a + b) / 4; let z = 0, d = 0;
  for (let k = 0; k < 8; k++) {
    suave[k] += 0.42 * (y[k] - media - suave[k]);
    lineas[k][pos[k]] = envio[k % 2][i] * 0.35 + suave[k] * 10 ** (-3 * largos[k] / FS / 2.4); pos[k] = (pos[k] + 1) % largos[k];
    if (k % 2) d += y[k]; else z += y[k];
  }
  if (vuelta) { salida[0][i] = seco[0][i] + z * 0.8; salida[1][i] = seco[1][i] + d * 0.8; }
}

let pico = 0;
for (const canal of salida) for (let i = 0; i < N; i++) { canal[i] = Math.tanh(canal[i] * 1.1); pico = Math.max(pico, Math.abs(canal[i])); }
const d = Buffer.alloc(44 + N * 4);
d.write('RIFF', 0); d.writeUInt32LE(36 + N * 4, 4); d.write('WAVEfmt ', 8); d.writeUInt32LE(16, 16); d.writeUInt16LE(1, 20); d.writeUInt16LE(2, 22);
d.writeUInt32LE(FS, 24); d.writeUInt32LE(FS * 4, 28); d.writeUInt16LE(4, 32); d.writeUInt16LE(16, 34); d.write('data', 36); d.writeUInt32LE(N * 4, 40);
for (let i = 0; i < N; i++) { d.writeInt16LE(Math.round(salida[0][i] / pico * 29000), 44 + i * 4); d.writeInt16LE(Math.round(salida[1][i] / pico * 29000), 46 + i * 4); }
fs.writeFileSync(process.argv[2], d);
console.log((N / FS).toFixed(2) + ' s');
