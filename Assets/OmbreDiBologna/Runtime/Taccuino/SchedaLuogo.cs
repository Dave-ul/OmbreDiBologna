using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una scheda del taccuino: il luogo, i riferimenti per trovarlo sulla pianta, com'era negli anni delle missioni, i
    /// fatti con la loro fonte, cosa se ne vede oggi e cosa il gioco ha inventato. I testi stanno in
    /// <c>Dati/Luoghi/&lt;id&gt;.json</c> e si leggono con <see cref="LettoreTaccuino"/>.
    /// </summary>
    [Serializable]
    public sealed class SchedaLuogo
    {
        /// <summary>L'id del luogo, uguale al nome del file.</summary>
        public string Id = "";
        public string Nome = "";
        /// <summary>Nomi esatti da <c>luoghi-1506.tsv</c>, <c>porte-1506.tsv</c> o delle strade dei builder.</summary>
        public List<string> Riferimenti = new();
        /// <summary>Metri in pianta entro cui Lucio che arriva scopre il luogo.</summary>
        public float RaggioScoperta;
        public List<EpocaLuogo> Epoche = new();
        public List<FattoLuogo> Fatti = new();
        public string Oggi = "";
        /// <summary>La riga "Oggi puoi vedere ..." in fondo alla missione, al massimo <see cref="LettoreTaccuino.MassimoOggiBreve"/> caratteri.</summary>
        public string OggiBreve = "";
        public string Inventato = "";
        /// <summary>Gli id delle missioni di <see cref="MissioniDelGioco.Ordine"/> di cui è il luogo principale.</summary>
        public List<string> PrincipaleDi = new();

        /// <summary>Il testo dell'epoca che contiene la data; null se nessuna la contiene.</summary>
        public string EpocaAl(DataStorica data)
        {
            foreach (var epoca in Epoche ?? new List<EpocaLuogo>())
                if (epoca != null && epoca.Periodo.Comprende(data))
                    return epoca.Testo;
            return null;
        }

        public bool PrincipaleDiMissione(string idMissione)
        {
            if (string.IsNullOrWhiteSpace(idMissione)) return false;
            foreach (var id in PrincipaleDi ?? new List<string>())
                if (string.Equals(id, idMissione.Trim(), StringComparison.Ordinal))
                    return true;
            return false;
        }
    }

    /// <summary>Come il luogo era in un intervallo di anni, date comprese.</summary>
    [Serializable]
    public sealed class EpocaLuogo
    {
        /// <summary>AAAA, AAAA-MM o AAAA-MM-GG.</summary>
        public string Dal = "";
        public string Al = "";
        public string Testo = "";

        /// <summary>Le date lette come <see cref="DataStorica"/>; il lettore le riempie e le valida.</summary>
        [JsonIgnore] public Periodo Periodo;
    }

    /// <summary>Un fatto storico e la sigla della fonte in <c>Docs/storia-1506.md</c>.</summary>
    [Serializable]
    public sealed class FattoLuogo
    {
        public string Testo = "";
        public string Fonte = "";
    }
}
