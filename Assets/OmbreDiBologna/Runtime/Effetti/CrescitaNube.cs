using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La curva del fumo della bomba, senza scena: la nube si gonfia in <c>crescita</c> secondi dal
    /// <see cref="ScalaIniziale"/> al raggio pieno e svanisce nell'ultima frazione della durata. Il gioco continua a usare
    /// la sfera di <see cref="NubeFumo"/> per l'accecamento: qui cambia solo quello che si vede.
    /// </summary>
    public static class CrescitaNube
    {
        /// <summary>Quanto è piccola la nube appena nata, rispetto al raggio pieno.</summary>
        public const float ScalaIniziale = 0.18f;

        /// <summary>Il fattore di crescita (0..1) al tempo dato: cresce, poi resta al raggio pieno.</summary>
        public static float Scala(float tempo, float durata, float crescita)
        {
            if (durata <= 0f) return 1f;
            var t = Mathf.Clamp01(tempo / durata);
            var c = Mathf.Clamp01(crescita / durata);
            if (c <= 0f) return 1f;
            if (t >= c) return 1f;
            return Mathf.Lerp(ScalaIniziale, 1f, t / c);
        }

        /// <summary>L'opacità (0..1) al tempo dato: piena finché non comincia la dissolvenza, poi scende a zero.</summary>
        public static float Alfa(float tempo, float durata, float dissolvenza)
        {
            if (durata <= 0f) return 0f;
            var t = Mathf.Clamp01(tempo / durata);
            var inizio = 1f - Mathf.Clamp01(dissolvenza);
            if (t <= inizio) return 1f;
            var finale = Mathf.Max(1e-4f, 1f - inizio);
            // Al quadrato: gli sbuffi sovrapposti restano fitti a lungo e con una retta la nube sparirebbe di colpo.
            var resto = Mathf.Clamp01(1f - (t - inizio) / finale);
            return resto * resto;
        }
    }
}
