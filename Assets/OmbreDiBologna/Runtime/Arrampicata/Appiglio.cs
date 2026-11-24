using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Bordo a cui Lucio si aggrappa (cornice, davanzale, trave). La posizione è il punto delle mani
    /// al centro del bordo, l'asse Z locale esce dal muro e la larghezza corre lungo l'asse X locale.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Appiglio : MonoBehaviour
    {
        const float LunghezzaFrecciaGizmo = 0.25f;
        static readonly Color ColoreGizmo = new(1f, 0.75f, 0.2f);
        static readonly Color ColoreGizmoSommita = new(0.3f, 0.9f, 0.4f);
        static readonly List<Appiglio> attivi = new();

        [Tooltip("Lunghezza del bordo (m); zero per un appiglio puntiforme.")]
        [Min(0f)] [SerializeField] float larghezza;
        [Tooltip("Sopra il bordo c'è un piano su cui Lucio può salire.")]
        [SerializeField] bool sommita;

        public static IReadOnlyList<Appiglio> Attivi => attivi;

        public float Larghezza => larghezza;
        public bool Sommita => sommita;

        public PresaAppiglio Presa => new(GetInstanceID(), transform.position, transform.forward, larghezza, sommita);

        public void Imposta(float larghezza, bool sommita)
        {
            this.larghezza = larghezza;
            this.sommita = sommita;
        }

        /// <summary>
        /// Riempie <paramref name="risultato"/> con le prese il cui bordo passa entro <paramref name="raggio"/> dal punto:
        /// gli appigli singoli e quelli dei gruppi della città.
        /// </summary>
        public static void Vicini(Vector3 punto, float raggio, List<PresaAppiglio> risultato)
        {
            risultato.Clear();
            var raggioQuadro = raggio * raggio;
            foreach (var appiglio in attivi)
            {
                var presa = appiglio.Presa;
                var piuVicino = presa.Punto(presa.ScostamentoPiuVicino(punto));
                if ((piuVicino - punto).sqrMagnitude <= raggioQuadro) risultato.Add(presa);
            }
            GruppoAppigli.Registro.Vicini(punto, raggio, risultato);
        }

        void OnEnable() => attivi.Add(this);

        void OnDisable() => attivi.Remove(this);

        void OnDrawGizmos()
        {
            var presa = Presa;
            Gizmos.color = sommita ? ColoreGizmoSommita : ColoreGizmo;
            Gizmos.DrawLine(presa.Punto(-presa.SemiLarghezza), presa.Punto(presa.SemiLarghezza));
            Gizmos.DrawLine(presa.Centro, presa.Centro + presa.Normale * LunghezzaFrecciaGizmo);
        }
    }
}
