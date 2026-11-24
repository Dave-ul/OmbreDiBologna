using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Tutte le prese ferme di un isolato in un componente solo: nella città sono decine di migliaia, e un oggetto per
    /// presa farebbe scene enormi. All'attivazione le prese vanno nel registro a griglia, nello spazio del mondo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GruppoAppigli : MonoBehaviour
    {
        /// <summary>Lato delle celle della griglia (m): poco più del raggio con cui Lucio cerca le prese.</summary>
        const float LatoCella = 4f;
        const float LunghezzaFrecciaGizmo = 0.25f;
        static readonly Color ColoreGizmo = new(1f, 0.75f, 0.2f);

        public static readonly RegistroAppigli Registro = new(LatoCella);

        [SerializeField] List<AppiglioLocale> prese = new();
        readonly List<int> registrate = new();

        public int Numero => prese.Count;

        public void Imposta(List<AppiglioLocale> nuove) => prese = nuove;

        public void Registra()
        {
            Cancella();
            foreach (var presa in prese)
            {
                var normale = transform.rotation * (Quaternion.Euler(0f, presa.Imbardata, 0f) * Vector3.forward);
                registrate.Add(Registro.Aggiungi(transform.TransformPoint(presa.Posizione), normale, presa.Larghezza, presa.Sommita));
            }
        }

        public void Cancella()
        {
            foreach (var id in registrate) Registro.Togli(id);
            registrate.Clear();
        }

        void OnEnable() => Registra();

        void OnDisable() => Cancella();

        void OnDrawGizmosSelected()
        {
            Gizmos.color = ColoreGizmo;
            foreach (var presa in prese)
            {
                var rotazione = transform.rotation * Quaternion.Euler(0f, presa.Imbardata, 0f);
                var centro = transform.TransformPoint(presa.Posizione);
                var lungo = rotazione * Vector3.right * (presa.Larghezza * 0.5f);
                Gizmos.DrawLine(centro - lungo, centro + lungo);
                Gizmos.DrawLine(centro, centro + rotazione * Vector3.forward * LunghezzaFrecciaGizmo);
            }
        }
    }
}
