using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Guardia dell'Ordine: lancia i raggi verso i punti del corpo di Lucio per il <see cref="CampoVisivo"/>, ascolta il
    /// <see cref="CanaleRumori"/> e passa tutto alla <see cref="MacchinaGuardia"/>; poi traduce l'azione in NavMesh e rotazione.
    /// La ronda è la <see cref="RondaGuardia"/> sulle tappe date dal builder. In caccia, da vicino, combatte con il
    /// <see cref="CombattenteGuardia"/> (vedi Guardia.Combattimento.cs) e lascia il resto alla macchina solo quando aspetta.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed partial class Guardia : MonoBehaviour
    {
        /// <summary>Sotto questa velocità al quadrato (m²/s²) la guardia non si gira nel senso del moto.</summary>
        const float MotoMinimo = 0.01f;
        /// <summary>Fuori dalla caccia l'agente frena a questa frazione della distanza d'arrivo.</summary>
        const float FrazioneFermata = 0.5f;
        /// <summary>Un punto spostato meno di questa frazione della distanza d'arrivo non ricalcola il percorso.</summary>
        const float FrazioneNuovoPercorso = 0.5f;
        static readonly List<Guardia> attive = new();

        [SerializeField] ConfigGuardie config;
        [SerializeField] TappaRonda[] tappe;
        [SerializeField] ControlloreLucio bersaglio;
        [Tooltip("Livelli che fermano la vista e l'udito: tutto tranne Lucio e le guardie.")]
        [SerializeField] LayerMask ostacoli = Physics.DefaultRaycastLayers;
        [SerializeField] int seme;
        [SerializeField] ConfigAttrezzi configAttrezzi;

        readonly StatoAccecamento accecamento = new();
        NavMeshAgent agente;
        MacchinaGuardia macchina;
        RondaGuardia ronda;
        bool sentito;
        Vector3 puntoRumore;
        float rumoreSentito;
        bool distrazioneSentita;
        StatoGuardia statoPrima;
        Vector3 destinazione = Vector3.positiveInfinity;
        bool destinazioneRaggiungibile;
        float faseGuardaIntorno;
        float imbardataArrivo;

        public StatoGuardia Stato => macchina?.Stato ?? StatoGuardia.Tranquilla;
        public float Sospetto => macchina?.Sospetto ?? 0f;
        /// <summary>Secondi senza vedere Lucio, per le prove.</summary>
        public float SenzaVista => macchina?.SenzaVista ?? 0f;
        /// <summary>Secondi nello stato attuale, per le prove.</summary>
        public float TempoNelloStato => macchina?.TempoNelloStato ?? 0f;
        /// <summary>Quante volte è stata richiamata, per le prove.</summary>
        public int Richiami => macchina?.Richiami ?? 0;
        public AzioneGuardia Azione => macchina?.Azione ?? AzioneGuardia.Ronda;
        /// <summary>La visibilità di Lucio nell'ultimo fotogramma.</summary>
        public float UltimaVisibilita { get; private set; }
        /// <summary>Quanto lo vedrebbe se non fosse nascosto, per le prove: raggi e campo visivo soltanto.</summary>
        public float VisibilitaSenzaNascondigli { get; private set; }
        public ConfigGuardie Config => config;
        /// <summary>Il fumo le ha tolto la vista: non vede, non para e non attacca.</summary>
        public bool Accecata => accecamento.Accecata(Time.time);
        public static IReadOnlyList<Guardia> Attive => attive;
        /// <summary>In caccia o in ricerca: è dentro la caccia comune del <see cref="GestoreCaccia"/>.</summary>
        public bool Coinvolta => Stato is StatoGuardia.InCaccia or StatoGuardia.Ricerca;
        /// <summary>Velocità dell'agente sul piano, zero se non cammina sulla NavMesh.</summary>
        public Vector3 VelocitaOrizzontale
        {
            get
            {
                if (agente == null || !agente.isOnNavMesh) return Vector3.zero;
                var v = agente.velocity;
                return new Vector3(v.x, 0f, v.z);
            }
        }

        /// <summary>
        /// Un'altra guardia vede Lucio lì: questa lo caccia (vedi <see cref="MacchinaGuardia.Richiama"/>). Accecata il richiamo
        /// non passa: non vede dove andare e la macchina la porta a cercare dopo <see cref="ConfigGuardie.TempoPerditaVista"/>.
        /// </summary>
        public void Richiama(Vector3 punto)
        {
            if (!RegoleAccecamento.AccettaRichiamo(Accecata)) return;
            macchina?.Richiama(punto);
        }

        /// <summary>La fuga di Lucio è riuscita: torna alla ronda.</summary>
        public void Calma() => macchina?.Calma();

        public void ImpostaAttrezzi(ConfigAttrezzi attrezzi) => configAttrezzi = attrezzi;

        public void Imposta(ConfigGuardie config, TappaRonda[] tappe, ControlloreLucio bersaglio, LayerMask ostacoli, int seme)
        {
            this.config = config;
            this.tappe = tappe;
            this.bersaglio = bersaglio;
            this.ostacoli = ostacoli;
            this.seme = seme;
        }

        /// <summary>Porta raggio, altezza e accelerazione dell'agente ai valori della configurazione.</summary>
        public static void AdattaAgente(NavMeshAgent agente, ConfigGuardie config)
        {
            agente.radius = config.Raggio;
            agente.height = config.Altezza;
            agente.acceleration = config.Accelerazione;
            agente.speed = config.VelocitaRonda;
            agente.stoppingDistance = config.DistanzaArrivo * FrazioneFermata;
            agente.updateRotation = false;
            agente.autoBraking = true;
        }

        void Awake()
        {
            agente = GetComponent<NavMeshAgent>();
            AdattaAgente(agente, config);
            // L'agente nativo non deve nascere prima che la NavMeshSurface della scena registri i dati (vedi AgenteNavMesh).
            AgenteNavMesh.Prepara(agente);
            macchina = new MacchinaGuardia(config, seme);
            ronda = new RondaGuardia(tappe, config.DistanzaArrivo);
            if (bersaglio == null) bersaglio = FindAnyObjectByType<ControlloreLucio>();
            PreparaCombattimento();
        }

        void Start() => AgenteNavMesh.Riaggancia(agente);

        void OnEnable()
        {
            CanaleRumori.Emesso += Ascolta;
            attive.Add(this);
        }

        void OnDisable()
        {
            CanaleRumori.Emesso -= Ascolta;
            attive.Remove(this);
        }

        void Ascolta(Rumore rumore)
        {
            var orecchie = Occhi();
            var muro = Physics.Linecast(orecchie, rumore.Posizione + Vector3.up * config.Raggio, ostacoli, QueryTriggerInteraction.Ignore);
            if (!Udito.Sente(orecchie, rumore, muro, config)) return;
            // Tra due fotogrammi vale Lucio prima delle distrazioni, poi il rumore più forte.
            if (sentito && (rumore.Distrazione && !distrazioneSentita || rumore.Distrazione == distrazioneSentita && rumore.Raggio <= rumoreSentito))
                return;
            sentito = true;
            puntoRumore = rumore.Posizione;
            rumoreSentito = rumore.Raggio;
            distrazioneSentita = rumore.Distrazione;
        }

        void Update()
        {
            if (Afferrata) return;
            var dt = Time.deltaTime;
            AggiornaAccecamento();
            var percezione = Percepisci();
            sentito = false;
            if (macchina.Stato != StatoGuardia.InCaccia) CercaCorpi();
            macchina.Aggiorna(percezione, dt);
            if (macchina.Stato != statoPrima) CambiaStato();
            if (AggiornaCombattimento(dt)) return;
            Agisci(dt);
        }

        Vector3 Occhi() => transform.position + Vector3.up * config.AltezzaOcchi;

        /// <summary>Gli occhi nella nube rinnovano l'accecamento; uscirne lascia il residuo.</summary>
        void AggiornaAccecamento()
        {
            if (configAttrezzi == null) return;
            accecamento.Aggiorna(NubiFumo.AccecaChiGuarda(Occhi(), Time.time), Time.time, configAttrezzi);
        }

        PercezioneGuardia Percepisci()
        {
            var percezione = new PercezioneGuardia
            {
                Sentito = sentito,
                PuntoRumore = puntoRumore,
                Distrazione = distrazioneSentita,
                AlPunto = AlPunto(),
            };
            UltimaVisibilita = Visibilita(out var dove);
            percezione.Visibilita = UltimaVisibilita;
            percezione.PosizioneBersaglio = dove;
            return percezione;
        }

        /// <summary>Quella del campo visivo, o zero se Lucio è nascosto (folla, tenda, pozzo di luce, acqua).</summary>
        float Visibilita(out Vector3 dove)
        {
            VisibilitaSenzaNascondigli = VisibilitaDelCorpo(out dove);
            if (bersaglio == null) return 0f;
            var busto = bersaglio.transform.position + Vector3.up * (bersaglio.AltezzaCorpo * 0.5f);
            var coperto = NubiFumo.CopreSegmento(Occhi(), busto, Time.time);
            return RegoleAccecamento.Visibilita(VisibilitaSenzaNascondigli, bersaglio.Nascosto || Accecata, coperto);
        }

        float VisibilitaDelCorpo(out Vector3 dove)
        {
            dove = Vector3.zero;
            if (bersaglio == null) return 0f;
            var piedi = bersaglio.transform.position;
            dove = piedi;
            var occhi = Occhi();
            var busto = piedi + Vector3.up * (bersaglio.AltezzaCorpo * 0.5f);
            var accovacciato = bersaglio.Stato == StatoMovimento.Accovacciata;
            // Fuori dal campo visivo non serve lanciare i raggi.
            if (CampoVisivo.Visibilita(occhi, transform.forward, busto, 1f, accovacciato, macchina.Attenta, config) <= 0f) return 0f;
            return CampoVisivo.Visibilita(occhi, transform.forward, busto, ParteScoperta(occhi, piedi, bersaglio.AltezzaCorpo),
                accovacciato, macchina.Attenta, config);
        }

        /// <summary>La frazione dei punti del corpo (piedi, busto, testa) che nessun muro copre, da 0 a 1.</summary>
        float ParteScoperta(Vector3 occhi, Vector3 piedi, float altezza)
        {
            var punti = config.PuntiDelCorpo;
            if (punti == null || punti.Length == 0) return 0f;
            var scoperti = 0;
            foreach (var frazione in punti)
            {
                var punto = piedi + Vector3.up * (altezza * frazione);
                if (!Physics.Linecast(occhi, punto, ostacoli, QueryTriggerInteraction.Ignore)) scoperti++;
            }
            return (float)scoperti / punti.Length;
        }

        bool AlPunto()
        {
            if (float.IsInfinity(destinazione.x)) return false;
            if (!agente.isOnNavMesh || !destinazioneRaggiungibile) return true;
            if (agente.pathPending) return false;
            return agente.remainingDistance <= config.DistanzaArrivo || agente.pathStatus != NavMeshPathStatus.PathComplete;
        }

        void CambiaStato()
        {
            if (macchina.Stato == StatoGuardia.Tranquilla) ronda.RiprendiDallaPiuVicina(transform.position);
            statoPrima = macchina.Stato;
            destinazione = Vector3.positiveInfinity;
        }

        void Agisci(float dt)
        {
            agente.speed = config.Velocita(macchina.Stato);
            agente.stoppingDistance = macchina.Azione == AzioneGuardia.Insegui ? config.DistanzaCattura : config.DistanzaArrivo * FrazioneFermata;
            switch (macchina.Azione)
            {
                case AzioneGuardia.Ronda:
                    FaiRonda(dt);
                    break;
                case AzioneGuardia.Guarda:
                    Ferma();
                    GiratiVerso(macchina.Punto, dt);
                    break;
                default:
                    VaiAlPunto(dt);
                    break;
            }
        }

        void FaiRonda(float dt)
        {
            ronda.Aggiorna(transform.position, dt);
            if (ronda.InSosta)
            {
                Ferma();
                if (ronda.Tappa.Orienta) GiratiVersoImbardata(ronda.Tappa.Imbardata, dt);
                return;
            }
            Vai(ronda.Destinazione);
            GiratiNelSensoDelMoto(dt);
        }

        void VaiAlPunto(float dt)
        {
            if (macchina.Azione == AzioneGuardia.Insegui && Raggiunto(macchina.Punto, config.DistanzaCattura))
            {
                Ferma();
                GiratiVerso(macchina.Punto, dt);
                return;
            }
            Vai(macchina.Punto);
            var arrivata = AlPunto() && macchina.Azione == AzioneGuardia.Controlla;
            if (!arrivata)
            {
                faseGuardaIntorno = 0f;
                imbardataArrivo = transform.eulerAngles.y;
                if (macchina.Azione == AzioneGuardia.Insegui && macchina.HaPunto) GiratiVerso(macchina.Punto, dt);
                else GiratiNelSensoDelMoto(dt);
                return;
            }
            faseGuardaIntorno += dt;
            var oscillazione = Mathf.Sin(faseGuardaIntorno * 2f * Mathf.PI / config.PeriodoGuardaIntorno) * config.AmpiezzaGuardaIntorno;
            GiratiVersoImbardata(imbardataArrivo + oscillazione, dt);
        }

        /// <summary>
        /// In caccia si ferma a <see cref="ConfigGuardie.DistanzaCattura"/> più lo spazio di frenata (v²/2a): a 5,2 m/s sono 1,35 m, e
        /// senza contarli la guardia finiva addosso a Lucio e lo spingeva.
        /// </summary>
        bool Raggiunto(Vector3 punto, float distanza)
        {
            var verso = punto - transform.position;
            verso.y = 0f;
            var frenata = config.Accelerazione > 0f ? agente.velocity.sqrMagnitude / (2f * config.Accelerazione) : 0f;
            var soglia = distanza + frenata;
            return verso.sqrMagnitude <= soglia * soglia;
        }

        void Vai(Vector3 punto)
        {
            var soglia = config.DistanzaArrivo * FrazioneNuovoPercorso;
            if (!agente.isOnNavMesh || (punto - destinazione).sqrMagnitude < soglia * soglia)
            {
                agente.isStopped = false;
                return;
            }
            destinazione = punto;
            destinazioneRaggiungibile = NavMesh.SamplePosition(punto, out var colpo, config.RaggioCampionamento, NavMesh.AllAreas) &&
                                        agente.SetDestination(colpo.position);
            agente.isStopped = !destinazioneRaggiungibile;
        }

        void Ferma()
        {
            if (agente.isOnNavMesh) agente.isStopped = true;
            destinazione = Vector3.positiveInfinity;
        }

        void GiratiNelSensoDelMoto(float dt)
        {
            var moto = agente.velocity;
            moto.y = 0f;
            if (moto.sqrMagnitude < MotoMinimo) return;
            GiratiVersoImbardata(Mathf.Atan2(moto.x, moto.z) * Mathf.Rad2Deg, dt);
        }

        void GiratiVerso(Vector3 punto, float dt) => GiratiVerso(punto, dt, config.VelocitaRotazione);

        /// <summary>Come <see cref="GiratiVerso(Vector3, float)"/>, ma a una velocità di rotazione data (gradi al secondo).</summary>
        void GiratiVerso(Vector3 punto, float dt, float gradiAlSecondo)
        {
            var verso = punto - transform.position;
            verso.y = 0f;
            if (verso.sqrMagnitude < MotoMinimo) return;
            GiratiVersoImbardata(Mathf.Atan2(verso.x, verso.z) * Mathf.Rad2Deg, dt, gradiAlSecondo);
        }

        void GiratiVersoImbardata(float imbardata, float dt) => GiratiVersoImbardata(imbardata, dt, config.VelocitaRotazione);

        /// <summary>Come <see cref="GiratiVersoImbardata(float, float)"/>, ma a una velocità di rotazione data.</summary>
        void GiratiVersoImbardata(float imbardata, float dt, float gradiAlSecondo)
        {
            var ora = transform.eulerAngles.y;
            var nuova = Mathf.MoveTowardsAngle(ora, imbardata, gradiAlSecondo * dt);
            transform.rotation = Quaternion.Euler(0f, nuova, 0f);
        }

        void OnDrawGizmosSelected()
        {
            if (config == null) return;
            var occhi = transform.position + Vector3.up * config.AltezzaOcchi;
            var mezzo = config.AngoloVista * 0.5f;
            Gizmos.color = Color.yellow;
            foreach (var lato in new[] { -mezzo, mezzo })
                Gizmos.DrawLine(occhi, occhi + Quaternion.Euler(0f, lato, 0f) * transform.forward * config.DistanzaVista);
            if (tappe == null) return;
            Gizmos.color = Color.cyan;
            for (var i = 0; i < tappe.Length; i++) Gizmos.DrawLine(tappe[i].Posizione, tappe[(i + 1) % tappe.Length].Posizione);
        }
    }
}
