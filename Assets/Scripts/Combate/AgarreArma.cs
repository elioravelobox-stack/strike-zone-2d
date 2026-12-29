using System;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>
    /// Por dónde se agarra un arma: el sitio de cada muñeca y la postura de cada dedo, calculados para que toquen el arma sin
    /// atravesarla. Los pone el menú LightWars > Preparar agarres.
    /// </summary>
    public sealed class AgarreArma : MonoBehaviour
    {
        [Serializable]
        public sealed class Mano
        {
            /// <summary>Medida desde el arma.</summary>
            public Pose muneca;
            /// <summary>El giro de cada hueso respecto al anterior: tres por dedo, empezando por el pulgar.</summary>
            public Quaternion[] dedos;
        }

        public Mano derecha;
        public Mano izquierda;
        /// <summary>La izquierda al sacar el cargador, o al meter cartuchos en la escopeta.</summary>
        public Mano enCargador;
        /// <summary>La izquierda al montar el arma.</summary>
        public Mano enCerrojo;
        /// <summary>Hacia dónde sale el cargador.</summary>
        public Vector3 sale = Vector3.down;
        /// <summary>Metros de la empuñadura al final de la culata.</summary>
        public float culata;
    }

    /// <summary>Los dedos de una mano de un personaje.</summary>
    public sealed class Dedos
    {
        readonly Transform[] huesos;
        readonly Quaternion[] abiertos;

        public Dedos(Transform muneca)
        {
            var lado = muneca.name[muneca.name.Length - 1];
            huesos = new Transform[15];
            for (var i = 0; i < huesos.Length; i++)
                huesos[i] = (i % 3 == 0 ? muneca : huesos[i - 1]).Find($"Dedo{i / 3}{(i % 3 == 0 ? "" : (i % 3).ToString())}.{lado}");
            abiertos = Array.ConvertAll(huesos, h => h.localRotation);
        }

        public void Poner(Quaternion[] postura)
        {
            for (var i = 0; i < huesos.Length; i++)
                huesos[i].localRotation = postura[i];
        }

        /// <param name="t">De la primera postura, 0, a la segunda, 1.</param>
        /// <param name="abre">De 0 a 1, cuánto se estiran por el camino.</param>
        public void Poner(Quaternion[] una, Quaternion[] otra, float t, float abre)
        {
            for (var i = 0; i < huesos.Length; i++)
                huesos[i].localRotation = Quaternion.Slerp(Quaternion.Slerp(una[i], otra[i], t), abiertos[i], abre);
        }
    }
}
