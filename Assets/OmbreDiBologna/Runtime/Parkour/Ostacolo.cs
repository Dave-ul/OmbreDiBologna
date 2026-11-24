using System.Collections.Generic;

namespace OmbreDiBologna
{
    public enum TipoOstacolo { Nessuno, Volteggio, Salita }

    /// <summary>Misura e classifica un ostacolo davanti a Nerina in corsa libera.</summary>
    public static class Ostacolo
    {
        /// <summary>
        /// Spessore dell'ostacolo: <paramref name="quote"/> sono le cime lette a passi di <paramref name="passo"/>
        /// dalla faccia in poi (meno infinito se il raggio non tocca niente); si contano quelle consecutive
        /// non sotto <paramref name="soglia"/>.
        /// </summary>
        public static float Profondita(IReadOnlyList<float> quote, float passo, float soglia)
        {
            var sopra = 0;
            while (sopra < quote.Count && quote[sopra] >= soglia) sopra++;
            return sopra * passo;
        }

        public static TipoOstacolo Classifica(float altezza, float profondita, ConfigParkour config)
        {
            if (altezza <= config.AltezzaMinimaOstacolo || altezza > config.AltezzaMassimaOstacolo) return TipoOstacolo.Nessuno;
            if (profondita <= 0f) return TipoOstacolo.Nessuno;
            if (profondita <= config.ProfonditaMassimaVolteggio) return TipoOstacolo.Volteggio;
            return altezza >= config.AltezzaMinimaSalita ? TipoOstacolo.Salita : TipoOstacolo.Nessuno;
        }
    }
}
