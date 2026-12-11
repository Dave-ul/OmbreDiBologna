using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Guida una missione nella scena: tiene l'avanzamento, a ogni fotogramma gli dà il mondo letto dai sistemi esistenti
    /// (<see cref="Guardia"/>, <see cref="GestoreCaccia"/>, <see cref="ControlloreLucio"/>, <see cref="RegistroBersagli"/>) e
    /// all'inizio di un obiettivo Fuggi fa partire la caccia. Manda i testi all'HUD, salva id e indice nel salvataggio, e con
    /// <see cref="Riprova"/> fa ripartire dall'obiettivo fallito.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GestoreMissione : MonoBehaviour
    {
        const float DurataMessaggioPredefinita = 4f;
        const float VisibilitaVistoPredefinita = 0.25f;

        [SerializeField] Missione missione;
        [SerializeField] ConfigMissioni config;
        [SerializeField] ControlloreLucio lucio;
        [SerializeField] NotorietaLucio notorieta;
        [SerializeField] GestoreCaccia caccia;
        [SerializeField] HudLucio hud;
        [Tooltip("Serve a salvare id e indice nel salvataggio.json; senza, si salva solo in memoria.")]
        [SerializeField] ConfigAttrezzi configAttrezzi;
        [Tooltip("I dialoghi della scena: l'Ascolta con IdDialogo lo avvia e lo interrompe, e i conclusi tornano qui.")]
        [SerializeField] RegistaDialoghi regista;
        [Tooltip("Il papa in movimento: la sua distanza dalle guardie che inseguono fa scattare CorteoDisturbato.")]
        [SerializeField] Transform papa;
        [Tooltip("Le soglie del conto di Nerina: la battuta dopo la missione e il giudizio dell'epilogo.")]
        [SerializeField] ConfigConto configConto;
        [Tooltip("Il conto di Nerina in JSON: lo leggono i fatti della missione e la migrazione del salvataggio.")]
        [SerializeField] TextAsset contoNerina;
        [Tooltip("I quattro testi finali dell'epilogo.")]
        [SerializeField] TextAsset finaliEpilogo;
        [Tooltip("I dialoghi della scena, per validare il conto e trovare il nodo scelto nell'epilogo.")]
        [SerializeField] TextAsset[] dialoghiDelConto = new TextAsset[0];
        [Tooltip("I suggerimenti dei tasti visti finora: si salvano insieme al resto della missione.")]
        [SerializeField] SuggerimentiScena suggerimenti;
        [Tooltip("Il taccuino dei luoghi: dopo la battuta del conto mostra la riga \"Oggi puoi vedere ...\".")]
        [SerializeField] TaccuinoLucio taccuino;

        readonly List<float> visibilita = new();
        readonly List<StatoGuardia> stati = new();
        readonly List<Vector3> cercatori = new();
        readonly List<string> abbattuti = new();

        AvanzamentoMissione avanzamento;
        FacoltativiMissione facoltativi;
        CantoDiBice canto;
        ISalvataggio salvataggio;
        int sconfitteAllInizio;
        string oggettoRubato = "";
        readonly HashSet<Guardia> guardieViste = new();
        readonly HashSet<Guardia> caduteContate = new();
        readonly HashSet<string> bersagliDellaMissione = new(StringComparer.Ordinal);
        FattiMissione fatti = new();
        ValutazioneMissione valutazione;
        RegoleConto regoleConto;
        FinaliEpilogo finali;
        float secondiRiuscita;
        /// <summary>La missione ha facoltativi che si segnano abbattendo qualcuno: solo allora si legge il registro.</summary>
        bool vuoleAbbattuti;
        /// <summary>L'obiettivo attivo è un Raggiungi bloccato dagli inseguitori: l'HUD lo dice al posto della riga.</summary>
        bool avvisoInseguitori;
        /// <summary>Il dialogo che ha avviato il gestore: solo quello si interrompe quando Lucio esce dal raggio.</summary>
        string dialogoAvviato = "";

        public event Action<string> ObiettivoCambiato;
        public event Action MissioneRiuscita;
        public event Action<CondizioneFallimento> MissioneFallita;

        /// <summary>La missione scelta dal menu riparte dall'obiettivo zero, anche se il salvataggio la ha a metà.</summary>
        public bool DallInizio { get; set; }

        public AvanzamentoMissione Avanzamento => avanzamento;
        public StatoMissione Stato => avanzamento != null ? avanzamento.Stato : StatoMissione.InCorso;
        public int IndiceObiettivo => avanzamento != null ? avanzamento.IndiceObiettivo : 0;

        /// <summary>
        /// L'obiettivo da cui è cominciata questa esecuzione: zero da capo, l'indice del salvataggio se si riprende. Le prove
        /// lo leggono al posto di <see cref="IndiceObiettivo"/>, perché i primi obiettivi possono chiudersi da soli (Lucio
        /// parte già dentro i loro raggi) e poi l'indice non dice più da dove si è partiti.
        /// </summary>
        public int IndiceDiAvvio { get; private set; }

        /// <summary>L'id della missione in corso (vuoto se il gestore non ne ha una).</summary>
        public string IdMissione => missione != null ? missione.Id : "";
        public CondizioneFallimento Motivo => avanzamento != null ? avanzamento.Motivo : CondizioneFallimento.Nessuna;
        public string TestoObiettivo => avanzamento?.ObiettivoCorrente == null
            ? ""
            : avvisoInseguitori
                ? TestoMissione.SeminaGliInseguitori
                : avanzamento.ObiettivoCorrente.Descrizione;

        /// <summary>L'obiettivo attivo, per chi deve sapere se un'interazione è accesa (vedi <see cref="ParlaCon"/>).</summary>
        public ObiettivoMissione ObiettivoCorrente => avanzamento != null ? avanzamento.ObiettivoCorrente : null;

        /// <summary>
        /// Dove sta l'obiettivo attivo (bussola e mappa), se ha un luogo o un bersaglio: falso per Fuggi senza luogo e per
        /// un bersaglio non ancora in scena.
        /// </summary>
        public bool PosizioneObiettivo(out Vector3 posizione)
        {
            posizione = default;
            var obiettivo = ObiettivoCorrente;
            if (obiettivo == null || !obiettivo.MostraSullaBussola) return false;
            var bersaglio = RegistroBersagli.Trova(obiettivo.IdBersaglio);
            if (bersaglio == null) return false;
            posizione = bersaglio.Posizione;
            return true;
        }

        /// <summary>Le tappe facoltative della missione, coi compiuti del salvataggio (per l'HUD e il conto di Nerina).</summary>
        public FacoltativiMissione Facoltativi => facoltativi;

        /// <summary>I fatti della missione in corso, per il conto di Nerina e per le prove.</summary>
        public FattiMissione Fatti => fatti;

        /// <summary>Quanto resta la battuta del conto a missione riuscita (almeno il messaggio di riuscita).</summary>
        public float SecondiRiuscita => secondiRiuscita;

        /// <summary>Il testo finale dell'epilogo, calcolato a missione riuscita; vuoto se non è l'epilogo.</summary>
        public string TestoFinaleEpilogo { get; private set; } = "";

        /// <summary>Il regista dei dialoghi della scena; lo assegna il builder, in scena si cerca da sé.</summary>
        public void ImpostaRegista(RegistaDialoghi regista) => this.regista = regista;

        /// <summary>
        /// Il conto di Nerina e i testi finali, tutti già in asset: il regole si leggono e si validano una volta sola, così
        /// un file sbagliato si ferma qui e non a metà missione.
        /// </summary>
        public void ImpostaConto(ConfigConto configConto, TextAsset conto, TextAsset finali, TextAsset[] dialoghi)
        {
            this.configConto = configConto;
            contoNerina = conto;
            finaliEpilogo = finali;
            dialoghiDelConto = dialoghi ?? new TextAsset[0];
            PreparaConto();
            // Le regole servono anche alla migrazione v4 del file: il salvataggio creato prima non le aveva.
            if (configAttrezzi != null)
                salvataggio = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, configAttrezzi, regoleConto);
        }

        void PreparaConto()
        {
            regoleConto = null;
            finali = null;
            if (contoNerina == null) return;
            try
            {
                var dialoghi = new Dictionary<string, Dialogo>(StringComparer.Ordinal);
                foreach (var file in dialoghiDelConto)
                {
                    if (file == null) continue;
                    try
                    {
                        var dialogo = LettoreDialoghi.Leggi(file.text);
                        if (dialogo != null && !string.IsNullOrWhiteSpace(dialogo.Id)) dialoghi[dialogo.Id] = dialogo;
                    }
                    catch (FormatException errore)
                    {
                        Debug.LogError($"Dialogo \"{file.name}\" non letto per il conto: {errore.Message}");
                    }
                }
                regoleConto = LettoreConto.Leggi(contoNerina.text, id => dialoghi.TryGetValue(id, out var trovato) ? trovato : null);
                if (finaliEpilogo != null) finali = LettoreFinali.Leggi(finaliEpilogo.text);
            }
            catch (FormatException errore)
            {
                Debug.LogError($"Conto di Nerina non letto: {errore.Message}");
            }
        }

        /// <summary>Chi sta in mezzo al corteo: senza, la distanza degli inseguitori dal papa resta infinita.</summary>
        public void ImpostaPapa(Transform papa) => this.papa = papa;

        /// <summary>Il papa in movimento, per le prove.</summary>
        public Transform Papa => papa;

        public void Imposta(Missione missione, ConfigMissioni config, ControlloreLucio lucio, NotorietaLucio notorieta,
            GestoreCaccia caccia, HudLucio hud)
        {
            this.missione = missione;
            this.config = config;
            this.lucio = lucio;
            this.notorieta = notorieta;
            this.caccia = caccia;
            this.hud = hud;
        }

        /// <summary>Dove si salva la missione; le prove usano un <see cref="SalvataggioVuoto"/>.</summary>
        public void UsaSalvataggio(ISalvataggio salvataggio) => this.salvataggio = salvataggio;

        /// <summary>Il salvataggio in uso, creato come in <see cref="Start"/> se non è ancora stato dichiarato.</summary>
        public ISalvataggio Salvataggio
        {
            get
            {
                if (salvataggio == null)
                    salvataggio = configAttrezzi != null
                        ? new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, configAttrezzi, regoleConto)
                        : new SalvataggioVuoto();
                return salvataggio;
            }
        }

        /// <summary>Senza un salvataggio dichiarato, in gioco si scrive nel salvataggio.json con questa configurazione.</summary>
        public void UsaConfigAttrezzi(ConfigAttrezzi attrezzi)
        {
            configAttrezzi = attrezzi;
            if (attrezzi != null) salvataggio = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, attrezzi, regoleConto);
        }

        void Start()
        {
            if (lucio == null) lucio = FindAnyObjectByType<ControlloreLucio>();
            if (notorieta == null) notorieta = FindAnyObjectByType<NotorietaLucio>();
            if (caccia == null) caccia = FindAnyObjectByType<GestoreCaccia>();
            if (hud == null) hud = FindAnyObjectByType<HudLucio>();
            if (regista == null) regista = FindAnyObjectByType<RegistaDialoghi>();
            if (suggerimenti == null) suggerimenti = FindAnyObjectByType<SuggerimentiScena>();
            if (taccuino == null) taccuino = FindAnyObjectByType<TaccuinoLucio>();
            if (regoleConto == null) PreparaConto();
            if (salvataggio == null)
                salvataggio = configAttrezzi != null
                    ? new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, configAttrezzi, regoleConto)
                    : new SalvataggioVuoto();
            if (avanzamento == null) Avvia();
        }

        /// <summary>Comincia (o ricomincia) la missione, riprendendo l'indice dal salvataggio se è la stessa missione.</summary>
        public void Avvia()
        {
            Sgancia();
            FermaDialogo();
            if (missione == null)
            {
                hud?.NascondiMissione();
                return;
            }
            sconfitteAllInizio = lucio != null ? lucio.Sconfitte : 0;
            oggettoRubato = "";
            avvisoInseguitori = false;
            fatti = new FattiMissione();
            valutazione = null;
            TestoFinaleEpilogo = "";
            secondiRiuscita = config != null ? config.DurataMessaggio : DurataMessaggioPredefinita;
            guardieViste.Clear();
            caduteContate.Clear();
            bersagliDellaMissione.Clear();
            if (missione.Obiettivi != null)
                foreach (var obiettivo in missione.Obiettivi)
                    if (obiettivo != null && obiettivo.Tipo == TipoObiettivo.Elimina &&
                        !string.IsNullOrWhiteSpace(obiettivo.IdBersaglio))
                        bersagliDellaMissione.Add(obiettivo.IdBersaglio.Trim());
            if (regista != null) regista.NodoRaggiunto += SuNodo;
            var dati = LeggiDati();
            ApplicaDialogoEpilogo(dati);
            avanzamento = new AvanzamentoMissione(missione);
            facoltativi = new FacoltativiMissione(missione);
            facoltativi.Completato += SuFacoltativo;
            avanzamento.ObiettivoCompletato += SuObiettivo;
            avanzamento.MissioneRiuscita += SuRiuscita;
            avanzamento.MissioneFallita += SuFallimento;
            canto = notorieta != null ? new CantoDiBice(avanzamento, notorieta.Notorieta) : null;
            vuoleAbbattuti = missione.Facoltativi != null &&
                             missione.Facoltativi.Exists(facoltativo => facoltativo != null && facoltativo.Tipo == TipoObiettivo.Elimina);

            IndiceDiAvvio = 0;
            if (dati != null && string.Equals(dati.MissioneId, missione.Id, StringComparison.Ordinal))
            {
                var indice = Capitoli.IndiceDiPartenza(dati, missione.Id, DallInizio);
                IndiceDiAvvio = indice;
                if (indice > 0) avanzamento.Riprendi(indice);
                // Da capo si rifanno anche i facoltativi: il capitolo scelto non eredita quelli di una partita a metà.
                if (!DallInizio) facoltativi.Riprendi(FacoltativiSalvati(dati));
            }

            AggiornaTesto();
            if (InFuga()) AvviaInseguimento();
        }

        void Update()
        {
            if (avanzamento == null || avanzamento.Stato != StatoMissione.InCorso) return;
            var mondo = LeggiMondo();
            // Gli id dei dialoghi finiti valgono un fotogramma solo: si svuota qui la raccolta del regista.
            if (regista != null) mondo.DialoghiConclusi = regista.PrendiConclusi();
            // Prima l'avanzamento (un Ascolta finito chiude l'obiettivo), poi il dialogo dell'obiettivo nuovo o di quello dopo.
            Avanza(Time.deltaTime, mondo);
            GestisciDialogo(mondo);
        }

        /// <summary>
        /// L'Ascolta con un dialogo lo avvia mentre Lucio è nel raggio e lo interrompe quando esce (al rientro ricomincia da
        /// capo). Gli altri dialoghi (quelli di <see cref="ParlaCon"/>) non si toccano.
        /// </summary>
        void GestisciDialogo(in StatoMondoMissione mondo)
        {
            var obiettivo = ObiettivoCorrente;
            var ascolto = obiettivo != null && obiettivo.Tipo == TipoObiettivo.Ascolta && obiettivo.UsaDialogo;
            if (!ascolto || regista == null)
            {
                FermaDialogo();
                return;
            }
            if (DistanzaInPianta(mondo.PosizioneLucio, mondo.PosizioneBersaglio) > obiettivo.Raggio)
            {
                FermaDialogo();
                return;
            }
            if (regista.InCorso && string.Equals(regista.IdInCorso, obiettivo.IdDialogo, StringComparison.Ordinal)) return;
            if (regista.Avvia(obiettivo.IdDialogo)) dialogoAvviato = obiettivo.IdDialogo;
        }

        /// <summary>Interrompe il dialogo avviato dal gestore, se è ancora quello in corso.</summary>
        void FermaDialogo()
        {
            if (dialogoAvviato.Length == 0) return;
            if (regista != null && regista.InCorso &&
                string.Equals(regista.IdInCorso, dialogoAvviato, StringComparison.Ordinal)) regista.Interrompi();
            dialogoAvviato = "";
        }

        static float DistanzaInPianta(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Un passo dell'avanzamento con un mondo già pronto; lo chiama Update, le prove possono fare lo stesso.</summary>
        public void Avanza(float dt, in StatoMondoMissione mondo)
        {
            if (avanzamento == null) return;
            AggiornaFatti();
            var passo = mondo;
            if (!string.IsNullOrEmpty(oggettoRubato))
            {
                passo.OggettoRubato = oggettoRubato;
                oggettoRubato = "";
            }
            avanzamento.Aggiorna(dt, passo);
            AggiornaAvvisoInseguitori(passo.GuardieInseguono);
            if (avanzamento.Stato == StatoMissione.InCorso) facoltativi?.Aggiorna(IndiceObiettivo, passo);
        }

        /// <summary>
        /// I fatti che il conto di Nerina legge dal mondo: una caccia durante l'obiettivo attivo e le guardie cadute da
        /// quando la missione è cominciata (quelle che erano bersagli non pesano).
        /// </summary>
        void AggiornaFatti()
        {
            foreach (var stato in stati)
                if (stato == StatoGuardia.InCaccia)
                {
                    fatti.SegnaCaccia(IndiceObiettivo);
                    break;
                }
            foreach (var guardia in Guardia.Attive)
                if (guardia != null) guardieViste.Add(guardia);
            foreach (var guardia in guardieViste)
            {
                if (guardia == null || !guardia.Abbattuta) continue;
                if (!caduteContate.Add(guardia)) continue;
                fatti.GuardiaAbbattuta(EraBersaglio(guardia), IndiceObiettivo);
            }
        }

        bool EraBersaglio(Guardia guardia) =>
            guardia.TryGetComponent<BersaglioGuardia>(out var bersaglio) &&
            !string.IsNullOrWhiteSpace(bersaglio.Id) && bersagliDellaMissione.Contains(bersaglio.Id.Trim());

        /// <summary>
        /// Il Raggiungi con <see cref="ObiettivoMissione.SenzaInseguitori"/> aspetta che le guardie smettano: finché inseguono
        /// l'HUD mostra l'avviso al posto della riga dell'obiettivo.
        /// </summary>
        void AggiornaAvvisoInseguitori(int guardieInseguono)
        {
            var obiettivo = avanzamento != null ? avanzamento.ObiettivoCorrente : null;
            var inseguono = obiettivo != null && obiettivo.SenzaInseguitori && guardieInseguono > 0;
            if (inseguono == avvisoInseguitori) return;
            avvisoInseguitori = inseguono;
            AggiornaTesto();
        }

        /// <summary>I facoltativi della missione in corso, dal salvataggio; vuoto se il file non ne ha.</summary>
        static IReadOnlyCollection<string> FacoltativiSalvati(DatiSalvataggio dati)
        {
            if (dati?.Facoltativi == null || string.IsNullOrWhiteSpace(dati.MissioneId)) return null;
            return dati.Facoltativi.TryGetValue(dati.MissioneId.Trim(), out var compiuti) ? compiuti : null;
        }

        /// <summary>Legge il mondo della scena: bersaglio attivo, guardie, caccia, salute e furti.</summary>
        public StatoMondoMissione LeggiMondo()
        {
            var obiettivo = avanzamento != null ? avanzamento.ObiettivoCorrente : null;
            var bersaglio = obiettivo != null ? RegistroBersagli.Trova(obiettivo.IdBersaglio) : null;
            var posizioneLucio = lucio != null ? lucio.transform.position : transform.position;
            RaccogliGuardie();
            if (vuoleAbbattuti)
            {
                abbattuti.Clear();
                foreach (var candidato in RegistroBersagli.Tutti)
                    if (candidato != null && !candidato.Vivo && !string.IsNullOrWhiteSpace(candidato.Id))
                        abbattuti.Add(candidato.Id.Trim());
            }
            return new StatoMondoMissione
            {
                PosizioneLucio = posizioneLucio,
                PosizioneBersaglio = bersaglio != null ? bersaglio.Posizione : posizioneLucio,
                BersaglioVivo = bersaglio == null || bersaglio.Vivo,
                BersaglioArrivato = bersaglio != null && bersaglio.Arrivato,
                LucioVisto = LetturaMissione.Visto(visibilita, config != null ? config.VisibilitaVisto : VisibilitaVistoPredefinita) ||
                             RegistroBersagli.QualcunoVedeLucio(),
                Allarme = caccia != null && caccia.Caccia != null && caccia.Caccia.InCorso,
                LucioSconfitto = lucio != null && lucio.Sconfitte > sconfitteAllInizio,
                OggettoRubato = "",
                GuardieInseguono = LetturaMissione.Inseguono(stati),
                DistanzaGuardieInseguono = LetturaMissione.DistanzaDaiCercatori(posizioneLucio, cercatori),
                DistanzaInseguitoriDalPapa = papa != null
                    ? LetturaMissione.DistanzaDaiCercatori(papa.position, cercatori)
                    : float.PositiveInfinity,
                BersagliAbbattuti = vuoleAbbattuti ? abbattuti : null,
            };
        }

        /// <summary>Un furto appena fatto: l'avanzamento lo vede al prossimo passo.</summary>
        public void NotificaFurto(string idOggetto)
        {
            if (!string.IsNullOrWhiteSpace(idOggetto)) oggettoRubato = idOggetto;
        }

        /// <summary>Dopo un fallimento riparte dall'ultimo obiettivo raggiunto; falso se non c'è niente da riprovare.</summary>
        public bool Riprova()
        {
            if (avanzamento == null || avanzamento.Stato != StatoMissione.Fallita) return false;
            return Riprendi(avanzamento.IndiceObiettivo);
        }

        /// <summary>Riprende da un indice (anche quello di un salvataggio).</summary>
        public bool Riprendi(int indice)
        {
            if (avanzamento == null || !avanzamento.Riprendi(indice)) return false;
            // Restano i fatti degli obiettivi già chiusi; quelli dell'obiettivo ripreso si rifanno da capo.
            fatti.TieniFinoA(avanzamento.IndiceObiettivo);
            guardieViste.Clear();
            caduteContate.Clear();
            FermaDialogo();
            sconfitteAllInizio = lucio != null ? lucio.Sconfitte : 0;
            oggettoRubato = "";
            hud?.MostraMessaggioMissione("", 0f);
            AggiornaTesto();
            if (InFuga()) AvviaInseguimento();
            return true;
        }

        void RaccogliGuardie()
        {
            visibilita.Clear();
            stati.Clear();
            cercatori.Clear();
            foreach (var guardia in Guardia.Attive)
            {
                if (guardia == null) continue;
                visibilita.Add(guardia.UltimaVisibilita);
                stati.Add(guardia.Stato);
                if (guardia.Coinvolta) cercatori.Add(guardia.transform.position);
            }
        }

        bool InFuga()
        {
            var obiettivo = avanzamento != null ? avanzamento.ObiettivoCorrente : null;
            return obiettivo != null && obiettivo.Tipo == TipoObiettivo.Fuggi;
        }

        /// <summary>La fuga fa scattare l'inseguimento solo se la missione lo vuole.</summary>
        bool Insegue() => missione == null || missione.InseguimentoAlFuggi;

        /// <summary>La caccia comincia come dopo un reato visto: le guardie della scena lo richiamano e la notorietà sale.</summary>
        void AvviaInseguimento()
        {
            if (!Insegue()) return;
            var punto = lucio != null ? lucio.transform.position : transform.position;
            foreach (var guardia in Guardia.Attive)
                if (guardia != null)
                    guardia.Richiama(punto);
            if (notorieta == null) return;
            notorieta.Commetti(Reato.Avvistato);
            var obiettivo = avanzamento != null ? avanzamento.ObiettivoCorrente : null;
            if (obiettivo != null && obiettivo.NotorietaMassima) notorieta.PortaAlMassimo();
        }

        void SuObiettivo(int indice)
        {
            avvisoInseguitori = false;
            var completato = missione.Obiettivi[indice];
            Mostra(TestoMissione.Completato(completato != null ? completato.Descrizione : ""));
            AggiornaTesto();
            if (InFuga()) AvviaInseguimento();
            Salva();
            ObiettivoCambiato?.Invoke(TestoObiettivo);
        }

        /// <summary>Un facoltativo appena preso: un messaggio e il conto aggiornato nell'HUD.</summary>
        void SuFacoltativo(string id)
        {
            fatti.SegnaFacoltativo(id, IndiceObiettivo);
            if (missione?.Facoltativi != null)
                foreach (var facoltativo in missione.Facoltativi)
                    if (facoltativo != null && string.Equals(facoltativo.Id?.Trim(), id, StringComparison.Ordinal))
                    {
                        Mostra(TestiFacoltativi.Preso(facoltativo.Descrizione));
                        break;
                    }
            AggiornaFacoltativi();
        }

        void SuRiuscita()
        {
            valutazione = ContoNerina.Valuta(regoleConto, missione != null ? missione.Id : "", fatti);
            var durata = config != null ? config.DurataMessaggio : DurataMessaggioPredefinita;
            var battuta = valutazione != null && configConto != null
                ? ContoNerina.BattutaDopo(regoleConto, missione.Id, valutazione.Totale, configConto)
                : null;
            if (!string.IsNullOrWhiteSpace(battuta))
            {
                hud?.MostraBattuta("Nerina", battuta, Array.Empty<string>());
                durata = ContoNerina.DurataDopoRiuscita(configConto, durata);
            }
            // Dopo la battuta del conto, la riga "Oggi puoi vedere ..." del luogo principale: l'attesa del ricaricamento
            // comprende anche quella, se no la scena cambierebbe prima che si legga.
            var riga = taccuino != null ? taccuino.RigaOggi(missione != null ? missione.Id : "") : null;
            if (!string.IsNullOrWhiteSpace(riga))
            {
                var secondiRiga = taccuino.SecondiRigaOggi;
                secondiRiuscita = RegoleTaccuino.SecondiConRiga(durata, secondiRiga);
                StartCoroutine(MostraRigaDopo(durata, riga, secondiRiga));
            }
            else secondiRiuscita = durata;
            Mostra(TestoMissione.Riuscita);
            PreparaFinale();
            Salva();
            MissioneRiuscita?.Invoke();
        }

        /// <summary>Toglie la battuta del conto e mostra la riga del taccuino per i suoi secondi.</summary>
        IEnumerator MostraRigaDopo(float attesa, string riga, float secondi)
        {
            if (attesa > 0f) yield return new WaitForSeconds(attesa);
            hud?.NascondiBattuta();
            hud?.MostraAvviso(riga, secondi);
        }

        /// <summary>
        /// L'ultima schermata: il testo finale sceglie l'esito dal nodo del dialogo (parti o resta) e il giudizio dal conto
        /// salvato, che a questo punto comprende anche l'epilogo.
        /// </summary>
        void PreparaFinale()
        {
            if (!string.Equals(missione.Id, MissioniDelGioco.IdEpilogo, StringComparison.Ordinal) || finali == null ||
                configConto == null) return;
            var esito = EsitoScelto();
            var dati = LeggiDati() ?? new DatiSalvataggio();
            if (valutazione != null)
            {
                var valori = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var momento in valutazione.Momenti) valori[momento.Key] = momento.Value;
                dati.Conto[missione.Id] = valori;
            }
            TestoFinaleEpilogo = RegoleEpilogo.TestoFinale(finali, esito, GiudizioDaiDati(dati));
        }

        EsitoEpilogo EsitoScelto()
        {
            if (fatti.NodoRaggiunto(RegoleEpilogo.DialogoAlto, RegoleEpilogo.NodoParti) ||
                fatti.NodoRaggiunto(RegoleEpilogo.DialogoBasso, RegoleEpilogo.NodoParti))
                return EsitoEpilogo.Parte;
            if (fatti.NodoRaggiunto(RegoleEpilogo.DialogoAlto, RegoleEpilogo.NodoResta) ||
                fatti.NodoRaggiunto(RegoleEpilogo.DialogoBasso, RegoleEpilogo.NodoResta))
                return EsitoEpilogo.Resta;
            Debug.LogWarning("Epilogo: nessun nodo parti/resta, la storia chiude con Nerina.");
            return EsitoEpilogo.Resta;
        }

        void SuFallimento(CondizioneFallimento motivo)
        {
            FermaDialogo();
            Mostra(TestoMissione.Fallimento(motivo));
            Salva();
            MissioneFallita?.Invoke(motivo);
        }

        void Mostra(string testo)
        {
            hud?.MostraMessaggioMissione(testo, config != null ? config.DurataMessaggio : DurataMessaggioPredefinita);
        }

        /// <summary>Rimette titolo e obiettivo nell'HUD: dopo un cambio di missione fatto dalle prove.</summary>
        public void RinfrescaHud()
        {
            AggiornaTesto();
            hud?.RinfrescaMissione();
        }

        void AggiornaTesto()
        {
            if (missione != null) hud?.ImpostaMissione(missione.Titolo, TestoObiettivo);
            AggiornaFacoltativi();
        }

        /// <summary>Il conto "Salvati: x/y" c'è solo mentre l'obiettivo attivo apre la finestra dei facoltativi.</summary>
        void AggiornaFacoltativi()
        {
            if (hud == null) return;
            if (missione == null || facoltativi == null || !TestiFacoltativi.Mostra(IndiceObiettivo, missione))
            {
                hud.ImpostaFacoltativi("");
                return;
            }
            hud.ImpostaFacoltativi(TestiFacoltativi.Riga(facoltativi.Compiuti.Count, missione.Facoltativi.Count));
        }

        DatiSalvataggio LeggiDati()
        {
            if (salvataggio == null) return null;
            return salvataggio.Carica(out var dati) ? dati : null;
        }

        /// <summary>
        /// L'epilogo sceglie il dialogo di Nerina dal giudizio del conto salvato: il file della missione ne porta uno per
        /// poter essere validato, ma in gioco parla quello giusto.
        /// </summary>
        void ApplicaDialogoEpilogo(DatiSalvataggio dati)
        {
            if (!string.Equals(missione.Id, MissioniDelGioco.IdEpilogo, StringComparison.Ordinal)) return;
            if (configConto == null)
            {
                Debug.LogWarning("Epilogo: manca ConfigConto, resta il dialogo del file della missione.");
                return;
            }
            var id = RegoleEpilogo.IdDialogo(GiudizioDaiDati(dati));
            if (missione.Obiettivi == null) return;
            foreach (var obiettivo in missione.Obiettivi)
                if (obiettivo != null && obiettivo.Tipo == TipoObiettivo.Parla &&
                    string.Equals(obiettivo.IdBersaglio, MissioniDelGioco.Nerina, StringComparison.Ordinal))
                    obiettivo.IdDialogo = id;
        }

        Giudizio GiudizioDaiDati(DatiSalvataggio dati) =>
            configConto != null ? ContoNerina.Giudizio(ContoNerina.Totale(dati), configConto) : Giudizio.Pari;

        /// <summary>
        /// Il giudizio del conto salvato: lo legge <see cref="CompagniaEpilogo"/> prima del proprio Start, così la Compagnia
        /// e i cavalli non dipendono dall'ordine degli Start e il file v4 si migra con le regole giuste.
        /// </summary>
        public Giudizio GiudizioDelConto()
        {
            if (regoleConto == null) PreparaConto();
            // Lo chiede CompagniaEpilogo prima dello Start del gestore: senza il file qui il conto sarebbe sempre basso.
            if (salvataggio == null && configAttrezzi != null)
                salvataggio = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, configAttrezzi, regoleConto);
            return GiudizioDaiDati(LeggiDati());
        }

        void SuNodo(string dialogo, string nodo) => fatti.SegnaNodo(dialogo, nodo, IndiceObiettivo);

        void Sgancia()
        {
            canto?.Stacca();
            canto = null;
            if (regista != null) regista.NodoRaggiunto -= SuNodo;
            if (avanzamento == null) return;
            if (facoltativi != null) facoltativi.Completato -= SuFacoltativo;
            avanzamento.ObiettivoCompletato -= SuObiettivo;
            avanzamento.MissioneRiuscita -= SuRiuscita;
            avanzamento.MissioneFallita -= SuFallimento;
        }

        void Salva()
        {
            if (salvataggio == null || missione == null || avanzamento == null) return;
            try
            {
                var dati = new DatiSalvataggio { MissioneId = missione.Id, IndiceObiettivo = avanzamento.IndiceObiettivo };
                // Solo quello che c'è davvero: la fusione del file tiene gli altri già salvati.
                if (facoltativi != null && facoltativi.Compiuti.Count > 0)
                    dati.Facoltativi[missione.Id] = new List<string>(facoltativi.Compiuti);
                if (valutazione != null)
                {
                    var valori = new Dictionary<string, int>(StringComparer.Ordinal);
                    foreach (var momento in valutazione.Momenti) valori[momento.Key] = momento.Value;
                    dati.Conto[missione.Id] = valori;
                }
                // Il file fonde: la maschera scritta qui si somma a quella già salvata.
                if (suggerimenti != null) dati.SuggerimentiVisti = suggerimenti.Maschera;
                salvataggio.Salva(dati);
            }
            catch (Exception errore)
            {
                Debug.LogWarning($"Missione non salvata: {errore.Message}");
            }
        }
    }
}
