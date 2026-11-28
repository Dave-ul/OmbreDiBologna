using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Quante guardie lo cercano secondo la notorietà, e quali chiamare: le più vicine all'ultimo avvistamento.</summary>
    public static class Rinforzi
    {
        /// <summary>Guardie che lo cercano in tutto: quella che l'ha scoperto più i rinforzi del livello (oltre l'ultimo vale l'ultimo).</summary>
        public static int Volute(ConfigNotorieta config, int livello)
        {
            var tabella = config.RinforziPerLivello;
            if (tabella == null || tabella.Length == 0) return 1;
            return 1 + Mathf.Max(0, tabella[Mathf.Clamp(livello, 0, tabella.Length - 1)]);
        }

        /// <summary>Gli indici delle guardie libere da chiamare, dalla più vicina in pianta, finché le coinvolte non sono <paramref name="volute"/>.</summary>
        public static List<int> Scegli(IReadOnlyList<Vector3> posizioni, IReadOnlyList<bool> coinvolte, Vector3 punto, int volute, float raggio)
        {
            var mancano = volute;
            var libere = new List<(int Indice, float Distanza)>();
            for (var i = 0; i < posizioni.Count; i++)
            {
                if (coinvolte[i])
                {
                    mancano--;
                    continue;
                }
                var distanza = Pianta(posizioni[i] - punto);
                if (distanza <= raggio) libere.Add((i, distanza));
            }
            libere.Sort((a, b) => a.Distanza != b.Distanza ? a.Distanza.CompareTo(b.Distanza) : a.Indice.CompareTo(b.Indice));
            var chiamate = new List<int>();
            for (var i = 0; i < libere.Count && chiamate.Count < mancano; i++) chiamate.Add(libere[i].Indice);
            return chiamate;
        }

        static float Pianta(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
