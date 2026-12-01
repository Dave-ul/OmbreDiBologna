using System;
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

        readonly List<float> visibilita = new();
        readonly List<StatoGuardia> stati = new();
        readonly List<Vector3> cercatori = new();

        AvanzamentoMissione avanzamento;
        ISalvataggio salvataggio;
        int sconfitteAllInizio;
        string oggettoRubato = "";
        /// <summary>Il dialogo che ha avviato il gestore: solo quello si interrompe quando Lucio esce dal raggio.</summary>
        string dialogoAvviato = "";

        public event Action<string> ObiettivoCambiato;
        public event Action MissioneRiuscita;
        public event Action<CondizioneFallimento> MissioneFallita;

        public AvanzamentoMissione Avanzamento => avanzamento;
        public StatoMissione Stato => avanzamento != null ? avanzamento.Stato : StatoMissione.InCorso;
        public int IndiceObiettivo => avanzamento != null ? avanzamento.IndiceObiettivo : 0;
        public CondizioneFallimento Motivo => avanzamento != null ? avanzamento.Motivo : CondizioneFallimento.Nessuna;
        public string TestoObiettivo => avanzamento?.ObiettivoCorrente != null ? avanzamento.ObiettivoCorrente.Descrizione : "";

        /// <summary>L'obiettivo attivo, per chi deve sapere se un'interazione è accesa (vedi <see cref="ParlaCon"/>).</summary>
        public ObiettivoMissione ObiettivoCorrente => avanzamento != null ? avanzamento.ObiettivoCorrente : null;

        /// <summary>Il regista dei dialoghi della scena; lo assegna il builder, in scena si cerca da sé.</summary>
        public void ImpostaRegista(RegistaDialoghi regista) => this.regista = regista;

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
                        ? new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, configAttrezzi)
                        : new SalvataggioVuoto();
                return salvataggio;
            }
        }

        /// <summary>Senza un salvataggio dichiarato, in gioco si scrive nel salvataggio.json con questa configurazione.</summary>
        public void UsaConfigAttrezzi(ConfigAttrezzi attrezzi)
        {
            configAttrezzi = attrezzi;
            if (attrezzi != null) salvataggio = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, attrezzi);
        }

        void Start()
        {
            if (lucio == null) lucio = FindAnyObjectByType<ControlloreLucio>();
            if (notorieta == null) notorieta = FindAnyObjectByType<NotorietaLucio>();
            if (caccia == null) caccia = FindAnyObjectByType<GestoreCaccia>();
            if (hud == null) hud = FindAnyObjectByType<HudLucio>();
            if (regista == null) regista = FindAnyObjectByType<RegistaDialoghi>();
            if (salvataggio == null)
                salvataggio = configAttrezzi != null
                    ? new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, configAttrezzi)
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
            avanzamento = new AvanzamentoMissione(missione);
            avanzamento.ObiettivoCompletato += SuObiettivo;
            avanzamento.MissioneRiuscita += SuRiuscita;
            avanzamento.MissioneFallita += SuFallimento;

            if (salvataggio != null && salvataggio.Carica(out var dati) && dati != null &&
                string.Equals(dati.MissioneId, missione.Id, StringComparison.Ordinal) && dati.IndiceObiettivo > 0)
                avanzamento.Riprendi(dati.IndiceObiettivo);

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
            var passo = mondo;
            if (!string.IsNullOrEmpty(oggettoRubato))
            {
                passo.OggettoRubato = oggettoRubato;
                oggettoRubato = "";
            }
            avanzamento.Aggiorna(dt, passo);
        }

        /// <summary>Legge il mondo della scena: bersaglio attivo, guardie, caccia, salute e furti.</summary>
        public StatoMondoMissione LeggiMondo()
        {
            var obiettivo = avanzamento != null ? avanzamento.ObiettivoCorrente : null;
            var bersaglio = obiettivo != null ? RegistroBersagli.Trova(obiettivo.IdBersaglio) : null;
            var posizioneLucio = lucio != null ? lucio.transform.position : transform.position;
            RaccogliGuardie();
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
            if (notorieta != null) notorieta.Commetti(Reato.Avvistato);
        }

        void SuObiettivo(int indice)
        {
            var completato = missione.Obiettivi[indice];
            Mostra(TestoMissione.Completato(completato != null ? completato.Descrizione : ""));
            AggiornaTesto();
            if (InFuga()) AvviaInseguimento();
            Salva();
            ObiettivoCambiato?.Invoke(TestoObiettivo);
        }

        void SuRiuscita()
        {
            Mostra(TestoMissione.Riuscita);
            Salva();
            MissioneRiuscita?.Invoke();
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

        void AggiornaTesto()
        {
            if (missione != null) hud?.ImpostaMissione(missione.Titolo, TestoObiettivo);
        }

        void Sgancia()
        {
            if (avanzamento == null) return;
            avanzamento.ObiettivoCompletato -= SuObiettivo;
            avanzamento.MissioneRiuscita -= SuRiuscita;
            avanzamento.MissioneFallita -= SuFallimento;
        }

        void Salva()
        {
            if (salvataggio == null || missione == null || avanzamento == null) return;
            try
            {
                salvataggio.Salva(new DatiSalvataggio { MissioneId = missione.Id, IndiceObiettivo = avanzamento.IndiceObiettivo });
            }
            catch (Exception errore)
            {
                Debug.LogWarning($"Missione non salvata: {errore.Message}");
            }
        }
    }
}
