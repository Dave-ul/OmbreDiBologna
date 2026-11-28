using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Punti attorno all'ultimo avvistamento che la guardia visita in ricerca: sempre gli stessi per lo stesso seme.</summary>
    public static class PuntiRicerca
    {
        /// <summary>Frazione minima del raggio: i punti non cadono sul centro, già visitato.</summary>
        public const float RaggioMinimo = 0.4f;

        /// <summary>Punti su un giro attorno al centro, con l'angolo di partenza e la distanza di ognuno dati dal seme.</summary>
        public static List<Vector3> Genera(Vector3 centro, int numero, float raggio, int seme)
        {
            var caso = new System.Random(seme);
            var punti = new List<Vector3>(numero);
            var passo = 2f * Mathf.PI / Math.Max(1, numero);
            var partenza = (float)caso.NextDouble() * passo;
            for (var i = 0; i < numero; i++)
            {
                var angolo = partenza + i * passo;
                var distanza = raggio * Mathf.Lerp(RaggioMinimo, 1f, (float)caso.NextDouble());
                punti.Add(centro + new Vector3(Mathf.Sin(angolo), 0f, Mathf.Cos(angolo)) * distanza);
            }
            return punti;
        }
    }
}
