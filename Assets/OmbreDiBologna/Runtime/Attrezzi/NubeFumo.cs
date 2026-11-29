using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una nube di fumo: una sfera che vive da <see cref="Nata"/> per <see cref="Durata"/> secondi e acceca chi ci sta
    /// dentro o chi la guarda attraverso.
    /// </summary>
    public struct NubeFumo
    {
        public Vector3 Centro;
        public float Raggio;
        /// <summary>Secondo di gioco in cui la bomba è scoppiata.</summary>
        public float Nata;
        public float Durata;

        public bool Attiva(float ora) => ora >= Nata && ora < Nata + Durata;

        /// <summary>Il punto è dentro la sfera mentre la nube è attiva; il bordo conta.</summary>
        public bool Contiene(Vector3 punto, float ora) =>
            Attiva(ora) && (punto - Centro).sqrMagnitude <= Raggio * Raggio;

        /// <summary>Il segmento passa dentro la sfera (anche tangente) mentre la nube è attiva.</summary>
        public bool Taglia(Vector3 da, Vector3 a, float ora) =>
            Attiva(ora) && VoloColtello.ColpisceBersaglio(da, a, Centro, Raggio);
    }

    /// <summary>Le nubi di fumo in scena: chi guarda da dentro una nube o attraverso una nube non vede.</summary>
    public static class NubiFumo
    {
        static readonly List<NubeFumo> nubi = new();

        public static IReadOnlyList<NubeFumo> Nubi => nubi;

        public static void Aggiungi(NubeFumo nube) => nubi.Add(nube);

        /// <summary>Toglie le nubi scadute.</summary>
        public static void Pulisci(float ora) => nubi.RemoveAll(n => !n.Attiva(ora));

        /// <summary>Svuota il registro (per le prove).</summary>
        public static void Svuota() => nubi.Clear();

        /// <summary>Gli occhi sono dentro una nube attiva: la guardia è accecata.</summary>
        public static bool AccecaChiGuarda(Vector3 occhi, float ora)
        {
            for (var i = 0; i < nubi.Count; i++)
                if (nubi[i].Contiene(occhi, ora)) return true;
            return false;
        }

        /// <summary>Una nube attiva sta tra gli occhi e il bersaglio: il raggio non passa.</summary>
        public static bool CopreSegmento(Vector3 occhi, Vector3 bersaglio, float ora)
        {
            for (var i = 0; i < nubi.Count; i++)
                if (nubi[i].Taglia(occhi, bersaglio, ora)) return true;
            return false;
        }
    }
}
