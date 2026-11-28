using System;

namespace OmbreDiBologna
{
    /// <summary>Ora del giorno di gioco (0-24, ora solare vera) e giorni passati da quando la scena è partita.</summary>
    public sealed class OrologioGiorno
    {
        public const float OreInUnGiorno = 24f;
        const float MinutiInUnOra = 60f;

        public OrologioGiorno(float oraIniziale) => Imposta(oraIniziale);

        public float Ora { get; private set; }
        public int GiorniPassati { get; private set; }

        public void Imposta(float ora)
        {
            if (ora is < 0f or >= OreInUnGiorno || float.IsNaN(ora))
                throw new ArgumentOutOfRangeException(nameof(ora), ora, "L'ora va da 0 a meno di 24.");
            Ora = ora;
        }

        /// <summary>Fa passare <paramref name="secondi"/> reali a <paramref name="minutiPerSecondo"/> minuti di gioco l'uno.</summary>
        public void Avanza(float secondi, float minutiPerSecondo)
        {
            if (secondi < 0f) throw new ArgumentOutOfRangeException(nameof(secondi), secondi, "Il tempo non torna indietro.");
            if (minutiPerSecondo < 0f) throw new ArgumentOutOfRangeException(nameof(minutiPerSecondo), minutiPerSecondo, "Il ritmo non può essere negativo.");
            var ora = (double)Ora + (double)secondi * minutiPerSecondo / MinutiInUnOra;
            var giorni = (int)Math.Floor(ora / OreInUnGiorno);
            GiorniPassati += giorni;
            Ora = (float)(ora - giorni * (double)OreInUnGiorno);
            if (Ora >= OreInUnGiorno) Ora = 0f;
        }
    }
}
