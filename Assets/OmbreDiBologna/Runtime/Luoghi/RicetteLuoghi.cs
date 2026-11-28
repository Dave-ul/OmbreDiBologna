using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Come il builder costruisce un luogo principale; i nomi in Dati/luoghi-1506.tsv sono in <see cref="RicetteLuoghi.Nomi"/>.</summary>
    public enum RicettaLuogo
    {
        SanPetronio, PalazzoComunale, TorreOrologio, Podesta, Arengo, ReEnzo, Asinelli, Garisenda, PalazzoBentivoglio, Scuderie,
        SanGiacomo, Chiesa, Sepolcro, Rocca,
    }

    /// <summary>Nomi delle ricette e varianti (figli del prefab che si accendono secondo la data) che ognuna costruisce.</summary>
    public static class RicetteLuoghi
    {
        public const string Statua = "Statua di Giulio II";
        public const string SantAmbrogio = "Sant'Ambrogio";
        public const string Palazzo = "Palazzo";
        public const string Guasto = "Guasto";
        public const string Rocca = "Rocca";
        public const string Rovine = "Rovine";

        public static readonly IReadOnlyDictionary<string, RicettaLuogo> Nomi = new Dictionary<string, RicettaLuogo>
        {
            ["san_petronio"] = RicettaLuogo.SanPetronio, ["palazzo_comunale"] = RicettaLuogo.PalazzoComunale,
            ["torre_orologio"] = RicettaLuogo.TorreOrologio, ["podesta"] = RicettaLuogo.Podesta, ["arengo"] = RicettaLuogo.Arengo,
            ["re_enzo"] = RicettaLuogo.ReEnzo, ["asinelli"] = RicettaLuogo.Asinelli, ["garisenda"] = RicettaLuogo.Garisenda,
            ["palazzo_bentivoglio"] = RicettaLuogo.PalazzoBentivoglio, ["scuderie"] = RicettaLuogo.Scuderie,
            ["san_giacomo"] = RicettaLuogo.SanGiacomo, ["chiesa"] = RicettaLuogo.Chiesa, ["sepolcro"] = RicettaLuogo.Sepolcro,
            ["rocca"] = RicettaLuogo.Rocca,
        };

        static readonly string[] Nessuna = { };

        public static IReadOnlyList<string> Varianti(RicettaLuogo ricetta) => ricetta switch
        {
            RicettaLuogo.SanPetronio => new[] { Statua, SantAmbrogio },
            RicettaLuogo.PalazzoBentivoglio => new[] { Palazzo, Guasto },
            RicettaLuogo.Rocca => new[] { Rocca, Rovine },
            _ => Nessuna,
        };
    }
}
