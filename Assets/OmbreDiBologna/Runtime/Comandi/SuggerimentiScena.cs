using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I suggerimenti dei tasti in scena, su Lucio: legge il mondo (tetti, muri, interazioni, guardie, nascondigli, acqua,
    /// torri, scorte) e chiede a <see cref="SuggerimentiTasti"/> quale mostrare, che decide la priorità e non ripete quelli
    /// già visti. I visti si leggono dal salvataggio all'avvio e <see cref="GestoreMissione"/> li risalva con la missione.
    /// Tace durante i dialoghi con scelte e con una schermata aperta.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SuggerimentiScena : MonoBehaviour
    {
        const float IntervalloControllo = 0.25f;
        const float RaggioNascondiglio = 8f;
        const float RaggioGuardiaAllaStrada = 15f;
        /// <summary>Quanto in alto sta il terreno sotto i piedi perché si dica che Lucio è su un tetto.</summary>
        const float AltezzaTetto = 3f;
        const float DistanzaMuro = 1.6f;
        const float AltezzaSguardo = 1.1f;

        [SerializeField] ConfigHud config;
        [SerializeField] ConfigAttrezzi configAttrezzi;
        [SerializeField] ConfigCombattimento combattimento;
        [SerializeField] HudLucio hud;

        SuggerimentiTasti suggerimenti;
        ControlloreLucio lucio;
        AttrezziLucio attrezzi;
        DistrazioniLucio distrazioni;
        RegistaDialoghi regista;
        SchermateGioco schermate;
        GestoreMissione gestore;
        MappaCitta mappa;
        int mascheraSalvata;
        float inizio;
        float prossimoControllo;
        float prossimoCercaMappa;
        bool caricata;

        /// <summary>L'ultimo suggerimento mostrato, per le prove e per la misura.</summary>
        public Abilita Ultimo { get; private set; } = Abilita.Nessuna;
        public string UltimoTesto { get; private set; } = "";

        /// <summary>La maschera dei visti: la scrive il salvataggio della missione.</summary>
        public int Maschera => suggerimenti != null ? suggerimenti.Maschera : 0;

        public void Imposta(ConfigHud config, ConfigAttrezzi configAttrezzi, ConfigCombattimento combattimento)
        {
            this.config = config;
            this.configAttrezzi = configAttrezzi;
            this.combattimento = combattimento;
        }

        void Start()
        {
            inizio = Time.time;
            suggerimenti = new SuggerimentiTasti(ElencoComandi.DellaMappa(),
                config != null ? config.IntervalloTraSuggerimenti : 6f);
            if (lucio == null) lucio = GetComponent<ControlloreLucio>();
            if (hud == null) hud = FindAnyObjectByType<HudLucio>();
            if (attrezzi == null) attrezzi = GetComponent<AttrezziLucio>();
            if (distrazioni == null) distrazioni = GetComponent<DistrazioniLucio>();
            CaricaMaschera();
        }

        void Update()
        {
            if (suggerimenti == null || lucio == null || Time.time < prossimoControllo) return;
            prossimoControllo = Time.time + IntervalloControllo;
            if (!caricata) CaricaMaschera();
            if (PausaAperta() || DialogoConScelte()) return;
            var abilita = RegoleSuggerimenti.PrimaNonVista(Situazione(), suggerimenti.Visto);
            if (abilita == Abilita.Nessuna) return;
            var testo = suggerimenti.Chiedi(abilita, Time.time);
            if (string.IsNullOrEmpty(testo)) return;
            Ultimo = abilita;
            UltimoTesto = testo;
            hud?.MostraMessaggioMissione(testo, config != null ? config.DurataSuggerimento : 5f);
        }

        /// <summary>La maschera si legge una volta sola, ma se il file non c'era (prima esecuzione) si riprova.</summary>
        void CaricaMaschera()
        {
            if (configAttrezzi == null) return;
            try
            {
                var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, configAttrezzi);
                if (file.Carica(out var dati) && dati != null) mascheraSalvata = dati.SuggerimentiVisti;
                caricata = true;
            }
            catch (Exception errore)
            {
                Debug.LogWarning($"Suggerimenti non letti dal salvataggio: {errore.Message}");
                caricata = true;
            }
            suggerimenti.Imposta(mascheraSalvata);
        }

        SituazioneSuggerimenti Situazione()
        {
            if (schermate == null) schermate = FindAnyObjectByType<SchermateGioco>();
            if (regista == null) regista = FindAnyObjectByType<RegistaDialoghi>();
            if (gestore == null) gestore = FindAnyObjectByType<GestoreMissione>();
            var piedi = lucio.transform.position;
            var obiettivo = gestore != null ? gestore.ObiettivoCorrente : null;
            return new SituazioneSuggerimenti
            {
                SecondiDallInizio = Time.time - inizio,
                SopraUnTetto = SopraUnTetto(piedi),
                DavantiAOstacolo = DavantiAOstacolo(),
                InterazioneAVicino = InterazioneAVicino(piedi),
                GuardiaSospettosa = GuardiaSospettosa(),
                NascondiglioVicino = NascondiglioVicino(piedi),
                ObiettivoFurtivo = obiettivo != null &&
                                   obiettivo.Tipo is TipoObiettivo.Ascolta or TipoObiettivo.Segui,
                MissioneConAttrezzi = gestore != null && MissioniDelGioco.DaMissioneConAttrezzi(gestore.IdMissione),
                GuardiaAllaStrada = GuardiaAllaStrada(piedi),
                HaSassi = distrazioni != null && distrazioni.Scorta != null && distrazioni.Scorta.Sassi > 0,
                GuardiaInCaccia = GuardiaInCaccia(piedi),
                InAcqua = lucio.InAcqua,
                TorreScoperta = TorreScoperta(),
                ScortaNonVuota = ScortaNonVuota(),
                Fermo = PausaAperta() || DialogoConScelte(),
            };
        }

        bool PausaAperta() => schermate != null && schermate.Aperta;

        bool DialogoConScelte()
        {
            var corrente = regista != null && regista.InCorso ? regista.Corrente : null;
            return corrente.HasValue && corrente.Value.Scelte.Count > 0;
        }

        bool SopraUnTetto(Vector3 piedi)
        {
            if (!lucio.ATerra) return false;
            var maschera = Physics.DefaultRaycastLayers & ~(1 << gameObject.layer) & ~LivelliGioco.Persone;
            var origine = piedi + Vector3.up * 40f;
            if (!Physics.Raycast(origine, Vector3.down, out var colpo, 60f, maschera, QueryTriggerInteraction.Ignore))
                return false;
            return origine.y - colpo.point.y >= AltezzaTetto;
        }

        bool DavantiAOstacolo()
        {
            var maschera = Physics.DefaultRaycastLayers & ~(1 << gameObject.layer) & ~LivelliGioco.Persone;
            var occhi = transform.position + Vector3.up * AltezzaSguardo;
            return Physics.Raycast(occhi, transform.forward, DistanzaMuro, maschera, QueryTriggerInteraction.Ignore);
        }

        static bool InterazioneAVicino(Vector3 piedi)
        {
            foreach (var interazione in Interazione.Disponibili)
                if (interazione != null && interazione.Distanza(piedi) >= 0f)
                    return true;
            return false;
        }

        static bool GuardiaSospettosa()
        {
            foreach (var guardia in Guardia.Attive)
                if (guardia != null && !guardia.Abbattuta &&
                    guardia.Stato is StatoGuardia.Sospettosa or StatoGuardia.InAllerta)
                    return true;
            return false;
        }

        static bool GuardiaAllaStrada(Vector3 piedi)
        {
            foreach (var guardia in Guardia.Attive)
                if (guardia != null && !guardia.Abbattuta && guardia.Stato == StatoGuardia.Tranquilla &&
                    InPianta(piedi, guardia.transform.position) <= RaggioGuardiaAllaStrada)
                    return true;
            return false;
        }

        bool GuardiaInCaccia(Vector3 piedi)
        {
            var distanza = combattimento != null ? combattimento.DistanzaIngaggio : 6f;
            foreach (var guardia in Guardia.Attive)
                if (guardia != null && !guardia.Abbattuta && guardia.Stato == StatoGuardia.InCaccia &&
                    InPianta(piedi, guardia.transform.position) <= distanza)
                    return true;
            return false;
        }

        static bool NascondiglioVicino(Vector3 piedi)
        {
            foreach (var nascondiglio in Nascondiglio.Attivi)
                if (nascondiglio != null && InPianta(piedi, nascondiglio.transform.position) <= RaggioNascondiglio)
                    return true;
            return false;
        }

        static float InPianta(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        bool TorreScoperta()
        {
            if (mappa == null && Time.time >= prossimoCercaMappa)
            {
                prossimoCercaMappa = Time.time + 1f;
                mappa = FindAnyObjectByType<MappaCitta>();
            }
            return mappa != null && mappa.Scoperte.Torri.Count > 0;
        }

        bool ScortaNonVuota()
        {
            if (attrezzi == null || attrezzi.Scorta == null) return false;
            foreach (var tipo in TipiAttrezzo.Tutti)
                if (attrezzi.Scorta.Quanti(tipo) > 0)
                    return true;
            return false;
        }
    }
}
