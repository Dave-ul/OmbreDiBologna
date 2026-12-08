using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le righe dei facoltativi nell'HUD: il conto di quelli salvati e il messaggio di ognuno preso. Il conto si vede solo
    /// mentre l'obiettivo principale in corso apre la finestra dei facoltativi (nel Guasto l'obiettivo del crollo).
    /// </summary>
    public static class TestiFacoltativi
    {
        public static string Riga(int salvati, int totali)
        {
            var massimo = Mathf.Max(0, totali);
            return $"Salvati: {Mathf.Clamp(salvati, 0, massimo)}/{massimo}";
        }

        /// <summary>Il messaggio breve di un facoltativo preso, con la sua descrizione se c'è.</summary>
        public static string Preso(string descrizione) =>
            string.IsNullOrWhiteSpace(descrizione) ? "Salvato" : "Salvato: " + descrizione.Trim();

        /// <summary>Vero se l'obiettivo attivo è dentro la finestra di almeno un facoltativo della missione.</summary>
        public static bool Mostra(int indiceObiettivo, Missione missione)
        {
            if (missione == null || missione.Facoltativi == null) return false;
            foreach (var facoltativo in missione.Facoltativi)
                if (FacoltativiMissione.Attivo(facoltativo, indiceObiettivo)) return true;
            return false;
        }
    }
}
