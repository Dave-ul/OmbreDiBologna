using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La statua di Giulio II in scena: ferma sulla facciata finché non finisce il dialogo <c>caduta-statua</c>, poi oscilla e
    /// cade ruotando sul perno della base, come dice la logica pura <see cref="CadutaStatua"/>. All'impatto alza la polvere
    /// e fa il tonfo, una volta sola.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StatuaCheCade : MonoBehaviour
    {
        [SerializeField] ConfigRitorno config;
        [SerializeField] RegistaDialoghi regista;
        [SerializeField] string idDialogo = "";
        [SerializeField] Transform statua;
        [SerializeField] float altezzaStatua = 1f;
        [SerializeField] Vector3 puntoATerra;
        [SerializeField] ParticleSystem polvere;
        [SerializeField] BancaAudio banca;

        CadutaStatua caduta;
        float altezza;
        Quaternion baseRotazione;
        Vector3 baseIniziale;
        Vector3 piede;
        AudioSource voce;

        public bool CadutaAvviata => caduta != null;
        public bool ATerra => caduta != null && caduta.ATerra;
        /// <summary>In che punto della caduta siamo (ferma, oscillazione, caduta, a terra).</summary>
        public FaseCadutaStatua Fase => caduta != null ? caduta.Fase : FaseCadutaStatua.Ferma;
        /// <summary>La punta della statua: in piedi la cima, a terra il punto d'impatto.</summary>
        public Vector3 Cima => caduta != null ? caduta.Cima : (statua != null ? statua.position : transform.position);
        /// <summary>Gradi percorsi dalla statua che si rovescia: serve alle prove per fotografarla a metà caduta.</summary>
        public float Angolo => caduta != null ? caduta.Angolo : 0f;

        public void Imposta(ConfigRitorno configRitorno, RegistaDialoghi registaDialoghi, string dialogo, Transform figura,
            float altezza, Vector3 terra, ParticleSystem polvereDellImpatto, BancaAudio bancaAudio)
        {
            config = configRitorno;
            regista = registaDialoghi;
            idDialogo = dialogo;
            statua = figura;
            altezzaStatua = altezza;
            puntoATerra = terra;
            polvere = polvereDellImpatto;
            banca = bancaAudio;
        }

        void Awake()
        {
            if (statua == null) statua = transform;
            baseRotazione = statua.rotation;
            baseIniziale = statua.position;
            // Il perno scende lungo il muro mentre la statua si rovescia: alla fine giace davanti alla facciata.
            piede = new Vector3(baseIniziale.x, 0f, baseIniziale.z);
        }

        void OnEnable()
        {
            if (regista != null) regista.Concluso += SuDialogo;
        }

        void OnDisable()
        {
            if (regista != null) regista.Concluso -= SuDialogo;
        }

        void Start()
        {
            if (banca == null) return;
            voce = gameObject.AddComponent<AudioSource>();
            voce.playOnAwake = false;
            voce.spatialBlend = 1f;
            voce.rolloffMode = AudioRolloffMode.Linear;
            voce.minDistance = 5f;
            voce.maxDistance = 70f;
        }

        /// <summary>Il dialogo è finito: la folla tira le corde e la statua comincia a oscillare.</summary>
        void SuDialogo(string id)
        {
            if (caduta != null || config == null || !string.Equals(id, idDialogo, System.StringComparison.Ordinal)) return;
            AvviaCaduta();
        }

        /// <summary>Fa partire la caduta, per le prove e per chi la comanda senza dialogo.</summary>
        public void AvviaCaduta()
        {
            if (caduta != null || config == null || statua == null) return;
            // Ruota sul perno della base: la cima arriva a un'altezza di statua dal muro, non alla distanza del punto d'impatto.
            altezza = Mathf.Max(0.1f, altezzaStatua);
            caduta = new CadutaStatua(config, statua.position, altezza, puntoATerra);
            caduta.Avvia();
        }

        void Update()
        {
            if (caduta == null) return;
            var evento = caduta.Aggiorna(Time.deltaTime);
            AggiornaPosa(caduta.Angolo);
            if (evento == EventoCadutaStatua.Impatto) Impatto();
        }

        void AggiornaPosa(float angolo)
        {
            var verso = puntoATerra - baseIniziale;
            verso.y = 0f;
            if (verso.sqrMagnitude < 1e-4f) verso = Vector3.forward;
            verso.Normalize();
            var asse = Vector3.Cross(Vector3.up, verso);
            var discesa = Mathf.Clamp01(angolo / 90f);
            statua.position = Vector3.Lerp(baseIniziale, piede, discesa);
            statua.rotation = Quaternion.AngleAxis(angolo, asse) * baseRotazione;
        }

        void Impatto()
        {
            if (polvere != null)
            {
                polvere.transform.position = puntoATerra;
                polvere.Emit(config.ParticellePolvereStatua);
            }
            if (voce != null && banca != null && banca.CadutaCorpo != null)
                voce.PlayOneShot(banca.CadutaCorpo, 1f);
        }
    }
}
