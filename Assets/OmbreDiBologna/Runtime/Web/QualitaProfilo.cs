using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quale livello di qualità usare nella prova profilo, letto dalle impostazioni per piattaforma del progetto
    /// (<c>ProjectSettings/QualitySettings.asset</c>): il Web usa il livello della piattaforma <c>WebGL</c>, così la prova in
    /// Editor misura la stessa pipeline del browser (ombre, cascate e risoluzione della shadow map). Si può chiedere un altro
    /// livello con <c>-qualita &lt;nome&gt;</c>. La logica è pura: legge il testo dell'asset, non il file.
    /// </summary>
    public static class QualitaProfilo
    {
        public const string PiattaformaWeb = "WebGL";
        public const string ArgomentoQualita = "-qualita";
        public const string SenzaNome = "(senza nome)";
        const string BloccoPiattaforme = "m_PerPlatformDefaultQuality:";
        const string ChiaveNome = "name:";

        /// <summary>I nomi dei livelli nell'ordine dell'indice, come li elenca l'asset.</summary>
        public static IReadOnlyList<string> Nomi(string testoAsset)
        {
            var nomi = new List<string>();
            if (string.IsNullOrEmpty(testoAsset)) return nomi;
            foreach (var riga in Righe(testoAsset))
            {
                var testo = riga.Trim();
                if (testo.StartsWith(BloccoPiattaforme, StringComparison.Ordinal)) break;
                if (!testo.StartsWith(ChiaveNome, StringComparison.Ordinal)) continue;
                var nome = testo[ChiaveNome.Length..].Trim();
                if (nome.Length > 0) nomi.Add(nome);
            }
            return nomi;
        }

        /// <summary>Il nome di un livello, o <see cref="SenzaNome"/> se l'indice non esiste.</summary>
        public static string NomeDi(string testoAsset, int livello)
        {
            var nomi = Nomi(testoAsset);
            return livello >= 0 && livello < nomi.Count ? nomi[livello] : SenzaNome;
        }

        /// <summary>
        /// Il guid dell'asset di pipeline di un livello (la riga <c>customRenderPipeline</c>, con il guid anche nella riga
        /// dopo); stringa vuota se quel livello non ha una pipeline sua o l'indice non esiste.
        /// </summary>
        public static string GuidPipelineDi(string testoAsset, int livello)
        {
            if (string.IsNullOrEmpty(testoAsset) || livello < 0) return "";
            var indice = -1;
            var nellaVoce = false;
            foreach (var riga in Righe(testoAsset))
            {
                var testo = riga.Trim();
                if (testo.StartsWith(BloccoPiattaforme, StringComparison.Ordinal)) break;
                // Ogni livello comincia con la voce di lista della serializzazione; le altre liste (piattaforme escluse)
                // non contano.
                if (testo.StartsWith("- ", StringComparison.Ordinal) && testo.Contains("serializedVersion", StringComparison.Ordinal))
                {
                    indice++;
                    nellaVoce = true;
                    continue;
                }
                if (indice != livello || !nellaVoce) continue;
                var guid = GuidDellaRiga(testo);
                if (!string.IsNullOrEmpty(guid)) return guid;
            }
            return "";
        }

        static string GuidDellaRiga(string testo)
        {
            var inizio = testo.IndexOf("guid:", StringComparison.Ordinal);
            if (inizio < 0) return "";
            var resto = testo[(inizio + "guid:".Length)..].TrimStart();
            var fine = resto.IndexOfAny(new[] { ',', '}', ' ' });
            var guid = (fine < 0 ? resto : resto[..fine]).Trim();
            return guid == "0" ? "" : guid;
        }

        /// <summary>L'indice del livello che la piattaforma usa di default, <c>-1</c> se l'asset non lo dice.</summary>
        public static int LivelloDi(string testoAsset, string piattaforma)
        {
            if (string.IsNullOrEmpty(testoAsset) || string.IsNullOrWhiteSpace(piattaforma)) return -1;
            var nelBlocco = false;
            foreach (var riga in Righe(testoAsset))
            {
                var testo = riga.Trim();
                if (!nelBlocco)
                {
                    if (testo.StartsWith(BloccoPiattaforme, StringComparison.Ordinal)) nelBlocco = true;
                    continue;
                }
                var duePunti = testo.IndexOf(':');
                if (duePunti <= 0) continue;
                if (!string.Equals(testo[..duePunti], piattaforma, StringComparison.Ordinal)) continue;
                return int.TryParse(testo[(duePunti + 1)..].Trim(), out var livello) ? livello : -1;
            }
            return -1;
        }

        /// <summary>
        /// Il livello da usare: quello chiesto per nome se c'è, altrimenti quello della piattaforma. <c>-1</c> quando il nome
        /// non esiste o la piattaforma non è elencata: chi chiama tiene il livello che c'era.
        /// </summary>
        public static int Scegli(string testoAsset, string piattaforma, string richiesto)
        {
            var nomi = Nomi(testoAsset);
            if (!string.IsNullOrWhiteSpace(richiesto))
            {
                for (var i = 0; i < nomi.Count; i++)
                    if (string.Equals(nomi[i], richiesto.Trim(), StringComparison.OrdinalIgnoreCase))
                        return i;
                return -1;
            }
            var livello = LivelloDi(testoAsset, piattaforma);
            return livello >= 0 && livello < nomi.Count ? livello : -1;
        }

        static IEnumerable<string> Righe(string testo) =>
            testo.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    }
}
