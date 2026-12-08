using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le campane sull'ora del ciclo giorno-notte: quando l'ora intera cambia dice quanti rintocchi suonare (1-12, con
    /// mezzogiorno e mezzanotte a 12) e non ripete l'ora già annunciata. Con il tempo accelerato o con un salto d'ora suona
    /// una volta sola l'ora d'arrivo, non tutte quelle saltate.
    /// </summary>
    public sealed class RintocchiCampane
    {
        /// <summary>L'ora costruita è già annunciata: le campane suonano al cambio d'ora, non all'avvio.</summary>
        public RintocchiCampane(float oraIniziale) => OraAnnunciata = OraIntera(oraIniziale);

        public int OraAnnunciata { get; private set; }

        /// <summary>Vero se l'ora intera è cambiata: <paramref name="rintocchi"/> è quanti ne vanno suonati adesso.</summary>
        public bool Aggiorna(float ora, out int rintocchi)
        {
            var intera = OraIntera(ora);
            if (intera == OraAnnunciata)
            {
                rintocchi = 0;
                return false;
            }
            OraAnnunciata = intera;
            rintocchi = Rintocchi(ora);
            return true;
        }

        /// <summary>I rintocchi dell'ora in corso: da 1 a 12, mezzanotte e mezzogiorno a 12.</summary>
        public static int Rintocchi(float ora)
        {
            var dodici = OraIntera(ora) % 12;
            return dodici == 0 ? 12 : dodici;
        }

        static int OraIntera(float ora)
        {
            if (float.IsNaN(ora)) throw new ArgumentOutOfRangeException(nameof(ora), ora, "L'ora non può essere NaN.");
            var intera = (int)Math.Floor(ora) % 24;
            return intera < 0 ? intera + 24 : intera;
        }
    }
}
