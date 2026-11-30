using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un punto d'interesse che non sta nella <see cref="MappaCitta"/> (il mercante, per ora): il nome e la posizione del
    /// transform finiscono sulla bussola dell'HUD, accanto ai punti dei luoghi.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SegnaleBussola : MonoBehaviour
    {
        static readonly List<SegnaleBussola> attivi = new();

        [SerializeField] string nome = "";

        public static IReadOnlyList<SegnaleBussola> Attivi => attivi;
        public string Nome => nome;

        public void Imposta(string nome) => this.nome = nome;

        void OnEnable() => attivi.Add(this);

        void OnDisable() => attivi.Remove(this);
    }
}
