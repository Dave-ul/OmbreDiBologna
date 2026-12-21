using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il giorno in cui si trova la città: decide quali varianti dei luoghi si vedono. Il sistema delle missioni (prompt 5.3)
    /// lo cambierà con <see cref="Imposta"/>; nella scena parte dal giorno della prima missione.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CalendarioCitta : MonoBehaviour
    {
        [SerializeField] DataStorica data = Missioni.Di(1).Data;

        public static CalendarioCitta Corrente { get; private set; }

        public DataStorica Data => data;

        public void Imposta(DataStorica nuova)
        {
            data = nuova;
            ApplicaATutti();
        }

        void OnEnable()
        {
            Corrente = this;
            ApplicaATutti();
        }

        void OnDisable()
        {
            if (Corrente == this) Corrente = null;
        }

        void ApplicaATutti()
        {
            foreach (var luogo in FindObjectsByType<VariantiLuogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) luogo.Applica(data);
            foreach (var neve in FindObjectsByType<NeveCitta>(FindObjectsInactive.Include, FindObjectsSortMode.None)) neve.Applica(data);
        }
    }
}
