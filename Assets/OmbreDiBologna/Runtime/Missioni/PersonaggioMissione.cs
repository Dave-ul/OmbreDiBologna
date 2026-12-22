using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un bersaglio che si muove, come ser Anselmo: va a passo d'uomo lungo le tappe con il NavMeshAgent se è su una NavMesh,
    /// altrimenti in linea retta; dice quando è arrivato all'ultima tappa e quando lo si è abbattuto. Guarda davanti a sé e
    /// conta come "Lucio visto" se Lucio gli è vicino, nel cono e senza muri né nascondigli in mezzo (<see cref="SguardoPersonaggio"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PersonaggioMissione : MonoBehaviour, IBersaglioMissione
    {
        [SerializeField] string id;
        [SerializeField] ConfigMissioni config;
        [SerializeField] Transform[] tappe = new Transform[0];
        [Tooltip("Livelli che fermano lo sguardo: tutto tranne Lucio e le persone.")]
        [SerializeField] LayerMask ostacoli = Physics.DefaultRaycastLayers;
        [Tooltip("Passo in m/s; zero vuol dire il passo d'uomo della configurazione (il corteo va più lento).")]
        [Min(0f)] [SerializeField] float passo;

        NavMeshAgent agente;
        ControlloreLucio lucio;
        int indice;
        int ultimaTappaImpostata = -1;
        bool usaAgente;
        GestoreMissione attesa;
        int indiceSegui;
        Vector3 velocita;

        public string Id => id;
        public Vector3 Posizione => transform.position;
        /// <summary>Velocità del passo fatto nell'ultimo aggiornamento, solo orizzontale.</summary>
        public Vector3 Velocita => velocita;
        public bool Vivo { get; private set; } = true;
        public bool VedeLucio { get; private set; }
        public bool Arrivato => tappe == null || indice >= tappe.Length;
        /// <summary>La tappa verso cui sta andando, per le prove.</summary>
        public int IndiceTappa => indice;

        /// <summary>
        /// Aspetta in <paramref name="tappe"/>[0] finché l'obiettivo attivo non è il Segui numero <paramref name="indiceSegui"/>:
        /// solo allora comincia a camminare (vedi <see cref="RegolePercorso"/>).
        /// </summary>
        public void AspettaIlSegui(GestoreMissione gestore, int indiceSegui)
        {
            attesa = gestore;
            this.indiceSegui = indiceSegui;
        }

        /// <summary>
        /// I livelli che fermano lo sguardo. Va dato senza Lucio e le persone: con il default il raggio verso Lucio colpisce la sua
        /// capsula e lo sguardo risulta sempre coperto (difetto del 5.3: ser Anselmo non vedeva mai Lucio).
        /// </summary>
        public void ImpostaOstacoli(LayerMask ostacoli) => this.ostacoli = ostacoli;

        /// <summary>Il passo della figura: il corteo del papa cammina più lento del passo d'uomo.</summary>
        public void ImpostaPasso(float metriAlSecondo) => passo = Mathf.Max(0f, metriAlSecondo);

        public void Imposta(string id, ConfigMissioni config, Transform[] tappe)
        {
            this.id = id;
            this.config = config;
            this.tappe = tappe ?? new Transform[0];
            indice = 0;
            ultimaTappaImpostata = -1;
            // In Edit mode OnEnable non passa: chi imposta l'id lo registra subito (builder e prove).
            RegistroBersagli.Registra(this);
        }

        /// <summary>Il bersaglio cade: non cammina più e non arriva.</summary>
        public void Abbatti()
        {
            Vivo = false;
            VedeLucio = false;
            velocita = Vector3.zero;
            if (agente != null && agente.isOnNavMesh) agente.isStopped = true;
        }

        void Awake()
        {
            agente = GetComponent<NavMeshAgent>();
            AgenteNavMesh.Prepara(agente);
        }

        void Start() => AgenteNavMesh.Riaggancia(agente);

        void OnEnable() => RegistroBersagli.Registra(this);

        void OnDisable() => RegistroBersagli.Dimentica(this);

        void Update()
        {
            if (!Vivo)
            {
                VedeLucio = false;
                velocita = Vector3.zero;
                return;
            }
            Passo(Time.deltaTime);
            Guarda();
        }

        /// <summary>Un passo del cammino; lo chiama Update, le prove lo chiamano a mano.</summary>
        public void Passo(float dt)
        {
            velocita = Vector3.zero;
            if (!Vivo || config == null || dt <= 0f) return;
            if (attesa != null && !RegolePercorso.PuoCamminare(attesa.IndiceObiettivo, indiceSegui, attesa.Stato))
            {
                Attendi();
                return;
            }
            if (agente != null && agente.isOnNavMesh && agente.isStopped) agente.isStopped = false;
            if (Arrivato) return;
            var tappa = tappe[indice];
            if (tappa == null)
            {
                AvanzaTappa();
                return;
            }

            if (agente != null && ultimaTappaImpostata != indice)
            {
                ultimaTappaImpostata = indice;
                agente.speed = PassoOra;
                agente.updateRotation = false;
                usaAgente = agente.isOnNavMesh && agente.SetDestination(tappa.position);
            }
            if (usaAgente)
            {
                Orientamento(agente.velocity, dt);
                velocita = Orizzontale(agente.velocity);
                if (!agente.pathPending && agente.remainingDistance <= config.DistanzaArrivo) AvanzaTappa();
                return;
            }

            var nuova = CamminoPersonaggio.Verso(transform.position, tappa.position, PassoOra, dt, out var raggiunta);
            var moto = nuova - transform.position;
            velocita = dt > 0f ? new Vector3(moto.x, 0f, moto.z) / dt : Vector3.zero;
            Orientamento(moto, dt);
            transform.position = nuova;
            if (raggiunta) AvanzaTappa();
        }

        static Vector3 Orizzontale(Vector3 v) => new(v.x, 0f, v.z);

        float PassoOra => passo > 0f ? passo : config.Passo;

        /// <summary>Torna alla prima tappa e ci resta: la missione non è ancora al Segui.</summary>
        void Attendi()
        {
            velocita = Vector3.zero;
            indice = 0;
            ultimaTappaImpostata = -1;
            usaAgente = false;
            if (tappe == null || tappe.Length == 0 || tappe[0] == null) return;
            var posto = tappe[0].position;
            if (agente != null && agente.isOnNavMesh)
            {
                agente.isStopped = true;
                if (Vector3.Distance(transform.position, posto) > 0.05f) agente.Warp(posto);
            }
            else transform.position = posto;
        }

        void AvanzaTappa()
        {
            indice++;
            ultimaTappaImpostata = -1;
            usaAgente = false;
        }

        void Orientamento(Vector3 moto, float dt)
        {
            var orizzontale = new Vector3(moto.x, 0f, moto.z);
            if (orizzontale.sqrMagnitude < Mathf.Epsilon) return;
            var imbardata = Mathf.Atan2(orizzontale.x, orizzontale.z) * Mathf.Rad2Deg;
            var ora = transform.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, Mathf.MoveTowardsAngle(ora, imbardata, config.VelocitaRotazione * dt), 0f);
        }

        /// <summary>Lo sguardo del personaggio: distanza e cono in pianta, con i raggi per i muri.</summary>
        void Guarda()
        {
            if (config == null)
            {
                VedeLucio = false;
                return;
            }
            if (lucio == null) lucio = FindAnyObjectByType<ControlloreLucio>();
            if (lucio == null)
            {
                VedeLucio = false;
                return;
            }
            var occhi = transform.position + Vector3.up * config.AltezzaOcchi;
            var bersaglio = lucio.transform.position + Vector3.up * (lucio.AltezzaCorpo * 0.5f);
            var coperto = Physics.Linecast(occhi, bersaglio, ostacoli, QueryTriggerInteraction.Ignore);
            VedeLucio = SguardoPersonaggio.Vede(transform.position, transform.forward, bersaglio,
                config.DistanzaVistaPersonaggio, config.AngoloVistaPersonaggio, coperto, lucio.Nascosto);
        }
    }
}
