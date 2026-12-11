using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OmbreDiBologna
{
    /// <summary>Che cosa misura un momento del conto di Nerina.</summary>
    [JsonConverter(typeof(ConvertitoreTipoMomento))]
    public enum TipoMomento
    {
        /// <summary>Un nodo raggiunto da una scelta di Lucio nel dialogo (dialogo/nodo).</summary>
        Scelta,
        /// <summary>Un facoltativo preso (l'id della tappa).</summary>
        Facoltativo,
        /// <summary>Un obiettivo passato senza che nessuna guardia sia mai stata in caccia.</summary>
        SenzaCaccia,
        /// <summary>Nessuna guardia abbattuta oltre ai bersagli della missione.</summary>
        SoloBersaglio,
    }

    /// <summary>
    /// Nei dati i tipi di momento si scrivono in italiano con il trattino ("senza-caccia", "solo-bersaglio"), come li
    /// chiama il design; dentro il codice restano i nomi del tipo. Un tipo che non si conosce ferma la lettura.
    /// </summary>
    public sealed class ConvertitoreTipoMomento : JsonConverter
    {
        static readonly Dictionary<string, TipoMomento> Nomi = new(StringComparer.OrdinalIgnoreCase)
        {
            ["scelta"] = TipoMomento.Scelta,
            ["facoltativo"] = TipoMomento.Facoltativo,
            ["senza-caccia"] = TipoMomento.SenzaCaccia,
            ["solo-bersaglio"] = TipoMomento.SoloBersaglio,
        };

        public override bool CanConvert(Type tipo) => tipo == typeof(TipoMomento);

        public override object ReadJson(JsonReader lettore, Type tipo, object esistente, JsonSerializer serializzatore)
        {
            var nome = lettore.Value as string;
            if (nome != null && Nomi.TryGetValue(nome.Trim(), out var trovato)) return trovato;
            throw new JsonSerializationException($"tipo di momento sconosciuto: \"{nome}\"");
        }

        public override void WriteJson(JsonWriter scrittore, object valore, JsonSerializer serializzatore)
        {
            foreach (var coppia in Nomi)
                if (Equals(coppia.Value, valore))
                {
                    scrittore.WriteValue(coppia.Key);
                    return;
                }
            throw new JsonSerializationException($"tipo di momento sconosciuto: {valore}");
        }
    }

    /// <summary>Il giudizio del conto: alto, pari o basso.</summary>
    public enum Giudizio
    {
        Basso,
        Pari,
        Alto,
    }

    /// <summary>
    /// Un momento del conto: l'id stabile, il tipo, il peso intero e i riferimenti che il tipo chiede (dialogo e nodo, id del
    /// facoltativo, indice dell'obiettivo). La descrizione è quella che si legge nei dati, per sapere a cosa serve.
    /// </summary>
    [Serializable]
    public sealed class MomentoConto
    {
        public string Id;
        public TipoMomento Tipo;
        public int Peso;
        public string Descrizione;
        public string Dialogo;
        public string Nodo;
        public string Facoltativo;
        public int IndiceObiettivo;
    }

    /// <summary>Le tre battute di Nerina dopo una missione: una per ogni giudizio.</summary>
    [Serializable]
    public sealed class BattuteNerina
    {
        public string Alto;
        public string Pari;
        public string Basso;
    }

    /// <summary>Le regole di una missione: i momenti da valutare e le battute con cui Nerina chiude.</summary>
    [Serializable]
    public sealed class RegolaMissione
    {
        public string Missione;
        public List<MomentoConto> Momenti = new();
        public BattuteNerina Battute = new();
    }

    /// <summary>Il conto intero, una regola per ogni missione dell'ordine di gioco.</summary>
    [Serializable]
    public sealed class RegoleConto
    {
        public List<RegolaMissione> Missioni = new();

        /// <summary>La regola di quella missione; null se non c'è.</summary>
        public RegolaMissione Di(string idMissione)
        {
            if (Missioni == null || string.IsNullOrWhiteSpace(idMissione)) return null;
            foreach (var regola in Missioni)
                if (regola != null && string.Equals(regola.Missione, idMissione.Trim(), StringComparison.Ordinal))
                    return regola;
            return null;
        }
    }
}
