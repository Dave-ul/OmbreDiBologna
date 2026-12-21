using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Un periodo di neve chiuso (dal e al compresi) con la sua fonte e una nota.</summary>
    public sealed class IntervalloNeve
    {
        public DataStorica Dal;
        public DataStorica Al;
        public string Fonte = string.Empty;
        public string Nota = string.Empty;

        public bool Comprende(DataStorica data) => !Dal.Vuota && !Al.Vuota && data >= Dal && data <= Al;
    }

    /// <summary>Legge e valida Dati/neve-1506.tsv: tabulazioni, righe con # ignorate, intestazione fissa.</summary>
    public static class LettoreNeve
    {
        public const string Intestazione = "dal\tal\tfonte\tnota";
        const char Commento = '#';

        public static List<IntervalloNeve> Leggi(string testo)
        {
            if (testo == null) throw new FormatException("Il file della neve è vuoto.");
            var righe = testo.Replace("\r", string.Empty).Split('\n');
            var intervalli = new List<IntervalloNeve>();
            var intestazione = false;
            for (var i = 0; i < righe.Length; i++)
            {
                var riga = righe[i];
                if (riga.Length == 0 || riga[0] == Commento) continue;
                if (!intestazione)
                {
                    if (riga.Trim() != Intestazione)
                        throw new FormatException($"Riga {i + 1}: serve l'intestazione \"{Intestazione}\".");
                    intestazione = true;
                    continue;
                }
                var campi = riga.Split('\t');
                if (campi.Length != 4) throw new FormatException($"Riga {i + 1}: servono 4 campi, ne ha {campi.Length}.");
                DataStorica dal, al;
                try
                {
                    dal = DataStorica.Leggi(campi[0], false);
                    al = DataStorica.Leggi(campi[1], true);
                }
                catch (FormatException errore)
                {
                    throw new FormatException($"Riga {i + 1}: {errore.Message}");
                }
                if (al < dal) throw new FormatException($"Riga {i + 1}: la fine {al} viene prima dell'inizio {dal}.");
                if (string.IsNullOrWhiteSpace(campi[2])) throw new FormatException($"Riga {i + 1}: manca la fonte.");
                if (string.IsNullOrWhiteSpace(campi[3])) throw new FormatException($"Riga {i + 1}: manca la nota.");
                var nuovo = new IntervalloNeve { Dal = dal, Al = al, Fonte = campi[2].Trim(), Nota = campi[3].Trim() };
                foreach (var altro in intervalli)
                    if (!(al < altro.Dal || dal > altro.Al))
                        throw new FormatException($"Riga {i + 1}: il periodo {dal}..{al} si sovrappone a {altro.Dal}..{altro.Al}.");
                intervalli.Add(nuovo);
            }
            if (!intestazione) throw new FormatException("Manca l'intestazione del file della neve.");
            return intervalli;
        }
    }

    /// <summary>Quando a Bologna c'è la neve: la logica pura sugli intervalli letti dal file dei dati.</summary>
    public static class PeriodoNeve
    {
        public static bool CeNeve(DataStorica data, IEnumerable<IntervalloNeve> intervalli)
        {
            if (data.Vuota || intervalli == null) return false;
            foreach (var intervallo in intervalli)
                if (intervallo.Comprende(data)) return true;
            return false;
        }
    }
}
