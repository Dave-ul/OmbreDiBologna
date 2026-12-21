using System;

namespace OmbreDiBologna
{
    /// <summary>Distanze di culling per livello della telecamera: logica pura, senza UnityEngine.Camera.</summary>
    public static class DistanzeCulling
    {
        public const int Livelli = 32;

        /// <summary>Copia le distanze e mette quella del livello dato: gli altri livelli restano com'erano.</summary>
        public static float[] ConLivello(float[] esistenti, int livello, float distanza)
        {
            if (livello < 0 || livello >= Livelli)
                throw new ArgumentOutOfRangeException(nameof(livello), livello, "livello fuori da 0 a 31");
            if (distanza <= 0f) throw new ArgumentOutOfRangeException(nameof(distanza), distanza, "la distanza deve essere positiva");
            var copia = new float[Livelli];
            if (esistenti != null)
                for (var i = 0; i < Livelli && i < esistenti.Length; i++) copia[i] = esistenti[i];
            copia[livello] = distanza;
            return copia;
        }
    }
}
