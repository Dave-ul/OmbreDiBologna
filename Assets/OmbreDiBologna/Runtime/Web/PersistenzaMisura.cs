using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OmbreDiBologna
{
    /// <summary>
    /// La prova della persistenza della misura nel browser: un contatore di avvii in <c>misura-persistenza.json</c> nella
    /// cartella dei dati (<see cref="PercorsiDati"/>). Un file mancante o illeggibile vale il primo avvio; ogni avvio
    /// riscrive il numero aumentato di uno, con <see cref="FileJson"/> che chiede la sincronizzazione di IndexedDB. Se la
    /// seconda apertura della pagina legge ancora <c>nessuna</c>, i file non stanno sopravvivendo al ricaricamento.
    /// </summary>
    public static class PersistenzaMisura
    {
        public const string NomeFile = "misura-persistenza.json";
        public const string RigaNessuna = "nessuna";
        const string Chiave = "avvii";

        /// <summary>Il percorso del contatore nella cartella dei dati del gioco.</summary>
        public static string Percorso => Path.Combine(PercorsiDati.Cartella, NomeFile);

        /// <summary>Il numero dell'avvio precedente nel testo del file; null se manca, è vuoto o non si legge.</summary>
        public static int? Precedente(string testo)
        {
            if (string.IsNullOrWhiteSpace(testo)) return null;
            try
            {
                var valore = JObject.Parse(testo)[Chiave];
                if (valore == null || valore.Type != JTokenType.Integer) return null;
                var numero = valore.Value<long>();
                return numero >= 0 && numero <= int.MaxValue ? (int)numero : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Il numero del prossimo avvio: il primo è 1.</summary>
        public static int Prossimo(int? precedente) => precedente.GetValueOrDefault() + 1;

        /// <summary>Il testo del file per il numero dato.</summary>
        public static string Testo(int avvii) => $"{{\"{Chiave}\": {avvii.ToString(CultureInfo.InvariantCulture)}}}";

        /// <summary>La riga di console con il numero precedente, o <c>nessuna</c> al primo avvio.</summary>
        public static string Riga(int? precedente) =>
            $"{DatiMisura.Prefisso} persistenza precedente="
            + (precedente.HasValue ? precedente.Value.ToString(CultureInfo.InvariantCulture) : RigaNessuna);

        /// <summary>Il numero dell'avvio precedente dal file; null se il file non c'è o non si legge.</summary>
        public static int? Leggi() => Precedente(FileJson.Leggi(Percorso));

        /// <summary>Scrive il numero dell'avvio appena iniziato (con la sincronizzazione dei file).</summary>
        public static void Scrivi(int avvii) => FileJson.Scrivi(Percorso, Testo(avvii));
    }
}
