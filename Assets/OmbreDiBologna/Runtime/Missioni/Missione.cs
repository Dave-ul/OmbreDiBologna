using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una missione data-driven: le tappe in sequenza, i fallimenti validi per tutta la missione e il tempo limite. Anno, data e
    /// ora sono testi (l'asset li mostra così come sono); i reparti che servono il gioco stanno altrove. L'asset lo crea un builder,
    /// con CreateAssetMenu per provarne uno a mano.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Missione", fileName = "Missione")]
    public sealed class Missione : ScriptableObject
    {
        [Tooltip("Identificativo stabile: non cambia con il titolo.")]
        public string Id;
        public string Titolo;
        [Tooltip("Testuale, come si legge in una carta del Cinquecento: \"1506\".")]
        public string Anno;
        [Tooltip("Testuale: \"20 ottobre 1506\".")]
        public string Data;
        [Tooltip("Testuale: \"giorno\", \"notte\", \"alba\".")]
        public string Ora;
        [Tooltip("Ora del giorno dell'inizio, da 0 a 24 (12 è mezzogiorno): la usa l'orologio.")]
        [Range(0f, 24f)] public float OraDelGiorno;

        [Tooltip("Secondi per finire la missione; zero vuol dire nessun limite.")]
        [Min(0f)] public float TempoLimite;

        [Tooltip("All'inizio del Fuggi tutte le guardie si mettono in caccia: spento se la fuga può restare silenziosa.")]
        public bool InseguimentoAlFuggi = true;

        public List<ObiettivoMissione> Obiettivi = new();
        [Tooltip("Valgono dalla prima all'ultima tappa.")]
        public List<CondizioneFallimento> Fallimenti = new();

        public bool HaTempoLimite => TempoLimite > 0f;

        /// <summary>
        /// Cosa manca o non torna nei dati, in italiano e per esteso; vuoto se la missione si può giocare. Si chiama prima della
        /// partita (o nel builder), così i dati sbagliati non fanno eccezioni a metà missione.
        /// </summary>
        public List<string> Valida()
        {
            var errori = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errori.Add("Manca l'id della missione.");
            if (string.IsNullOrWhiteSpace(Titolo)) errori.Add("Manca il titolo della missione.");
            if (Obiettivi == null || Obiettivi.Count == 0) errori.Add("La missione non ha obiettivi.");
            else
                for (var i = 0; i < Obiettivi.Count; i++)
                    ValidaObiettivo(i + 1, Obiettivi[i], errori);

            ValidaCondizioni("Missione", Fallimenti, errori);
            if (Contiene(Fallimenti, CondizioneFallimento.TempoScaduto) && !HaTempoLimite)
                errori.Add("TempoScaduto senza tempo limite: serve un tempo limite maggiore di zero.");
            return errori;
        }

        static void ValidaObiettivo(int numero, ObiettivoMissione obiettivo, List<string> errori)
        {
            var chi = $"Obiettivo {numero}";
            if (obiettivo == null)
            {
                errori.Add($"{chi}: manca.");
                return;
            }
            if (string.IsNullOrWhiteSpace(obiettivo.Descrizione)) errori.Add($"{chi}: manca la descrizione per l'HUD.");
            if (obiettivo.VuoleBersaglio && string.IsNullOrWhiteSpace(obiettivo.IdBersaglio))
                errori.Add($"{chi} ({obiettivo.Tipo}): manca l'id del bersaglio o del luogo.");
            if (obiettivo.UsaRaggio && obiettivo.Raggio <= 0f)
                errori.Add($"{chi} ({obiettivo.Tipo}): il raggio deve essere maggiore di zero.");
            if (obiettivo.UsaDurata && obiettivo.Durata <= 0f)
                errori.Add($"{chi} ({obiettivo.Tipo}): la durata deve essere maggiore di zero.");
            if (obiettivo.Tipo == TipoObiettivo.Parla && string.IsNullOrWhiteSpace(obiettivo.IdDialogo))
                errori.Add($"{chi} (Parla): manca l'id del dialogo.");
            ValidaCondizioni(chi, obiettivo.Fallimenti, errori);
            if (Contiene(obiettivo.Fallimenti, CondizioneFallimento.TempoScaduto) && obiettivo.TempoLimite <= 0f)
                errori.Add($"{chi}: TempoScaduto senza tempo limite: serve un tempo limite maggiore di zero.");
            if (Contiene(obiettivo.Fallimenti, CondizioneFallimento.CorteoDisturbato) && obiettivo.RaggioCorteo <= 0f)
                errori.Add($"{chi}: CorteoDisturbato senza raggio dal papa: serve un raggio maggiore di zero.");
        }

        static void ValidaCondizioni(string chi, List<CondizioneFallimento> condizioni, List<string> errori)
        {
            if (condizioni == null) return;
            foreach (var condizione in condizioni)
                if (condizione == CondizioneFallimento.Nessuna)
                    errori.Add($"{chi}: Nessuna non è una condizione di fallimento.");
        }

        public static bool Contiene(List<CondizioneFallimento> condizioni, CondizioneFallimento cercata) =>
            condizioni != null && condizioni.Contains(cercata);
    }
}
