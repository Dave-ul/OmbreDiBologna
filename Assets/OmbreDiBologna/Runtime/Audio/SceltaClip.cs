using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Sceglie un indice a caso da un elenco senza ripetere l'ultimo scelto: due passi uguali di fila si sentono, e due
    /// colpi uguali pure. Il seme rende la sequenza ripetibile nei test.
    /// </summary>
    public sealed class SceltaClip
    {
        readonly Random caso;

        public SceltaClip(int seme) => caso = new Random(seme);

        /// <summary>L'ultimo indice scelto, -1 all'inizio.</summary>
        public int Ultimo { get; private set; } = -1;

        /// <summary>Un indice da 0 a <paramref name="quante"/> - 1, mai uguale a <see cref="Ultimo"/>; -1 se non ce ne sono.</summary>
        public int Scegli(int quante)
        {
            if (quante <= 0) return -1;
            if (quante == 1)
            {
                Ultimo = 0;
                return 0;
            }
            int indice;
            do indice = caso.Next(quante);
            while (indice == Ultimo);
            Ultimo = indice;
            return indice;
        }

        /// <summary>Come <see cref="Scegli(int)"/>, ma restituisce l'elemento; null se l'elenco è vuoto.</summary>
        public T Scegli<T>(IReadOnlyList<T> elenco) where T : class
        {
            if (elenco == null) return null;
            var indice = Scegli(elenco.Count);
            return indice < 0 ? null : elenco[indice];
        }
    }
}
