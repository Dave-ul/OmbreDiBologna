using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Divide il fronte di un isolato in lotti di larghezza intera, in moduli.</summary>
    public static class DivisioneLotti
    {
        /// <summary>
        /// Larghezze dei lotti, in moduli, che sommate danno <paramref name="moduli"/>. Il numero di lotti si sceglie
        /// a caso tra quelli possibili; ogni lotto parte dal minimo e riceve i moduli che avanzano uno alla volta.
        /// </summary>
        public static int[] Dividi(int moduli, int minimo, int massimo, Random caso)
        {
            if (minimo <= 0 || minimo > massimo)
                throw new ArgumentException($"Lotti tra {minimo} e {massimo} moduli: servono 0 < minimo <= massimo.");
            var pochi = (moduli + massimo - 1) / massimo;
            var tanti = moduli / minimo;
            if (pochi > tanti)
                throw new ArgumentException($"Un fronte di {moduli} moduli non si divide in lotti tra {minimo} e {massimo}.");

            var lotti = new int[caso.Next(pochi, tanti + 1)];
            Array.Fill(lotti, minimo);
            Distribuisci(lotti, moduli - lotti.Length * minimo, massimo, caso);
            return lotti;
        }

        static void Distribuisci(int[] lotti, int avanzo, int massimo, Random caso)
        {
            var nonPieni = new List<int>(lotti.Length);
            for (var i = 0; i < lotti.Length; i++) nonPieni.Add(i);
            for (; avanzo > 0; avanzo--)
            {
                var scelto = caso.Next(nonPieni.Count);
                var lotto = nonPieni[scelto];
                lotti[lotto]++;
                if (lotti[lotto] == massimo) nonPieni.RemoveAt(scelto);
            }
        }
    }
}
