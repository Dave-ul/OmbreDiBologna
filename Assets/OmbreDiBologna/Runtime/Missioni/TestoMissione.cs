namespace OmbreDiBologna
{
    /// <summary>Le righe delle missioni per l'HUD: i motivi del fallimento in italiano e i tre messaggi del design.</summary>
    public static class TestoMissione
    {
        public const string Riuscita = "Missione riuscita";
        /// <summary>Al posto dell'obiettivo Raggiungi con <see cref="ObiettivoMissione.SenzaInseguitori"/> finché inseguono.</summary>
        public const string SeminaGliInseguitori = "Semina le guardie prima di raggiungere Bice";

        public static string Motivo(CondizioneFallimento motivo) => motivo switch
        {
            CondizioneFallimento.LucioSconfitto => "Lucio è stato sconfitto",
            CondizioneFallimento.Avvistato => "Lucio è stato visto",
            CondizioneFallimento.BersaglioPerso => "il bersaglio è stato perso",
            CondizioneFallimento.BersaglioUcciso => "il bersaglio è stato ucciso",
            CondizioneFallimento.TempoScaduto => "il tempo è scaduto",
            CondizioneFallimento.Allarme => "la città è in allarme",
            CondizioneFallimento.CorteoDisturbato => "il corteo è stato disturbato",
            _ => "",
        };

        public static string Fallimento(CondizioneFallimento motivo) => $"Missione fallita: {Motivo(motivo)}";

        public static string Completato(string descrizione) => $"Obiettivo completato: {descrizione}";
    }
}
