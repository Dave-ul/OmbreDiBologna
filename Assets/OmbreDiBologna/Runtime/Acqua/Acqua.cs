using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Acqua del canale o di una vasca dei tintori: una scatola con il centro nella posizione e le dimensioni
    /// nella scala, ruotata solo attorno all'asse verticale. Non ha collider: il fondo e le sponde sono blocchi.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Acqua : MonoBehaviour
    {
        static readonly Color ColoreGizmo = new(0.2f, 0.55f, 0.9f, 0.6f);
        static readonly List<Acqua> attive = new();

        [Tooltip("Il colore copre Lucio anche a galla (vasche dei tintori).")]
        [SerializeField] bool nasconde;

        public SpecchioAcqua Specchio =>
            new(transform.position, transform.lossyScale, transform.eulerAngles.y, nasconde);

        /// <summary>Gli specchi d'acqua della scena accesi, per chi cerca il più vicino (gli ambienti).</summary>
        public static System.Collections.Generic.IReadOnlyList<Acqua> Attive => attive;

        public void Imposta(bool nasconde) => this.nasconde = nasconde;

        /// <summary>Lo specchio d'acqua che contiene il punto; falso se il punto è all'asciutto.</summary>
        public static bool Cerca(Vector3 punto, out SpecchioAcqua specchio)
        {
            foreach (var acqua in attive)
            {
                specchio = acqua.Specchio;
                if (specchio.Contiene(punto)) return true;
            }
            specchio = default;
            return false;
        }

        void OnEnable() => attive.Add(this);

        void OnDisable() => attive.Remove(this);

        void OnDrawGizmos()
        {
            Gizmos.color = ColoreGizmo;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), transform.lossyScale);
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }
    }
}
