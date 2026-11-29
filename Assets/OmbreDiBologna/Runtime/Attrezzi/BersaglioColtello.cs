using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quale guardia prende il coltello: il primo busto toccato dal segmento del passo, dentro il raggio del colpo e prima del
    /// muro o della portata massima. Un coltello colpisce una guardia sola.
    /// </summary>
    public static class BersaglioColtello
    {
        const float LunghezzaTrascurabile = 1e-8f;

        /// <summary>Indice del bersaglio più vicino lungo il segmento, o -1 se nessuno è toccato entro <paramref name="distanzaMassima"/>.</summary>
        public static int Scegli(Vector3 prima, Vector3 dopo, IReadOnlyList<Vector3> centri, float raggio, float distanzaMassima) =>
            Scegli(prima, dopo, centri, raggio, distanzaMassima, 0f);

        /// <summary>
        /// Come <see cref="Scegli(Vector3, Vector3, IReadOnlyList{Vector3}, float, float)"/>, ma il raggio del coltello si somma a
        /// quello del corpo della guardia: un tiro che passa a mezzo metro dal centro del busto la prende lo stesso.
        /// </summary>
        public static int Scegli(Vector3 prima, Vector3 dopo, IReadOnlyList<Vector3> centri, float raggio, float distanzaMassima,
            float raggioCorpo)
        {
            raggio += raggioCorpo;
            var segmento = dopo - prima;
            var lunghezza = segmento.sqrMagnitude;
            var migliore = distanzaMassima;
            var scelto = -1;
            for (var i = 0; i < centri.Count; i++)
            {
                var t = lunghezza < LunghezzaTrascurabile
                    ? 0f
                    : Mathf.Clamp01(Vector3.Dot(centri[i] - prima, segmento) / lunghezza);
                var punto = prima + segmento * t;
                if ((punto - centri[i]).sqrMagnitude > raggio * raggio) continue;
                var distanza = Vector3.Distance(prima, punto);
                if (distanza > migliore) continue;
                migliore = distanza;
                scelto = i;
            }
            return scelto;
        }
    }
}
