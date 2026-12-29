using System;
using System.Collections.Generic;
using LightWars.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.Mapas
{
    /// <summary>
    /// Plano pequeño del mapa entero: una flecha para quien juega y, durante un momento, un punto del color de la camiseta donde un rival
    /// acaba de disparar. Quien no dispara no sale, salvo que sea de la misma escuadra. Se ve a través de él, para que no tape la partida.
    /// </summary>
    public sealed class MiniMapa : MonoBehaviour
    {
        const int Cuadros = 136;
        // Lo que asoma del muro que cierra el mapa.
        const float Orla = 0.5f;
        const int PuntosDeMarca = 64;
        // Lo que se ve a un rival desde su último disparo, y en cuánto se apaga al final.
        const float SegundosALaVista = 2.5f;
        const float SegundosDeApagado = 0.9f;
        const float SegundosDeLatido = 0.25f;

        public static readonly Color32 Libre = new(20, 26, 32, 84);
        public static readonly Color32 Pared = new(236, 241, 245, 128);
        static Sprite[] punto;
        static Sprite[] flecha;

        readonly List<(Rival rival, RectTransform marca)> rivales = new();
        JugadorMapa jugador;
        RectTransform yo;
        Texture2D plano;
        // Metros del centro al borde.
        float medio;

        public static MiniMapa Crear(Transform padre, PiezaMando sitio, JugadorMapa jugador, Color color)
        {
            var mini = new GameObject("MiniMapa", typeof(RawImage)).AddComponent<MiniMapa>();
            var rect = (RectTransform)mini.transform;
            rect.SetParent(padre, false);
            sitio.Colocar(rect);
            mini.jugador = jugador;
            mini.medio = jugador.Mapa.Medio + Orla;
            mini.plano = Dibujar(mini.medio);
            var fondo = mini.GetComponent<RawImage>();
            (fondo.texture, fondo.raycastTarget) = (mini.plano, false);
            punto ??= Marca((x, y) => 1f - Mathf.Sqrt(x * x + y * y));
            flecha ??= Marca(DentroDeFlecha);
            mini.yo = mini.Marcar("Yo", flecha, color, 46f);
            return mini;
        }

        public void Anadir(Rival rival)
        {
            var marca = Marcar("Punto " + rival.Id, punto, rival.Color, 32f);
            marca.gameObject.AddComponent<CanvasGroup>();
            marca.gameObject.SetActive(false);
            rivales.Add((rival, marca));
            // La flecha propia siempre queda encima.
            yo.SetAsLastSibling();
        }

        void LateUpdate()
        {
            // Quien se queda mirando ya no está en el mapa.
            yo.gameObject.SetActive(jugador != null && jugador.Caminante != null);
            if (yo.gameObject.activeSelf)
            {
                Colocar(yo, jugador.Caminante.transform.position);
                yo.localRotation = Quaternion.Euler(0f, 0f, -jugador.Caminante.Giro);
            }
            foreach (var (rival, marca) in rivales)
            {
                var hace = rival == null ? float.MaxValue : Time.time - rival.UltimoDisparo;
                if (rival != null && rival.Companero)
                {
                    marca.gameObject.SetActive(rival.Vivo);
                    Colocar(marca, rival.transform.position);
                    marca.localScale = Vector3.one * Latido(hace);
                    continue;
                }
                marca.gameObject.SetActive(rival != null && rival.Vivo && hace < SegundosALaVista);
                if (!marca.gameObject.activeSelf)
                    continue;
                Colocar(marca, rival.LugarDelDisparo);
                marca.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01((SegundosALaVista - hace) / SegundosDeApagado);
                // Late con cada disparo.
                marca.localScale = Vector3.one * Latido(hace);
            }
        }

        static float Latido(float hace) => 1f + 0.45f * Mathf.Clamp01(1f - hace / SegundosDeLatido);

        void Colocar(RectTransform marca, Vector3 lugar) =>
            marca.anchorMin = marca.anchorMax = new Vector2(Mathf.InverseLerp(-medio, medio, lugar.x), Mathf.InverseLerp(-medio, medio, lugar.z));

        RectTransform Marcar(string nombre, Sprite[] forma, Color color, float tamano)
        {
            var marca = Pintar(nombre, transform, forma[0], Color.white);
            marca.sizeDelta = Vector2.one * tamano;
            ConstructorUI.Estirar(Pintar("Color", marca, forma[1], color).gameObject, marca);
            return marca;
        }

        static RectTransform Pintar(string nombre, Transform padre, Sprite forma, Color color)
        {
            var imagen = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
            imagen.transform.SetParent(padre, false);
            (imagen.sprite, imagen.color, imagen.raycastTarget) = (forma, color, false);
            return imagen.rectTransform;
        }

        // Es pared lo que no deja pasar a alguien de pie.
        static Texture2D Dibujar(float medio)
        {
            var colores = new Color32[Cuadros * Cuadros];
            for (var i = 0; i < colores.Length; i++)
            {
                var pie = new Vector3((i % Cuadros + 0.5f) / Cuadros * 2f - 1f, 0f, (i / Cuadros + 0.5f) / Cuadros * 2f - 1f) * medio;
                colores[i] = Physics.CheckCapsule(pie + Vector3.up * 0.6f, pie + Vector3.up * 1.5f, 0.2f, Capas.Mapa | Capas.Limite) ? Pared : Libre;
            }
            var textura = new Texture2D(Cuadros, Cuadros, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            textura.SetPixels32(colores);
            textura.Apply(false, true);
            return textura;
        }

        static float DentroDeFlecha(float x, float y)
        {
            x = Mathf.Abs(x);
            var costado = ((1f - y) * 0.8f - x * 1.85f) / 2.016f;
            var cola = (y + 0.45f + x * 0.5f) / 1.118f;
            return Mathf.Min(costado, cola);
        }

        /// <param name="dentro">Lo que falta para salirse de la forma, de 1 en el centro a 0 en el borde.</param>
        /// <returns>El borde, oscuro por fuera y blanco por dentro, y el relleno que lleva el color.</returns>
        static Sprite[] Marca(Func<float, float, float> dentro)
        {
            var borde = new Color[PuntosDeMarca * PuntosDeMarca];
            var relleno = new Color[borde.Length];
            for (var i = 0; i < borde.Length; i++)
            {
                var d = dentro((i % PuntosDeMarca + 0.5f) / PuntosDeMarca * 2f - 1f, (i / PuntosDeMarca + 0.5f) / PuntosDeMarca * 2f - 1f);
                float Desde(float inicio) => Mathf.Clamp01((d - inicio) * PuntosDeMarca / 3f);
                var blanco = Desde(0.09f);
                borde[i] = new Color(blanco, blanco, blanco, Desde(0f));
                relleno[i] = new Color(1f, 1f, 1f, Desde(0.21f));
            }
            return new[] { Imagen(borde), Imagen(relleno) };
        }

        static Sprite Imagen(Color[] colores)
        {
            var textura = new Texture2D(PuntosDeMarca, PuntosDeMarca, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            textura.SetPixels(colores);
            textura.Apply(true, true);
            return Sprite.Create(textura, new Rect(0f, 0f, PuntosDeMarca, PuntosDeMarca), Vector2.one * 0.5f);
        }

        void OnDestroy() => Destroy(plano);
    }
}
