using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>I luoghi principali prendono l'altezza dalla loro riga di altezze-1506.tsv.</summary>
    public static class AltezzeLuoghi
    {
        /// <summary>Sostituisce l'altezza di ogni luogo con quella della sua riga; un luogo senza riga è un errore.</summary>
        public static void Applica(IEnumerable<LuogoDati> luoghi, TabellaAltezze tabella)
        {
            foreach (var luogo in luoghi) luogo.Altezza = tabella.Altezza(luogo.Nome);
        }

        /// <summary>
        /// Muri di una navata coperta a capanna perché il colmo arrivi all'altezza della riga (la facciata di San Petronio):
        /// la cima, non la gronda, è la quota del 1506.
        /// </summary>
        public static float MuriSottoIlColmo(float cima, float larghezza, float gronda, float pendenza) =>
            cima - Tetto.AltezzaColmo(larghezza, gronda, pendenza);
    }
}
