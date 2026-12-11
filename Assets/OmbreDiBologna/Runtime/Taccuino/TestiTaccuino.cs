using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// I testi del pannello del taccuino: l'elenco dei luoghi (i non ancora visitati senza nome) e la scheda composta con
    /// l'epoca della data in corso, i fatti con le loro fonti in fondo, cosa se ne vede oggi e cosa è inventato.
    /// </summary>
    public static class TestiTaccuino
    {
        /// <summary>Al posto del nome di un luogo che Lucio non ha ancora visitato.</summary>
        public const string NonScoperto = "Luogo non ancora visitato";

        /// <summary>Una riga dell'elenco a sinistra: l'id, il testo da mostrare e se il luogo è stato scoperto.</summary>
        public readonly struct VoceTaccuino
        {
            public VoceTaccuino(string id, string testo, bool scoperto)
            {
                Id = id;
                Testo = testo;
                Scoperto = scoperto;
            }

            public string Id { get; }
            public string Testo { get; }
            public bool Scoperto { get; }
        }

        /// <summary>La scheda come si legge a destra: testi già pronti, senza elementi dell'interfaccia.</summary>
        public sealed class SchedaMostrata
        {
            public string Nome = "";
            public string Epoca = "";
            public readonly List<string> Fatti = new();
            public string Oggi = "";
            public string Inventato = "";
            /// <summary>Le sigle delle fonti, una per sigla, nell'ordine dei fatti.</summary>
            public readonly List<string> Fonti = new();
        }

        public static List<VoceTaccuino> Voci(IEnumerable<SchedaLuogo> schede, Func<string, bool> scoperto)
        {
            var voci = new List<VoceTaccuino>();
            foreach (var scheda in schede ?? Array.Empty<SchedaLuogo>())
            {
                if (scheda == null) continue;
                var nota = scoperto != null && scoperto(scheda.Id);
                voci.Add(new VoceTaccuino(scheda.Id, nota ? scheda.Nome : NonScoperto, nota));
            }
            return voci;
        }

        /// <summary>La scheda alla data data: null se la scheda non c'è.</summary>
        public static SchedaMostrata Componi(SchedaLuogo scheda, DataStorica data)
        {
            if (scheda == null) return null;
            var mostrata = new SchedaMostrata
            {
                Nome = scheda.Nome,
                Epoca = scheda.EpocaAl(data) ?? "",
                Oggi = scheda.Oggi,
                Inventato = scheda.Inventato,
            };
            foreach (var fatto in scheda.Fatti ?? new List<FattoLuogo>())
            {
                if (fatto == null) continue;
                mostrata.Fatti.Add(fatto.Testo);
                var fonte = fatto.Fonte?.Trim();
                if (!string.IsNullOrEmpty(fonte) && !mostrata.Fonti.Contains(fonte)) mostrata.Fonti.Add(fonte);
            }
            return mostrata;
        }
    }
}
