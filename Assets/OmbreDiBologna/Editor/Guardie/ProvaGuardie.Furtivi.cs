using System.Globalization;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove degli attacchi silenziosi: da dietro nel vicolo est, dall'alto del tetto delle case est nord, da un nascondiglio
    /// dietro i banchi del mercato e da dietro con un testimone. Scrivono la sequenza di Lucio, i testimoni e, per ogni guardia,
    /// se è afferrata o abbattuta e se il suo corpo è stato trovato.
    /// </summary>
    public static partial class ProvaGuardie
    {
        /// <summary>Nel vicolo est, tre metri dietro la sentinella (che guarda verso ovest).</summary>
        static readonly Vector3 NelVicoloDietroLaSentinella = new(26.2f, 0f, 0f);
        /// <summary>Sul tetto delle case est nord, vicino al bordo ovest: camminando verso ovest si cade davanti alla sentinella.</summary>
        static readonly Vector3 SulTettoDelleCaseEstNord = new(25.6f, 9f, 2.6f);

        /// <summary>I tasti tenuti e le pressioni ripetute, in un solo programma.</summary>
        static Tasti[] Unisci(Tasti[] tenuti, Tasti[] ripetute) => tenuti.Concat(ripetute).ToArray();

        /// <summary>La parte furtiva della riga: sequenza di Lucio, contatori e, per ogni guardia, afferrata, abbattuta e corpo.</summary>
        static string RigaFurtiva(ControlloreLucio lucio, Prova prova)
        {
            if (!lucio.TryGetComponent<CombattimentoLucio>(out var combattimento)) return "";
            var sequenza = combattimento.Sequenza;
            var fase = sequenza == null
                ? "-"
                : string.Format(CultureInfo.InvariantCulture, "{0} {1:0.00}/{2:0.00}", sequenza.Tipo, sequenza.Tempo, sequenza.Durata);
            var testo = string.Format(CultureInfo.InvariantCulture,
                " | furtivo {0} ultimo {1} attacchi {2} visti {3} testimoni {4} salute {5:0} sconfitte {6} in caduta {7}",
                fase, combattimento.UltimoTipo, combattimento.AttacchiFurtivi, combattimento.AttacchiVisti, combattimento.UltimiTestimoni,
                lucio.SaluteAttuale, lucio.Sconfitte, lucio.InCaduta);
            if (!string.IsNullOrEmpty(prova.DistanzaDa))
            {
                var vicina = GuardieDellaProva(prova).FirstOrDefault(g => g.name == prova.DistanzaDa);
                if (vicina != null)
                    testo += string.Format(CultureInfo.InvariantCulture, " distanza {0:0.00}",
                        Colpo.DistanzaInPianta(lucio.transform.position, vicina.transform.position));
            }
            return testo + string.Concat(GuardieDellaProva(prova).Select(g => string.Format(CultureInfo.InvariantCulture,
                " | {0} furtiva: {1} afferrata {2} abbattuta {3} corpo {4} trovati {5}",
                g.name, g.Stato, g.Afferrata, g.Abbattuta, g.CorpoTrovato, g.CorpiTrovati)));
        }
    }
}
