using System;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quando un <see cref="ParlaCon"/> si può usare: solo sull'obiettivo attivo Parla, con il suo dialogo e il suo bersaglio.
    /// Così la stessa figura non parla durante un altro obiettivo né a missione finita.
    /// </summary>
    public static class RegoleParlaCon
    {
        public static bool Attiva(ObiettivoMissione obiettivo, string idBersaglio, string idDialogo)
        {
            if (obiettivo == null || obiettivo.Tipo != TipoObiettivo.Parla) return false;
            if (string.IsNullOrWhiteSpace(idDialogo)) return false;
            if (!string.Equals(obiettivo.IdDialogo, idDialogo, StringComparison.Ordinal)) return false;
            return string.IsNullOrWhiteSpace(idBersaglio) ||
                   string.Equals(obiettivo.IdBersaglio, idBersaglio, StringComparison.Ordinal);
        }
    }
}
