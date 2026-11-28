using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Nascondiglio della scena: lo spazio dietro il banco chiuso dalle tende o la parte del pozzo di luce che dall'androne non si
    /// vede. Una scatola senza collider con il centro nella posizione e le dimensioni nella scala, ruotata solo attorno all'asse
    /// verticale, come <see cref="Acqua"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Nascondiglio : MonoBehaviour
    {
        static readonly Color ColoreGizmo = new(0.35f, 0.85f, 0.4f, 0.6f);
        static readonly List<Nascondiglio> attivi = new();

        [SerializeField] TipoNascondiglio tipo = TipoNascondiglio.Tenda;

        public TipoNascondiglio Tipo => tipo;
        public VolumeNascondiglio Volume => new(transform.position, transform.lossyScale, transform.eulerAngles.y, tipo);
        public static IReadOnlyList<Nascondiglio> Attivi => attivi;

        public void Imposta(TipoNascondiglio tipo) => this.tipo = tipo;

        /// <summary>Il tipo del nascondiglio che contiene il punto, o <see cref="TipoNascondiglio.Nessuno"/>.</summary>
        public static TipoNascondiglio Cerca(Vector3 punto)
        {
            foreach (var nascondiglio in attivi)
                if (nascondiglio.Volume.Contiene(punto)) return nascondiglio.tipo;
            return TipoNascondiglio.Nessuno;
        }

        void OnEnable() => attivi.Add(this);

        void OnDisable() => attivi.Remove(this);

        void OnDrawGizmos()
        {
            Gizmos.color = ColoreGizmo;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), transform.lossyScale);
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }
    }
}
