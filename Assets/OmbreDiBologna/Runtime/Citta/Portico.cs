using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Ripartizioni regolari lungo una facciata: archi del portico e finestre.</summary>
    public static class Ripartizione
    {
        /// <summary>Quante parti uguali, almeno una, si avvicinano di più al passo desiderato.</summary>
        public static int Numero(float lunghezza, float passo) => Mathf.Max(1, Mathf.RoundToInt(lunghezza / passo));

        /// <summary>Centri di <paramref name="numero"/> parti uguali di un tratto centrato sullo zero.</summary>
        public static float[] Centri(float lunghezza, int numero)
        {
            var parte = lunghezza / numero;
            var centri = new float[numero];
            for (var i = 0; i < numero; i++) centri[i] = -lunghezza * 0.5f + parte * (i + 0.5f);
            return centri;
        }
    }

    /// <summary>Pilastri e archi del portico di una casa, nello spazio locale della facciata.</summary>
    public static class Portico
    {
        /// <summary>
        /// Centri dei pilastri lungo una facciata larga <paramref name="larghezza"/> e centrata sullo zero, uno più
        /// degli archi. Il primo e l'ultimo stanno sul confine con le case vicine, che li condividono; in testa e in
        /// coda al fronte rientrano di mezzo pilastro per non sporgere dall'isolato.
        /// </summary>
        public static float[] Pilastri(float larghezza, float passo, float latoPilastro, bool primo, bool ultimo)
        {
            var archi = Ripartizione.Numero(larghezza, passo);
            var pilastri = new float[archi + 1];
            var parte = larghezza / archi;
            for (var i = 0; i <= archi; i++) pilastri[i] = -larghezza * 0.5f + parte * i;
            if (primo) pilastri[0] += latoPilastro * 0.5f;
            if (ultimo) pilastri[archi] -= latoPilastro * 0.5f;
            return pilastri;
        }

        /// <summary>Quota da cui parte un arco a tutto sesto di luce data, perché la chiave stia sotto la fascia.</summary>
        public static float Imposta(float luce, float altezzaPortico, float fascia)
        {
            var imposta = altezzaPortico - fascia - luce * 0.5f;
            if (imposta <= 0f)
                throw new ArgumentException($"Un arco di {luce} m non sta in un portico alto {altezzaPortico} m con {fascia} m di fascia.");
            return imposta;
        }
    }
}
