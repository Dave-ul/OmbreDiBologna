using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Collega comandi, telecamera e CharacterController al MotoreMovimento e alla MacchinaArrampicata.
    /// Mentre Nerina è appesa il CharacterController è spento e il corpo segue la macchina.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ControlloreNerina : MonoBehaviour
    {
        const float MargineRaggio = 0.95f;

        [SerializeField] ConfigMovimento config;
        [SerializeField] ConfigArrampicata configArrampicata;
        [SerializeField] ComandiGiocatore comandi;
        [SerializeField] TelecameraNerina telecamera;
        [Tooltip("Figura visibile, schiacciata in altezza quando Nerina si accovaccia.")]
        [SerializeField] Transform figura;

        readonly List<PresaAppiglio> vicini = new();
        CharacterController corpo;
        MotoreMovimento motore;
        MacchinaArrampicata arrampicata;
        Vector3 partenza;
        float altezzaApplicata;

        public StatoMovimento Stato => motore.Stato;
        public StatoArrampicata StatoArrampicata => arrampicata.Stato;
        public float AltezzaCorpo => motore.AltezzaCorpo;

        public void Imposta(ConfigMovimento config, ConfigArrampicata configArrampicata, ComandiGiocatore comandi,
            TelecameraNerina telecamera, Transform figura)
        {
            this.config = config;
            this.configArrampicata = configArrampicata;
            this.comandi = comandi;
            this.telecamera = telecamera;
            this.figura = figura;
        }

        void Awake()
        {
            corpo = GetComponent<CharacterController>();
            motore = new MotoreMovimento(config);
            arrampicata = new MacchinaArrampicata(configArrampicata);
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
            var salto = comandi.ConsumaSalto();
            var accovacciata = comandi.ConsumaAccovacciata();
            if (arrampicata.Appesa)
                AggiornaAppesa(salto, accovacciata, dt);
            else
                AggiornaLibera(salto, accovacciata, dt);
        }

        void AggiornaLibera(bool salto, bool accovacciata, float dt)
        {
            var velocita = motore.Aggiorna(LeggiIngresso(salto, accovacciata), LeggiContatti(), dt);
            ApplicaAltezza(motore.AltezzaCorpo);
            corpo.Move(velocita * dt);
            transform.rotation = Quaternion.Euler(0f, motore.Imbardata, 0f);
            if (transform.position.y < config.QuotaRitorno)
            {
                TornaAllaPartenza();
                return;
            }
            ProvaAdAggrapparti(dt);
        }

        void ProvaAdAggrapparti(float dt)
        {
            var aTerra = corpo.isGrounded;
            if (aTerra) vicini.Clear();
            else CercaVicini();
            arrampicata.Aggiorna(new IngressoArrampicata
            {
                ATerra = aTerra,
                Piedi = transform.position,
                Avanti = transform.forward,
                Vicini = vicini,
            }, dt);
            if (!arrampicata.Appesa) return;
            ApplicaAltezza(config.AltezzaInPiedi);
            corpo.enabled = false;
        }

        void AggiornaAppesa(bool salto, bool lascia, float dt)
        {
            CercaVicini();
            arrampicata.Aggiorna(new IngressoArrampicata
            {
                Direzione = comandi.Movimento,
                SaltoPremuto = salto,
                LasciaPremuto = lascia,
                Vicini = vicini,
            }, dt);
            transform.SetPositionAndRotation(arrampicata.PosizioneCorpo, Quaternion.Euler(0f, arrampicata.Imbardata, 0f));
            if (!arrampicata.AppenaLiberata) return;
            corpo.enabled = true;
            motore.Riprendi(arrampicata.VelocitaRilascio, arrampicata.Imbardata);
        }

        void CercaVicini()
        {
            var mani = transform.position + Vector3.up * configArrampicata.AltezzaMani;
            var raggio = Mathf.Max(configArrampicata.RaggioSalto, configArrampicata.RaggioPresa);
            Appiglio.Vicini(mani, raggio, vicini);
        }

        IngressoMovimento LeggiIngresso(bool salto, bool accovacciata) => new()
        {
            Direzione = DirezioneRelativa.DaTelecamera(comandi.Movimento, telecamera.Imbardata),
            Corsa = comandi.Corsa,
            AccovacciataPremuta = accovacciata,
            SaltoPremuto = salto,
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
