using Unity.Cinemachine;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Porta lo SguardoOrbitale sugli assi della CinemachineOrbitalFollow e alza o abbassa la mira.</summary>
    public sealed class TelecameraLucio : MonoBehaviour
    {
        [SerializeField] ConfigTelecamera config;
        [SerializeField] ComandiGiocatore comandi;
        [SerializeField] CinemachineOrbitalFollow orbita;
        [SerializeField] ControlloreLucio lucio;
        [Tooltip("Punto seguito e inquadrato dalla telecamera, figlio di Lucio.")]
        [SerializeField] Transform mira;

        SguardoOrbitale sguardo;
        GiroCitta giro;

        /// <summary>Gradi attorno all'asse verticale da cui la telecamera guarda Lucio.</summary>
        public float Imbardata => sguardo.Imbardata;
        /// <summary>Gradi sopra l'orizzonte da cui la telecamera guarda Lucio: guidano l'alzo dei lanci.</summary>
        public float Beccheggio => sguardo.Beccheggio;
        /// <summary>Vero durante il giro della città da una torre di osservazione.</summary>
        public bool InGiro => giro != null;
        public float Distanza => orbita.Radius;

        /// <summary>Il giro parte dallo sguardo attuale e ci torna: intanto il mouse non conta.</summary>
        public void IniziaGiro(ConfigOsservazione osservazione) =>
            giro = new GiroCitta(osservazione, sguardo.Imbardata, sguardo.Beccheggio, config.Distanza);

        public void Imposta(ConfigTelecamera config, ComandiGiocatore comandi, CinemachineOrbitalFollow orbita,
            ControlloreLucio lucio, Transform mira)
        {
            this.config = config;
            this.comandi = comandi;
            this.orbita = orbita;
            this.lucio = lucio;
            this.mira = mira;
        }

        /// <summary>Il moltiplicatore della sensibilità delle opzioni, senza toccare la config della telecamera.</summary>
        public void ImpostaSensibilita(float moltiplicatore) => sguardo.ImpostaSensibilita(moltiplicatore);

        /// <summary>Il moltiplicatore in vigore: le prove leggono che sia stato applicato davvero.</summary>
        public float Sensibilita => sguardo != null ? sguardo.Sensibilita : 1f;

        /// <summary>Gira la telecamera (e quindi il movimento) verso l'imbardata data: serve alle prove senza mouse.</summary>
        public void Orienta(float imbardata) => sguardo.Orienta(imbardata);

        /// <summary>Gira la telecamera all'imbardata e al beccheggio dati: per mirare in su o in giù nelle prove.</summary>
        public void Orienta(float imbardata, float beccheggio) => sguardo.Orienta(imbardata, beccheggio);

        void Awake() => sguardo = new SguardoOrbitale(config);

        void Update()
        {
            if (giro != null) AvanzaGiro(Time.deltaTime);
            else Segui(Time.deltaTime);
            mira.localPosition = Vector3.up * (lucio.AltezzaCorpo - config.AbbassamentoMira);
        }

        void Segui(float dt)
        {
            sguardo.Ruota(comandi.SguardoMouse, comandi.SguardoStick, dt);
            orbita.HorizontalAxis.Value = sguardo.Imbardata;
            orbita.VerticalAxis.Value = sguardo.Beccheggio;
        }

        void AvanzaGiro(float dt)
        {
            giro.Aggiorna(dt);
            orbita.HorizontalAxis.Value = giro.Imbardata;
            orbita.VerticalAxis.Value = giro.Beccheggio;
            orbita.Radius = giro.Distanza;
            if (!giro.Finito) return;
            orbita.Radius = config.Distanza;
            giro = null;
        }
    }
}
