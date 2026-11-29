namespace OmbreDiBologna
{
    /// <summary>La ruota degli attrezzi: uno scelto alla volta, che gira in tondo in tutti e due i versi.</summary>
    public sealed class RuotaAttrezzi
    {
        /// <summary>Gradi della ruota; i tipi seguono l'ordine di <see cref="TipiAttrezzo.Tutti"/>.</summary>
        int Indice => (int)Scelto;

        public TipoAttrezzo Scelto { get; private set; } = TipoAttrezzo.Coltelli;

        /// <summary>Passa al tipo dopo; dall'ultimo torna al primo.</summary>
        public void Successivo() => Scelto = TipiAttrezzo.Tutti[(Indice + 1) % TipiAttrezzo.Tutti.Length];

        /// <summary>Passa al tipo prima; dal primo torna all'ultimo.</summary>
        public void Precedente() =>
            Scelto = TipiAttrezzo.Tutti[(Indice - 1 + TipiAttrezzo.Tutti.Length) % TipiAttrezzo.Tutti.Length];

        public void Scegli(TipoAttrezzo tipo) => Scelto = tipo;

        /// <summary>Sceglie il tipo all'indice della ruota; falso e niente cambiato fuori da 0..2.</summary>
        public bool Scegli(int indice)
        {
            if (indice < 0 || indice >= TipiAttrezzo.Tutti.Length) return false;
            Scelto = TipiAttrezzo.Tutti[indice];
            return true;
        }
    }
}
