using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il ponte sottile fra le macchine pure e l'Animator di una figura: riceve un <see cref="ComandoAnimazione"/> e
    /// chiama <c>CrossFadeInFixedTime</c> quando lo stato cambia; per gli stati guidati dal progresso dà il tempo
    /// normalizzato al parametro di Motion Time dello stato (uno per stato) invece di chiamare <c>Play</c>, così la
    /// dissolvenza parte dal fotogramma giusto e lo stato che esce non salta; per la locomozione e l'accovacciata dà
    /// il parametro di miscela e il ritmo. Nessuna allocazione per fotogramma (hash precalcolati).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class AnimatoreFigura : MonoBehaviour
    {
        static readonly int ParametroVelocita = Animator.StringToHash("Velocita");
        static readonly int ParametroRitmo = Animator.StringToHash("Ritmo");
        static readonly int ParametroAccovacciataVelocita = Animator.StringToHash("VelocitaAccovacciata");

        [SerializeField] ConfigAnimazioni config;
        [SerializeField] float scalaFigura = 1f;

        const float PassoFaseX = 0.37f;
        const float PassoFaseZ = 0.61f;

        Animator animatore;
        int[] hashStati;
        int[] parametriProgresso;
        float[] dissolvenze;
        bool[] guidati;
        VoceAnimazione[] voci;
        AnimazioneFigura corrente;
        bool mostrato;
        float parametroLocomozione = -1f;
        float parametroAccovacciata = -1f;
        float ultimoRitmo = -1f;

        public AnimazioneFigura Corrente => corrente;
        public ConfigAnimazioni Config => config;
        public float ScalaFigura => scalaFigura;

        public void Imposta(ConfigAnimazioni nuovaConfig, float nuovaScala)
        {
            config = nuovaConfig;
            scalaFigura = Mathf.Max(0.01f, nuovaScala);
            Prepara();
        }

        void Awake()
        {
            animatore = GetComponent<Animator>();
            animatore.applyRootMotion = false;
            animatore.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            Prepara();
        }

        void Prepara()
        {
            if (animatore == null) animatore = GetComponent<Animator>();
            if (config == null) return;
            var numero = System.Enum.GetValues(typeof(AnimazioneFigura)).Length;
            if (hashStati != null && hashStati.Length == numero && config.Voci != null && config.Voci.Length == numero) return;
            hashStati = new int[numero];
            parametriProgresso = new int[numero];
            dissolvenze = new float[numero];
            guidati = new bool[numero];
            voci = new VoceAnimazione[numero];
            for (var i = 0; i < numero; i++)
            {
                var voce = config.Voci != null && i < config.Voci.Length ? config.Voci[i] : null;
                voci[i] = voce;
                hashStati[i] = Animator.StringToHash(voce != null && !string.IsNullOrEmpty(voce.NomeStato)
                    ? voce.NomeStato
                    : ((AnimazioneFigura)i).ToString());
                parametriProgresso[i] = Animator.StringToHash(config.ParametroProgressoDi((AnimazioneFigura)i));
                dissolvenze[i] = voce != null ? Mathf.Max(0f, voce.DissolvenzaIngresso) : 0.15f;
                guidati[i] = voce != null && voce.GuidataDalProgresso;
            }
        }

        /// <summary>Mostra lo stato chiesto nel fotogramma corrente.</summary>
        public void Mostra(in ComandoAnimazione comando)
        {
            if (config == null || animatore == null) return;
            if (hashStati == null) Prepara();
            var indice = (int)comando.Quale;
            if (indice < 0 || indice >= hashStati.Length) return;
            var statoGuidato = guidati[indice];
            if (statoGuidato && voci[indice] != null)
                animatore.SetFloat(parametriProgresso[indice], voci[indice].TempoNormalizzato(comando.Progresso, comando.Segmento));
            if (!mostrato)
            {
                corrente = comando.Quale;
                mostrato = true;
                // Ognuno parte da un punto diverso del ciclo, sempre lo stesso per il suo posto: la folla non respira all'unisono.
                animatore.Play(hashStati[indice], 0, statoGuidato ? 0f : FaseDiPartenza(transform.position));
            }
            else if (comando.Quale != corrente)
            {
                corrente = comando.Quale;
                animatore.CrossFadeInFixedTime(hashStati[indice], dissolvenze[indice]);
            }

            if (comando.Quale == AnimazioneFigura.Locomozione)
                ApplicaLocomozione(comando.Velocita, true);
            else if (comando.Quale == AnimazioneFigura.Accovacciata)
                ApplicaAccovacciata(comando.Velocita);
        }

        /// <summary>Punto del ciclo (0-1) da cui parte una figura, ricavato dal suo posto.</summary>
        public static float FaseDiPartenza(Vector3 posto) => Mathf.Repeat(posto.x * PassoFaseX + posto.z * PassoFaseZ, 1f);

        void ApplicaLocomozione(float velocita, bool aggiorna)
        {
            var miscela = PassoLocomozione.Calcola(config, velocita, scalaFigura);
            if (aggiorna && !Mathf.Approximately(miscela.Parametro, parametroLocomozione))
            {
                parametroLocomozione = miscela.Parametro;
                animatore.SetFloat(ParametroVelocita, miscela.Parametro);
            }
            if (!Mathf.Approximately(miscela.Ritmo, ultimoRitmo))
            {
                ultimoRitmo = miscela.Ritmo;
                animatore.SetFloat(ParametroRitmo, miscela.Ritmo);
            }
        }

        void ApplicaAccovacciata(float velocita)
        {
            var vociAcc = config.Accovacciata;
            if (vociAcc == null || vociAcc.Length == 0) return;
            var naturale = vociAcc.Length > 1 ? vociAcc[1].VelocitaNaturale : 1f;
            var parametro = naturale > 1e-4f ? Mathf.Clamp01(velocita / naturale) : 0f;
            if (!Mathf.Approximately(parametro, parametroAccovacciata))
            {
                parametroAccovacciata = parametro;
                animatore.SetFloat(ParametroAccovacciataVelocita, parametro);
            }
            var ritmo = naturale > 1e-4f && velocita > config.SogliaFermo
                ? Mathf.Clamp(velocita / (naturale * Mathf.Max(0.01f, scalaFigura)), config.RitmoMinimo, config.RitmoMassimo)
                : 1f;
            if (!Mathf.Approximately(ritmo, ultimoRitmo))
            {
                ultimoRitmo = ritmo;
                animatore.SetFloat(ParametroRitmo, ritmo);
            }
        }
    }
}
