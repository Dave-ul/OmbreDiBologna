using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Con E Lucio fa la cosa più vicina tra quelle che può raggiungere.</summary>
    public static class SceltaInterazione
    {
        /// <param name="distanze">Una per interazione: negativa o NaN se non si raggiunge.</param>
        /// <returns>L'indice della più vicina, o -1.</returns>
        public static int PiuVicina(IReadOnlyList<float> distanze)
        {
            var scelta = -1;
            for (var i = 0; i < distanze.Count; i++)
            {
                var d = distanze[i];
                if (float.IsNaN(d) || d < 0f) continue;
                if (scelta < 0 || d < distanze[scelta]) scelta = i;
            }
            return scelta;
        }
    }
}
