// Crea los sonidos de las armas por síntesis (no usa grabaciones de nadie).
// Uso: node Herramientas/sonidos-armas.js   -> Assets/Resources/Sonidos/*.wav
const fs = require('fs'), path = require('path');
const FS = 44100, SALIDA = path.join(__dirname, '..', 'Assets', 'Resources', 'Sonidos');

let semilla = 1;
const azar = () => (semilla = (semilla * 16807) % 2147483647) / 2147483647;
const ruido = () => azar() * 2 - 1;
const buffer = s => new Float64Array(Math.ceil(s * FS));

// Filtro de dos polos (RBJ).
function filtro(tipo, f, q = 0.707) {
  let b0, b1, b2, a1, a2, x1 = 0, x2 = 0, y1 = 0, y2 = 0;
  const afinar = f => {
    const w = 2 * Math.PI * Math.min(f, FS * 0.45) / FS, c = Math.cos(w), al = Math.sin(w) / (2 * q), a0 = 1 + al;
    [b0, b1, b2] = tipo === 'bajo' ? [(1 - c) / 2, 1 - c, (1 - c) / 2] : tipo === 'alto' ? [(1 + c) / 2, -1 - c, (1 + c) / 2] : [al, 0, -al];
    b0 /= a0; b1 /= a0; b2 /= a0; a1 = -2 * c / a0; a2 = (1 - al) / a0;
  };
  afinar(f);
  const pasar = x => { const y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; };
  pasar.afinar = afinar;
  return pasar;
}

// Golpe metálico: varias resonancias que no son múltiplos entre sí y un chasquido.
function metal(b, t, tonos, vol, apagado = 0.012) {
  const chasquido = filtro('alto', 2500), modos = tonos.map(f => [f * (0.98 + 0.04 * azar()), azar() * 6.28, apagado * (0.6 + azar())]);
  for (let i = Math.floor(t * FS), n = 0; i < b.length && n < FS * 0.25; i++, n++) {
    const s = n / FS;
    let v = chasquido(ruido()) * Math.exp(-s / 0.0025) * 0.9;
    for (const [f, fase, tau] of modos) v += Math.sin(6.2832 * f * s + fase) * Math.exp(-s / tau) / modos.length * 1.6;
    b[i] += v * vol * Math.min(1, s * 4000);
  }
}

// Roce de piezas al deslizarse.
function roce(b, t, dura, f, vol) {
  const paso = filtro('banda', f, 1.2);
  for (let i = Math.floor(t * FS), n = 0, total = dura * FS; n < total && i < b.length; i++, n++)
    b[i] += paso(ruido()) * vol * Math.sin(Math.PI * n / total) * (0.7 + 0.3 * Math.sin(n / FS * 6.28 * 70));
}

function disparo(a) {
  semilla = a.semilla;
  const b = buffer(a.dura), n = b.length;
  // Onda de la explosión: sube de golpe, baja por debajo de cero y vuelve.
  for (let i = 0; i < n; i++) { const t = i / FS / a.onda; if (t > 9) break; b[i] += (1 - t) * Math.exp(-0.9 * t) * 1.3; }
  // Gas saliendo: ruido que se vuelve grave al apagarse.
  const agudo = filtro('bajo', a.brillo), corte = filtro('alto', a.cuerpo);
  for (let i = 0; i < n; i++) {
    const s = i / FS;
    if (i % 32 === 0) agudo.afinar(Math.max(a.cuerpo * 2, a.brillo * Math.exp(-s / (a.gas * 1.6))));
    b[i] += corte(agudo(ruido())) * (Math.exp(-s / a.gas) * 1.5 + Math.exp(-s / (a.gas * 4)) * 0.5) * a.fuerzaGas;
  }
  // Golpe grave que se nota en el pecho: un tono muy breve y, sobre todo, ruido grave.
  let fase = 0;
  const retumbo = filtro('banda', a.grave[0] * 2.2, 0.8);
  for (let i = 0; i < n; i++) {
    const s = i / FS, f = a.grave[1] + (a.grave[0] - a.grave[1]) * Math.exp(-s / 0.03);
    fase += 6.2832 * f / FS;
    b[i] += (Math.sin(fase) * Math.exp(-s / (a.golpe * 0.45)) * 0.55 + retumbo(ruido()) * Math.exp(-s / a.golpe) * 3.2) * a.fuerzaGolpe * Math.min(1, s * 900);
  }
  // Saturación, como la que sufre un micrófono cerca de un arma.
  for (let i = 0; i < n; i++) b[i] = Math.tanh(b[i] * a.empuje);
  // Rebotes cercanos y eco final.
  const seco = Float64Array.from(b);
  for (let k = 0; k < 14; k++) {
    const retraso = Math.floor((0.007 + 0.1 * azar() * a.sala) * FS), g = 0.3 * a.sala * Math.exp(-retraso / FS / 0.05) * (azar() < 0.5 ? -1 : 1), suave = filtro('bajo', 2600);
    for (let i = retraso; i < n; i++) b[i] += suave(seco[i - retraso]) * g;
  }
  const cola = filtro('bajo', 3000), sinGraves = filtro('alto', 110);
  for (let i = 0; i < n; i++) {
    const s = i / FS;
    if (i % 64 === 0) cola.afinar(500 + 2600 * Math.exp(-s / (a.eco * 0.7)));
    b[i] += sinGraves(cola(ruido())) * 3.4 * a.fuerzaEco * Math.min(1, s / 0.012) * Math.exp(-s / a.eco);
  }
  for (const [t, tonos, vol, tau] of a.piezas) metal(b, t, tonos, vol, tau);
  (a.extra || (() => {}))(b);
  return b;
}

const recarga = (dura, s, hacer) => { semilla = s; const b = buffer(dura); hacer(b); return b; };

const sonidos = {
  // Equilibrado: el que oye todo el mundo al empezar.
  disparo_rifle: disparo({ semilla: 11, dura: 0.5, onda: 0.0008, brillo: 7000, cuerpo: 450, gas: 0.016, fuerzaGas: 1, grave: [150, 65], golpe: 0.045, fuerzaGolpe: 0.8, empuje: 1.7, sala: 0.8, eco: 0.1, fuerzaEco: 0.2, piezas: [[0.045, [1900, 3100, 4300], 0.07, 0.008]] }),
  // 9 mm: seco y corto, con el cerrojo pesado muy presente.
  disparo_uzi: disparo({ semilla: 23, dura: 0.34, onda: 0.00055, brillo: 6000, cuerpo: 750, gas: 0.009, fuerzaGas: 0.95, grave: [230, 120], golpe: 0.022, fuerzaGolpe: 0.55, empuje: 1.5, sala: 0.5, eco: 0.055, fuerzaEco: 0.13, piezas: [[0.022, [1250, 2050, 3350], 0.2, 0.009], [0.052, [980, 1720, 2900], 0.16, 0.01]] }),
  // 5,56: chasquido agudo y el muelle de la culata zumbando.
  disparo_m4: disparo({ semilla: 37, dura: 0.6, onda: 0.00045, brillo: 12500, cuerpo: 900, gas: 0.013, fuerzaGas: 1.25, grave: [170, 85], golpe: 0.03, fuerzaGolpe: 0.5, empuje: 2, sala: 0.8, eco: 0.13, fuerzaEco: 0.2, piezas: [[0.05, [2350, 3720, 5180, 6900], 0.1, 0.028]] }),
  // 7,62: más grave y pesado, con el golpe del cerrojo.
  disparo_ak47: disparo({ semilla: 41, dura: 0.8, onda: 0.0012, brillo: 5200, cuerpo: 240, gas: 0.024, fuerzaGas: 1.15, grave: [125, 48], golpe: 0.085, fuerzaGolpe: 1.25, empuje: 2.2, sala: 1, eco: 0.17, fuerzaEco: 0.26, piezas: [[0.055, [820, 1480, 2350], 0.17, 0.013], [0.09, [700, 1310, 2100], 0.1, 0.012]] }),
  // Calibre 12: estampido largo y grave; después, la corredera "chac-chac".
  disparo_escopeta: disparo({ semilla: 59, dura: 1.3, onda: 0.0024, brillo: 3800, cuerpo: 110, gas: 0.05, fuerzaGas: 1.35, grave: [95, 36], golpe: 0.17, fuerzaGolpe: 1.6, empuje: 2.4, sala: 1.2, eco: 0.3, fuerzaEco: 0.34, piezas: [],
    extra: b => { roce(b, 0.4, 0.07, 1500, 0.22); metal(b, 0.46, [640, 1180, 1990, 3050], 0.36, 0.016); roce(b, 0.56, 0.07, 1900, 0.2); metal(b, 0.63, [760, 1420, 2260, 3600], 0.44, 0.015); } }),

  recarga_rifle: recarga(1.45, 3, b => { metal(b, 0.12, [1500, 2600, 3900], 0.3); roce(b, 0.16, 0.16, 1700, 0.14); roce(b, 0.7, 0.13, 1500, 0.16); metal(b, 0.84, [900, 1700, 2900], 0.5, 0.014); roce(b, 1.12, 0.07, 2300, 0.18); metal(b, 1.24, [1400, 2500, 3700], 0.55, 0.013); }),
  recarga_uzi: recarga(1.25, 5, b => { metal(b, 0.1, [1900, 3000, 4600], 0.26, 0.008); roce(b, 0.13, 0.12, 2300, 0.12); roce(b, 0.58, 0.1, 2100, 0.14); metal(b, 0.7, [1250, 2150, 3400], 0.46, 0.01); roce(b, 0.94, 0.05, 2700, 0.18); metal(b, 1.0, [1500, 2450, 4000], 0.4, 0.009); metal(b, 1.09, [1100, 1900, 3300], 0.5, 0.01); }),
  recarga_m4: recarga(1.45, 7, b => { metal(b, 0.1, [2400, 3600, 5200], 0.26, 0.009); roce(b, 0.14, 0.14, 2500, 0.1); roce(b, 0.72, 0.1, 2200, 0.13); metal(b, 0.83, [1600, 2700, 4200], 0.44, 0.011); metal(b, 1.18, [2100, 3300, 4900], 0.62, 0.02); }),
  recarga_ak47: recarga(1.75, 9, b => { metal(b, 0.14, [900, 1700, 2600], 0.4, 0.013); roce(b, 0.18, 0.18, 1200, 0.16); roce(b, 0.84, 0.14, 1100, 0.18); metal(b, 0.99, [620, 1150, 2050], 0.62, 0.017); roce(b, 1.32, 0.09, 1700, 0.24); metal(b, 1.41, [1000, 1800, 2700], 0.5, 0.013); metal(b, 1.55, [720, 1350, 2300], 0.68, 0.016); }),
  // Mete cartuchos de uno en uno y acciona la corredera.
  recarga_escopeta: recarga(2.35, 13, b => { for (let k = 0; k < 5; k++) { const t = 0.12 + k * 0.31; roce(b, t, 0.08, 1300, 0.16); metal(b, t + 0.09, [1050, 1900, 2900], 0.34, 0.009); } roce(b, 1.82, 0.08, 1500, 0.24); metal(b, 1.89, [640, 1180, 1990], 0.5, 0.016); roce(b, 2.0, 0.08, 1900, 0.22); metal(b, 2.08, [760, 1420, 2260, 3600], 0.62, 0.015); }),
};

const picos = { disparo_uzi: 0.72, disparo_rifle: 0.8, disparo_m4: 0.85, disparo_ak47: 0.92, disparo_escopeta: 0.97 };
fs.mkdirSync(SALIDA, { recursive: true });
for (const [nombre, b] of Object.entries(sonidos)) {
  const continua = filtro('alto', 28);
  let pico = 0;
  for (let i = 0; i < b.length; i++) { b[i] = continua(b[i]) * Math.min(1, (b.length - i) / (FS * 0.03)); pico = Math.max(pico, Math.abs(b[i])); }
  const g = (picos[nombre] || 0.5) / pico, d = Buffer.alloc(44 + b.length * 2);
  d.write('RIFF', 0); d.writeUInt32LE(36 + b.length * 2, 4); d.write('WAVEfmt ', 8); d.writeUInt32LE(16, 16); d.writeUInt16LE(1, 20); d.writeUInt16LE(1, 22);
  d.writeUInt32LE(FS, 24); d.writeUInt32LE(FS * 2, 28); d.writeUInt16LE(2, 32); d.writeUInt16LE(16, 34); d.write('data', 36); d.writeUInt32LE(b.length * 2, 40);
  for (let i = 0; i < b.length; i++) d.writeInt16LE(Math.round(b[i] * g * 32767), 44 + i * 2);
  fs.writeFileSync(path.join(SALIDA, nombre + '.wav'), d);
  console.log(nombre, (b.length / FS).toFixed(2) + ' s');
}
