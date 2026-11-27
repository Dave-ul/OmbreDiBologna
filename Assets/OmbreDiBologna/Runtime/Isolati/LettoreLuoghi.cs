using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OmbreDiBologna
{
    /// <summary>Riga di Dati/torri-1506.tsv: misure in metri reali.</summary>
    public sealed class TorreDati
    {
        public string Nome = "";
        public PuntoGeo Punto;
        public float Altezza;
        public float? Lato;
        public string Fonte = "";
    }

    /// <summary>Riga di Dati/conventi-1506.tsv.</summary>
    public sealed class ConventoDati
    {
        public string Nome = "";
        public PuntoGeo Punto;
        public bool Chiostro;
        public string Fonte = "";
    }

    /// <summary>Legge i file dei luoghi in Dati/: campi separati da tabulazioni, righe con # ignorate, intestazione fissa.</summary>
    public static class LettoreLuoghi
    {
        public const string IntestazioneTorri = "nome\tlat\tlon\taltezza\tlato\tfonte\tnota";
        public const string IntestazioneConventi = "nome\tlat\tlon\tchiostro\tfonte\tnota";
        public const string IntestazionePorte = "tipo\tnome\tposizione\tfonte\tnota";

        const char Commento = '#';

        public static List<TorreDati> Torri(string testo) => Righe(testo, IntestazioneTorri, "torri", (campi, riga) => new TorreDati
        {
            Nome = Testo(campi, 0, riga),
            Punto = new PuntoGeo(Numero(campi, 1, riga), Numero(campi, 2, riga)),
            Altezza = (float)Numero(campi, 3, riga),
            Lato = campi[4].Length == 0 ? null : (float)Numero(campi, 4, riga),
            Fonte = Testo(campi, 5, riga),
        });

        public static List<ConventoDati> Conventi(string testo) => Righe(testo, IntestazioneConventi, "conventi", (campi, riga) => new ConventoDati
        {
            Nome = Testo(campi, 0, riga),
            Punto = new PuntoGeo(Numero(campi, 1, riga), Numero(campi, 2, riga)),
            Chiostro = campi[3] switch
            {
                "si" => true,
                "no" => false,
                _ => throw new FormatException($"riga {riga}: chiostro dev'essere \"si\" o \"no\", non \"{campi[3]}\""),
            },
            Fonte = Testo(campi, 4, riga),
        });

        static readonly Dictionary<string, TipoPorta> TipiPorta = new()
        {
            ["porta"] = TipoPorta.Porta, ["murata"] = TipoPorta.Murata, ["torresotto"] = TipoPorta.Torresotto, ["grada"] = TipoPorta.Grada,
        };

        public static List<PortaDati> Porte(string testo) => Righe(testo, IntestazionePorte, "porte", (campi, riga) => new PortaDati
        {
            Tipo = TipiPorta.TryGetValue(campi[0], out var tipo)
                ? tipo
                : throw new FormatException($"riga {riga}: tipo \"{campi[0]}\" sconosciuto ({string.Join(", ", TipiPorta.Keys)})"),
            Nome = Testo(campi, 1, riga),
            Posizione = Testo(campi, 2, riga),
            Fonte = Testo(campi, 3, riga),
        });

        static List<T> Righe<T>(string testo, string intestazione, string file, Func<string[], int, T> leggi)
        {
            var righe = testo.Replace("\r", "").Split('\n');
            if (righe[0].Trim() != intestazione)
                throw new FormatException($"{file}, riga 1: l'intestazione deve essere \"{intestazione}\"");
            var colonne = intestazione.Split('\t').Length;
            var esito = new List<T>();
            for (var i = 1; i < righe.Length; i++)
            {
                if (righe[i].Trim().Length == 0 || righe[i].TrimStart()[0] == Commento) continue;
                var campi = righe[i].Split('\t').Select(c => c.Trim()).ToArray();
                if (campi.Length < colonne - 1)
                    throw new FormatException($"{file}, riga {i + 1}: servono {colonne} campi separati da tabulazioni, ce ne sono {campi.Length}");
                esito.Add(leggi(campi, i + 1));
            }
            return esito;
        }

        static string Testo(string[] campi, int indice, int riga) =>
            campi[indice].Length > 0 ? campi[indice] : throw new FormatException($"riga {riga}: il campo {indice + 1} è vuoto");

        static double Numero(string[] campi, int indice, int riga) =>
            double.TryParse(campi[indice].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var valore)
                ? valore
                : throw new FormatException($"riga {riga}: \"{campi[indice]}\" non è un numero");
    }
}
