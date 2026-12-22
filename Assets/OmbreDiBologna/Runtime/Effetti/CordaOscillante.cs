using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La corda del rampino, senza scena: riempie un array di punti fra la mano e l'appiglio con una pancia che cala con la
    /// tensione e un'onda che si smorza nel tempo. I due capi restano esattamente sulla mano e sulla presa, e il metodo non
    /// alloca niente: l'array lo prepara una volta <see cref="ControlloreLucio"/>.
    /// </summary>
    public static class CordaOscillante
    {
        /// <summary>La tensione (0..1) dalla distanza: vicino alla presa la corda è tesa, lontano pende.</summary>
        public static float Tensione(float distanza, float portata)
        {
            if (portata <= 0f) return 1f;
            return Mathf.Clamp01(1f - Mathf.Max(0f, distanza) / portata);
        }

        /// <summary>Riempie <paramref name="punti"/> con la corda; i capi sono esatti, il resto è la curva.</summary>
        public static void Riempi(Vector3[] punti, Vector3 mano, Vector3 presa, float tempo, float tensione,
            float pancia, float ampiezza, float frequenza, float smorzamento)
        {
            if (punti == null || punti.Length == 0) return;
            var n = punti.Length;
            if (n == 1)
            {
                punti[0] = mano;
                return;
            }

            var verso = presa - mano;
            var lunghezza = verso.magnitude;
            var laterale = lunghezza < 1e-5f ? Vector3.right : Vector3.Cross(verso / lunghezza, Vector3.up);
            if (laterale.sqrMagnitude < 1e-4f) laterale = Vector3.right;
            laterale.Normalize();

            var abbassamento = pancia * (1f - Mathf.Clamp01(tensione));
            var onda = ampiezza * Mathf.Exp(-Mathf.Max(0f, smorzamento) * Mathf.Max(0f, tempo));
            var fase = 2f * Mathf.PI * Mathf.Max(0f, frequenza) * Mathf.Max(0f, tempo);
            var oscillazione = onda * Mathf.Sin(fase);
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)(n - 1);
                var punto = Vector3.LerpUnclamped(mano, presa, t);
                punto += Vector3.down * (abbassamento * 4f * t * (1f - t));
                punto += laterale * (oscillazione * Mathf.Sin(Mathf.PI * t));
                punti[i] = punto;
            }
            punti[0] = mano;
            punti[n - 1] = presa;
        }
    }
}
