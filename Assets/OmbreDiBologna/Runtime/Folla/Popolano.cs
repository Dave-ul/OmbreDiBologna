using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Popolano della folla: un NavMeshAgent che il suo <see cref="GruppoFolla"/> manda al posto nel crocchio, con l'andatura semplice
    /// di <see cref="Andatura"/> su braccia, gambe e corpo. Camminando guarda dove va, fermo si gira dove guarda il gruppo. Le monete
    /// gettate lo staccano dal gruppo per un po' (Popolano.Monete.cs).
    /// <para>L'agente è facoltativo: le figure ferme (le folle delle missioni, che restano <see cref="Popolano"/> perché
    /// <see cref="RegoleOccultamento"/> conta quei componenti) non ne hanno, e chi non ce l'ha sta fermo. Non lo richiede
    /// <c>RequireComponent</c> perché in una scena senza NavMesh l'agente nativo non nasce ("Failed to create agent") e
    /// l'epilogo, per scelta, non ha NavMesh.</para>
    /// </summary>
    public sealed partial class Popolano : MonoBehaviour
    {
        /// <summary>Sotto questa velocità (m/s) non si gira nel senso del moto ma verso dove guarda il gruppo.</summary>
        const float VelocitaPerGirarsi = 0.2f;
        /// <summary>Frena a questa frazione della distanza d'arrivo dal suo posto.</summary>
        const float FrazioneFermata = 0.5f;
        /// <summary>Meno importante delle guardie (50): nell'evitarsi cede il passo.</summary>
        const int PrioritaEvitamento = 60;

        static readonly List<Popolano> attivi = new();

        [SerializeField] ConfigFolla config;
        [SerializeField] Transform figura;
        [SerializeField] Transform spallaSinistra;
        [SerializeField] Transform spallaDestra;
        [SerializeField] Transform ancaSinistra;
        [SerializeField] Transform ancaDestra;
        [Tooltip("Fase del passo alla partenza, in giri: i popolani di un gruppo non vanno tutti al passo.")]
        [SerializeField, Range(0f, 1f)] float faseIniziale;

        NavMeshAgent agente;
        Andatura andatura;
        Vector3 destinazione = Vector3.positiveInfinity;
        float imbardataRiposo;

        public static IReadOnlyList<Popolano> Attivi => attivi;
        public Vector3 Velocita => agente != null && agente.isOnNavMesh ? agente.velocity : Vector3.zero;

        public void Imposta(ConfigFolla config, Transform figura, Transform spallaSinistra, Transform spallaDestra, Transform ancaSinistra,
            Transform ancaDestra, float faseIniziale)
        {
            this.config = config;
            this.figura = figura;
            this.spallaSinistra = spallaSinistra;
            this.spallaDestra = spallaDestra;
            this.ancaSinistra = ancaSinistra;
            this.ancaDestra = ancaDestra;
            this.faseIniziale = faseIniziale;
        }

        /// <summary>Porta raggio, altezza, passo e accelerazione dell'agente ai valori della configurazione.</summary>
        public static void AdattaAgente(NavMeshAgent agente, ConfigFolla config, float altezza)
        {
            agente.radius = config.Raggio;
            agente.height = altezza;
            agente.speed = config.VelocitaGruppi;
            agente.acceleration = config.Accelerazione;
            agente.angularSpeed = config.VelocitaRotazione;
            agente.stoppingDistance = config.DistanzaArrivo * FrazioneFermata;
            agente.autoBraking = true;
            agente.updateRotation = false;
            agente.avoidancePriority = PrioritaEvitamento;
        }

        void Awake()
        {
            agente = GetComponent<NavMeshAgent>();
            AgenteNavMesh.Prepara(agente);
            andatura = new Andatura(config, faseIniziale);
            imbardataRiposo = transform.eulerAngles.y;
        }

        void Start() => AgenteNavMesh.Riaggancia(agente);

        void OnEnable() => attivi.Add(this);

        void OnDisable() => attivi.Remove(this);

        /// <summary>Va verso il posto nel gruppo alla velocità data; fermo, si gira verso <paramref name="imbardata"/>.</summary>
        public void Segui(Vector3 posto, float velocita, float imbardata)
        {
            if (Attratto) return;
            imbardataRiposo = imbardata;
            if (agente == null || !agente.isOnNavMesh) return;
            agente.speed = velocita;
            var soglia = config.NuovoPercorso;
            if ((posto - destinazione).sqrMagnitude < soglia * soglia) return;
            destinazione = posto;
            if (NavMesh.SamplePosition(posto, out var colpo, config.RaggioCampionamento, NavMesh.AllAreas)) agente.SetDestination(colpo.position);
        }

        void Update()
        {
            var dt = Time.deltaTime;
            AggiornaRaccolta(dt);
            var moto = Velocita;
            moto.y = 0f;
            Girati(moto, dt);
            Anima(moto.magnitude, dt);
        }

        void Girati(Vector3 moto, float dt)
        {
            var voluta = moto.sqrMagnitude >= VelocitaPerGirarsi * VelocitaPerGirarsi
                ? Mathf.Atan2(moto.x, moto.z) * Mathf.Rad2Deg
                : imbardataRiposo;
            var nuova = Mathf.MoveTowardsAngle(transform.eulerAngles.y, voluta, config.VelocitaRotazione * dt);
            transform.rotation = Quaternion.Euler(0f, nuova, 0f);
        }

        void Anima(float velocita, float dt)
        {
            var posa = andatura.Aggiorna(velocita, dt);
            if (figura != null) figura.localPosition = Vector3.up * (posa.Sobbalzo - abbassamento);
            Ruota(spallaSinistra, posa.Braccia);
            Ruota(spallaDestra, -posa.Braccia);
            Ruota(ancaSinistra, posa.Gambe);
            Ruota(ancaDestra, -posa.Gambe);
        }

        /// <summary>Braccia e gambe pendono lungo -Y dal perno: ruotare attorno a X di -angolo ne porta la punta in avanti.</summary>
        static void Ruota(Transform perno, float avanti)
        {
            if (perno != null) perno.localRotation = Quaternion.Euler(-avanti, 0f, 0f);
        }
    }
}
