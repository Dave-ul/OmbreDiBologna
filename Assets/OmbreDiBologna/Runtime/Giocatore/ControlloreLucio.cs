using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Collega comandi, telecamera e CharacterController al MotoreMovimento, alla MacchinaArrampicata e
    /// alla MacchinaParkour. Mentre Lucio è appeso o scavalca il CharacterController è spento e il corpo
    /// segue la macchina. Con la corsa libera tenuta scavalca gli ostacoli bassi, salta da solo tra i tetti
    /// correggendo la traiettoria e si aggrappa anche ai bordi senza Appiglio. L'acqua, i tuffi e i danni da
    /// caduta sono in ControlloreLucio.Acqua.cs, la schivata e i colpi subiti in ControlloreLucio.Combattimento.cs.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class ControlloreLucio : MonoBehaviour
    {
        const float MargineRaggio = 0.95f;

        [SerializeField] ConfigMovimento config;
        [SerializeField] ConfigArrampicata configArrampicata;
        [SerializeField] ConfigParkour configParkour;
        [SerializeField] ComandiGiocatore comandi;
        [SerializeField] TelecameraLucio telecamera;
        [Tooltip("Figura visibile, schiacciata in altezza quando Lucio si accovaccia.")]
        [SerializeField] Transform figura;

        readonly List<PresaAppiglio> vicini = new();
        CharacterController corpo;
        MotoreMovimento motore;
        MacchinaArrampicata arrampicata;
        MacchinaParkour parkour;
        SensoriParkour sensori;
        Vector3 partenza;
        float altezzaApplicata;
        float tempoDaAtterraggio = float.PositiveInfinity;
        float velocitaAtterraggio;
        float altezzaAtterraggio;

        public StatoMovimento Stato => motore.Stato;
        public StatoArrampicata StatoArrampicata => arrampicata.Stato;
        public StatoParkour StatoParkour => parkour.Stato;
        public float AltezzaCorpo => motore.AltezzaCorpo;
        public TelecameraLucio Telecamera => telecamera;
        /// <summary>Velocità del motore a terra o di quello a nuoto quando è in acqua.</summary>
        public Vector3 Velocita => nuoto != null && nuoto.Attivo ? nuoto.Velocita : motore != null ? motore.Velocita : Vector3.zero;
        public float VelocitaVerticale => Velocita.y;
        public float ProgressoArrampicata => arrampicata != null ? arrampicata.Progresso : 0f;
        public bool VersoSommita => arrampicata != null && arrampicata.VersoSommita;
        public int DirezioneSpostamento => arrampicata != null ? arrampicata.DirezioneSpostamento : 0;
        public float ProgressoParkour => parkour != null ? parkour.Progresso : 0f;
        /// <summary>Secondi dall'ultimo atterraggio; infinito se non è ancora atterrato.</summary>
        public float TempoDaAtterraggio => tempoDaAtterraggio;
        /// <summary>Velocità verticale (in valore assoluto) all'ultimo atterraggio.</summary>
        public float VelocitaAtterraggio => velocitaAtterraggio;
        /// <summary>Altezza dell'ultima caduta finita a terra (m), zero se non c'è stata.</summary>
        public float AltezzaAtterraggio => altezzaAtterraggio;
        public bool Accovacciato => motore != null && motore.Accovacciata;
        /// <summary>Con i piedi a terra: né appeso, né in un movimento di parkour, né in acqua.</summary>
        public bool ATerra => corpo.isGrounded && !arrampicata.Appeso && !parkour.Attiva && !nuoto.Attivo;
        /// <summary>Fermato dal gioco (in cima a una torre di osservazione): i comandi non lo muovono.</summary>
        public bool Fermo { get; private set; }

        /// <summary>Ferma Lucio dove sta, o lo libera. Fermo resta soggetto alla gravità e non accumula salti.</summary>
        public void Ferma(bool fermo)
        {
            Fermo = fermo;
            if (fermo) motore.Riprendi(Vector3.zero, motore.Imbardata);
        }

        public void Imposta(ConfigMovimento config, ConfigArrampicata configArrampicata, ConfigParkour configParkour,
            ComandiGiocatore comandi, TelecameraLucio telecamera, Transform figura)
        {
            this.config = config;
            this.configArrampicata = configArrampicata;
            this.configParkour = configParkour;
            this.comandi = comandi;
            this.telecamera = telecamera;
            this.figura = figura;
        }

        void Awake()
        {
            corpo = GetComponent<CharacterController>();
            motore = new MotoreMovimento(config);
            motore.Riprendi(Vector3.zero, transform.eulerAngles.y);
            arrampicata = new MacchinaArrampicata(configArrampicata);
            parkour = new MacchinaParkour(configParkour);
            sensori = new SensoriParkour(configParkour, config, (1 << gameObject.layer) | LivelliGioco.Persone);
            partenza = transform.position;
            AdattaCorpo(corpo, config);
            altezzaApplicata = config.AltezzaInPiedi;
            PreparaAcquaESalute();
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
            AggiornaMovimento(Time.deltaTime);
            AggiornaRampino();
            AggiornaOccultamento();
        }

        void AggiornaMovimento(float dt)
        {
            if (!float.IsPositiveInfinity(tempoDaAtterraggio)) tempoDaAtterraggio += dt;
            if (InTuffo) tempoTuffo += dt;
            var salto = comandi.ConsumaSalto();
            var accovacciata = comandi.ConsumaAccovacciata();
            if (InAttaccoFurtivo) return;
            if (Fermo)
            {
                AggiornaFermo(dt);
                return;
            }
            if (parkour.Attiva || arrampicata.Appeso) caduta.Interrompi();
            if (parkour.Attiva)
                AggiornaParkour(dt);
            else if (arrampicata.Appeso)
                AggiornaAppeso(salto, accovacciata, dt);
            else if (nuoto.Attivo)
                AggiornaInAcqua(accovacciata, dt);
            else
                AggiornaLibera(salto, accovacciata, dt);
        }

        void AggiornaLibera(bool salto, bool accovacciata, float dt)
        {
            if (MuoviInCombattimento(dt))
            {
                if (!EntraInAcqua()) RegistraCaduta();
                return;
            }
            var corsaLibera = comandi.CorsaLibera && corpo.isGrounded;
            if (corsaLibera && ProvaOstacolo()) return;
            if (corpo.isGrounded && ProvaTuffo(salto)) salto = false;
            else if (corsaLibera && ProvaSaltoTraTetti(salto)) salto = false;
            var velocita = motore.Aggiorna(LeggiIngresso(salto, accovacciata), LeggiContatti(), dt);
            ApplicaAltezza(motore.AltezzaCorpo);
            corpo.Move(velocita * dt);
            transform.rotation = Quaternion.Euler(0f, motore.Imbardata, 0f);
            if (EntraInAcqua()) return;
            if (RegistraCaduta()) return;
            if (transform.position.y < config.QuotaRitorno)
            {
                TornaAllaPartenza();
                return;
            }
            ProvaAdAggrapparti(dt);
        }

        void AggiornaFermo(float dt)
        {
            var velocita = motore.Aggiorna(new IngressoMovimento(), LeggiContatti(), dt);
            corpo.Move(velocita * dt);
        }

        void ProvaAdAggrapparti(float dt)
        {
            var aTerra = corpo.isGrounded;
            if (aTerra) vicini.Clear();
            else CercaViciniEBordi();
            arrampicata.Aggiorna(new IngressoArrampicata
            {
                ATerra = aTerra,
                Piedi = transform.position,
                Avanti = transform.forward,
                Vicini = vicini,
            }, dt);
            if (!arrampicata.Appeso) return;
            ApplicaAltezza(config.AltezzaInPiedi);
            corpo.enabled = false;
        }

        void AggiornaAppeso(bool salto, bool lascia, float dt)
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

        void CercaViciniEBordi()
        {
            CercaVicini();
            var mani = transform.position + Vector3.up * configArrampicata.AltezzaMani;
            if (comandi.CorsaLibera && sensori.Bordo(mani, transform.forward, out var bordo)) vicini.Add(bordo);
        }

        bool ProvaOstacolo()
        {
            var orizzontale = Orizzontale(motore.Velocita);
            var velocita = orizzontale.magnitude;
            if (velocita < configParkour.VelocitaMinimaOstacolo) return false;
            var avanti = orizzontale / velocita;
            var piedi = transform.position;
            if (!sensori.Ostacolo(piedi, avanti, out var tipo, out var arrivo, out var cima)) return false;
            if (!parkour.Inizia(tipo, piedi, arrivo, cima, avanti, velocita)) return false;
            ApplicaAltezza(config.AltezzaInPiedi);
            corpo.enabled = false;
            return true;
        }

        /// <summary>
        /// Salto assistito: sul bordo parte da solo, altrimenti con il tasto. Mira a un tetto oltre il vuoto o,
        /// se è troppo lontano, al suo bordo per aggrapparsi; falso se non c'è nessuno dei due.
        /// </summary>
        bool ProvaSaltoTraTetti(bool salto)
        {
            var orizzontale = Orizzontale(motore.Velocita);
            var velocita = orizzontale.magnitude;
            if (velocita < configParkour.VelocitaMinimaOstacolo) return false;
            var avanti = orizzontale / velocita;
            var piedi = transform.position;
            var automatico = velocita >= configParkour.VelocitaSaltoAutomatico && sensori.BordoDavanti(piedi, avanti);
            if (!salto && !automatico) return false;
            var campioni = sensori.CampioniSalto(piedi, avanti);
            if (!SaltoTraTetti.Scegli(piedi, avanti, campioni, configParkour, config.Gravita, out var lancio) &&
                !SaltoTraTetti.VersoUnBordo(piedi, avanti, campioni, configParkour, config.Gravita,
                    configArrampicata.AltezzaMani, out lancio)) return false;
            motore.Lancia(lancio, Mathf.Atan2(lancio.x, lancio.z) * Mathf.Rad2Deg);
            return true;
        }

        void AggiornaParkour(float dt)
        {
            parkour.Aggiorna(dt);
            transform.SetPositionAndRotation(parkour.PosizioneCorpo, Quaternion.Euler(0f, parkour.Imbardata, 0f));
            if (!parkour.AppenaFinita) return;
            corpo.enabled = true;
            motore.Riprendi(parkour.VelocitaUscita, parkour.Imbardata);
        }

        static Vector3 Orizzontale(Vector3 v) => new(v.x, 0f, v.z);

        void CercaVicini()
        {
            var mani = transform.position + Vector3.up * configArrampicata.AltezzaMani;
            var raggio = Mathf.Max(configArrampicata.RaggioSalto, configArrampicata.RaggioPresa);
            Appiglio.Vicini(mani, raggio, vicini);
        }

        IngressoMovimento LeggiIngresso(bool salto, bool accovacciata) => new()
        {
            Direzione = DirezioneRelativa.DaTelecamera(comandi.Movimento, telecamera.Imbardata),
            Corsa = comandi.CorsaLibera,
            AccovacciataPremuta = accovacciata,
            SaltoPremuto = salto,
            LimiteCamminata = limiteCamminata,
        };

        Contatti LeggiContatti() => new()
        {
            ATerra = corpo.isGrounded,
            SpazioSopra = CePostoInPiedi(),
            ToccaSoffitto = (corpo.collisionFlags & CollisionFlags.Above) != 0,
            NormaleTerreno = corpo.isGrounded ? sensori.NormaleTerreno(transform.position) : Vector3.up,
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
        }

        void TornaAllaPartenza()
        {
            nuoto.Esci();
            caduta.Interrompi();
            corpo.enabled = false;
            transform.position = partenza;
            corpo.enabled = true;
        }
    }
}
