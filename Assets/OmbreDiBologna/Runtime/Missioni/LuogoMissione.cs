using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un luogo che una missione nomina per id: la posizione è quella dell'oggetto, il raggio serve ai raggi degli obiettivi
    /// Raggiungi, Ascolta e Fuggi e al gizmo (l'oggetto non ha collider).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LuogoMissione : MonoBehaviour, IBersaglioMissione
    {
        [SerializeField] string id;
        [Tooltip("Raggio in pianta del luogo (m): lo leggono gli obiettivi.")]
        [Min(0f)] public float raggio = 3f;

        public string Id => id;
        public float Raggio => raggio;
        public Vector3 Posizione => transform.position;
        public bool Vivo => true;
        public bool Arrivato => true;
        public bool VedeLucio => false;

        public void Imposta(string id, float raggio)
        {
            this.id = id;
            this.raggio = Mathf.Max(0f, raggio);
            // In Edit mode OnEnable non passa: chi imposta l'id lo registra subito (builder e prove).
            RegistroBersagli.Registra(this);
        }

        void OnEnable() => RegistroBersagli.Registra(this);

        void OnDisable() => RegistroBersagli.Dimentica(this);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.55f, 0.42f, 0.12f);
            Gizmos.DrawWireSphere(transform.position, raggio);
        }
    }
}
