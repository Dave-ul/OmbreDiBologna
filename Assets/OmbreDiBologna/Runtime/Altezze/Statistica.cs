using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Mediane e quartili di una serie di misure, per i riepiloghi della scala.</summary>
    public static class Statistica
    {
        /// <summary>La mediana; 0 se non ci sono valori. I valori vengono ordinati qui, l'ingresso non cambia.</summary>
        public static float Mediana(IReadOnlyList<float> valori) => Quartile(valori, 0.5f);

        /// <summary>
        /// Il percentile con interpolazione lineare tra i due valori vicini (0 e 1 sono il minimo e il massimo);
        /// 0 se non ci sono valori.
        /// </summary>
        public static float Quartile(IReadOnlyList<float> valori, float quota)
        {
            if (valori == null || valori.Count == 0) return 0f;
            var ordinati = new List<float>(valori);
            ordinati.Sort();
            var posizione = Math.Clamp(quota, 0f, 1f) * (ordinati.Count - 1);
            var sotto = (int)Math.Floor(posizione);
            var sopra = (int)Math.Ceiling(posizione);
            return ordinati[sotto] + (ordinati[sopra] - ordinati[sotto]) * (posizione - sotto);
        }
    }
}
