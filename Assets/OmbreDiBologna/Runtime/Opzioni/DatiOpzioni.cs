using System;

namespace OmbreDiBologna
{
    /// <summary>Le opzioni scelte dal giocatore, salvate in un file loro (versione 1).</summary>
    [Serializable]
    public sealed class DatiOpzioni
    {
        public const int VersioneAttuale = 1;

        public int Versione = VersioneAttuale;
        /// <summary>Moltiplicatore della sensibilità della telecamera, non i gradi per pixel.</summary>
        public float Sensibilita;
        /// <summary>Da 0 (spento) a 1 (tutto).</summary>
        public float Volume;
        public bool Sottotitoli;
        /// <summary>Scala dei testi dell'interfaccia, 1 = come disegnata.</summary>
        public float DimensioneTesti;
        /// <summary>La giuria apre tutti i capitoli; un file senza il campo vale falso.</summary>
        public bool SbloccaTutto;

        public static DatiOpzioni Predefinite(ConfigOpzioni config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            return new DatiOpzioni
            {
                Versione = VersioneAttuale,
                Sensibilita = config.SensibilitaPredefinita,
                Volume = config.VolumePredefinito,
                Sottotitoli = config.SottotitoliPredefiniti,
                DimensioneTesti = config.DimensioneTestiPredefinita,
            };
        }

        public DatiOpzioni Copia() => new()
        {
            Versione = Versione,
            Sensibilita = Sensibilita,
            Volume = Volume,
            Sottotitoli = Sottotitoli,
            DimensioneTesti = DimensioneTesti,
            SbloccaTutto = SbloccaTutto,
        };
    }
}
