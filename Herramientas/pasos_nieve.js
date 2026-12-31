// Pisadas en la nieve: el crujido de muchos granos que se aplastan, sobre un golpe sordo. Hechas aquí, sin grabaciones.
// node Herramientas/pasos_nieve.js <carpeta>
const fs = require('fs');
const ritmo = 22050, largo = Math.round(ritmo * 0.36);
for (let cual = 1; cual <= 4; cual++) {
  let semilla = cual * 7919;
  const azar = () => ((semilla = (semilla * 1103515245 + 12345) % 2147483648) / 2147483648);
  const x = new Float64Array(largo);
  // Granos: chasquidos cortos, cada uno con su tono. Primero apoya el talón y después empuja la punta.
  const partes = [[0.012, 0.11, 1], [0.13 + 0.02 * azar(), 0.13, 0.62]];
  for (const [desde, dura, fuerza] of partes)
    for (let g = 0; g < 150; g++) {
      const t = Math.pow(azar(), 1.25), inicio = Math.floor((desde + t * dura) * ritmo);
      const tono = 900 + 3300 * azar() * azar(), cae = 0.0016 + 0.0035 * azar(), a = fuerza * (0.25 + 0.75 * azar()) * Math.pow(1 - t, 0.6) * Math.min(1, t * 9 + 0.25);
      let filtro = 0;
      for (let i = 0; i < ritmo * cae * 6 && inicio + i < largo; i++) {
        const s = i / ritmo;
        filtro += 0.45 * (azar() * 2 - 1 - filtro);
        x[inicio + i] += a * Math.exp(-s / cae) * (0.6 * filtro + 0.4 * Math.sin(6.2832 * tono * s + g));
      }
    }
  // El peso del cuerpo.
  for (let i = 0; i < largo; i++) {
    const s = i / ritmo;
    x[i] = x[i] * 0.34 + 0.5 * Math.exp(-s / 0.035) * Math.min(1, s * 220) * Math.sin(6.2832 * (105 - 160 * s) * s);
  }
  // Más mullido: un filtro suave, y al nivel de los demás pasos.
  let y = 0, tope = 0;
  for (let i = 0; i < largo; i++) { y += 0.62 * (x[i] - y); x[i] = y * Math.min(1, (largo - i) / 900); tope = Math.max(tope, Math.abs(x[i])); }
  const b = Buffer.alloc(44 + largo * 2);
  b.write('RIFF', 0); b.writeUInt32LE(36 + largo * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22);
  b.writeUInt32LE(ritmo, 24); b.writeUInt32LE(ritmo * 2, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(largo * 2, 40);
  for (let i = 0; i < largo; i++) b.writeInt16LE(Math.round(x[i] / tope * 0.72 * 32767), 44 + i * 2);
  fs.writeFileSync(`${process.argv[2]}/paso_nieve_${cual}.wav`, b);
}
