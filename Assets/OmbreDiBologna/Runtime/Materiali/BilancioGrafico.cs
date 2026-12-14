using System.Collections.Generic;
using System.Globalization;

namespace OmbreDiBologna
{
    /// <summary>Una voce del bilancio grafico: il nome, il misurato e il tetto, nella stessa unità.</summary>
    public readonly struct VoceBilancio
    {
        public readonly string Nome;
        public readonly float Misurato;
        public readonly float Tetto;

        public VoceBilancio(string nome, float misurato, float tetto)
        {
            Nome = nome;
            Misurato = misurato;
            Tetto = tetto;
        }

        /// <summary>Fuori bilancio quando il misurato supera il tetto; uguale al tetto è dentro.</summary>
        public bool Fuori => Misurato > Tetto;
    }

    /// <summary>
    /// Il confronto puro fra i numeri misurati in scena e i tetti di <see cref="ConfigMateriali"/>: dice chi sta dentro,
    /// chi è fuori e scrive la riga del resoconto. Non tocca Unity.
    /// </summary>
    public static class BilancioGrafico
    {
        /// <summary>Sta nel tetto quando non lo supera.</summary>
        public static bool Dentro(float misurato, float tetto) => misurato <= tetto;

        /// <summary>Le sole voci fuori bilancio, nell'ordine in cui arrivano.</summary>
        public static IReadOnlyList<VoceBilancio> Fuori(IEnumerable<VoceBilancio> voci)
        {
            var fuori = new List<VoceBilancio>();
            foreach (var voce in voci)
                if (voce.Fuori) fuori.Add(voce);
            return fuori;
        }

        /// <summary>La riga TSV: nome, misurato, tetto, esito. I numeri sono senza decimali se interi.</summary>
        public static string Riga(VoceBilancio voce) =>
            $"{voce.Nome}\t{Numero(voce.Misurato)}\t{Numero(voce.Tetto)}\t{(voce.Fuori ? "fuori" : "dentro")}";

        static string Numero(float valore) => valore.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
