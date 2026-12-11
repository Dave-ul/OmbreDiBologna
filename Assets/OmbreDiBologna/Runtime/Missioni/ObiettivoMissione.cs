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
        [Tooltip("Id stabile, per i facoltativi: resta lo stesso nel salvataggio e nel conto di Nerina.")]
        public string Id;
        public TipoObiettivo Tipo;
        [Tooltip("La riga per l'HUD, in italiano.")]
        [TextArea(1, 3)] public string Descrizione;
        [Tooltip("L'id del luogo, della persona o dell'oggetto; per Fuggi può restare vuoto (nessun luogo di fuga).")]
        public string IdBersaglio;
        [Tooltip("Metri in pianta. Non serve a Elimina e Ruba.")]
        [Min(0f)] public float Raggio;
        [Tooltip("Per Raggiungi: quanto Lucio può stare sotto il bersaglio, in metri (0 = nessun controllo).")]
        [Min(0f)] public float DislivelloMassimo;
        [Tooltip("Secondi da restare nel raggio, solo per Ascolta senza dialogo.")]
        [Min(0f)] public float Durata;
        [Tooltip("L'id del dialogo in Dati/Dialoghi: per Parla, e per l'Ascolta che finisce col dialogo.")]
        public string IdDialogo;
        [Tooltip("Secondi dall'inizio di questo obiettivo; zero = nessun limite per questo obiettivo.")]
        [Min(0f)] public float TempoLimite;
        [Tooltip("Metri in pianta: da quanto la guardia che insegue è vicina al papa scatta CorteoDisturbato.")]
        [Min(0f)] public float RaggioCorteo;
        [Tooltip("Falliscono solo mentre questo obiettivo è quello attivo.")]
        public List<CondizioneFallimento> Fallimenti = new();

        [Header("Solo facoltativi")]
        [Tooltip("Primo indice dell'obiettivo principale in cui la tappa è attiva (0 = primo).")]
        [Min(0)] public int DaObiettivo;
        [Tooltip("Ultimo indice dell'obiettivo principale in cui la tappa è attiva, compreso.")]
        [Min(0)] public int AObiettivo;

        [Header("Notorietà")]
        [Tooltip("Entrando in questo obiettivo la notorietà va al massimo (la fuga del Guasto).")]
        public bool NotorietaMassima;
        [Tooltip("Alla fine dell'obiettivo il canto di Bice abbassa la notorietà come un cantastorie pagato, ma senza soldi, una volta sola.")]
        public bool CantoDiBice;
        [Tooltip("Un Raggiungi con questo flag non si chiude finché una guardia insegue Lucio: prima bisogna seminarle.")]
        public bool SenzaInseguitori;

        /// <summary>Fuggi può non avere un luogo e Parla ha il suo dialogo: nessuno dei due chiede un bersaglio.</summary>
        public bool VuoleBersaglio => Tipo is not (TipoObiettivo.Fuggi or TipoObiettivo.Parla);

        public bool UsaRaggio => Tipo is TipoObiettivo.Raggiungi or TipoObiettivo.Ascolta or TipoObiettivo.Segui or TipoObiettivo.Fuggi;

        /// <summary>
        /// I tipi che hanno un posto o un bersaglio da indicare sulla bussola e sulla mappa: Fuggi senza luogo resta fuori.
        /// </summary>
        public bool MostraSullaBussola => Tipo is TipoObiettivo.Raggiungi or TipoObiettivo.Ascolta or TipoObiettivo.Parla
            or TipoObiettivo.Segui or TipoObiettivo.Elimina or TipoObiettivo.Ruba;

        /// <summary>L'Ascolta con un dialogo non ha timer: finisce quando il dialogo finisce.</summary>
        public bool UsaDurata => Tipo == TipoObiettivo.Ascolta && !UsaDialogo;

        /// <summary>Vero per Parla e per l'Ascolta legata a un dialogo.</summary>
        public bool UsaDialogo => Tipo == TipoObiettivo.Parla ||
                                  (Tipo == TipoObiettivo.Ascolta && !string.IsNullOrWhiteSpace(IdDialogo));
    }
}
