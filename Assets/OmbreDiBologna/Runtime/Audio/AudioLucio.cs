using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I suoni di Lucio: un passo ogni tanta strada fatta (pietra su strade e tetti, terra dove il suolo è un orto), poi
    /// atterraggi e tuffi, colpi, parate e schivate del <see cref="CombattimentoLucio"/>, coltelli, fumo e rampino degli
    /// <see cref="AttrezziLucio"/>, le monete di <see cref="DistrazioniLucio"/>, il tonfo della guardia abbattuta. I suoni
    /// sono nello spazio, dalla parte di Lucio; gli eventi si leggono dai contatori dei componenti, senza nuovi canali.
    /// </summary>
    [RequireComponent(typeof(ControlloreLucio))]
    public sealed class AudioLucio : MonoBehaviour
    {
        const float AltezzaDelSuolo = 0.15f;
        const float LunghezzaDelRaggio = 3f;

        [SerializeField] ConfigAudio config;
        [SerializeField] BancaAudio banca;

        readonly SceltaClip passi = new(1187);
        readonly SceltaClip colpi = new(2611);
        readonly SceltaClip spade = new(3919);
        readonly SceltaClip monete = new(4523);

        ControlloreLucio lucio;
        CombattimentoLucio combattimento;
        AttrezziLucio attrezzi;
        DistrazioniLucio distrazioni;
        AudioSource voce;

        Vector3 ultimoPiede;
        float stradaFatta;
        float volo;
        bool primaATerra;
        bool primaInAcqua;
        bool primaInTuffo;
        int colpiDati;
        int colpiSubiti;
        int colpiBloccati;
        int parate;
        int schivate;
        int abbattute;
        int attrezziUsati;
        int manciate;

        /// <summary>Quanti suoni ha fatto partire, per le prove.</summary>
        public int Suoni { get; private set; }
        public ConfigAudio Config => config;

        public void Imposta(ConfigAudio config, BancaAudio banca)
        {
            this.config = config;
            this.banca = banca;
            if (voce != null) AdattaVoce();
        }

        void Awake()
        {
            lucio = GetComponent<ControlloreLucio>();
            TryGetComponent(out combattimento);
            TryGetComponent(out attrezzi);
            TryGetComponent(out distrazioni);
            voce = gameObject.AddComponent<AudioSource>();
            voce.playOnAwake = false;
            voce.spatialBlend = 1f;
            voce.rolloffMode = AudioRolloffMode.Linear;
            AdattaVoce();
        }

        /// <summary>Lo stato di partenza si legge in Start: in Awake Lucio può non avere ancora i suoi motori.</summary>
        void Start()
        {
            ultimoPiede = transform.position;
            primaATerra = lucio.ATerra;
            if (distrazioni != null && distrazioni.Scorta != null) manciate = distrazioni.Scorta.Manciate;
        }

        void AdattaVoce()
        {
            if (voce == null) return;
            voce.minDistance = config != null ? config.DistanzaMinima : 3f;
            voce.maxDistance = config != null ? config.DistanzaMassima : 60f;
        }

        void Update()
        {
            if (config == null || banca == null || voce == null) return;
            Passi(Time.deltaTime);
            AtterraggioETuffo(Time.deltaTime);
            Combattimenti();
            Attrezzi();
            Monete();
        }

        /// <summary>Un passo ogni <see cref="ConfigAudio.DistanzaPasso"/> camminando e <see cref="ConfigAudio.DistanzaPassoCorsa"/> correndo.</summary>
        void Passi(float dt)
        {
            var piede = transform.position;
            var cammina = lucio.ATerra && lucio.Stato is StatoMovimento.Camminata or StatoMovimento.Corsa;
            var scarto = new Vector2(piede.x - ultimoPiede.x, piede.z - ultimoPiede.z).magnitude;
            ultimoPiede = piede;
            if (!cammina)
            {
                stradaFatta = 0f;
                return;
            }
            stradaFatta += scarto;
            var soglia = lucio.Stato == StatoMovimento.Corsa ? config.DistanzaPassoCorsa : config.DistanzaPasso;
            if (stradaFatta < soglia) return;
            stradaFatta -= soglia;
            SuonaPasso();
        }

        void SuonaPasso()
        {
            var suolo = SuoloSottoIPiedi();
            var clip = suolo == TipoSuolo.Terra ? passi.Scegli(banca.PassiTerra) : passi.Scegli(banca.PassiPietra);
            var volume = lucio.Stato == StatoMovimento.Corsa ? 1f : 0.65f;
            Suona(clip, volume, Variazione(0.94f, 1.06f));
        }

        enum TipoSuolo { Pietra, Terra }

        /// <summary>
        /// Terra solo se sotto i piedi si riconosce il materiale di un orto o di un prato: sui collider senza renderer
        /// (le mesh unite stanno su figli "Aspetto") resta pietra, che è il suolo di strade e tetti.
        /// </summary>
        TipoSuolo SuoloSottoIPiedi()
        {
            var origine = transform.position + Vector3.up * AltezzaDelSuolo;
            if (!Physics.Raycast(origine, Vector3.down, out var colpo, LunghezzaDelRaggio, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                return TipoSuolo.Pietra;
            var renderer = colpo.collider.GetComponentInParent<Renderer>();
            if (renderer == null || renderer.sharedMaterial == null) return TipoSuolo.Pietra;
            var nome = renderer.sharedMaterial.name;
            return nome.Contains("Orto") || nome.Contains("Terra") || nome.Contains("Prato") ? TipoSuolo.Terra : TipoSuolo.Pietra;
        }

        void AtterraggioETuffo(float dt)
        {
            var inVolo = !lucio.ATerra && !lucio.InAcqua && !lucio.InTuffo;
            if (inVolo) volo += dt;
            if (!primaInAcqua && lucio.InAcqua && (lucio.InTuffo || primaInTuffo))
                Suona(banca.Tuffo, 1f, Variazione(0.95f, 1.05f));
            else if (!primaATerra && lucio.ATerra && volo >= config.VoloMinimoAtterraggio)
                Suona(banca.Atterraggio, 0.9f, Variazione(0.95f, 1.05f));
            if (!inVolo) volo = 0f;
            primaATerra = lucio.ATerra;
            primaInAcqua = lucio.InAcqua;
            primaInTuffo = lucio.InTuffo;
        }

        void Combattimenti()
        {
            if (combattimento == null) return;
            if (combattimento.ColpiDati > colpiDati || combattimento.ColpiSubiti > colpiSubiti)
                Suona(colpi.Scegli(banca.Colpi), 1f, Variazione(0.95f, 1.06f));
            if (combattimento.ColpiBloccati > colpiBloccati || combattimento.Parate > parate)
                Suona(spade.Scegli(banca.Spade), 1f, Variazione(0.93f, 1.05f));
            if (combattimento.Schivate > schivate) Suona(banca.FruscioMantello, 0.8f, Variazione(0.9f, 1.1f));
            if (combattimento.Abbattute > abbattute) Suona(banca.CadutaCorpo, 1f, Variazione(0.92f, 1.04f));
            colpiDati = combattimento.ColpiDati;
            colpiSubiti = combattimento.ColpiSubiti;
            colpiBloccati = combattimento.ColpiBloccati;
            parate = combattimento.Parate;
            schivate = combattimento.Schivate;
            abbattute = combattimento.Abbattute;
        }

        void Attrezzi()
        {
            if (attrezzi == null || attrezzi.Usi <= attrezziUsati) return;
            attrezziUsati = attrezzi.Usi;
            switch (attrezzi.UltimoUso)
            {
                case "Coltelli":
                    Suona(Coltello(banca.ColtelloEstratto), 0.9f, Variazione(0.95f, 1.05f));
                    Suona(Coltello(banca.ColtelloColpo), 0.9f, Variazione(0.95f, 1.05f));
                    break;
                case "Fumo":
                    Suona(banca.Fumo, 1f, Variazione(0.95f, 1.05f));
                    break;
                case "Rampino":
                    Suona(banca.Rampino, 0.9f, Variazione(0.95f, 1.05f));
                    break;
            }
        }

        AudioClip Coltello(AudioClip[] clips) => clips != null && clips.Length > 0 ? clips[colpi.Scegli(clips.Length)] : null;

        void Monete()
        {
            if (distrazioni == null || distrazioni.Scorta == null) return;
            var adesso = distrazioni.Scorta.Manciate;
            if (adesso < manciate) Suona(monete.Scegli(banca.Monete), 0.9f, Variazione(0.96f, 1.06f));
            manciate = adesso;
        }

        void Suona(AudioClip clip, float volume, float tonalita)
        {
            if (clip == null) return;
            voce.pitch = tonalita;
            voce.PlayOneShot(clip, config.VolumeEffetti * volume);
            Suoni++;
        }

        static float Variazione(float minimo, float massimo) => Random.Range(minimo, massimo);
    }
}
