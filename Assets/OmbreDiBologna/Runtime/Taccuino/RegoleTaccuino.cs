using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Le regole del taccuino che stanno nei testi: la riga "Oggi puoi vedere ..." del luogo principale.</summary>
    public static class RegoleTaccuino
    {
        /// <summary>
        /// Quanto aspetta il ricaricamento della scena a missione riuscita: la battuta del conto più la riga "Oggi puoi
        /// vedere ..." che viene dopo. Una riga negativa o nulla non accorcia l'attesa della battuta.
        /// </summary>
        public static float SecondiConRiga(float secondiBattuta, float secondiRiga) =>
            secondiBattuta + Math.Max(0f, secondiRiga);

        /// <summary>La riga breve del luogo principale della missione; null se nessun luogo lo è.</summary>
        public static string RigaOggi(string idMissione, IEnumerable<SchedaLuogo> schede)
        {
            if (string.IsNullOrWhiteSpace(idMissione)) return null;
            foreach (var scheda in schede ?? Array.Empty<SchedaLuogo>())
                if (scheda != null && scheda.PrincipaleDiMissione(idMissione))
                    return scheda.OggiBreve;
            return null;
        }
    }
}
