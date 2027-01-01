// Crea los sonidos de las armas a partir de grabaciones reales de dominio público (CC0).
// Uso: node sonidos-armas.js <carpeta con las grabaciones> <carpeta de salida>
// Necesita ffmpeg. El origen de cada grabación está en Assets/Resources/Sonidos/LEEME.txt.
const { execFileSync } = require('child_process');
const path = require('path');

const [, , ORIGEN, SALIDA] = process.argv;
const HZ = 44100;
const LIB = 'disparos/x/Prepared SFX Library/';
const SHELLS = 'rec_cartuchos/x/ShotgunSounds/';
const cache = {};

function leer(archivo) {
  return cache[archivo] ??= (() => {
    const crudo = execFileSync('ffmpeg', ['-v', 'error', '-i', path.join(ORIGEN, archivo),
      '-af', 'highpass=f=60', '-ac', '1', '-ar', String(HZ), '-f', 'f32le', '-'], { maxBuffer: 1 << 30 });
    return new Float32Array(crudo.buffer, crudo.byteOffset, crudo.length / 4);
  })();
}

/** Trozo de una grabación, entre dos segundos. Con tono 0.9 suena más grave y dura más. */
function trozo(archivo, desde, hasta, tono = 1) {
  const x = leer(archivo);
  const n = Math.floor((hasta - desde) * HZ / tono);
  const y = new Float32Array(n);
  for (let i = 0; i < n; i++) {
    const p = desde * HZ + i * tono, k = Math.floor(p);
    y[i] = (x[k] ?? 0) + ((x[k + 1] ?? 0) - (x[k] ?? 0)) * (p - k);
  }
  const pico = y.reduce((m, v) => Math.max(m, Math.abs(v)), 1e-9);
  // Entrada y salida suaves, para que no se oiga el corte.
  const entra = 0.002 * HZ, sale = Math.min(0.25 * n, 0.12 * HZ);
  return y.map((v, i) => v / pico * Math.min(1, i / entra, (n - i) / sale));
}

function mezclar(segundos, pistas) {
  const y = new Float32Array(Math.floor(segundos * HZ));
  for (const [inicio, volumen, x] of pistas) {
    const d = Math.floor(inicio * HZ);
    for (let i = 0; i < x.length && d + i < y.length; i++)
      y[d + i] += x[i] * volumen;
  }
  const fin = 0.05 * HZ;
  for (let i = 0; i < fin; i++)
    y[y.length - 1 - i] *= i / fin;
  return y;
}

// Un disparo real es un pico brevísimo: por el altavoz de un teléfono sonaría flojo.
// Se comprime como en los juegos, lo justo para que el primer tercio de segundo tenga la fuerza pedida.
function comprimir(x, fuerza) {
  const n = Math.min(x.length, Math.floor(0.33 * HZ));
  for (let empuje = 1; ; empuje *= 1.15) {
    const y = x.map(v => Math.tanh(v * empuje));
    const pico = y.reduce((m, v) => Math.max(m, Math.abs(v)), 0);
    const media = Math.sqrt(y.subarray(0, n).reduce((s, v) => s + v * v, 0) / n) / pico;
    if (media >= fuerza || empuje > 60)
      return y.map(v => v / pico * 0.95);
  }
}

function guardar(nombre, x) {
  const crudo = Buffer.alloc(x.length * 2);
  x.forEach((v, i) => crudo.writeInt16LE(Math.round(Math.max(-1, Math.min(1, v)) * 32767), i * 2));
  execFileSync('ffmpeg', ['-v', 'error', '-y', '-f', 's16le', '-ar', String(HZ), '-ac', '1', '-i', '-',
    '-bitexact', path.join(SALIDA, nombre + '.wav')], { input: crudo });
}

// Cada disparo mezcla una toma cercana, que da el golpe, y otra más lejana, que da el eco.
const disparo = (segundos, fuerza, cerca, lejos, volumenLejos) => comprimir(mezclar(segundos,
  [[0, 1, trozo(...cerca)], [0.004, volumenLejos, trozo(...lejos)]]), fuerza);

guardar('disparo_ak47', disparo(1.1, 0.31,
  [LIB + 'AK-47/C_28P.wav', 6.015, 7.1], [LIB + 'AK-47/C_31P.wav', 4.405, 5.5], 0.3));
guardar('disparo_m4', disparo(1.0, 0.29,
  [LIB + 'AR-15/D_32P.wav', 5.635, 6.7], [LIB + 'AR-15/D_24P.wav', 3.905, 5], 0.3));
guardar('disparo_uzi', disparo(0.7, 0.23,
  [LIB + 'Carl Gustav M45/G_31P.wav', 3.495, 4.3, 1.08], [LIB + 'Carl Gustav M45/G_20P.wav', 5.255, 6, 1.08], 0.22));
guardar('disparo_rifle', disparo(1.2, 0.4,
  [LIB + 'Tikka/W_29P.wav', 0.565, 1.8, 0.96], [LIB + 'Tikka/W_24P.wav', 0.745, 2, 0.96], 0.9));
guardar('disparo_escorpion', disparo(0.6, 0.22,
  [LIB + 'PPSh/P_22P.wav', 1.138, 1.9, 1.22], [LIB + 'PPSh/P_16P.wav', 0.286, 1, 1.22], 0.2));
guardar('disparo_aguila', disparo(1.2, 0.37,
  [LIB + '1911/A_42P.wav', 0.935, 2.1, 0.8], [LIB + '1911/A_34P.wav', 1.536, 2.8, 0.8], 0.5));
guardar('disparo_francotirador', disparo(1.9, 0.42,
  [LIB + 'Mosin Nagant/M_26P.wav', 1.13, 2.9, 0.78], [LIB + 'Mosin Nagant/M_21P.wav', 1.028, 2.9, 0.78], 0.9));
guardar('disparo_vector', disparo(0.6, 0.23,
  [LIB + '1911/A_42P.wav', 4.994, 5.7, 1.16], [LIB + '1911/A_34P.wav', 6.648, 7.4, 1.16], 0.2));
guardar('disparo_mp5', disparo(0.6, 0.22,
  [LIB + 'PPSh/P_18P.wav', 1.223, 2, 0.98], [LIB + 'PPSh/P_30P.wav', 0.961, 1.8, 0.98], 0.2));
guardar('disparo_scar', disparo(1.1, 0.33,
  [LIB + 'SKS/U_14P.wav', 3.569, 4.7, 0.92], [LIB + 'SKS/U_19P.wav', 2.607, 3.8, 0.92], 0.35));
guardar('disparo_aug', disparo(1.0, 0.27,
  [LIB + 'AR-15/D_32P.wav', 5.635, 6.7, 1.12], [LIB + 'AR-15/D_24P.wav', 3.905, 5, 1.12], 0.25));
guardar('disparo_tactico', disparo(1.4, 0.37,
  [LIB + 'SKS/U_14P.wav', 6.747, 8.1, 0.78], [LIB + 'SKS/U_19P.wav', 8.008, 9.4, 0.78], 0.6));
guardar('disparo_awp', disparo(1.9, 0.42,
  [LIB + 'Tikka/W_29P.wav', 5.657, 7.4, 0.8], [LIB + 'Tikka/W_24P.wav', 5.369, 7.1, 0.8], 1));
// El más grande: un golpe grave debajo del disparo.
const retumbo = Float32Array.from({ length: 0.9 * HZ }, (_, i) => Math.sin(2 * Math.PI * (38 * i / HZ + 9 * (1 - Math.exp(-i / HZ * 14)) / 14)) * Math.exp(-i / HZ * 6));
guardar('disparo_pesado', comprimir(mezclar(2.3, [
  [0, 1, trozo(LIB + 'Mosin Nagant/M_26P.wav', 6.097, 7.9, 0.62)], [0.004, 1, trozo(LIB + 'Mosin Nagant/M_21P.wav', 5.012, 6.8, 0.62)], [0, 0.55, retumbo]]), 0.46));
// Con silenciador: solo queda el soplido, sin el chasquido agudo ni el eco.
const apagado = (x, corte) => { const a = 1 - Math.exp(-2 * Math.PI * corte / HZ); let y = 0, z = 0; return x.map(v => (z += a * ((y += a * (v - y)) - z))); };
guardar('disparo_silencioso', mezclar(0.45, [
  [0, 0.5, comprimir(apagado(trozo(LIB + 'Savage 10 .300 Blackout/T_27P.wav', 0.944, 1.4, 1.1), 1500).map((v, i) => v * Math.exp(-i / HZ * 16)), 0.3)],
  [0.03, 0.1, trozo('rec_pistola/a.wav', 1.2, 1.56, 1.5)]]));
// La corredera se monta justo después: el juego la mueve entre 0,30 y 0,60 s.
const corredera = tono => trozo('rec_corredera/a.wav', 0.06, 0.47, tono);
guardar('disparo_escopeta', mezclar(1.3, [
  [0, 1, disparo(1.3, 0.36, [LIB + 'Nova/O_21P.wav', 0.425, 1.8, 0.94], [LIB + 'Nova/O_17P.wav', 3.695, 5, 0.94], 0.4)],
  [0.3, 0.3, corredera(1.1)]]));

// Recargas. El juego saca el cargador al 14-34 % del tiempo, mete el nuevo al 42-60 % y monta el arma al 74-90 %.
const saca = tono => trozo('rec_asalto/a.wav', 0.06, 0.5, tono);
const mete = tono => trozo('rec_real/a.wav', 0.58, 0.95, tono);
const monta = tono => trozo('rec_asalto/a.wav', 1.04, 1.5, tono);
// Van más flojas que los disparos, y acaban justo cuando el arma ya puede disparar.
const recarga = (segundos, tonoSaca, tonoMete, sonidoMonta) => mezclar(segundos, [
  [segundos * 0.12, 0.3, saca(tonoSaca)],
  [segundos * 0.6 - 0.12 / tonoMete, 0.4, mete(tonoMete)],
  [segundos * 0.74, 0.42, sonidoMonta]]);

guardar('recarga_rifle', recarga(1.5, 0.88, 0.82, monta(0.86)));
guardar('recarga_m4', recarga(1.5, 1.05, 1.0, monta(1.08)));
guardar('recarga_ak47', recarga(1.8, 0.8, 0.88, corredera(0.92)));
guardar('recarga_uzi', recarga(1.3, 1.2, 1.15, trozo('rec_pistola/a.wav', 1.2, 1.56, 1.12)));
guardar('recarga_escorpion', recarga(1.2, 1.3, 1.24, trozo('rec_pistola/a.wav', 1.2, 1.56, 1.22)));
guardar('recarga_aguila', recarga(1.6, 0.98, 0.92, trozo('rec_pistola/a.wav', 1.2, 1.56, 0.86)));
guardar('recarga_francotirador', recarga(2.6, 0.78, 0.76, corredera(0.8)));
guardar('recarga_vector', recarga(1.4, 1.14, 1.05, trozo('rec_pistola/a.wav', 1.2, 1.56, 1.04)));
guardar('recarga_mp5', recarga(1.4, 1.1, 1.08, monta(1.16)));
guardar('recarga_scar', recarga(1.7, 0.9, 0.92, monta(0.93)));
guardar('recarga_aug', recarga(1.8, 0.96, 0.9, monta(1)));
guardar('recarga_silencioso', recarga(1.5, 1, 0.97, monta(1.12)));
guardar('recarga_tactico', recarga(2.2, 0.86, 0.84, monta(0.82)));
guardar('recarga_awp', recarga(2.8, 0.8, 0.8, corredera(0.86)));
guardar('recarga_pesado', recarga(3.2, 0.66, 0.66, corredera(0.68)));
// Tres cartuchos y corredera.
const cartucho = n => trozo(SHELLS + '4 Shell Reload.mp3', [0.08, 1.12, 2.32][n], [0.56, 1.62, 2.8][n], 1.1);
guardar('recarga_escopeta', mezclar(2.4, [
  [0.18, 0.3, cartucho(0)], [0.7, 0.3, cartucho(1)], [1.22, 0.3, cartucho(2)],
  [1.8, 0.4, trozo(SHELLS + 'Rack.mp3', 0.58, 1.05)]]));
