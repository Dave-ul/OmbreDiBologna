using System;

namespace OmbreDiBologna
{
    /// <summary>Numero di piani delle case lungo un fronte.</summary>
    public static class Piani
    {
        /// <summary>
        /// Piani di <paramref name="quante"/> case in fila: la prima a caso tra minimo e massimo, ogni altra a non più
        /// di <paramref name="salto"/> piani dalla precedente, così i tetti salgono e scendono a gradoni.
        /// </summary>
        public static int[] Sequenza(int quante, int minimo, int massimo, int salto, Random caso)
        {
            if (minimo < 1 || minimo > massimo || salto < 0)
                throw new ArgumentException($"Piani tra {minimo} e {massimo} con salto {salto}: servono 1 <= minimo <= massimo e salto >= 0.");
            var piani = new int[quante];
            for (var i = 0; i < quante; i++)
            {
                var basso = i == 0 ? minimo : Math.Max(minimo, piani[i - 1] - salto);
                var alto = i == 0 ? massimo : Math.Min(massimo, piani[i - 1] + salto);
                piani[i] = caso.Next(basso, alto + 1);
            }
            return piani;
        }

        /// <summary>Dal suolo alla gronda: il piano terra con il portico, i piani sopra e il sottotetto sotto la gronda.</summary>
        public static float AltezzaFacciata(int piani, float altezzaPortico, float altezzaPiano, float sottotetto = 0f) =>
            altezzaPortico + (piani - 1) * altezzaPiano + sottotetto;
    }
}
