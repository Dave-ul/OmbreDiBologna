using System;
using Newtonsoft.Json;

namespace OmbreDiBologna
{
    /// <summary>Come finisce l'epilogo: Lucio parte con i fratelli o resta con Nerina e la Compagnia.</summary>
    public enum EsitoEpilogo
    {
        Parte,
        Resta,
    }

    /// <summary>
    /// Le regole dell'epilogo: il dialogo si sceglie dal giudizio del conto, i due nodi finali danno l'esito e i quattro testi
    /// brevi chiudono la schermata dopo l'ultima battuta.
    /// </summary>
    public static class RegoleEpilogo
    {
        public const string DialogoAlto = "epilogo-alto";
        public const string DialogoBasso = "epilogo-basso";
        public const string NodoParti = "parti";
        public const string NodoResta = "resta";

        /// <summary>
        /// Il dialogo del giudizio. Un conto pari non è un rimprovero: chiude con il dialogo alto, quello in cui Nerina
        /// riconosce il lavoro fatto senza farne una festa.
        /// </summary>
        public static string IdDialogo(Giudizio giudizio) =>
            giudizio == Giudizio.Basso ? DialogoBasso : DialogoAlto;

        /// <summary>L'esito del nodo scelto alla fine del dialogo.</summary>
        public static EsitoEpilogo Esito(string nodoScelto)
        {
            if (string.Equals(nodoScelto, NodoParti, StringComparison.Ordinal)) return EsitoEpilogo.Parte;
            if (string.Equals(nodoScelto, NodoResta, StringComparison.Ordinal)) return EsitoEpilogo.Resta;
            throw new ArgumentException($"\"{nodoScelto}\" non è un nodo finale dell'epilogo", nameof(nodoScelto));
        }

        /// <summary>Il testo della schermata finale per quell'esito e quel giudizio.</summary>
        public static string TestoFinale(FinaliEpilogo finali, EsitoEpilogo esito, Giudizio giudizio) =>
            finali?.TestoFinale(esito, giudizio);

        /// <summary>La Compagnia del Portico si vede solo con un conto alto: con un conto basso Nerina è rimasta sola.</summary>
        public static bool MostraLaCompagnia(Giudizio giudizio) => giudizio == Giudizio.Alto;

        /// <summary>Due cavalli se i fratelli hanno potuto aspettare, uno solo se Lucio parte senza onore.</summary>
        public static int CavalliAllaPorta(Giudizio giudizio) => giudizio == Giudizio.Alto ? 2 : 1;

        /// <summary>Dove finisce la storia: alla porta se Lucio parte, sui tetti dei tintori se resta.</summary>
        public static UnityEngine.Vector3 Destino(EsitoEpilogo esito, UnityEngine.Vector3 allaPorta,
            UnityEngine.Vector3 suiTetti) => esito == EsitoEpilogo.Parte ? allaPorta : suiTetti;
    }

    /// <summary>I quattro testi della schermata finale, letti da un JSON di Dati.</summary>
    [Serializable]
    public sealed class FinaliEpilogo
    {
        public string AltoParte;
        public string AltoResta;
        public string BassoParte;
        public string BassoResta;

        public string TestoFinale(EsitoEpilogo esito, Giudizio giudizio)
        {
            var alto = giudizio != Giudizio.Basso;
            return esito switch
            {
                EsitoEpilogo.Parte => alto ? AltoParte : BassoParte,
                EsitoEpilogo.Resta => alto ? AltoResta : BassoResta,
                _ => throw new ArgumentOutOfRangeException(nameof(esito)),
            };
        }
    }

    /// <summary>Legge i quattro testi finali e si ferma se ne manca uno.</summary>
    public static class LettoreFinali
    {
        public static FinaliEpilogo Leggi(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("i testi finali sono vuoti");
            FinaliEpilogo finali;
            try
            {
                finali = JsonConvert.DeserializeObject<FinaliEpilogo>(json);
            }
            catch (JsonException errore)
            {
                throw new FormatException($"JSON non leggibile: {errore.Message}", errore);
            }
            if (finali == null) throw new FormatException("i testi finali sono vuoti");
            Controlla("AltoParte", finali.AltoParte);
            Controlla("AltoResta", finali.AltoResta);
            Controlla("BassoParte", finali.BassoParte);
            Controlla("BassoResta", finali.BassoResta);
            return finali;
        }

        static void Controlla(string campo, string testo)
        {
            if (string.IsNullOrWhiteSpace(testo))
                throw new FormatException($"il testo finale \"{campo}\" è vuoto");
        }
    }
}
