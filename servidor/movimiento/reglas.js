export const MAXIMO = 11; // 10 jugadores y una reconexión a medias

const RUTA = /^\/sala\/([0-9a-f-]{36})\/([0-9a-f-]{36})$/;

/** La sala y el jugador de la dirección /sala/{sala}/{jugador}, o null si no es de las nuestras. */
export function leerDestino(url) {
  const partes = RUTA.exec(new URL(url).pathname);
  return partes && { sala: partes[1], jugador: partes[2] };
}

/** Los movimientos son datos pequeños: lo demás no se repite. */
export const esMovimiento = (mensaje) => typeof mensaje !== "string" && mensaje.byteLength > 0 && mensaje.byteLength <= 64;
