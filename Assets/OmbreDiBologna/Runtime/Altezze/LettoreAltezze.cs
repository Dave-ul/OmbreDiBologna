using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OmbreDiBologna
{
    /// <summary>
    /// Legge e valida Dati/altezze-1506.tsv: campi separati da tabulazioni, righe con # ignorate, intestazione fissa. Ogni errore
    /// dice la riga; una stima senza la ragione nella nota, una fonte vuota o un nome ripetuto sono errori.
    /// </summary>
    public static class LettoreAltezze
    {
        public const string Intestazione = "nome\ttipo\tzona\taltezza_1506\taltezza_oggi\tpiani\tfonte\tcertezza\tnota";
        const char Commento = '#';
        const string File = "altezze-1506.tsv";

        static readonly Dictionary<string, TipoAltezza> Tipi = new()
        {
            ["luogo"] = TipoAltezza.Luogo, ["torre"] = TipoAltezza.Torre, ["campanile"] = TipoAltezza.Campanile,
            ["porta"] = TipoAltezza.Porta, ["torresotto"] = TipoAltezza.Torresotto, ["mura"] = TipoAltezza.Mura,
            ["categoria"] = TipoAltezza.Categoria,
        };

        static readonly Dictionary<string, ZonaAltezza> Zone = new()
        {
            [""] = ZonaAltezza.Nessuna, ["centro"] = ZonaAltezza.Centro, ["strade-maggiori"] = ZonaAltezza.StradeMaggiori,
            ["mura"] = ZonaAltezza.Mura, ["canali"] = ZonaAltezza.Canali,
        };

        static readonly Dictionary<string, CertezzaAltezza> Certezze = new()
        {
            ["misurata"] = CertezzaAltezza.Misurata, ["storica"] = CertezzaAltezza.Storica, ["stimata"] = CertezzaAltezza.Stimata,
        };

        /// <summary>Il nome dato a un valore del file, per i messaggi e per scrivere il file.</summary>
        public static string NomeDi(TipoAltezza tipo) => Tipi.First(t => t.Value == tipo).Key;

        public static TabellaAltezze Leggi(string testo)
        {
            var righe = testo.Replace("\r", "").Split('\n');
            if (righe[0].Trim() != Intestazione)
                throw new FormatException($"{File}, riga 1: l'intestazione deve essere \"{Intestazione}\"");
            var colonne = Intestazione.Split('\t').Length;
            var esito = new List<RigaAltezza>();
            var visti = new Dictionary<string, int>();
            for (var i = 1; i < righe.Length; i++)
            {
                if (righe[i].Trim().Length == 0 || righe[i].TrimStart()[0] == Commento) continue;
                var numero = i + 1;
                var campi = righe[i].Split('\t').Select(c => c.Trim()).ToArray();
                if (campi.Length < colonne - 1)
                    throw Errore(numero, $"servono {colonne} campi separati da tabulazioni, ce ne sono {campi.Length}");
                var riga = Riga(campi, numero);
                if (visti.TryGetValue(riga.Nome, out var prima))
                    throw Errore(numero, $"\"{riga.Nome}\" c'è già alla riga {prima}");
                visti[riga.Nome] = numero;
                esito.Add(riga);
            }
            return new TabellaAltezze(esito);
        }

        static RigaAltezza Riga(string[] campi, int numero)
        {
            var riga = new RigaAltezza
            {
                Nome = Obbligatorio(campi[0], "nome", numero),
                Tipo = Valore(Tipi, campi[1], "tipo", numero),
                Zona = Valore(Zone, campi[2], "zona", numero),
                Altezza1506 = Positivo(campi[3], "altezza_1506", numero),
                AltezzaOggi = Oggi(campi[4], numero),
                Piani = PianiDi(campi[5], numero),
                Fonti = Obbligatorio(campi[6], "fonte", numero).Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToList(),
                Certezza = Valore(Certezze, campi[7], "certezza", numero),
                Nota = campi.Length > 8 ? campi[8] : "",
                Riga = numero,
            };
            if (riga.Certezza == CertezzaAltezza.Stimata && riga.Nota.Length == 0)
                throw Errore(numero, $"\"{riga.Nome}\" è stimata: la nota deve dire la ragione");
            return riga;
        }

        static T Valore<T>(Dictionary<string, T> valori, string campo, string nome, int numero) =>
            valori.TryGetValue(campo, out var valore)
                ? valore
                : throw Errore(numero, $"{nome} \"{campo}\" sconosciuta ({string.Join(", ", valori.Keys.Where(k => k.Length > 0))})");

        static string Obbligatorio(string campo, string nome, int numero) =>
            campo.Length > 0 ? campo : throw Errore(numero, $"il campo {nome} è vuoto");

        static float Positivo(string campo, string nome, int numero)
        {
            var valore = Numero(campo, nome, numero);
            return valore > 0f ? valore : throw Errore(numero, $"{nome} dev'essere positiva, non {campo}");
        }

        /// <summary>Vuota o zero: l'edificio oggi non c'è più.</summary>
        static float? Oggi(string campo, int numero)
        {
            if (campo.Length == 0) return null;
            var valore = Numero(campo, "altezza_oggi", numero);
            if (valore < 0f) throw Errore(numero, $"altezza_oggi non può essere negativa ({campo})");
            return valore > 0f ? valore : null;
        }

        static int? PianiDi(string campo, int numero)
        {
            if (campo.Length == 0) return null;
            if (!int.TryParse(campo, NumberStyles.None, CultureInfo.InvariantCulture, out var piani) || piani < 1)
                throw Errore(numero, $"piani dev'essere un intero da 1 in su, non \"{campo}\"");
            return piani;
        }

        static float Numero(string campo, string nome, int numero) =>
            float.TryParse(campo.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var valore)
                ? valore
                : throw Errore(numero, $"{nome} \"{campo}\" non è un numero");

        static FormatException Errore(int numero, string testo) => new($"{File}, riga {numero}: {testo}");
    }
}
