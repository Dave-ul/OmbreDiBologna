using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una tappa della missione: cosa fare, la riga che l'HUD mostra, su chi o su quale luogo (l'id che il passo B lega alla
    /// scena) e le misure che servono al suo tipo. Il raggio è sempre in metri in pianta; per <see cref="TipoObiettivo.Segui"/>
    /// è la distanza massima prima di perdere il bersaglio, per <see cref="TipoObiettivo.Fuggi"/> il raggio di ricerca.
    /// </summary>
    [Serializable]
    public sealed class ObiettivoMissione
    {
        public TipoObiettivo Tipo;
        [Tooltip("La riga per l'HUD, in italiano.")]
        [TextArea(1, 3)] public string Descrizione;
        [Tooltip("L'id del luogo, della persona o dell'oggetto; per Fuggi può restare vuoto (nessun luogo di fuga).")]
        public string IdBersaglio;
        [Tooltip("Metri in pianta. Non serve a Elimina e Ruba.")]
        [Min(0f)] public float Raggio;
        [Tooltip("Secondi da restare nel raggio, solo per Ascolta.")]
        [Min(0f)] public float Durata;
        [Tooltip("Falliscono solo mentre questo obiettivo è quello attivo.")]
        public List<CondizioneFallimento> Fallimenti = new();

        /// <summary>Fuggi può non avere un luogo: allora basta essere fuori dal raggio di ricerca.</summary>
        public bool VuoleBersaglio => Tipo != TipoObiettivo.Fuggi;

        public bool UsaRaggio => Tipo is TipoObiettivo.Raggiungi or TipoObiettivo.Ascolta or TipoObiettivo.Segui or TipoObiettivo.Fuggi;

        public bool UsaDurata => Tipo == TipoObiettivo.Ascolta;
    }
}
