using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Sul prefab di un luogo: i figli che esistono solo in certi anni (macerie del Guasto, statua di Giulio II, rocca di
    /// Galliera). <see cref="Applica"/> accende quelli del periodo che comprende la data; gli altri figli non si toccano.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VariantiLuogo : MonoBehaviour
    {
        [Serializable]
        public struct Variante
        {
            [Tooltip("Nome del figlio diretto del luogo.")]
            public string Figlio;
            public Periodo Periodo;
        }

        [SerializeField] List<Variante> varianti = new();

        public IReadOnlyList<Variante> Elenco => varianti;

        public void Imposta(IEnumerable<Variante> nuove) => varianti = new List<Variante>(nuove);

        public void Applica(DataStorica data)
        {
            foreach (var variante in varianti)
            {
                var figlio = transform.Find(variante.Figlio);
                if (figlio == null) throw new MissingReferenceException($"{name}: manca il figlio \"{variante.Figlio}\" della variante.");
                figlio.gameObject.SetActive(variante.Periodo.Comprende(data));
            }
        }

        void OnEnable()
        {
            if (CalendarioCitta.Corrente != null) Applica(CalendarioCitta.Corrente.Data);
        }
    }
}
