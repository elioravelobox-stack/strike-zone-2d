// Repetidor de prueba para el PC, con las mismas reglas que worker.js. Uso: node local.js [puerto]
import { createServer } from "node:http"; import { createHash } from "node:crypto"; import { dejaPasar, esMovimiento, esVoz, leerDestino, MAXIMO } from "./reglas.js";
const salas = new Map();
function trama(op, datos) { const n = datos.length; return Buffer.concat([n < 126 ? Buffer.from([0x80 | op, n]) : Buffer.from([0x80 | op, 126, n >> 8, n & 255]), datos]); }
export const servidor = createServer((q, r) => { const d = leerDestino("http://x" + q.url); r.writeHead(d ? 426 : 404).end(); });
servidor.on("upgrade", (q, s) => {
  const d = leerDestino("http://x" + q.url); if (!d) return s.end("HTTP/1.1 404 No\r\n\r\n");
  const nombre = d.tipo + d.sala, cuenta = {}; const sala = salas.get(nombre) ?? new Map(); salas.set(nombre, sala); sala.get(d.jugador)?.end(trama(8, Buffer.from([3, 232]))); sala.delete(d.jugador);
  if (sala.size >= MAXIMO) return s.end("HTTP/1.1 409 Llena\r\n\r\n");
  s.write("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + createHash("sha1").update(q.headers["sec-websocket-key"] + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11").digest("base64") + "\r\n\r\n");
  s.setNoDelay(true); sala.set(d.jugador, s); let b = Buffer.alloc(0); const fuera = () => { if (sala.get(d.jugador) === s) sala.delete(d.jugador); if (!sala.size) salas.delete(nombre); };
  s.on("data", (t) => { b = Buffer.concat([b, t]); for (;;) { if (b.length < 2) return; const op = b[0] & 15; let n = b[1] & 127, i = 2; if (n === 126) { if (b.length < 4) return; n = b.readUInt16BE(2); i = 4; } else if (n === 127) return s.destroy(); if (b.length < i + 4 + n) return;
    const m = b.subarray(i, i + 4), c = Buffer.from(b.subarray(i + 4, i + 4 + n)); for (let k = 0; k < n; k++) c[k] ^= m[k & 3]; b = b.subarray(i + 4 + n);
    if (op === 8) { s.end(trama(8, c.subarray(0, 2))); return fuera(); } if (op === 9) s.write(trama(10, c)); if (op === 2 && (d.tipo === "voz" ? esVoz(c) && dejaPasar(cuenta, Date.now()) : esMovimiento(c))) for (const o of sala.values()) if (o !== s) o.write(trama(2, c)); } });
  s.on("close", fuera); s.on("error", fuera);
});
if (process.argv[1]?.endsWith("local.js")) servidor.listen(+(process.argv[2] ?? 5700), "127.0.0.1", () => console.log("listo"));
