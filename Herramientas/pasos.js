// Fabrica las pisadas de los mapas desde cero, sin grabaciones: golpe del talón, roce de la suela y apoyo de la punta.
// Uso: node pasos.js <carpeta de salida>
const fs = require('fs');
const path = require('path');

const HZ = 22050;
const VARIANTES = 4;

// Siempre los mismos números, para que al repetirlo salga lo mismo.
let semilla = 20261228;
const azar = () => ((semilla = (semilla * 1103515245 + 12345) & 0x7fffffff) / 0x7fffffff);
const entre = (a, b) => a + (b - a) * azar();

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

const vacio = (segundos) => new Float32Array(Math.floor(segundos * HZ));
const ruido = (segundos, forma) => vacio(segundos).map((_, i) => (azar() * 2 - 1) * forma(i / HZ));
const cae = (t, segundos) => Math.exp(-t / segundos);

function sumar(destino, x, inicio, volumen) {
  const d = Math.floor(inicio * HZ);
  const pico = x.reduce((m, v) => Math.max(m, Math.abs(v)), 1e-9);
  for (let i = 0; i < x.length && d + i < destino.length; i++) destino[d + i] += x[i] / pico * volumen;
}

/** Golpe sordo que baja de tono. */
const golpe = (hz, segundos) => {
  let fase = 0;
  return vacio(segundos * 6).map((_, i) => {
    const t = i / HZ;
    fase += 2 * Math.PI * hz * (1 + 0.7 * cae(t, 0.012)) / HZ;
    return Math.sin(fase) * cae(t, segundos) * Math.min(1, t / 0.0015);
  });
};

/** Muchos granos sueltos que crujen a la vez. */
function granos(segundos, cuantos, hz) {
  const y = vacio(segundos);
  for (let g = 0; g < cuantos; g++) {
    // Más al pisar y menos al final.
    const t = segundos * 0.85 * Math.pow(azar(), 1.6);
    const grano = banda(ruido(0.008, (u) => cae(u, 0.0014)), hz * entre(0.55, 1.7), 1.2);
    sumar(y, grano, t, Math.pow(azar(), 2.2) * (1 - 0.6 * t / segundos));
  }
  return y;
}

const suelos = {
  // Losas con tierra: seco, con un poco de arenilla.
  piedra: (y) => {
    const punta = entre(0.065, 0.085);
    sumar(y, golpe(entre(82, 98), 0.022), 0, 0.85);
    sumar(y, banda(ruido(0.06, (t) => cae(t, 0.007)), entre(1500, 2100), 1.6), 0, 0.5);
    sumar(y, golpe(entre(105, 125), 0.014), punta, 0.35);
    sumar(y, banda(ruido(0.05, (t) => cae(t, 0.006)), entre(2100, 2900), 1.5), punta, 0.26);
    sumar(y, granos(0.16, 34, 2600), 0.01, 0.2);
  },
  // Muelle: más duro y con el eco corto de los contenedores.
  cemento: (y) => {
    const punta = entre(0.06, 0.08);
    sumar(y, golpe(entre(100, 120), 0.018), 0, 0.75);
    sumar(y, banda(ruido(0.05, (t) => cae(t, 0.0045)), entre(2300, 3100), 1.4), 0, 0.62);
    sumar(y, banda(ruido(0.05, (t) => cae(t, 0.004)), entre(2900, 3700), 1.3), punta, 0.34);
    sumar(y, banda(ruido(0.09, (t) => Math.sin(Math.PI * Math.min(1, t / 0.08))), 1700, 1.8), 0.02, 0.09);
    for (const [cuando, cuanto] of [[0.031, 0.2], [0.047, 0.15], [0.071, 0.1]]) {
      const d = Math.floor(cuando * HZ);
      for (let i = y.length - 1; i >= d; i--) y[i] += y[i - d] * cuanto;
    }
  },
  // Arena: casi sin golpe, el pie se hunde y cruje.
  arena: (y) => {
    sumar(y, golpe(entre(62, 74), 0.03), 0.004, 0.5);
    sumar(y, granos(0.2, 190, 2300), 0, 0.75);
    sumar(y, banda(ruido(0.17, (t) => Math.sin(Math.PI * Math.min(1, t / 0.16)) ** 1.5), entre(1100, 1500), 2.2), 0.01, 0.34);
    sumar(y, granos(0.12, 60, 3000), entre(0.09, 0.11), 0.34);
  }
};

const salida = process.argv[2];
for (const [suelo, pisar] of Object.entries(suelos)) {
  for (let v = 1; v <= VARIANTES; v++) {
    const y = vacio(0.3);
    pisar(y);
    const fin = 0.05 * HZ;
    for (let i = 0; i < fin; i++) y[y.length - 1 - i] *= i / fin;
    const pico = y.reduce((m, x) => Math.max(m, Math.abs(x)), 0);
    const datos = Buffer.alloc(44 + y.length * 2);
    datos.write('RIFF', 0); datos.writeUInt32LE(36 + y.length * 2, 4); datos.write('WAVEfmt ', 8);
    datos.writeUInt32LE(16, 16); datos.writeUInt16LE(1, 20); datos.writeUInt16LE(1, 22);
    datos.writeUInt32LE(HZ, 24); datos.writeUInt32LE(HZ * 2, 28); datos.writeUInt16LE(2, 32); datos.writeUInt16LE(16, 34);
    datos.write('data', 36); datos.writeUInt32LE(y.length * 2, 40);
    y.forEach((x, i) => datos.writeInt16LE(Math.round(x / pico * 0.89 * 32767), 44 + i * 2));
    fs.writeFileSync(path.join(salida, `paso_${suelo}_${v}.wav`), datos);
  }
}
