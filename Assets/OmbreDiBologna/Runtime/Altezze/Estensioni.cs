using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Il rettangolo che contiene una figura in pianta, allineato agli assi est-ovest e nord-sud.</summary>
    public readonly struct Estensioni
    {
        public readonly Vector2 Minimo;
        public readonly Vector2 Massimo;

        Estensioni(Vector2 minimo, Vector2 massimo)
        {
            Minimo = minimo;
            Massimo = massimo;
        }

        public float Larghezza => Massimo.x - Minimo.x;
        public float Lunghezza => Massimo.y - Minimo.y;
        public Vector2 Centro => (Minimo + Massimo) * 0.5f;

        /// <summary>Il rettangolo minimo che contiene i punti; vuoto se non ce ne sono.</summary>
        public static Estensioni Di(IReadOnlyList<Vector2> punti)
        {
            if (punti == null || punti.Count == 0) return new Estensioni(Vector2.zero, Vector2.zero);
            var minimo = punti[0];
            var massimo = punti[0];
            foreach (var punto in punti)
            {
                minimo = Vector2.Min(minimo, punto);
                massimo = Vector2.Max(massimo, punto);
            }
            return new Estensioni(minimo, massimo);
        }
    }
}
