namespace OmbreDiBologna
{
    /// <summary>Cosa chiede un obiettivo della missione.</summary>
    public enum TipoObiettivo
    {
        /// <summary>Entrare nel raggio di un luogo (o di una persona).</summary>
        Raggiungi,
        /// <summary>Restare nel raggio per <see cref="ObiettivoMissione.Durata"/> secondi di fila.</summary>
        Ascolta,
        /// <summary>Seguire un bersaglio senza allontanarsi oltre il raggio e senza farsi vedere.</summary>
        Segui,
        /// <summary>Il bersaglio non è più vivo.</summary>
        Elimina,
        /// <summary>Raccogliere l'oggetto indicato.</summary>
        Ruba,
        /// <summary>Nessuno che insegue più, fuori dal raggio di ricerca, o al luogo di fuga.</summary>
        Fuggi,
        /// <summary>Parlare con qualcuno fino alla fine del suo dialogo (<see cref="ObiettivoMissione.IdDialogo"/>).</summary>
        Parla,
    }

    /// <summary>Perché una missione fallisce. <see cref="Nessuna"/> vuol dire "non è fallita".</summary>
    public enum CondizioneFallimento
    {
        Nessuna = 0,
        LucioSconfitto,
        /// <summary>Una guardia vede Lucio.</summary>
        Avvistato,
        /// <summary>In un <see cref="TipoObiettivo.Segui"/>: il bersaglio è fuori dal raggio.</summary>
        BersaglioPerso,
        BersaglioUcciso,
        /// <summary>Passato il <see cref="Missione.TempoLimite"/>.</summary>
        TempoScaduto,
        /// <summary>La città è in allarme.</summary>
        Allarme,
        /// <summary>Una guardia insegue Lucio a meno di <see cref="ObiettivoMissione.RaggioCorteo"/> dal papa in movimento.</summary>
        CorteoDisturbato,
    }
}
