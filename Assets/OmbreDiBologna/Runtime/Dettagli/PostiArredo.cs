using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OmbreDiBologna
{
    /// <summary>Un posto d'arredo scritto dal builder in un TSV, con il suo indice dentro il tipo.</summary>
    public sealed class PostoArredoScritto
    {
        public TipoArredo Tipo;
        public int Indice;
        public UnityEngine.Vector2 Posizione;
        public float Imbardata;
        public UnityEngine.Vector2 Misura;
        public float Altezza;
        /// <summary>Quota del centro visivo dell'oggetto da terra: per l'edicola sta in alto, per i panni alla corda.</summary>
        public float Centro;
    }

    /// <summary>
    /// I posti dell'arredo in un piccolo TSV: il builder li scrive perché dopo l'unione delle mesh gli oggetti
    /// singoli non esistono più, e le fotografie devono poterli ritrovare senza lasciare oggetti nella scena.
    /// </summary>
    public static class PostiArredo
    {
        public const string Intestazione = "tipo\tindice\tx\tz\timbardata\tlarghezza\tprofondita\taltezza\tcentro";
        const int Campi = 9;
        static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

        public static string Scrivi(IEnumerable<PostoArredo> posti)
        {
            var testo = new StringBuilder();
            testo.AppendLine(Intestazione);
            var indici = new Dictionary<TipoArredo, int>();
            foreach (var posto in posti)
            {
                var indice = indici.TryGetValue(posto.Tipo, out var quanti) ? quanti : 0;
                indici[posto.Tipo] = indice + 1;
                testo.Append(posto.Tipo).Append('\t').Append(indice).Append('\t')
                    .Append(Numero(posto.Posizione.x)).Append('\t').Append(Numero(posto.Posizione.y)).Append('\t')
                    .Append(Numero(posto.Imbardata)).Append('\t').Append(Numero(posto.Misura.x)).Append('\t')
                    .Append(Numero(posto.Misura.y)).Append('\t').Append(Numero(posto.Altezza)).Append('\t')
                    .Append(Numero(posto.Centro)).AppendLine();
            }
            return testo.ToString();
        }

        public static List<PostoArredoScritto> Leggi(string testo)
        {
            var esito = new List<PostoArredoScritto>();
            if (string.IsNullOrWhiteSpace(testo)) return esito;
            var righe = testo.Replace("\r", "").Split('\n');
            if (righe[0].Trim() != Intestazione)
                throw new FormatException($"arredo, riga 1: l'intestazione deve essere \"{Intestazione}\"");
            var indici = new Dictionary<(TipoArredo, int), bool>();
            for (var i = 1; i < righe.Length; i++)
            {
                if (righe[i].Trim().Length == 0) continue;
                var campi = righe[i].Split('\t');
                if (campi.Length != Campi)
                    throw new FormatException($"arredo, riga {i + 1}: servono {Campi} campi separati da tabulazioni");
                var posto = Riga(campi, i + 1);
                if (!indici.TryAdd((posto.Tipo, posto.Indice), true))
                    throw new FormatException($"arredo, riga {i + 1}: {posto.Tipo} {posto.Indice} è già usato");
                esito.Add(posto);
            }
            return esito;
        }

        public static PostoArredoScritto Trova(IEnumerable<PostoArredoScritto> posti, TipoArredo tipo, int indice)
        {
            foreach (var posto in posti)
                if (posto.Tipo == tipo && posto.Indice == indice) return posto;
            return null;
        }

        /// <summary>Legge il nome di un soggetto tipo "Arredo Botte 3"; null se non è un arredo.</summary>
        public static bool ProvaNome(string soggetto, out TipoArredo tipo, out int indice)
        {
            tipo = default;
            indice = 0;
            if (string.IsNullOrWhiteSpace(soggetto)) return false;
            var parti = soggetto.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parti.Length != 3 || parti[0] != "Arredo") return false;
            if (!Enum.TryParse(parti[1], false, out tipo) || !Enum.IsDefined(typeof(TipoArredo), tipo)) return false;
            return int.TryParse(parti[2], NumberStyles.Integer, Cultura, out indice) && indice >= 0;
        }

        static PostoArredoScritto Riga(string[] campi, int riga)
        {
            if (!Enum.TryParse(campi[0].Trim(), false, out TipoArredo tipo) || !Enum.IsDefined(typeof(TipoArredo), tipo))
                throw new FormatException($"arredo, riga {riga}: tipo sconosciuto \"{campi[0]}\"");
            var indice = Intero(campi[1], riga);
            if (indice < 0) throw new FormatException($"arredo, riga {riga}: indice negativo");
            var x = Numero(campi[2], riga);
            var z = Numero(campi[3], riga);
            var imbardata = Numero(campi[4], riga);
            var larghezza = Numero(campi[5], riga);
            var profondita = Numero(campi[6], riga);
            var altezza = Numero(campi[7], riga);
            var centro = Numero(campi[8], riga);
            if (larghezza <= 0f || profondita <= 0f || altezza <= 0f)
                throw new FormatException($"arredo, riga {riga}: misure non positive");
            return new PostoArredoScritto
            {
                Tipo = tipo, Indice = indice, Posizione = new UnityEngine.Vector2(x, z), Imbardata = imbardata,
                Misura = new UnityEngine.Vector2(larghezza, profondita), Altezza = altezza, Centro = centro,
            };
        }

        static int Intero(string testo, int riga) =>
            int.TryParse(testo.Trim(), NumberStyles.Integer, Cultura, out var valore)
                ? valore
                : throw new FormatException($"arredo, riga {riga}: \"{testo}\" non è un numero intero");

        static float Numero(string testo, int riga) =>
            float.TryParse(testo.Trim(), NumberStyles.Float, Cultura, out var valore)
                ? valore
                : throw new FormatException($"arredo, riga {riga}: \"{testo}\" non è un numero");

        static string Numero(float valore) => valore.ToString("0.###", Cultura);
    }
}
