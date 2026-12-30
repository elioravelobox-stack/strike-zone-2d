export const MAXIMO = 11; // 10 jugadores y una reconexión a medias

const RUTA = /^\/(sala|voz)\/([0-9a-f-]{36})\/([0-9a-f-]{36})$/;

/** De la dirección /sala/{sala}/{jugador}, el movimiento, o /voz/{sala}/{jugador}, el micrófono. Null si no es de las nuestras. */
export function leerDestino(url) {
  const partes = RUTA.exec(new URL(url).pathname);
  return partes && { tipo: partes[1], sala: partes[2], jugador: partes[3] };
}

/** Los movimientos son datos pequeños: lo demás no se repite. */
export const esMovimiento = (mensaje) => typeof mensaje !== "string" && mensaje.byteLength > 0 && mensaje.byteLength <= 64;

export const BYTES_DE_VOZ = 808;
// Cada teléfono manda como mucho 10 por segundo. Se deja algo más, por los que llegan juntos tras un tirón de la red.
export const PAQUETES_POR_SEGUNDO = 14;

/** Una décima de segundo de voz, tal como la escribe CanalVoz.cs. */
export const esVoz = (mensaje) => typeof mensaje !== "string" && mensaje.byteLength === BYTES_DE_VOZ;

/** Cuenta los paquetes de cada segundo: quien mande de más no gasta lo de los demás. */
export function dejaPasar(cuenta, ahora) {
  const segundo = Math.floor(ahora / 1000);
  if (cuenta.segundo !== segundo) [cuenta.segundo, cuenta.van] = [segundo, 0];
  return ++cuenta.van <= PAQUETES_POR_SEGUNDO;
}
