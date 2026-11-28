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

    /// <summary>Riga di Dati/luoghi-1506.tsv: misure in metri reali, fronte in gradi da nord.</summary>
    public sealed class LuogoDati
    {
        public string Nome = "";
        public string Gruppo = "";
        public RicettaLuogo Ricetta;
        public PuntoGeo Punto;
        public float Fronte;
        public float Larghezza;
        public float Profondita;
        public float Altezza;
        /// <summary>Vero se la base si riduce con la città, falso se resta a grandezza vera come le torri.</summary>
        public bool InScalaPianta;
        public List<string> Fonti = new();
    }

    /// <summary>Riga di Dati/varianti-1506.tsv.</summary>
    public sealed class VarianteDati
    {
        public string Luogo = "";
        public string Variante = "";
        public Periodo Periodo;
        public List<string> Fonti = new();
    }

    /// <summary>Riga di Dati/osservazione-1506.tsv: il nome di una torre o di un campanile marcato.</summary>
    public sealed class OsservatorioDati
    {
        public string Nome = "";
    }

    /// <summary>Legge i file dei luoghi in Dati/: campi separati da tabulazioni, righe con # ignorate, intestazione fissa.</summary>
    public static class LettoreLuoghi
    {
        public const string IntestazioneTorri = "nome\tlat\tlon\taltezza\tlato\tfonte\tnota";
        public const string IntestazioneConventi = "nome\tlat\tlon\tchiostro\tfonte\tnota";
        public const string IntestazionePorte = "tipo\tnome\tposizione\tfonte\tnota";
        public const string IntestazionePrincipali = "nome\tgruppo\tricetta\tlat\tlon\tfronte\tlarghezza\tprofondita\taltezza\tscala\tfonte\tnota";
        public const string IntestazioneVarianti = "luogo\tvariante\tdal\tal\tfonte\tnota";
        public const string IntestazioneOsservatori = "nome\tnota";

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

        static readonly Dictionary<string, bool> Scale = new() { ["pianta"] = true, ["vera"] = false };

        public static List<LuogoDati> Principali(string testo) => Righe(testo, IntestazionePrincipali, "luoghi", (campi, riga) => new LuogoDati
        {
            Nome = Testo(campi, 0, riga),
            Gruppo = Testo(campi, 1, riga),
            Ricetta = RicetteLuoghi.Nomi.TryGetValue(campi[2], out var ricetta)
                ? ricetta
                : throw new FormatException($"riga {riga}: ricetta \"{campi[2]}\" sconosciuta ({string.Join(", ", RicetteLuoghi.Nomi.Keys)})"),
            Punto = new PuntoGeo(Numero(campi, 3, riga), Numero(campi, 4, riga)),
            Fronte = (float)Numero(campi, 5, riga),
            Larghezza = Positivo(campi, 6, riga),
            Profondita = Positivo(campi, 7, riga),
            Altezza = Positivo(campi, 8, riga),
            InScalaPianta = Scale.TryGetValue(campi[9], out var inPianta)
                ? inPianta
                : throw new FormatException($"riga {riga}: scala \"{campi[9]}\" sconosciuta (pianta, vera)"),
            Fonti = Sigle(Testo(campi, 10, riga)),
        });

        public static List<VarianteDati> Varianti(string testo) => Righe(testo, IntestazioneVarianti, "varianti", (campi, riga) => new VarianteDati
        {
            Luogo = Testo(campi, 0, riga),
            Variante = Testo(campi, 1, riga),
            Periodo = PeriodoDi(campi[2], campi[3], riga),
            Fonti = Sigle(Testo(campi, 4, riga)),
        });

        public static List<OsservatorioDati> Osservatori(string testo) => Righe(testo, IntestazioneOsservatori, "osservazione",
            (campi, riga) => new OsservatorioDati { Nome = Testo(campi, 0, riga) });

        static Periodo PeriodoDi(string dal, string al, int riga)
        {
            try
            {
                return new Periodo(dal.Length == 0 ? DataStorica.Nessuna : DataStorica.Leggi(dal, false),
                    al.Length == 0 ? DataStorica.Nessuna : DataStorica.Leggi(al, true));
            }
            catch (Exception errore) when (errore is FormatException or ArgumentException)
            {
                throw new FormatException($"riga {riga}: {errore.Message}", errore);
            }
        }

        /// <summary>Più sigle nello stesso campo si separano con il punto e virgola.</summary>
        static List<string> Sigle(string campo) => campo.Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

        static float Positivo(string[] campi, int indice, int riga)
        {
            var valore = (float)Numero(campi, indice, riga);
            return valore > 0f ? valore : throw new FormatException($"riga {riga}: il campo {indice + 1} dev'essere positivo");
        }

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
