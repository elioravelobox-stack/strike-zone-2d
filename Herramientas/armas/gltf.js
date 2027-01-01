// Lee un modelo glTF (escena quieta, sin animar) y devuelve sus trozos ya colocados en el mundo.
const fs = require('fs'), path = require('path');

const por = (a, b) => { const r = new Array(16).fill(0); for (let c = 0; c < 4; c++) for (let f = 0; f < 4; f++) for (let k = 0; k < 4; k++) r[c * 4 + f] += a[k * 4 + f] * b[c * 4 + k]; return r; };
const local = n => {
  if (n.matrix) return n.matrix;
  const [x, y, z, w] = n.rotation ?? [0, 0, 0, 1], [a, b, c] = n.scale ?? [1, 1, 1], t = n.translation ?? [0, 0, 0];
  return [(1 - 2 * (y * y + z * z)) * a, 2 * (x * y + z * w) * a, 2 * (x * z - y * w) * a, 0, 2 * (x * y - z * w) * b, (1 - 2 * (x * x + z * z)) * b, 2 * (y * z + x * w) * b, 0,
    2 * (x * z + y * w) * c, 2 * (y * z - x * w) * c, (1 - 2 * (x * x + y * y)) * c, 0, ...t, 1];
};
const TIPOS = { 5120: [Int8Array, 127], 5121: [Uint8Array, 255], 5122: [Int16Array, 32767], 5123: [Uint16Array, 65535], 5125: [Uint32Array, 1], 5126: [Float32Array, 1] };
const CUANTOS = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4, MAT4: 16 };

exports.leer = carpeta => {
  const g = JSON.parse(fs.readFileSync(path.join(carpeta, 'scene.gltf'), 'utf8'));
  const bin = g.buffers.map(b => fs.readFileSync(path.join(carpeta, b.uri)));
  const datos = i => {
    const a = g.accessors[i], v = g.bufferViews[a.bufferView], n = CUANTOS[a.type], [T, tope] = TIPOS[a.componentType], lado = T.BYTES_PER_ELEMENT, paso = v.byteStride ?? n * lado;
    const crudo = bin[v.buffer], desde = (v.byteOffset ?? 0) + (a.byteOffset ?? 0), r = new Float64Array(a.count * n);
    const vista = new DataView(crudo.buffer, crudo.byteOffset), leo = { 5120: 'getInt8', 5121: 'getUint8', 5122: 'getInt16', 5123: 'getUint16', 5125: 'getUint32', 5126: 'getFloat32' }[a.componentType];
    for (let k = 0; k < a.count; k++) for (let c = 0; c < n; c++) r[k * n + c] = vista[leo](desde + k * paso + c * lado, true) / (a.normalized ? tope : 1);
    return r;
  };
  const trozos = [];
  const bajar = (i, m, nombres) => {
    const n = g.nodes[i], mundo = por(m, local(n)), suyos = [...nombres, n.name ?? ''];
    if (n.mesh !== undefined) for (const p of g.meshes[n.mesh].primitives) {
      const uno = { nombre: suyos.filter(x => x && !/^(Sketchfab_model|root|GLTF_SceneRootNode|RootNode|.*\.fbx)$/i.test(x)).join('/'), malla: g.meshes[n.mesh].name, material: g.materials?.[p.material]?.name ?? '', mat: g.materials?.[p.material], piel: n.skin !== undefined };
      const P = datos(p.attributes.POSITION), N = p.attributes.NORMAL === undefined ? null : datos(p.attributes.NORMAL), U = p.attributes.TEXCOORD_0 === undefined ? null : datos(p.attributes.TEXCOORD_0);
      const M = uno.piel ? [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1] : mundo;
      uno.puntos = new Float64Array(P.length); uno.normales = new Float64Array(P.length); uno.uv = U ?? new Float64Array(P.length / 3 * 2);
      // Las normales, con la inversa traspuesta: hay piezas estiradas y otras en espejo.
      const c = [M[5] * M[10] - M[6] * M[9], M[6] * M[8] - M[4] * M[10], M[4] * M[9] - M[5] * M[8], M[2] * M[9] - M[1] * M[10], M[0] * M[10] - M[2] * M[8], M[1] * M[8] - M[0] * M[9], M[1] * M[6] - M[2] * M[5], M[2] * M[4] - M[0] * M[6], M[0] * M[5] - M[1] * M[4]];
      const det = M[0] * c[0] + M[1] * c[1] + M[2] * c[2];
      for (let k = 0; k < P.length; k += 3) {
        const [x, y, z] = [P[k], P[k + 1], P[k + 2]], [a, b, d] = N ? [N[k], N[k + 1], N[k + 2]] : [0, 1, 0];
        for (let f = 0; f < 3; f++) uno.puntos[k + f] = M[f] * x + M[4 + f] * y + M[8 + f] * z + M[12 + f];
        const v = [0, 1, 2].map(f => (c[f] * a + c[3 + f] * b + c[6 + f] * d) * Math.sign(det)), l = Math.hypot(...v) || 1;
        for (let f = 0; f < 3; f++) uno.normales[k + f] = v[f] / l;
      }
      const I = p.indices === undefined ? Array.from({ length: P.length / 3 }, (_, k) => k) : Array.from(datos(p.indices));
      uno.caras = det < 0 ? I.map((_, k) => I[k - k % 3 + [0, 2, 1][k % 3]]) : I;
      trozos.push(uno);
    }
    for (const h of n.children ?? []) bajar(h, mundo, suyos);
  };
  for (const r of g.scenes[g.scene ?? 0].nodes) bajar(r, [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1], []);
  return { trozos, g };
};

exports.caja = t => { const a = [1e9, 1e9, 1e9], b = [-1e9, -1e9, -1e9]; for (const u of [].concat(t)) for (let k = 0; k < u.puntos.length; k++) { a[k % 3] = Math.min(a[k % 3], u.puntos[k]); b[k % 3] = Math.max(b[k % 3], u.puntos[k]); } return [a, b]; };

if (require.main === module) {
  const { trozos } = exports.leer(process.argv[2]), f = v => v.map(x => x.toFixed(3)).join(',');
  console.log('==', path.basename(process.argv[2]), trozos.length, 'trozos', trozos.reduce((s, t) => s + t.caras.length / 3, 0), 'caras; caja', exports.caja(trozos).map(f).join('  '));
  for (const t of trozos) console.log(t.caras.length / 3, '|', t.nombre.slice(-60), '|', t.material, '|', exports.caja(t).map(f).join('  '), t.piel ? 'PIEL' : '');
}
