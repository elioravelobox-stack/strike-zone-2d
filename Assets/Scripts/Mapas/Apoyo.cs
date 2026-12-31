using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>Cómo queda un cuerpo tumbado sobre lo que tenga debajo, para que en una escalera o una cuesta no se hunda ni flote.</summary>
    public static class Apoyo
    {
        // Puntos del cuerpo donde se mira el suelo, del centro hacia la cabeza y del centro hacia los pies.
        static readonly float[] Adelante = { 0.35f, 0.75f };
        static readonly float[] Atras = { -0.35f, -0.75f, -1.25f };
        const float GradosComoMucho = 40f;

        /// <param name="pies">Donde está el jugador.</param>
        /// <param name="giro">Hacia dónde mira, en grados.</param>
        /// <returns>Cuánto se levanta la cabeza, en grados, y cuánto sube el cuerpo, en metros.</returns>
        public static (float grados, float alza) Medir(Vector3 pies, float giro)
        {
            var frente = Quaternion.Euler(0f, giro, 0f) * Vector3.forward;
            var centro = Suelo(pies, pies.y, 0.5f);
            // La recta que mejor sigue el suelo, por mínimos cuadrados.
            var (n, sz, sy, szz, szy) = (1f, 0f, centro, 0f, 0f);
            void Mirar(float[] sitios)
            {
                var (anterior, antes) = (centro, 0f);
                foreach (var z in sitios)
                {
                    var alto = Suelo(pies + frente * z, anterior, Mathf.Abs(z - antes) * 0.9f + 0.15f);
                    (n, sz, sy, szz, szy) = (n + 1f, sz + z, sy + alto, szz + z * z, szy + z * alto);
                    (anterior, antes) = (alto, z);
                }
            }
            Mirar(Adelante);
            Mirar(Atras);
            var sube = Mathf.Clamp((n * szy - sz * sy) / (n * szz - sz * sz), -Mathf.Tan(GradosComoMucho * Mathf.Deg2Rad), Mathf.Tan(GradosComoMucho * Mathf.Deg2Rad));
            return (Mathf.Atan(sube) * Mathf.Rad2Deg, Mathf.Clamp((sy - sube * sz) / n - pies.y, -0.4f, 0.6f));
        }

        // La altura del suelo ahí. Un salto mayor de lo que sube una escalera es una pared o un hueco: el cuerpo sigue recto.
        static float Suelo(Vector3 lugar, float cerca, float salto)
        {
            var desde = new Vector3(lugar.x, cerca + salto + 0.05f, lugar.z);
            return Physics.Raycast(desde, Vector3.down, out var piso, 2f * salto + 0.05f, Capas.Mapa) ? piso.point.y : cerca;
        }
    }
}
