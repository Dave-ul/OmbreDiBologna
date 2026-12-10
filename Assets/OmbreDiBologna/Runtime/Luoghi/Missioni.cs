using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Le sette missioni e l'epilogo di Docs/design.md con il giorno in cui cominciano (numero 0 per l'epilogo).</summary>
    public static class Missioni
    {
        public readonly struct Missione
        {
            public readonly int Numero;
            public readonly string Nome;
            public readonly DataStorica Data;

            public Missione(int numero, string nome, DataStorica data)
            {
                Numero = numero;
                Nome = nome;
                Data = data;
            }
        }

        public const int NumeroEpilogo = 0;

        /// <summary>
        /// Dove il design dà solo il mese o la stagione il giorno è scelto qui: il bando dopo la bolla del 10-11 ottobre, il lume
        /// a metà inverno, il Guasto al 3 maggio (prima data della demolizione), il banco di Torrani a metà 1510, il ritorno
        /// al 27 maggio 1511 (la prima parte, la rocca di Galliera), l'epilogo al 13 giugno 1512.
        /// </summary>
        public static readonly IReadOnlyList<Missione> Tutte = new[]
        {
            new Missione(1, "Il bando", new DataStorica(1506, 10, 20)),
            new Missione(2, "La notte della fuga", new DataStorica(1506, 11, 1)),
            new Missione(3, "L'ingresso del papa", new DataStorica(1506, 11, 11)),
            new Missione(4, "Il lume dell'Asinelli", new DataStorica(1507, 1, 15)),
            new Missione(5, "Il Guasto", new DataStorica(1507, 5, 3)),
            new Missione(6, "Il banco di Torrani", new DataStorica(1510, 6, 15)),
            new Missione(7, "Il ritorno", new DataStorica(1511, 5, 27)),
            new Missione(NumeroEpilogo, "Epilogo", new DataStorica(1512, 6, 13)),
        };

        public static Missione Epilogo => Di(NumeroEpilogo);

        public static Missione Di(int numero)
        {
            foreach (var missione in Tutte)
                if (missione.Numero == numero) return missione;
            throw new ArgumentOutOfRangeException(nameof(numero), $"Non c'è la missione {numero}: sono 1-7 e 0 per l'epilogo.");
        }
    }
}
