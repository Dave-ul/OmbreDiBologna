using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Collega comandi, telecamera e CharacterController al MotoreMovimento.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ControlloreNerina : MonoBehaviour
    {
        const float MargineRaggio = 0.95f;

        [SerializeField] ConfigMovimento config;
        [SerializeField] ComandiGiocatore comandi;
        [SerializeField] TelecameraNerina telecamera;
        [Tooltip("Figura visibile, schiacciata in altezza quando Nerina si accovaccia.")]
        [SerializeField] Transform figura;

        CharacterController corpo;
        MotoreMovimento motore;
        Vector3 partenza;
        float altezzaApplicata;

        public StatoMovimento Stato => motore.Stato;
        public float AltezzaCorpo => motore.AltezzaCorpo;

        public void Imposta(ConfigMovimento config, ComandiGiocatore comandi, TelecameraNerina telecamera, Transform figura)
        {
            this.config = config;
            this.comandi = comandi;
            this.telecamera = telecamera;
            this.figura = figura;
        }

        void Awake()
        {
            corpo = GetComponent<CharacterController>();
            motore = new MotoreMovimento(config);
            partenza = transform.position;
            AdattaCorpo(corpo, config);
            altezzaApplicata = config.AltezzaInPiedi;
        }

        /// <summary>Porta raggio, gradino, pendenza e altezza in piedi del CharacterController ai valori della configurazione.</summary>
        public static void AdattaCorpo(CharacterController corpo, ConfigMovimento config)
        {
            corpo.radius = config.Raggio;
            corpo.stepOffset = config.AltezzaGradino;
            corpo.skinWidth = config.Pelle;
            corpo.slopeLimit = config.PendenzaMassima;
            corpo.height = config.AltezzaInPiedi;
            corpo.center = Vector3.up * (config.AltezzaInPiedi * 0.5f);
        }

        void Update()
        {
            var dt = Time.deltaTime;
            var velocita = motore.Aggiorna(LeggiIngresso(), LeggiContatti(), dt);
            ApplicaAltezza(motore.AltezzaCorpo);
            corpo.Move(velocita * dt);
            transform.rotation = Quaternion.Euler(0f, motore.Imbardata, 0f);
            if (transform.position.y < config.QuotaRitorno) TornaAllaPartenza();
        }

        IngressoMovimento LeggiIngresso() => new()
        {
            Direzione = DirezioneRelativa.DaTelecamera(comandi.Movimento, telecamera.Imbardata),
            Corsa = comandi.Corsa,
            AccovacciataPremuta = comandi.ConsumaAccovacciata(),
            SaltoPremuto = comandi.ConsumaSalto(),
        };

        Contatti LeggiContatti() => new()
        {
            ATerra = corpo.isGrounded,
            SpazioSopra = CePostoInPiedi(),
            ToccaSoffitto = (corpo.collisionFlags & CollisionFlags.Above) != 0,
        };

        bool CePostoInPiedi()
        {
            var raggio = config.Raggio * MargineRaggio;
            var basso = transform.position + Vector3.up * (config.Raggio + config.Pelle);
            var alto = transform.position + Vector3.up * (config.AltezzaInPiedi - config.Raggio);
            var altriLivelli = ~(1 << gameObject.layer);
            return !Physics.CheckCapsule(basso, alto, raggio, altriLivelli, QueryTriggerInteraction.Ignore);
        }

        void ApplicaAltezza(float altezza)
        {
            if (Mathf.Approximately(altezza, altezzaApplicata)) return;
            altezzaApplicata = altezza;
            corpo.height = altezza;
            corpo.center = Vector3.up * (altezza * 0.5f);
            if (figura != null) figura.localScale = new Vector3(1f, altezza / config.AltezzaInPiedi, 1f);
        }

        void TornaAllaPartenza()
        {
            corpo.enabled = false;
            transform.position = partenza;
            corpo.enabled = true;
        }
    }
}
