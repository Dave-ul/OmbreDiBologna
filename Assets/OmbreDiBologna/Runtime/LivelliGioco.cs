using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Nomi dei livelli fisici del gioco (il builder li aggiunge al TagManager) e maschere che ne servono a runtime.</summary>
    public static class LivelliGioco
    {
        public const string Giocatore = "Giocatore";
        public const string Guardie = "Guardie";
        public const string Folla = "Folla";
        public const string Dettagli = "Dettagli";

        /// <summary>Guardie e popolani: si urtano, ma non sono muri da scavalcare né bordi da prendere.</summary>
        public static int Persone => LayerMask.GetMask(Guardie, Folla);
    }
}
