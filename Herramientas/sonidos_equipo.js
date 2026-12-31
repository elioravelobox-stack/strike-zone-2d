// Fabrica desde cero, sin grabaciones, los sonidos de las granadas y de las armas del piso.
// Uso: node sonidos_equipo.js <carpeta de salida>
const fs = require('fs');
const path = require('path');

const HZ = 22050;
let semilla = 20261230;
const azar = () => ((semilla = (semilla * 1103515245 + 12345) & 0x7fffffff) / 0x7fffffff);
const entre = (a, b) => a + (b - a) * azar();
const cae = (t, segundos) => Math.exp(-t / segundos);
const vacio = (segundos) => new Float32Array(Math.floor(segundos * HZ));
const ruido = (segundos, forma) => vacio(segundos).map((_, i) => (azar() * 2 - 1) * forma(i / HZ));

/** Deja pasar solo las frecuencias alrededor de una. */
function banda(x, centro, ancho) {
  const w = 2 * Math.PI * centro / HZ, alfa = Math.sin(w) * Math.sinh(Math.LN2 / 2 * ancho * w / Math.sin(w));
  const [b0, a0, a1, a2] = [alfa, 1 + alfa, -2 * Math.cos(w), 1 - alfa];
  let [x1, x2, y1, y2] = [0, 0, 0, 0];
  return x.map((v) => {
    const y = (b0 * v - b0 * x2 - a1 * y1 - a2 * y2) / a0;
    [x2, x1, y2, y1] = [x1, v, y1, y];
    return y;
  });
}

/** Quita lo agudo, con un corte que baja con el tiempo: así se apaga un estampido. */
function apagar(x, desde, hasta, segundos) {
  let a = 0, b = 0;
  return x.map((v, i) => {
    const k = 1 - Math.exp(-2 * Math.PI * (hasta + (desde - hasta) * cae(i / HZ, segundos)) / HZ);
    a += (v - a) * k;
    b += (a - b) * k;
    return b;
  });
}

function sumar(destino, x, inicio, volumen) {
  const d = Math.floor(inicio * HZ);
  const pico = x.reduce((m, v) => Math.max(m, Math.abs(v)), 1e-9);
  for (let i = 0; i < x.length && d + i < destino.length; i++) destino[d + i] += x[i] / pico * volumen;
}

/** Golpe que baja de tono. */
const golpe = (hz, segundos, baja = 0.7, rapido = 0.012) => {
  let fase = 0;
  return vacio(segundos * 6).map((_, i) => {
    const t = i / HZ;
    fase += 2 * Math.PI * hz * (1 + baja * cae(t, rapido)) / HZ;
    return Math.sin(fase) * cae(t, segundos) * Math.min(1, t / 0.0015);
  });
};

/** Pieza de metal que suena al chocar: varios tonos que no encajan entre sí. */
const metal = (hz, segundos) => {
  const tonos = [1, 2.31, 3.17, 4.52, 6.08].map((n) => [hz * n * entre(0.98, 1.02), segundos / (0.7 + n * 0.45), 1 / n]);
  return vacio(segundos * 5).map((_, i) => tonos.reduce((s, [f, d, v]) => s + (f < HZ * 0.46 ? Math.sin(2 * Math.PI * f * i / HZ) * cae(i / HZ, d) * v : 0), 0));
};
const clic = (hz, segundos) => banda(ruido(segundos * 6, (t) => cae(t, segundos)), hz, 1.4);

const sonidos = {
  explosion: () => {
    const y = vacio(2.3);
    sumar(y, ruido(0.05, (t) => cae(t, 0.006)), 0, 0.9);
    sumar(y, apagar(ruido(1.2, (t) => cae(t, 0.16)), 7000, 260, 0.09), 0, 1);
    sumar(y, golpe(46, 0.24, 2.2, 0.05), 0, 1);
    sumar(y, apagar(ruido(2.2, (t) => Math.min(1, t / 0.06) * cae(t, 0.55)), 900, 130, 0.5), 0.03, 0.62);
    // Trozos que caen después.
    for (let i = 0; i < 46; i++) sumar(y, clic(entre(1400, 5200), entre(0.002, 0.007)), 0.25 + 1.5 * Math.pow(azar(), 1.5), 0.13 * azar());
    return y.map((v) => Math.tanh(v * 1.7));
  },
  granada_rebote: () => {
    const y = vacio(0.34);
    sumar(y, metal(910, 0.05), 0, 0.6);
    sumar(y, golpe(170, 0.02), 0, 0.7);
    sumar(y, clic(2600, 0.004), 0, 0.5);
    sumar(y, metal(1240, 0.03), 0.075, 0.12);
    return y;
  },
  granada_anilla: () => {
    const y = vacio(0.5);
    sumar(y, clic(3400, 0.004), 0, 0.5);
    sumar(y, metal(2350, 0.05), 0.004, 0.32);
    sumar(y, banda(ruido(0.07, (t) => Math.sin(Math.PI * Math.min(1, t / 0.07))), 4200, 0.9), 0.07, 0.22);
    sumar(y, metal(3100, 0.07), 0.15, 0.4);
    sumar(y, clic(2100, 0.006), 0.15, 0.6);
    return y;
  },
  arma_recoger: () => {
    const y = vacio(0.62);
    sumar(y, banda(ruido(0.16, (t) => Math.sin(Math.PI * Math.min(1, t / 0.16))), 1300, 1.8), 0, 0.28);
    sumar(y, metal(640, 0.03), 0.1, 0.4);
    sumar(y, golpe(140, 0.02), 0.1, 0.55);
    sumar(y, clic(2500, 0.005), 0.25, 0.75);
    sumar(y, metal(1180, 0.028), 0.25, 0.3);
    sumar(y, clic(3300, 0.004), 0.33, 0.9);
    sumar(y, golpe(210, 0.014), 0.33, 0.4);
    return y;
  },
  arma_cambiar: () => {
    const y = vacio(0.42);
    sumar(y, banda(ruido(0.18, (t) => Math.sin(Math.PI * Math.min(1, t / 0.18)) ** 2), 1700, 1.8), 0, 0.42);
    sumar(y, clic(2800, 0.004), 0.17, 0.7);
    sumar(y, metal(980, 0.022), 0.17, 0.26);
    sumar(y, golpe(180, 0.014), 0.17, 0.4);
    return y;
  }
};

const salida = process.argv[2];
for (const [nombre, hacer] of Object.entries(sonidos)) {
  const y = hacer();
  const fin = Math.floor(0.06 * HZ);
  for (let i = 0; i < fin; i++) y[y.length - 1 - i] *= i / fin;
  const pico = y.reduce((m, x) => Math.max(m, Math.abs(x)), 0);
  const tope = nombre === 'explosion' ? 0.95 : 0.8;
  const datos = Buffer.alloc(44 + y.length * 2);
  datos.write('RIFF', 0); datos.writeUInt32LE(36 + y.length * 2, 4); datos.write('WAVEfmt ', 8);
  datos.writeUInt32LE(16, 16); datos.writeUInt16LE(1, 20); datos.writeUInt16LE(1, 22);
  datos.writeUInt32LE(HZ, 24); datos.writeUInt32LE(HZ * 2, 28); datos.writeUInt16LE(2, 32); datos.writeUInt16LE(16, 34);
  datos.write('data', 36); datos.writeUInt32LE(y.length * 2, 40);
  y.forEach((x, i) => datos.writeInt16LE(Math.round(x / pico * tope * 32767), 44 + i * 2));
  fs.writeFileSync(path.join(salida, `${nombre}.wav`), datos);
}
