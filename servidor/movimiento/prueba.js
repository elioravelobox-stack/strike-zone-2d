// node prueba.js            prueba el repetidor en este PC
// node prueba.js wss://…     prueba el que está publicado y mide lo que tarda
import { servidor } from "./local.js"; import { leerDestino, esMovimiento } from "./reglas.js";
let mal = 0; const ver = (n, b, x = "") => { console.log(b ? "PASA" : "FALLA", n, b ? "" : x); if (!b) mal++; }; const id = (n) => "aaaaaaaa-0000-4000-8000-00000000000" + n; const remoto = process.argv[2]; const espera = (ms) => new Promise((r) => setTimeout(r, remoto ? ms + 900 : ms));
if (!remoto) await new Promise((r) => servidor.listen(5701, "127.0.0.1", r));
const entrar = (s, j) => new Promise((ok) => { const w = new WebSocket(`${remoto ?? "ws://127.0.0.1:5701"}/sala/${id(s)}/${id(j)}`); w.binaryType = "arraybuffer"; w.llegan = []; w.onmessage = (e) => w.llegan.push([...new Uint8Array(e.data)].join()); w.onopen = () => ok(w); w.onerror = () => ok(null); });
const [a, b, c, otra] = await Promise.all([entrar(1, 1), entrar(1, 2), entrar(1, 3), entrar(2, 4)]); a.send(new Uint8Array([1, 2, 3])); await espera(60);
ver("el movimiento llega a los demas de la sala", b.llegan[0] === "1,2,3" && c.llegan[0] === "1,2,3"); ver("no vuelve a quien lo mando ni sale de la sala", !a.llegan.length && !otra.llegan.length);
a.send("hola"); a.send(new Uint8Array(65)); a.send(new Uint8Array(0)); await espera(60); ver("lo que no es movimiento no se repite", b.llegan.length === 1);
const b2 = await entrar(1, 2); await espera(60); a.send(new Uint8Array([9])); await espera(60); ver("si alguien vuelve a entrar, sustituye a su conexion vieja", b.readyState !== 1 && b2.llegan[0] === "9" && c.llegan.length === 2);
c.close(); await espera(60); a.send(new Uint8Array([7])); await espera(60); ver("si uno se va, los demas siguen", b2.llegan.at(-1) === "7");
let n = 0; b2.onmessage = () => n++; for (let k = 0; k < 600; k++) a.send(new Uint8Array(20)); await espera(200); ver("aguanta una rafaga de 600", n === 600, n);
ver("direcciones raras no entran", (await entrar("x", 1)) === null && leerDestino("http://x/sala/../y") === null && leerDestino("http://x/") === null && !esMovimiento("a")); if (remoto) { const t = []; for (let k = 0; k < 40; k++) { const i = performance.now(); await new Promise((r) => { b2.onmessage = r; a.send(new Uint8Array(16)); }); t.push(performance.now() - i); await new Promise((r) => setTimeout(r, 60)); } t.sort((x, y) => x - y); console.log(`de un jugador a otro: normal ${t[20].toFixed(0)} ms, casi el peor ${t[37].toFixed(0)} ms`); } console.log("FIN fallos=" + mal); process.exit(mal);
