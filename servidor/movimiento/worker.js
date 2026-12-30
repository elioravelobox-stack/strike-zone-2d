// Repite el movimiento y la voz de cada jugador a los demás de su sala. No guarda nada ni decide nada:
// las vidas, las bajas y el ganador los lleva Supabase.
import { DurableObject } from "cloudflare:workers";
import { dejaPasar, esMovimiento, esVoz, leerDestino, MAXIMO } from "./reglas.js";

// El movimiento y la voz de una misma sala van en objetos distintos: si la voz se atasca, la partida sigue igual.
class Repetidor extends DurableObject {
  // Solo se repite lo que vale para este tipo de sala.
  vale() {
    return false;
  }

  async fetch(request) {
    const { jugador } = leerDestino(request.url);
    // Si vuelve tras perder la conexión, la anterior sobra.
    for (const vieja of this.ctx.getWebSockets(jugador)) vieja.close(1000, "Otra conexión");
    if (this.ctx.getWebSockets().length >= MAXIMO) return new Response("Sala llena", { status: 409 });

    const [cliente, servidor] = Object.values(new WebSocketPair());
    // Así la sala duerme cuando nadie se mueve y no gasta tiempo del plan gratis.
    this.ctx.acceptWebSocket(servidor, [jugador]);
    return new Response(null, { status: 101, webSocket: cliente });
  }

  webSocketMessage(ws, mensaje) {
    if (!this.vale(mensaje, ws)) return;
    for (const otra of this.ctx.getWebSockets()) {
      if (otra === ws) continue;
      try {
        otra.send(mensaje);
      } catch {
        // Se está cerrando: el siguiente mensaje ya no la encontrará.
      }
    }
  }

  webSocketClose(ws, codigo) {
    ws.close(codigo === 1005 || codigo === 1006 ? 1000 : codigo);
  }
}

export class Sala extends Repetidor {
  vale(mensaje) {
    return esMovimiento(mensaje);
  }
}

export class Voz extends Repetidor {
  // Se pierde si la sala se duerme, y no importa: solo cuenta el segundo en curso.
  cuentas = new WeakMap();

  vale(mensaje, ws) {
    if (!esVoz(mensaje)) return false;
    if (!this.cuentas.has(ws)) this.cuentas.set(ws, {});
    return dejaPasar(this.cuentas.get(ws), Date.now());
  }
}

export default {
  async fetch(request, env) {
    const destino = leerDestino(request.url);
    if (!destino) return new Response("No existe", { status: 404 });
    if (request.headers.get("Upgrade") !== "websocket") return new Response("Falta WebSocket", { status: 426 });
    const salas = destino.tipo === "voz" ? env.VOCES : env.SALAS;
    return salas.get(salas.idFromName(destino.sala)).fetch(request);
  }
};
