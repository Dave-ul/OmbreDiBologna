using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Scelte pure per le mesh dell'arredo: quale livello di dettaglio usare (il più ricco entro un tetto di
    /// triangoli) e se una panca va girata perché il lato lungo segua la facciata.
    /// </summary>
    public static class SceltaLodArredo
    {
        /// <summary>L'indice del livello più ricco entro il tetto; -1 se nessun livello ci sta.</summary>
        public static int Livello(int[] triangoliPerLivello, int tetto)
        {
            if (triangoliPerLivello == null || triangoliPerLivello.Length == 0 || tetto <= 0) return -1;
            var migliore = -1;
            for (var i = 0; i < triangoliPerLivello.Length; i++)
            {
                if (triangoliPerLivello[i] <= 0 || triangoliPerLivello[i] > tetto) continue;
                if (migliore < 0 || triangoliPerLivello[i] > triangoliPerLivello[migliore]) migliore = i;
            }
            return migliore;
        }

        /// <summary>I triangoli del livello più leggero, per il resoconto quando nessun livello sta nel tetto.</summary>
        public static int TriangoliMinimi(int[] triangoliPerLivello)
        {
            var minimo = int.MaxValue;
            if (triangoliPerLivello != null)
                foreach (var triangoli in triangoliPerLivello)
                    if (triangoli > 0) minimo = Mathf.Min(minimo, triangoli);
            return minimo == int.MaxValue ? 0 : minimo;
        }

        /// <summary>La panca vuole il lato lungo lungo la facciata (X locale): vero se il modello lo ha su Z.</summary>
        public static bool GiraDiNovanta(Vector3 estensione, TipoArredo tipo) =>
            tipo == TipoArredo.Panca && estensione.z > estensione.x;
    }
}
