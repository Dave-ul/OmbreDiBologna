using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il puntatore del mouse e la pausa. Nel browser Esc toglie il blocco senza che il gioco riceva il tasto: se il
    /// blocco cade da solo mentre si gioca, la pausa si apre lo stesso. Sul desktop, e quando il blocco l'abbiamo tolto
    /// noi (pausa aperta, cursore libero), non succede niente.
    /// </summary>
    public static class RegoleCursore
    {
        /// <summary>Vero se il blocco è caduto per colpa del browser e va aperta la pausa.</summary>
        public static bool ApriPausa(CursorLockMode prima, CursorLockMode adesso, bool toltoDaNoi, bool schermataAperta,
            bool browser)
        {
            if (!browser || schermataAperta || toltoDaNoi) return false;
            return prima == CursorLockMode.Locked && adesso != CursorLockMode.Locked;
        }
    }
}
