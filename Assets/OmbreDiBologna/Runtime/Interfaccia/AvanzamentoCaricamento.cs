using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>In che punto del caricamento siamo: la scena si legge, si attiva, i quartieri si aprono.</summary>
    public enum FaseCaricamento
    {
        Lettura,
        Attivazione,
        Quartieri,
    }

    /// <summary>
    /// La barra del caricamento senza MonoBehaviour: dalla frazione di <c>AsyncOperation.progress</c> alla frazione da 0 a 1,
    /// alla percentuale e alla riga che dice cosa succede. <c>progress</c> si ferma a 0,9 finché la scena non si attiva,
    /// poi salta a 1: la lettura arriva a 90 %, l'attivazione e i quartieri chiudono la barra.
    /// </summary>
    public static class AvanzamentoCaricamento
    {
        /// <summary>Dove si ferma <c>AsyncOperation.progress</c> prima che la scena si attivi.</summary>
        public const float ProgressoPrimaDellAttivazione = 0.9f;

        public const string TestoAttivazione = "Preparo la città…";
        public const string TestoQuartieri = "Apro i quartieri…";

        const string ModelloLettura = "Carico {0}… {1} %";
        const string NomeBologna = "Bologna";
        const string NomeMenu = "Menu principale";

        /// <summary>La frazione da 0 a 1; la lettura si ferma a 0,9, le altre fasi chiudono la barra.</summary>
        public static float Frazione(float progresso, FaseCaricamento fase) =>
            fase == FaseCaricamento.Lettura ? Mathf.Clamp(progresso, 0f, ProgressoPrimaDellAttivazione) : 1f;

        /// <summary>La percentuale scritta accanto alla barra.</summary>
        public static int Percentuale(float progresso, FaseCaricamento fase) =>
            Mathf.RoundToInt(100f * Frazione(progresso, fase));

        /// <summary>La riga sotto la barra: "Carico Bologna… 60 %", "Preparo la città…", "Apro i quartieri…".</summary>
        public static string Testo(string scena, float progresso, FaseCaricamento fase) => fase switch
        {
            FaseCaricamento.Lettura => string.Format(ModelloLettura, NomeBreve(scena), Percentuale(progresso, fase)),
            FaseCaricamento.Attivazione => TestoAttivazione,
            _ => TestoQuartieri,
        };

        /// <summary>Il nome della scena come lo legge il giocatore: "Bologna1506" è "Bologna".</summary>
        public static string NomeBreve(string scena) => scena switch
        {
            MenuPrincipale.NomeScenaGioco => NomeBologna,
            SchermateGioco.ScenaMenu => NomeMenu,
            _ => scena,
        };
    }
}
