using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un appiglio visto dalla logica: un bordo orizzontale dove vanno le mani, lungo
    /// <see cref="SemiLarghezza"/> per parte attorno al centro (zero per un appiglio puntiforme).
    /// </summary>
    public readonly struct PresaAppiglio
    {
        public readonly int Id;
        /// <summary>Punto delle mani al centro del bordo, sulla faccia esterna.</summary>
        public readonly Vector3 Centro;
        /// <summary>Orizzontale e unitaria, esce dal muro.</summary>
        public readonly Vector3 Normale;
        public readonly float SemiLarghezza;
        /// <summary>Vero se sopra il bordo c'è un piano su cui salire.</summary>
        public readonly bool Sommita;

        public PresaAppiglio(int id, Vector3 centro, Vector3 normale, float larghezza, bool sommita)
        {
            Id = id;
            Centro = centro;
            Normale = Vector3.ProjectOnPlane(normale, Vector3.up).normalized;
            SemiLarghezza = Mathf.Max(0f, larghezza * 0.5f);
            Sommita = sommita;
        }

        /// <summary>Destra di chi guarda il muro.</summary>
        public Vector3 Destra => Vector3.Cross(Vector3.up, -Normale);

        public Vector3 Punto(float scostamento) => Centro + Destra * Limita(scostamento);

        public float ScostamentoPiuVicino(Vector3 punto) => Limita(Vector3.Dot(punto - Centro, Destra));

        public float Limita(float scostamento) => Mathf.Clamp(scostamento, -SemiLarghezza, SemiLarghezza);
    }
}
