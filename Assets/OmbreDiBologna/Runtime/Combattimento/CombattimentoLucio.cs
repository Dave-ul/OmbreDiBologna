using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il combattimento di Lucio in scena: legge le pressioni dai <see cref="ComandiGiocatore"/>, fa avanzare il
    /// <see cref="CombattenteLucio"/> e traduce le sue fasi in movimento (schivata) e rotazione (aggancio della guardia
    /// più vicina verso la telecamera o verso chi lo attacca). I colpi partiti colpiscono la guardia agganciata o quella
    /// scelta davanti; i reati contano solo se qualcuno lo vede.
    /// </summary>
    [DefaultExecutionOrder(OrdineEsecuzione)]
    [RequireComponent(typeof(ControlloreLucio))]
    public sealed class CombattimentoLucio : MonoBehaviour
    {
        /// <summary>Prima delle guardie: queste leggono la sua fase nello stesso fotogramma.</summary>
        public const int OrdineEsecuzione = -10;

        /// <summary>Sotto questa lunghezza (m) il comando di schivata non indica una direzione.</summary>
        const float DirezioneMinima = 0.1f;

        [SerializeField] ConfigCombattimento config;
        [SerializeField] ComandiGiocatore comandi;

        readonly List<Guardia> guardie = new();
        readonly List<Vector3> posizioni = new();
        readonly List<VittimaFurtiva> vittime = new();
        readonly List<Guardia> guardieVittime = new();
        readonly List<Osservatore> osservatori = new();
        readonly List<Guardia> guardieOsservatrici = new();
        readonly List<int> testimoni = new();
        ControlloreLucio lucio;
        NotorietaLucio notorieta;
        Vector3 piediPartenza;
        Vector3 piediArrivo;
        Guardia vittima;
        float imbardataVittima;

        public ConfigCombattimento Config => config;
        public CombattenteLucio Combattente { get; private set; }
        /// <summary>L'ultima guardia agganciata da un attacco o da una parata.</summary>
        public Guardia Bersaglio { get; private set; }
        public int ColpiDati { get; private set; }
        public int ColpiBloccati { get; private set; }
        public int ColpiAVuoto { get; private set; }
        public int Parate { get; private set; }
        public int Schivate { get; private set; }
        public int ColpiSubiti { get; private set; }
        public int Abbattute { get; private set; }
        /// <summary>L'attacco silenzioso in corso, o null.</summary>
        public SequenzaFurtiva Sequenza { get; private set; }
        public int AttacchiFurtivi { get; private set; }
        /// <summary>Attacchi silenziosi con almeno un testimone.</summary>
        public int AttacchiVisti { get; private set; }
        public int UltimiTestimoni { get; private set; }
        public TipoAttaccoFurtivo UltimoTipo { get; private set; }

        public void Imposta(ConfigCombattimento config, ComandiGiocatore comandi)
        {
            this.config = config;
            this.comandi = comandi;
        }

        void Awake()
        {
            lucio = GetComponent<ControlloreLucio>();
            TryGetComponent(out notorieta);
            Combattente = new CombattenteLucio(config);
        }

        void Update()
        {
            var dt = Time.deltaTime;
            var ingresso = new IngressoCombattimento
            {
                Attacco = comandi.ConsumaAttacco(),
                Parata = comandi.ConsumaParata(),
                Schivata = comandi.ConsumaSchivata(),
                CambiaArma = comandi.ConsumaCambioArma(),
                PuoAgire = lucio.ATerra && !lucio.Fermo,
            };
            if (Sequenza != null)
            {
                AggiornaFurtivo(dt);
                lucio.ImpostaCombattimento(true, true);
                return;
            }
            if (ingresso.Attacco && Combattente.Fase == FaseLucio.Pronto && ProvaAttaccoFurtivo())
            {
                ingresso.Attacco = false;
                AggiornaFurtivo(0f);
                lucio.ImpostaCombattimento(true, true);
                return;
            }
            var colpo = Combattente.Aggiorna(ingresso, dt);
            if (Combattente.AttaccoIniziato) IniziaAttacco();
            if (Combattente.ParataIniziata) IniziaParata();
            if (Combattente.SchivataIniziata) IniziaSchivata();
            if (colpo.Partito) Colpisci(colpo);
            lucio.ImpostaCombattimento(Combattente.Impegnato, Combattente.Fase != FaseLucio.Pronto);
        }

        /// <summary>In contrattacco si rigira verso la guardia parata; altrimenti cerca la guardia davanti alla telecamera.</summary>
        void IniziaAttacco()
        {
            if (Combattente.InContrattacco && BersaglioVicino(Bersaglio, config.RaggioAggancio))
            {
                GiratiVerso(Bersaglio.transform.position);
                return;
            }
            Aggancia(ImbardataMira());
        }

        /// <summary>Chi sta caricando il colpo diventa il bersaglio; se non c'è nessuno, cerca davanti alla telecamera.</summary>
        void IniziaParata()
        {
            var attaccante = GuardiaCheAttacca();
            if (attaccante == null)
            {
                Aggancia(ImbardataMira());
                return;
            }
            Bersaglio = attaccante;
            GiratiVerso(attaccante.transform.position);
        }

        /// <summary>Schiva verso dove spinge il comando; senza comando si allontana da chi sta attaccando, o indietreggia.</summary>
        void IniziaSchivata()
        {
            var direzione = DirezioneRelativa.DaTelecamera(comandi.Movimento, ImbardataMira());
            direzione.y = 0f;
            if (direzione.magnitude < DirezioneMinima) direzione = LontanoDaChiAttacca();
            lucio.Schiva(direzione.normalized * VelocitaSchivata(), config.DurataSchivata);
        }

        Vector3 LontanoDaChiAttacca()
        {
            var attaccante = GuardiaCheAttacca();
            if (attaccante == null) return -transform.forward;
            var via = transform.position - attaccante.transform.position;
            via.y = 0f;
            return via.magnitude < DirezioneMinima ? -transform.forward : via;
        }

        float VelocitaSchivata() => config.DurataSchivata > 0f ? config.DistanzaSchivata / config.DurataSchivata : 0f;

        float ImbardataMira() => lucio.Telecamera != null ? lucio.Telecamera.Imbardata : transform.eulerAngles.y;

        /// <summary>
        /// Fra le guardie davanti alla mira entro il raggio d'aggancio prende la più vicina e si gira verso di lei; se davanti non ce
        /// n'è, la più vicina tutto intorno, così una guardia arrivata di lato o alle spalle non lo fa colpire a vuoto.
        /// </summary>
        void Aggancia(float imbardataMira)
        {
            RiempiGuardie();
            var scelta = SceltaBersaglio.Scegli(transform.position, imbardataMira, posizioni, config.RaggioAggancio,
                config.AngoloAggancio, config.DislivelloMassimo);
            if (scelta == SceltaBersaglio.Nessuno)
                scelta = SceltaBersaglio.Scegli(transform.position, imbardataMira, posizioni, config.RaggioAggancio, Colpo.GiroTondo,
                    config.DislivelloMassimo);
            if (scelta == SceltaBersaglio.Nessuno)
            {
                Bersaglio = null;
                return;
            }
            Bersaglio = guardie[scelta];
            GiratiVerso(Bersaglio.transform.position);
        }

        /// <summary>La guardia in caricamento più vicina entro il raggio d'aggancio, o null.</summary>
        Guardia GuardiaCheAttacca()
        {
            Guardia scelta = null;
            var migliore = float.PositiveInfinity;
            var attive = Guardia.Attive;
            for (var i = 0; i < attive.Count; i++)
            {
                var guardia = attive[i];
                if (!guardia.Attacca) continue;
                var distanza = Colpo.DistanzaInPianta(transform.position, guardia.transform.position);
                if (distanza > config.RaggioAggancio || distanza >= migliore) continue;
                migliore = distanza;
                scelta = guardia;
            }
            return scelta;
        }

        void RiempiGuardie()
        {
            guardie.Clear();
            posizioni.Clear();
            var attive = Guardia.Attive;
            for (var i = 0; i < attive.Count; i++)
            {
                var guardia = attive[i];
                if (guardia.Abbattuta) continue;
                guardie.Add(guardia);
                posizioni.Add(guardia.transform.position);
            }
        }

        void Colpisci(ColpoLucio colpo)
        {
            var arma = config.Parametri(colpo.Arma);
            var imbardata = transform.eulerAngles.y;
            var guardia = BersaglioValido(Bersaglio) &&
                          Colpo.Raggiunge(transform.position, imbardata, Bersaglio.transform.position, arma.Portata, arma.Angolo,
                              config.DislivelloMassimo)
                ? Bersaglio
                : GuardiaDavanti(imbardata, arma.Portata, arma.Angolo);
            if (guardia == null)
            {
                ColpiAVuoto++;
                return;
            }
            var frontale = Colpo.DiFronte(guardia.transform.position, guardia.transform.eulerAngles.y, transform.position,
                config.AngoloDifesa);
            var primaFerita = !guardia.GiaFerita;
            var esito = guardia.RiceviColpo(colpo.Danno, colpo.Contrattacco, frontale, transform.position);
            if (esito == EsitoColpo.Bloccato)
            {
                ColpiBloccati++;
                ScintilleParata(guardia.transform.position);
                return;
            }
            if (esito == EsitoColpo.Abbattuta)
            {
                ColpiDati++;
                Abbattute++;
                if (notorieta != null) notorieta.Segnala(Reato.Uccisione);
                return;
            }
            if (esito != EsitoColpo.Ferita) return;
            ColpiDati++;
            if (primaFerita && notorieta != null) notorieta.Segnala(Reato.Aggressione);
        }

        /// <summary>La guardia scelta per il colpo fra quelle non abbattute, entro portata e arco.</summary>
        Guardia GuardiaDavanti(float imbardata, float portata, float angolo)
        {
            RiempiGuardie();
            var scelta = SceltaBersaglio.Scegli(transform.position, imbardata, posizioni, portata, angolo, config.DislivelloMassimo);
            return scelta == SceltaBersaglio.Nessuno ? null : guardie[scelta];
        }

        bool BersaglioValido(Guardia guardia) => guardia != null && !guardia.Abbattuta;

        bool BersaglioVicino(Guardia guardia, float raggio) =>
            BersaglioValido(guardia) && Colpo.DistanzaInPianta(transform.position, guardia.transform.position) <= raggio;

        void GiratiVerso(Vector3 punto) => lucio.Gira(Colpo.ImbardataVerso(transform.position, punto));

        /// <summary>Le scintille della parata al punto fra le due lame, se la scena ha il gestore degli effetti.</summary>
        void ScintilleParata(Vector3 avversario)
        {
            if (EffettiScena.Istanza == null) return;
            EffettiScena.Istanza.Scintille(PuntoParata.Tra(transform.position, avversario,
                EffettiScena.ConfigCorrente.AltezzaLame));
        }

        /// <summary>Un colpo di guardia su Lucio: parato, schivato o subito.</summary>
        public EsitoDifesa Subisci(Guardia attaccante, float danno)
        {
            var esito = Combattente.RiceviColpo();
            switch (esito)
            {
                case EsitoDifesa.Parato:
                    Parate++;
                    Bersaglio = attaccante;
                    if (attaccante != null) ScintilleParata(attaccante.transform.position);
                    break;
                case EsitoDifesa.Schivato:
                    Schivate++;
                    break;
                default:
                    ColpiSubiti++;
                    lucio.Ferisci(danno);
                    break;
            }
            return esito;
        }

        // --- Attacchi silenziosi ---

        /// <summary>
        /// Con l'attacco premuto cerca una vittima ignara: dall'alto se sta scendendo, da un nascondiglio o da dietro. Se la
        /// trova comincia la sequenza e la guardia resta ferma; falso se non c'è nessuno da cogliere.
        /// </summary>
        bool ProvaAttaccoFurtivo()
        {
            RiempiVittime();
            var tipo = SceltaAttaccoFurtivo.Scegli(new LucioFurtivo
            {
                Piedi = transform.position,
                ATerra = lucio.ATerra,
                InVolo = lucio.InCaduta,
                Nascosto = lucio.Nascosto,
            }, vittime, config, out var indice);
            if (tipo == TipoAttaccoFurtivo.Nessuno) return false;
            var scelta = vittime[indice];
            CominciaFurtivo(tipo, scelta, guardieVittime[indice]);
            return true;
        }

        /// <summary>Le guardie che si possono cogliere di sorpresa, senza liste nuove a ogni fotogramma.</summary>
        void RiempiVittime()
        {
            vittime.Clear();
            guardieVittime.Clear();
            var attive = Guardia.Attive;
            for (var i = 0; i < attive.Count; i++)
            {
                var guardia = attive[i];
                // Chi rifiuta l'attacco silenzioso (Ferracane) non si coglie alle spalle: niente sequenza, si va al duello.
                if (guardia.Abbattuta || guardia.Afferrata || guardia.RifiutaFurtivo) continue;
                vittime.Add(new VittimaFurtiva
                {
                    Piedi = guardia.transform.position,
                    Imbardata = guardia.transform.eulerAngles.y,
                    Ignara = guardia.Stato != StatoGuardia.InCaccia,
                });
                guardieVittime.Add(guardia);
            }
        }

        void CominciaFurtivo(TipoAttaccoFurtivo tipo, in VittimaFurtiva scelta, Guardia guardia)
        {
            Sequenza = new SequenzaFurtiva(tipo, config);
            UltimoTipo = tipo;
            vittima = guardia;
            imbardataVittima = scelta.Imbardata;
            piediPartenza = transform.position;
            piediArrivo = SceltaAttaccoFurtivo.PostoDiLucio(scelta, config);
            guardia.Afferra(Sequenza);
            lucio.IniziaFurtivo();
        }

        /// <summary>
        /// Un fotogramma della sequenza: Lucio scivola alle spalle della vittima (o le piomba addosso), poi cade il colpo e
        /// alla fine il corpo torna libero.
        /// </summary>
        void AggiornaFurtivo(float dt)
        {
            var evento = Sequenza.Aggiorna(dt);
            lucio.PortaA(Vector3.Lerp(piediPartenza, piediArrivo, Avvicinamento()), imbardataVittima);
            if (evento == EventoFurtivo.Colpisce) ColpisciFurtivo();
            else if (evento == EventoFurtivo.Finito) ConcludiFurtivo();
        }

        /// <summary>Quanto del percorso verso la vittima è fatto: dall'alto la piombata, altrimenti fino al colpo.</summary>
        float Avvicinamento() => Sequenza.Tipo == TipoAttaccoFurtivo.DallAlto
            ? Sequenza.ProgressoPiombata
            : config.MomentoColpoFurtivo > 0f
                ? Mathf.Clamp01(Sequenza.Tempo / config.MomentoColpoFurtivo)
                : 1f;

        /// <summary>
        /// Il colpo: la vittima cade qualunque sia la salute e chi ha visto Lucio o la vittima fa da testimone, con il reato
        /// e il richiamo delle compagne, come un'uccisione in vista.
        /// </summary>
        void ColpisciFurtivo()
        {
            if (vittima == null) return;
            vittima.AbbattiInSilenzio();
            Abbattute++;
            AttacchiFurtivi++;
            UltimiTestimoni = ContaTestimoni();
            if (UltimiTestimoni == 0) return;
            AttacchiVisti++;
            if (notorieta != null) notorieta.Commetti(Reato.Uccisione);
            for (var i = 0; i < testimoni.Count; i++) guardieOsservatrici[testimoni[i]].Richiama(transform.position);
        }

        /// <summary>Quanti vedono l'attacco: Lucio (qui mai nascosto) o la vittima che cade. Riempie <see cref="testimoni"/>.</summary>
        int ContaTestimoni()
        {
            var configGuardie = vittima.Config;
            if (configGuardie == null) return 0;
            RiempiOsservatori();
            var busto = vittima.transform.position + Vector3.up * (configGuardie.Altezza * 0.5f);
            return ChiHaVisto.Testimoni(osservatori, transform.position + Vector3.up * (lucio.AltezzaCorpo * 0.5f),
                lucio.Stato == StatoMovimento.Accovacciata, false, busto, config.VisibilitaTestimoneFurtivo, testimoni, configGuardie);
        }

        /// <summary>Le altre guardie con i loro raggi: la vittima non può testimoniare contro se stessa.</summary>
        void RiempiOsservatori()
        {
            osservatori.Clear();
            guardieOsservatrici.Clear();
            var piediVittima = vittima.transform.position;
            var altezzaVittima = vittima.Config.Altezza;
            var attive = Guardia.Attive;
            for (var i = 0; i < attive.Count; i++)
            {
                var guardia = attive[i];
                if (guardia == vittima || guardia.Abbattuta) continue;
                osservatori.Add(guardia.ComeOsservatore(transform.position, lucio.AltezzaCorpo, piediVittima, altezzaVittima));
                guardieOsservatrici.Add(guardia);
            }
        }

        void ConcludiFurtivo()
        {
            lucio.FineFurtivo();
            Sequenza = null;
            vittima = null;
        }
    }
}
