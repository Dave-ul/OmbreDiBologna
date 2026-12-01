using System;
using System.IO;

namespace OmbreDiBologna
{
    /// <summary>
    /// Scrittura dei file JSON: prima un .tmp, poi la sostituzione, così un'interruzione non lascia un file a metà; un file
    /// che non si riesce a leggere si sposta accanto a sé come .rotto invece di perderlo. Dopo ogni modifica chiede la
    /// sincronizzazione: nel browser la cartella dei dati sta in IndexedDB e senza quella i file non restano.
    /// </summary>
    public static class FileJson
    {
        public const string SuffissoTemporaneo = ".tmp";
        public const string SuffissoRotto = ".rotto";
        public const string SuffissoVecchio = ".vecchio";

        public static void Scrivi(string percorso, string testo)
        {
            Controlla(percorso);
            var cartella = Path.GetDirectoryName(percorso);
            if (!string.IsNullOrEmpty(cartella)) Directory.CreateDirectory(cartella);
            var temporaneo = percorso + SuffissoTemporaneo;
            File.WriteAllText(temporaneo, testo ?? "");
            if (File.Exists(percorso)) File.Replace(temporaneo, percorso, null);
            else File.Move(temporaneo, percorso);
            SincronizzazioneFile.DopoModifica();
        }

        /// <summary>Torna il testo del file, o null se non c'è.</summary>
        public static string Leggi(string percorso)
        {
            Controlla(percorso);
            return File.Exists(percorso) ? File.ReadAllText(percorso) : null;
        }

        /// <summary>Sposta un file illeggibile accanto a sé con .rotto e torna il percorso nuovo.</summary>
        public static string MettiDaParte(string percorso)
        {
            Controlla(percorso);
            var rotto = percorso + SuffissoRotto;
            if (File.Exists(rotto)) File.Delete(rotto);
            File.Move(percorso, rotto);
            SincronizzazioneFile.DopoModifica();
            return rotto;
        }

        /// <summary>Mette da parte un salvataggio come .vecchio (nuova partita); null se il file non c'era.</summary>
        public static string MettiDaParteVecchio(string percorso)
        {
            Controlla(percorso);
            if (!File.Exists(percorso)) return null;
            var vecchio = percorso + SuffissoVecchio;
            if (File.Exists(vecchio)) File.Delete(vecchio);
            File.Move(percorso, vecchio);
            SincronizzazioneFile.DopoModifica();
            return vecchio;
        }

        static void Controlla(string percorso)
        {
            if (string.IsNullOrWhiteSpace(percorso)) throw new ArgumentException("manca il percorso", nameof(percorso));
        }
    }
}
