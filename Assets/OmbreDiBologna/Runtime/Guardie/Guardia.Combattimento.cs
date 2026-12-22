using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il combattimento della guardia: in caccia, entro <see cref="ConfigCombattimento.DistanzaIngaggio"/> da Lucio a terra, chiede il
    /// turno al <see cref="GestoreCombattimento"/>; col turno si avvicina e carica il colpo, senza resta a
    /// <see cref="ConfigCombattimento.DistanzaAttesa"/> girata verso di lui. Parata da Lucio si sbilancia; finita la salute è abbattuta
    /// e si spegne, così esce dalle guardie attive e non fa più da testimone.
    /// </summary>
    public sealed partial class Guardia
    {
        [SerializeField] ConfigCombattimento configCombattimento;

        CombattenteGuardia combattente;
        CombattimentoLucio avversario;
        static int ultimoId;

        /// <summary>Id stabile della guardia, per i turni d'attacco.</summary>
        public int Id { get; private set; }
        public CombattenteGuardia Combattente => combattente;
        // Nel duello la salute la tiene il duellante: anche l'abbattimento è il suo.
        public bool Abbattuta => (combattente != null && combattente.Abbattuta) ||
                                 (Duellante != null && Duellante.Abbattuto);
        /// <summary>Chi la sfida a duello (Ferracane): para al posto suo e rifiuta l'attacco silenzioso.</summary>
        public IDuellante Duellante { get; set; }
        public bool RifiutaFurtivo => Duellante != null && Duellante.RifiutaFurtivo;
        public bool GiaFerita => combattente != null && combattente.GiaFerita;
        /// <summary>Dal caricamento alla fine del recupero.</summary>
        public bool Attacca => combattente != null && combattente.Attacca;
        /// <summary>In caccia e abbastanza vicina da combattere.</summary>
        public bool InCombattimento { get; private set; }
        /// <summary>Distanza da Lucio in pianta, aggiornata quando lo ingaggia.</summary>
        public float DistanzaDaLucio { get; private set; } = float.PositiveInfinity;
        public int Attacchi { get; private set; }
        public int ColpiInferti { get; private set; }

        public void ImpostaCombattimento(ConfigCombattimento config) => configCombattimento = config;

        void PreparaCombattimento()
        {
            Id = ++ultimoId;
            if (configCombattimento == null) return;
            combattente = new CombattenteGuardia(configCombattimento);
            if (bersaglio != null) bersaglio.TryGetComponent(out avversario);
        }

        /// <summary>
        /// Fa avanzare la macchina di combattimento; vero se la guardia sta combattendo (o sta finendo un attacco) e
        /// l'Update non deve fare altro.
        /// </summary>
        bool AggiornaCombattimento(float dt)
        {
            // Accecata non attacca: resta alla macchina degli stati, che la porta a cercare l'ultimo punto.
            if (combattente == null || avversario == null || !RegoleAccecamento.PuoAttaccare(Accecata)) return false;
            var evento = combattente.Aggiorna(dt);
            if (evento == EventoGuardia.Colpisce) ColpisciLucio();
            else if (evento == EventoGuardia.AttaccoFinito && GestoreCombattimento.Attivo != null) GestoreCombattimento.Attivo.Fine(this);
            InCombattimento = macchina.Stato == StatoGuardia.InCaccia && Ingaggiata();
            if (!InCombattimento && combattente.Pronta) return false;
            Combatti(dt);
            return true;
        }

        Vector3 Lucio => avversario != null ? avversario.transform.position : transform.position;

        /// <summary>In caccia, entro la distanza d'ingaggio e senza troppo dislivello tra i piedi.</summary>
        bool Ingaggiata()
        {
            var verso = Lucio - transform.position;
            DistanzaDaLucio = new Vector2(verso.x, verso.z).magnitude;
            return DistanzaDaLucio <= configCombattimento.DistanzaIngaggio &&
                   Mathf.Abs(verso.y) <= configCombattimento.DislivelloMassimo;
        }

        void Combatti(float dt)
        {
            switch (combattente.Fase)
            {
                case FaseCombattimento.Attesa:
                    Ingaggia(Lucio, dt);
                    break;
                case FaseCombattimento.Anticipo:
                    Ferma();
                    GiratiVerso(Lucio, dt, configCombattimento.RotazioneInAttacco);
                    break;
                default:
                    Ferma();
                    break;
            }
        }

        /// <summary>
        /// Chi aspetta resta a <see cref="ConfigCombattimento.DistanzaAttesa"/>; chi ha il turno si avvicina e, con Lucio
        /// nell'arco d'inizio, comincia il colpo.
        /// </summary>
        void Ingaggia(Vector3 lucio, float dt)
        {
            var turno = GestoreCombattimento.Attivo != null && GestoreCombattimento.Attivo.HaIlTurno(this);
            var fermata = turno ? config.DistanzaCattura : configCombattimento.DistanzaAttesa;
            agente.speed = config.Velocita(StatoGuardia.InCaccia);
            agente.stoppingDistance = fermata;
            if (Raggiunto(lucio, fermata)) Ferma();
            else Vai(lucio);
            GiratiVerso(lucio, dt);
            if (!turno) return;
            var arma = configCombattimento.ArmaGuardia;
            if (!Colpo.Raggiunge(transform.position, transform.eulerAngles.y, lucio, arma.Portata,
                    configCombattimento.AngoloInizioAttacco, configCombattimento.DislivelloMassimo)) return;
            if (combattente.IniziaAttacco()) Attacchi++;
        }

        /// <summary>Il colpo di guardia: se non arriva a Lucio va a vuoto, se no Lucio para, schiva o lo prende.</summary>
        void ColpisciLucio()
        {
            var arma = configCombattimento.ArmaGuardia;
            var lucio = Lucio;
            if (!Colpo.Raggiunge(transform.position, transform.eulerAngles.y, lucio, arma.Portata, arma.Angolo,
                    configCombattimento.DislivelloMassimo)) return;
            var esito = avversario.Subisci(this, arma.Danno);
            if (esito == EsitoDifesa.Parato)
            {
                combattente.Parata();
                // La parata di Lucio apre il duello: Ferracane si sbilancia e resta scoperto per poco.
                Duellante?.ParataDiLucio();
            }
            else if (esito == EsitoDifesa.Colpito) ColpiInferti++;
        }

        /// <summary>Un colpo di Lucio: lo passa alla macchina, abbatte la guardia o la manda a caccia di chi l'ha colpita.</summary>
        public EsitoColpo RiceviColpo(float danno, bool contrattacco, bool frontale, Vector3 daDove)
        {
            // Nel duello la salute la tiene il duellante: fuori dall'apertura ogni colpo è parato.
            if (Duellante != null) return RiceviColpoDaDuello(contrattacco);
            if (combattente == null) return EsitoColpo.Nessuno;
            var esito = combattente.RiceviColpo(danno, contrattacco, RegoleAccecamento.Frontale(frontale, Accecata));
            if (esito == EsitoColpo.Abbattuta) Abbatti();
            else if (esito != EsitoColpo.Nessuno && macchina.Stato != StatoGuardia.InCaccia) Richiama(daDove);
            return esito;
        }

        EsitoColpo RiceviColpoDaDuello(bool contrattacco)
        {
            switch (Duellante.RiceviColpo(contrattacco))
            {
                case EsitoDuello.Parato:
                    return EsitoColpo.Bloccato;
                case EsitoDuello.Colpito:
                    return EsitoColpo.Ferita;
                case EsitoDuello.Abbattuto:
                    Abbatti();
                    return EsitoColpo.Abbattuta;
                default:
                    return EsitoColpo.Nessuno;
            }
        }

        /// <summary>Fuori combattimento: ferma l'agente, spegne il collider e si disattiva (esce dalle guardie attive).</summary>
        void Abbatti()
        {
            EffettiScena.Istanza?.PolvereCorpo(transform.position);
            InCombattimento = false;
            if (!corpi.Contains(this)) corpi.Add(this);
            if (agente.isOnNavMesh) agente.isStopped = true;
            agente.enabled = false;
            if (TryGetComponent(out Collider collider)) collider.enabled = false;
            enabled = false;
        }
    }
}
