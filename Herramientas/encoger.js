// Deja el APK más pequeño sin tocar nada de lo que lleva: vuelve a comprimir cada archivo con Zopfli, comprueba que al
// descomprimirlo sale igual, y lo firma otra vez con la misma clave. Ahorra un 3 %, lo justo para que siga cabiendo en GitHub.
//   node Herramientas/encoger.js Builds/JuegoAR.apk [trabajos a la vez, 4]
const fs = require('fs'), path = require('path'), os = require('os'), zlib = require('zlib'), { spawn, execFileSync } = require('child_process');
const [, , apk, ala = '4'] = process.argv;
const android = 'C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/PlaybackEngines/AndroidPlayer';
const herramientas = android + '/SDK/build-tools/36.0.0', java = android + '/OpenJDK/bin/java.exe';
const temporal = fs.mkdtempSync(path.join(os.tmpdir(), 'encoger-'));

function leer(b) {
  let fin = b.length - 22;
  while (b.readUInt32LE(fin) !== 0x06054b50) fin--;
  const lista = [];
  for (let i = 0, o = b.readUInt32LE(fin + 16); i < b.readUInt16LE(fin + 10); i++) {
    const largo = b.readUInt16LE(o + 28), sitio = b.readUInt32LE(o + 42), dentro = b.readUInt32LE(o + 20);
    const desde = sitio + 30 + b.readUInt16LE(sitio + 26) + b.readUInt16LE(sitio + 28);
    lista.push({ nombre: b.toString('utf8', o + 46, o + 46 + largo), modo: b.readUInt16LE(o + 10), fecha: b.readUInt32LE(o + 12), crc: b.readUInt32LE(o + 16), entero: b.readUInt32LE(o + 24), sitio, datos: b.subarray(desde, desde + dentro) });
    o += 46 + largo + b.readUInt16LE(o + 30) + b.readUInt16LE(o + 32);
  }
  return lista.sort((x, y) => x.sitio - y.sitio);
}

function escribir(archivo, lista) {
  const trozos = [], indice = [];
  let o = 0;
  const pon = b => { trozos.push(b); o += b.length; };
  for (const e of lista) {
    const nombre = Buffer.from(e.nombre), sitio = o;
    // Lo que va sin comprimir se lee directamente del APK: tiene que empezar en múltiplo de 4, y las bibliotecas en página entera.
    const paso = e.modo === 0 ? (e.nombre.endsWith('.so') ? 16384 : 4) : 1;
    const relleno = (paso - (o + 30 + nombre.length) % paso) % paso;
    const c = Buffer.alloc(30);
    c.writeUInt32LE(0x04034b50, 0); c.writeUInt16LE(20, 4); c.writeUInt16LE(0x800, 6); c.writeUInt16LE(e.modo, 8); c.writeUInt32LE(e.fecha, 10);
    c.writeUInt32LE(e.crc, 14); c.writeUInt32LE(e.datos.length, 18); c.writeUInt32LE(e.entero, 22); c.writeUInt16LE(nombre.length, 26); c.writeUInt16LE(relleno, 28);
    pon(c); pon(nombre); pon(Buffer.alloc(relleno)); pon(e.datos);
    const d = Buffer.alloc(46);
    d.writeUInt32LE(0x02014b50, 0); d.writeUInt16LE(20, 4); c.copy(d, 6, 4, 28); d.writeUInt32LE(sitio, 42);
    indice.push(d, nombre);
  }
  const desde = o;
  indice.forEach(pon);
  const f = Buffer.alloc(22);
  f.writeUInt32LE(0x06054b50, 0); f.writeUInt16LE(lista.length, 8); f.writeUInt16LE(lista.length, 10); f.writeUInt32LE(o - desde, 12); f.writeUInt32LE(desde, 16);
  pon(f);
  fs.writeFileSync(archivo, Buffer.concat(trozos));
}

(async () => {
  const original = leer(fs.readFileSync(apk)).filter(e => !/^META-INF\/(MANIFEST\.MF|.*\.(SF|RSA|DSA|EC))$/.test(e.nombre));
  // Un archivo, un trabajo; los pequeños van juntos. Los grandes primero, que son los que más tardan.
  const [grandes, chicos] = [original.filter(e => e.modo === 8 && e.entero > 5e6), original.filter(e => e.modo === 8 && e.entero <= 5e6 && e.entero > 200)];
  const grupos = grandes.sort((x, y) => y.entero - x.entero).map(e => [e]);
  for (let i = 0; i < 6; i++) grupos.push(chicos.filter((_, k) => k % 6 === i));
  const mejores = new Map();
  let siguiente = 0;
  await Promise.all(Array.from({ length: +ala }, async () => {
    while (siguiente < grupos.length) {
      const n = siguiente++, [entra, sale] = ['a', 'b'].map(l => path.join(temporal, l + n + '.zip'));
      escribir(entra, grupos[n]);
      const codigo = await new Promise(listo => {
        const p = spawn(herramientas + '/zipalign.exe', ['-z', '-f', '4', entra, sale], { stdio: 'ignore' });
        p.on('error', () => listo(-1)); p.on('exit', listo);
      });
      if (codigo !== 0) throw new Error('zipalign acabó con ' + codigo);
      for (const e of leer(fs.readFileSync(sale))) mejores.set(e.nombre, e);
    }
  }));
  const antes = fs.statSync(apk).size;
  let cambiados = 0;
  for (const e of original) {
    const m = mejores.get(e.nombre);
    if (!m || m.modo !== 8 || m.datos.length >= e.datos.length) continue;
    if (!zlib.inflateRawSync(m.datos).equals(zlib.inflateRawSync(e.datos))) throw new Error('No sale igual: ' + e.nombre);
    e.datos = m.datos;
    cambiados++;
  }
  const junto = path.join(temporal, 'junto.apk'), firmado = path.join(temporal, 'firmado.apk');
  escribir(junto, original);
  // La clave de pruebas de Android, la misma que usa Unity: su contraseña es pública y siempre esta.
  const firma = path.join(os.homedir(), '.android', 'debug.keystore'), apksigner = ['-jar', herramientas + '/lib/apksigner.jar'];
  execFileSync(java, [...apksigner, 'sign', '--ks', firma, '--ks-pass', 'pass:android', '--ks-key-alias', 'androiddebugkey', '--alignment-preserved', 'true', '--v1-signing-enabled', 'false', '--v3-signing-enabled', 'false', '--in', junto, '--out', firmado], { stdio: 'inherit' });
  const quien = f => /SHA-256 digest: (\w+)/.exec(execFileSync(java, [...apksigner, 'verify', '--print-certs', f]).toString())[1];
  if (quien(firmado) !== quien(apk)) throw new Error('La firma no es la misma: los teléfonos no aceptarían la actualización');
  fs.copyFileSync(firmado, apk);
  fs.rmSync(temporal, { recursive: true });
  const ahora = fs.statSync(apk).size;
  console.log(`${cambiados} archivos más pequeños: de ${antes} a ${ahora} bytes, ${((1 - ahora / antes) * 100).toFixed(2)} % menos. Caben ${100 * 1024 * 1024 - ahora} más en GitHub.`);
})().catch(e => { console.error('SIN CAMBIOS:', e.message); process.exit(1); });
