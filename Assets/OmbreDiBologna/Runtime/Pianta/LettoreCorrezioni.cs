using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OmbreDiBologna
{
    /// <summary>Legge Dati/correzioni-1506.tsv: azione, nome, valore, fonte, nota separati da tabulazioni.</summary>
    public static class LettoreCorrezioni
    {
        public const string Intestazione = "azione\tnome\tvalore\tfonte\tnota";
        const char Commento = '#';

        static readonly Dictionary<string, AzioneCorrezione> Azioni = new()
        {
            ["togli"] = AzioneCorrezione.Togli,
            ["stringi"] = AzioneCorrezione.Stringi,
            ["scopri"] = AzioneCorrezione.Scopri,
            ["mura"] = AzioneCorrezione.Mura,
            ["aggiungi_canale"] = AzioneCorrezione.AggiungiCanale,
        };

        public static List<Correzione> Leggi(string testo)
        {
            var righe = testo.Replace("\r", "").Split('\n');
            if (righe[0].Trim() != Intestazione)
                throw new FormatException($"correzioni, riga 1: l'intestazione deve essere \"{Intestazione}\"");
            var correzioni = new List<Correzione>();
            for (var i = 1; i < righe.Length; i++)
            {
                var riga = righe[i];
                if (riga.Trim().Length == 0 || riga.TrimStart()[0] == Commento) continue;
                correzioni.Add(Riga(riga, i + 1));
            }
            return correzioni;
        }

        static Correzione Riga(string riga, int numero)
        {
            var campi = riga.Split('\t').Select(c => c.Trim()).ToArray();
            string Campo(int i) => i < campi.Length ? campi[i] : "";
            FormatException Errore(string motivo) => new($"correzioni, riga {numero}: {motivo}");

            if (!Azioni.TryGetValue(Campo(0), out var azione)) throw Errore($"azione sconosciuta \"{Campo(0)}\"");
            var correzione = new Correzione
            {
                Azione = azione, Nome = Campo(1), Fonte = Campo(3), Nota = Campo(4), Riga = numero,
            };
            if (!correzione.Nomi.Any()) throw Errore("manca il nome");
            if (!correzione.SigleFonti.Any()) throw Errore("manca la fonte");
            if (azione == AzioneCorrezione.Stringi) correzione.Larghezza = Larghezza(Campo(2), Errore);
            if (azione == AzioneCorrezione.AggiungiCanale) correzione.Punti = Punti(Campo(2), Errore);
            return correzione;
        }

        static float Larghezza(string valore, Func<string, FormatException> errore)
        {
            if (float.TryParse(valore, NumberStyles.Float, CultureInfo.InvariantCulture, out var metri) && metri > 0f)
                return metri;
            throw errore($"larghezza non valida \"{valore}\" (metri, col punto decimale)");
        }

        static List<PuntoGeo> Punti(string valore, Func<string, FormatException> errore)
        {
            var punti = new List<PuntoGeo>();
            foreach (var coppia in valore.Split(';'))
            {
                var parti = coppia.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parti.Length != 2 ||
                    !double.TryParse(parti[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                    !double.TryParse(parti[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
                    throw errore($"coordinata non valida \"{coppia.Trim()}\" (\"lat lon\" separate da \";\")");
                punti.Add(new PuntoGeo(lat, lon));
            }
            if (punti.Count < 2) throw errore("un canale ha bisogno di almeno due punti");
            return punti;
        }
    }
}
