namespace OmbreDiBologna
{
    /// <summary>Come è andata la lettura di un file di dati: letto, letto e portato alla versione attuale, o rifiutato.</summary>
    public enum StatoCaricamento
    {
        Ok,
        Migrato,
        Rifiutato,
    }

    /// <summary>L'esito di una lettura: i dati con il loro stato e, quando serve, il motivo (anche quando è andata bene).</summary>
    public sealed class EsitoCaricamento<T>
    {
        EsitoCaricamento(StatoCaricamento stato, T dati, string motivo)
        {
            Stato = stato;
            Dati = dati;
            Motivo = motivo ?? "";
        }

        public StatoCaricamento Stato { get; }
        /// <summary>I dati letti; null se la lettura è stata rifiutata.</summary>
        public T Dati { get; }
        /// <summary>Perché è stata rifiutata, o cosa è stato aggiustato o migrato.</summary>
        public string Motivo { get; }

        public bool Riuscito => Stato != StatoCaricamento.Rifiutato;

        public static EsitoCaricamento<T> Accettato(T dati, StatoCaricamento stato, string motivo = "") =>
            new(stato, dati, motivo);

        public static EsitoCaricamento<T> Rifiutato(string motivo) => new(StatoCaricamento.Rifiutato, default, motivo);
    }
}
