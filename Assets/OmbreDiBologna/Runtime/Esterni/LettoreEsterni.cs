using System;
using System.Collections.Generic;
using System.IO;

namespace OmbreDiBologna
{
    /// <summary>Una riga di Dati/esterni-1506.tsv: dove sta un asset esterno e dove finisce nel gioco.</summary>
    public sealed class RigaEsterno
    {
        public string Fonte;
        public string Zip;
        public string Percorso;
        public string Destinazione;
        public string Tipo;
        public string Licenza;
        public string Autore;
        public string Url;
    }

    /// <summary>
    /// Lettore puro dell'elenco degli asset esterni: rifiuta righe incomplete, destinazioni doppie o fuori dalla
    /// cartella della fonte, tipi sconosciuti e licenze che non siano CC0 o QAL-1.0.
    /// </summary>
    public static class LettoreEsterni
    {
        public const string LicenzaCc0 = "CC0";
        public const string LicenzaQal = "QAL-1.0";
        public const string TipoPersonaggio = "personaggio";
        public const string TipoAnimazione = "animazione";
        public const string TipoOggetto = "oggetto";
        public const string TipoDettaglio = "dettaglio";
        public const string TipoParticella = "particella";
        public const string TipoCielo = "cielo";
        public const string TipoTexture = "texture";
        public const int Campi = 8;

        public static readonly string[] LicenzeAmmesse = { LicenzaCc0, LicenzaQal };
        public static readonly string[] TipiAmmessi =
        {
            TipoPersonaggio, TipoAnimazione, TipoOggetto, TipoDettaglio, TipoParticella, TipoCielo, TipoTexture,
        };

        public static List<RigaEsterno> LeggiFile(string percorso) => Leggi(File.ReadAllText(percorso));

        public static List<RigaEsterno> Leggi(string testo)
        {
            if (testo == null) throw new FormatException("Elenco esterni mancante.");
            var righe = new List<RigaEsterno>();
            var visti = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var numero = 0;
            foreach (var grezza in testo.Split('\n'))
            {
                numero++;
                var riga = grezza.TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(riga) || riga.TrimStart().StartsWith("#")) continue;
                var campi = riga.Split('\t');
                if (numeroPrimaRiga(righe, numero, campi)) continue;
                if (campi.Length != Campi)
                    throw new FormatException($"Riga {numero}: servono {Campi} campi, trovati {campi.Length}.");
                for (var i = 0; i < Campi; i++) campi[i] = campi[i].Trim();
                for (var i = 0; i < Campi; i++)
                    if (campi[i].Length == 0)
                        throw new FormatException($"Riga {numero}: il campo {i + 1} è vuoto.");
                var voce = new RigaEsterno
                {
                    Fonte = campi[0], Zip = campi[1], Percorso = campi[2], Destinazione = campi[3],
                    Tipo = campi[4], Licenza = campi[5], Autore = campi[6], Url = campi[7],
                };
                Controlla(voce, numero);
                if (!visti.Add(voce.Destinazione))
                    throw new FormatException($"Riga {numero}: destinazione doppia {voce.Destinazione}.");
                righe.Add(voce);
            }
            return righe;
        }

        static bool numeroPrimaRiga(List<RigaEsterno> righe, int numero, string[] campi) =>
            righe.Count == 0 && campi.Length > 0 && campi[0].Trim() == "fonte" && numero >= 1;

        static void Controlla(RigaEsterno voce, int numero)
        {
            if (Array.IndexOf(LicenzeAmmesse, voce.Licenza) < 0)
                throw new FormatException($"Riga {numero}: licenza non ammessa {voce.Licenza}.");
            if (Array.IndexOf(TipiAmmessi, voce.Tipo) < 0)
                throw new FormatException($"Riga {numero}: tipo sconosciuto {voce.Tipo}.");
            var destinazione = voce.Destinazione.Replace('\\', '/');
            if (destinazione.StartsWith("/") || destinazione.Contains("..") || destinazione.Contains("//"))
                throw new FormatException($"Riga {numero}: destinazione non valida {voce.Destinazione}.");
            var prefisso = voce.Fonte + "/";
            if (!destinazione.StartsWith(prefisso, StringComparison.Ordinal) || destinazione.Length <= prefisso.Length)
                throw new FormatException($"Riga {numero}: {voce.Destinazione} non sta sotto Esterni/{voce.Fonte}/.");
        }
    }
}
