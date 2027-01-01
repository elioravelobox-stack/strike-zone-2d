// Quita triángulos a una malla que ya trae su dibujo sin que se corra. Lo mismo que Assets/Editor/Aligerador.cs: une cada punto con uno
// vecino que ya existe, y por las costuras del dibujo solo a lo largo de ellas.
exports.aligerar = ({ puntos, caras: triangulos }, quiero) => {
  const numero = new Map(), N = puntos.length / 3, sitio = new Int32Array(N), p = [];
  for (let i = 0; i < N; i++) { const q = [puntos[i * 3], puntos[i * 3 + 1], puntos[i * 3 + 2]], k = q.map(x => Math.round(x * 20000)).join(); if (!numero.has(k)) { numero.set(k, p.length); p.push(q); } sitio[i] = numero.get(k); }
  const t = Int32Array.from(triangulos), total = t.length / 3, viva = new Uint8Array(total), vecinas = p.map(() => new Set()), suma = p.map(() => new Float64Array(10));
  const resta = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], cruz = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], punto = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], uni = a => { const l = Math.hypot(...a) || 1; return [a[0] / l, a[1] / l, a[2] / l]; };
  const sumar = (q, n, en, peso) => { const f = [...n, -punto(n, en)]; let k = 0; for (let i = 0; i < 4; i++) for (let j = i; j < 4; j++) q[k++] += f[i] * f[j] * peso * (i === j ? 1 : 2); };
  const error = (a, b, [x, y, z]) => { const v = [x, y, z, 1]; let k = 0, s = 0; for (let i = 0; i < 4; i++) for (let j = i; j < 4; j++, k++) s += (a[k] + b[k]) * v[i] * v[j]; return Math.max(0, s); };
  let quedan = 0; const S = (c, k) => sitio[t[c * 3 + k]], usos = new Map();
  for (let c = 0; c < total; c++) { const [a, b, d] = [S(c, 0), S(c, 1), S(c, 2)]; if (a === b || b === d || a === d) continue; viva[c] = 1; quedan++; for (const v of [a, b, d]) vecinas[v].add(c); }
  for (let c = 0; c < total; c++) if (viva[c]) {
    const n = cruz(resta(p[S(c, 1)], p[S(c, 0)]), resta(p[S(c, 2)], p[S(c, 0)])), l = Math.hypot(...n), u = uni(n);
    for (let k = 0; k < 3; k++) { sumar(suma[S(c, k)], u, p[S(c, k)], l); const [a, b] = [S(c, k), S(c, (k + 1) % 3)], llave = a < b ? a * 1e7 + b : b * 1e7 + a, uso = usos.get(llave); if (uso) uso.veces++; else usos.set(llave, { veces: 1, cara: c, a, b }); }
  }
  for (const { veces, cara, a, b } of usos.values()) if (veces === 1) { const filo = resta(p[b], p[a]), n = uni(cruz(resta(p[S(cara, 1)], p[S(cara, 0)]), resta(p[S(cara, 2)], p[S(cara, 0)]))); for (const v of [a, b]) sumar(suma[v], uni(cruz(filo, n)), p[v], punto(filo, filo) * 8); }
  const monton = [], version = new Int32Array(p.length);
  const subir = x => { let i = monton.push(x) - 1; while (i) { const j = (i - 1) >> 1; if (monton[j][0] <= x[0]) break; monton[i] = monton[j]; i = j; } monton[i] = x; };
  const sacar = () => { const r = monton[0], x = monton.pop(); if (monton.length) { let i = 0; for (;;) { let j = i * 2 + 1; if (j >= monton.length) break; if (j + 1 < monton.length && monton[j + 1][0] < monton[j][0]) j++; if (monton[j][0] >= x[0]) break; monton[i] = monton[j]; i = j; } monton[i] = x; } return r; };
  const meter = (de, a) => { const d = resta(p[de], p[a]), l = punto(d, d); subir([error(suma[de], suma[a], p[a]) + l * l * 0.002, de, a, version[de], version[a]]); };
  for (const { a, b } of usos.values()) { meter(a, b); meter(b, a); }
  const vale = (de, a, pasa) => {
    for (const c of vecinas[de]) {
      const s = [S(c, 0), S(c, 1), S(c, 2)]; if (s.includes(a)) continue;
      for (let n = 0; n < 3; n++) if (s[n] === de && !pasa.has(t[c * 3 + n])) return false;
      const q = s.map(v => p[v === de ? a : v]), antes = cruz(resta(p[s[1]], p[s[0]]), resta(p[s[2]], p[s[0]])), luego = cruz(resta(q[1], q[0]), resta(q[2], q[0]));
      if (punto(uni(antes), uni(luego)) < 0.35) return false;
    }
    return true;
  };
  while (quedan > quiero && monton.length) {
    const [, de, a, v1, v2] = sacar(); if (!vecinas[de] || !vecinas[a] || v1 !== version[de] || v2 !== version[a]) continue;
    const pasa = new Map(); for (const c of vecinas[de]) { let uno = -1, otro = -1; for (let k = 0; k < 3; k++) { if (S(c, k) === de) uno = t[c * 3 + k]; else if (S(c, k) === a) otro = t[c * 3 + k]; } if (otro >= 0) pasa.set(uno, otro); }
    if (!pasa.size || !vale(de, a, pasa)) continue;
    for (let k = 0; k < 10; k++) suma[a][k] += suma[de][k];
    for (const c of vecinas[de]) {
      if ([S(c, 0), S(c, 1), S(c, 2)].includes(a)) { viva[c] = 0; quedan--; for (let k = 0; k < 3; k++) if (S(c, k) !== de) vecinas[S(c, k)].delete(c); continue; }
      for (let k = 0; k < 3; k++) if (S(c, k) === de) t[c * 3 + k] = pasa.get(t[c * 3 + k]);
      vecinas[a].add(c);
    }
    vecinas[de] = null; version[a]++;
    const junto = new Set(); for (const c of vecinas[a]) for (let k = 0; k < 3; k++) junto.add(S(c, k)); junto.delete(a); for (const o of junto) { meter(a, o); meter(o, a); }
  }
  const r = []; for (let c = 0; c < total; c++) if (viva[c]) r.push(t[c * 3], t[c * 3 + 1], t[c * 3 + 2]); return r;
};
