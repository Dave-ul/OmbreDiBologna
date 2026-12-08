using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un facoltativo del Guasto che si prende con E: vale solo mentre l'obiettivo principale apre la finestra del
    /// <see cref="ObiettivoMissione"/> dato, avvisa il <see cref="GestoreMissione"/>, fa sparire l'oggetto o, se c'è una
    /// via di fuga, fa correre la figura (la serva) fino a lì e poi la nasconde.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InterazioneFacoltativo : Interazione
    {
        const float DistanzaPredefinita = 2.5f;
        const float AltezzaMassimaPredefinita = 2f;
        const float ArrivoPredefinito = 0.8f;

        [SerializeField] ObiettivoMissione facoltativo;
        [SerializeField] GestoreMissione gestore;
        [SerializeField] GameObject aspetto;
        [SerializeField, Min(0.1f)] float distanza = DistanzaPredefinita;
        [SerializeField, Min(0.1f)] float altezzaMassima = AltezzaMassimaPredefinita;
        [Tooltip("Se c'è, dopo la liberazione la figura corre qui e sparisce.")]
        [SerializeField] Transform fuga;
        [SerializeField, Min(0.1f)] float arrivo = ArrivoPredefinito;

        NavMeshAgent agente;
        bool destinazioneImpostata;

        public bool Preso { get; private set; }

        /// <summary>L'id del facoltativo, per le prove.</summary>
        public string IdFacoltativo => facoltativo != null ? facoltativo.Id : "";

        public void Imposta(ObiettivoMissione facoltativo, GestoreMissione gestore, GameObject aspetto, Transform fuga = null)
        {
            this.facoltativo = facoltativo;
            this.gestore = gestore;
            this.aspetto = aspetto;
            this.fuga = fuga;
        }

        void Awake() => agente = GetComponent<NavMeshAgent>();

        /// <summary>Vero solo quando la missione è all'obiettivo che apre i facoltativi e questo non è ancora preso.</summary>
        public bool Attivo =>
            !Preso && gestore != null && gestore.Facoltativi != null && facoltativo != null &&
            FacoltativiMissione.Attivo(facoltativo, gestore.IndiceObiettivo) && !gestore.Facoltativi.Fatto(facoltativo.Id);

        public override float Distanza(Vector3 piedi)
        {
            if (!Attivo) return -1f;
            var verso = transform.position - piedi;
            // La serva sta a terra e i piedi di Lucio possono assestarsi poco sotto: conta solo il troppo in alto.
            if (verso.y > altezzaMassima) return -1f;
            var pianta = new Vector2(verso.x, verso.z).magnitude;
            return pianta <= distanza ? pianta : -1f;
        }

        public override bool Esegui(GameObject lucio)
        {
            if (lucio == null || Distanza(lucio.transform.position) < 0f) return false;
            Preso = true;
            gestore.NotificaFurto(facoltativo.IdBersaglio);
            if (fuga != null)
            {
                Scappa();
                return true;
            }
            if (aspetto != null) aspetto.SetActive(false);
            return true;
        }

        /// <summary>La figura liberata corre alla sua via d'uscita sulla NavMesh, poi sparisce.</summary>
        void Scappa()
        {
            if (agente == null) agente = GetComponent<NavMeshAgent>();
            if (agente == null) return;
            if (!agente.enabled) agente.enabled = true;
            if (!agente.isOnNavMesh) return;
            agente.isStopped = false;
            agente.updateRotation = false;
            destinazioneImpostata = agente.SetDestination(fuga.position);
        }

        void Update()
        {
            if (fuga == null || !Preso || agente == null || !agente.enabled) return;
            if (!agente.isOnNavMesh) return;
            if (!destinazioneImpostata) destinazioneImpostata = agente.SetDestination(fuga.position);
            if (!agente.pathPending && agente.remainingDistance <= Mathf.Max(arrivo, 0.05f)) gameObject.SetActive(false);
        }
    }
}
