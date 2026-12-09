using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come sta andando la missione.</summary>
    public enum StatoMissione
    {
        InCorso,
        Riuscita,
        Fallita,
    }

    /// <summary>
    /// Il mondo visto dall'avanzamento in questo fotogramma: dove sono Lucio e il bersaglio dell'obiettivo attivo, se il bersaglio è
    /// vivo e arrivato, se una guardia vede Lucio, se la città è in allarme, che cosa ha appena rubato e quante guardie lo inseguono
    /// (con la distanza dalla più vicina di quelle che lo cercano, in pianta). Lo riempie chi guida la missione in scena.
    /// </summary>
    public struct StatoMondoMissione
    {
        public Vector3 PosizioneLucio;
        public Vector3 PosizioneBersaglio;
        [Tooltip("Falso quando il bersaglio dell'obiettivo è morto (Elimina, BersaglioUcciso).")]
        public bool BersaglioVivo;
        [Tooltip("Vero quando chi si segue è arrivato al suo luogo d'arrivo.")]
        public bool BersaglioArrivato;
        public bool LucioVisto;
        public bool Allarme;
        public bool LucioSconfitto;
        [Tooltip("L'id dell'oggetto rubato in questo fotogramma; vuoto o diverso se non c'è stato nessun furto.")]
        public string OggettoRubato;
        [Tooltip("Gli id dei bersagli abbattuti (per i facoltativi Elimina); null o vuoto se nessuno.")]
        public IReadOnlyCollection<string> BersagliAbbattuti;
        [Tooltip("Quante guardie stanno inseguendo Lucio.")]
        public int GuardieInseguono;
        [Tooltip("Distanza in pianta dalla più vicina guardia che lo cerca ancora.")]
        public float DistanzaGuardieInseguono;
        [Tooltip("Distanza in pianta dalla guardia che insegue più vicina al papa in movimento, per CorteoDisturbato.")]
        public float DistanzaInseguitoriDalPapa;
        [Tooltip("Gli id dei dialoghi arrivati alla fine; vuoto o null se nessuno.")]
        public IReadOnlyCollection<string> DialoghiConclusi;
    }
}
