using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum TipoPunto
    {
        Luogo,
        Porta,
        Torresotto,
        Torre,
        Campanile,
        Convento,
    }

    /// <summary>Un punto della mappa che si scopre dalle torri: il nome fa da identificativo, la posizione è sulla pianta.</summary>
    [Serializable]
    public struct PuntoInteresse
    {
        public string Nome;
        public TipoPunto Tipo;
        public Vector2 Posizione;

        /// <summary>Il nome fa da identificativo nel salvataggio: due punti con lo stesso nome sono un errore dei dati.</summary>
        public static void TuttiDiversi(IEnumerable<PuntoInteresse> punti)
        {
            var visti = new HashSet<string>();
            foreach (var punto in punti)
                if (!visti.Add(punto.Nome))
                    throw new InvalidOperationException($"Due punti d'interesse si chiamano \"{punto.Nome}\".");
        }
    }
}
