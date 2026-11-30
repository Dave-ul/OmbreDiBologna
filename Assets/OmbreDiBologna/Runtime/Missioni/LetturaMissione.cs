using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le parti pure della traduzione scena → <see cref="StatoMondoMissione"/>: se una guardia vede Lucio, quante lo inseguono e
    /// quanto è lontana la più vicina di quelle che lo cercano (in pianta, come tutte le distanze delle missioni).
    /// </summary>
    public static class LetturaMissione
    {
        /// <summary>
        /// Basta una visibilità almeno pari alla soglia del testimone: un'ombra al bordo del cono non fa fallire il Segui, mentre i
        /// nascondigli, che la mettono a zero, non lo fanno vedere mai. Con una soglia non positiva vale qualsiasi visibilità sopra zero.
        /// </summary>
        public static bool Visto(IReadOnlyList<float> visibilita, float soglia)
        {
            if (visibilita == null) return false;
            var minima = soglia > 0f ? soglia : float.Epsilon;
            for (var i = 0; i < visibilita.Count; i++)
                if (visibilita[i] >= minima) return true;
            return false;
        }

        public static int Inseguono(IReadOnlyList<StatoGuardia> stati)
        {
            if (stati == null) return 0;
            var quante = 0;
            for (var i = 0; i < stati.Count; i++)
                if (stati[i] == StatoGuardia.InCaccia) quante++;
            return quante;
        }

        /// <summary>La distanza dalla più vicina di quelle che lo cercano; senza nessuno vale infinito.</summary>
        public static float DistanzaDaiCercatori(Vector3 lucio, IReadOnlyList<Vector3> cercatori)
        {
            var minima = float.PositiveInfinity;
            if (cercatori == null) return minima;
            for (var i = 0; i < cercatori.Count; i++)
            {
                var dx = cercatori[i].x - lucio.x;
                var dz = cercatori[i].z - lucio.z;
                var distanza = Mathf.Sqrt(dx * dx + dz * dz);
                if (distanza < minima) minima = distanza;
            }
            return minima;
        }
    }
}
