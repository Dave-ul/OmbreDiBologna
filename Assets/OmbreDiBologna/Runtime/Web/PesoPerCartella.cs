using System.Collections.Generic;
using System.Linq;

namespace OmbreDiBologna
{
    /// <summary>Una riga del peso dello ZIP: una cartella e i suoi byte.</summary>
    public readonly struct PesoCartella
    {
        public PesoCartella(string cartella, long byteInteri)
        {
            Cartella = cartella;
            Byte = byteInteri;
        }

        public string Cartella { get; }
        public long Byte { get; }
    }

    /// <summary>
    /// Il peso della build per cartella, dal BuildReport: gli asset del gioco per cartella e sottocartella
    /// (<c>Assets/OmbreDiBologna/Audio/Effetti</c>), i pacchetti uno per pacchetto (<c>Packages/com.unity…</c>), gli altri
    /// asset di <c>Assets</c> per cartella, e le risorse interne di Unity tutte insieme. Le righe vanno dalla più pesante,
    /// col totale in fondo e i numeri sempre col punto.
    /// </summary>
    public static class PesoPerCartella
    {
        public const string RisorseInterne = "Unity (risorse interne)";
        public const string Intestazione = "cartella\tbyte\tMB";
        const string CartellaGioco = "Assets/OmbreDiBologna";
        const double BytePerMB = 1024.0 * 1024.0;

        /// <summary>La cartella di un asset del BuildReport; le risorse interne di Unity finiscono tutte insieme.</summary>
        public static string GruppoDi(string percorso)
        {
            if (string.IsNullOrWhiteSpace(percorso)) return RisorseInterne;
            var pezzi = percorso.Replace('\\', '/').Split('/').Where(p => p.Length > 0).ToArray();
            // L'ultimo pezzo è il file: restano le cartelle.
            var cartelle = pezzi.Length > 1 ? pezzi.Take(pezzi.Length - 1).ToArray() : new[] { pezzi[0] };
            if (cartelle[0] == "Packages" && cartelle.Length > 1) return "Packages/" + cartelle[1];
            if (cartelle[0] != "Assets") return RisorseInterne;
            if (cartelle.Length > 1 && cartelle[1] == "OmbreDiBologna")
                return string.Join("/", cartelle.Take(4));
            return string.Join("/", cartelle.Take(2));
        }

        /// <summary>Le cartelle con i loro byte, dalla più pesante (a pari peso l'ordine alfabetico).</summary>
        public static IReadOnlyList<PesoCartella> Raggruppa(IEnumerable<KeyValuePair<string, long>> asset)
        {
            var somme = new Dictionary<string, long>();
            if (asset != null)
            {
                foreach (var voce in asset)
                {
                    var cartella = GruppoDi(voce.Key);
                    somme[cartella] = somme.TryGetValue(cartella, out var bytePrima) ? bytePrima + voce.Value : voce.Value;
                }
            }
            return somme.Select(voce => new PesoCartella(voce.Key, voce.Value))
                .OrderByDescending(voce => voce.Byte)
                .ThenBy(voce => voce.Cartella)
                .ToList();
        }

        /// <summary>Il TSV per il file: intestazione, una riga per cartella e il totale.</summary>
        public static string Tsv(IEnumerable<KeyValuePair<string, long>> asset)
        {
            var pesi = Raggruppa(asset);
            var righe = new List<string> { Intestazione };
            righe.AddRange(pesi.Select(peso => $"{peso.Cartella}\t{peso.Byte}\t{Megabyte(peso.Byte)}"));
            var totale = pesi.Sum(peso => peso.Byte);
            righe.Add($"TOTALE\t{totale}\t{Megabyte(totale)}");
            return string.Join("\n", righe) + "\n";
        }

        static string Megabyte(long byteInteri) => Numero.Testo(byteInteri / BytePerMB, 1);
    }
}
