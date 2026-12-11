using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il taccuino dei luoghi di Lucio: legge le schede da <c>Dati/Luoghi</c> (i TextAsset li dà il builder), sa dove sta
    /// ogni luogo grazie ai <see cref="PostoLettura"/> risolti dal builder, e ogni mezzo secondo guarda se Lucio è arrivato
    /// vicino a uno di quelli non ancora visitati; le torri osservate ne scoprono altri col loro raggio. Gli scoperti stanno
    /// in <see cref="DatiSalvataggio.LuoghiScoperti"/> e ogni nuova scoperta lo scrive e lo dice all'HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TaccuinoLucio : MonoBehaviour
    {
        const float IntervalloScopertaPredefinito = 0.5f;
        const float DurataAvvisoPredefinita = 3f;
        const float SecondiRigaOggiPredefiniti = 6f;

        [SerializeField] TextAsset[] schede = new TextAsset[0];
        [SerializeField] List<PostoLettura> posti = new();
        [SerializeField] ConfigTaccuino config;
        [SerializeField] ControlloreLucio lucio;
        [SerializeField] HudLucio hud;

        readonly List<SchedaLuogo> lette = new();
        readonly Dictionary<string, SchedaLuogo> perId = new(StringComparer.Ordinal);
        readonly List<LuogoDaScoprire> daScoprire = new();

        ISalvataggio salvataggio;
        MappaCitta mappa;
        float prossimaScoperta;

        /// <summary>Un luogo appena scoperto: lo ascolta chi deve aggiornare la sua schermata.</summary>
        public event Action<SchedaLuogo> Scoperto;

        public IReadOnlyList<SchedaLuogo> Schede => lette;
        public IReadOnlyList<PostoLettura> Posti => posti;
        public ScoperteTaccuino Scoperte { get; } = new();
        public float SecondiRigaOggi => config != null ? config.SecondiRigaOggi : SecondiRigaOggiPredefiniti;

        /// <summary>Le schede e i posti risolti dal builder: l'id di ogni scheda è il nome del suo file.</summary>
        public void Imposta(TextAsset[] schede, List<PostoLettura> posti, ConfigTaccuino config)
        {
            this.schede = schede ?? new TextAsset[0];
            this.posti = posti ?? new List<PostoLettura>();
            this.config = config;
        }

        /// <summary>Cambia dove si salvano i luoghi scoperti e ricarica da lì; lo usa <see cref="SalvataggioGioco"/>.</summary>
        public void UsaSalvataggio(ISalvataggio nuovo)
        {
            salvataggio = nuovo ?? throw new ArgumentNullException(nameof(nuovo));
            Carica();
        }

        void Awake()
        {
            Leggi();
            salvataggio ??= new SalvataggioVuoto();
            Carica();
        }

        void Start()
        {
            if (lucio == null) lucio = GetComponent<ControlloreLucio>();
            if (lucio == null) lucio = FindAnyObjectByType<ControlloreLucio>();
            if (hud == null) hud = FindAnyObjectByType<HudLucio>();
            mappa = FindAnyObjectByType<MappaCitta>();
            if (mappa != null) mappa.Osservata += SuOsservazione;
            if (lucio == null) enabled = false;
        }

        void OnDestroy()
        {
            if (mappa != null) mappa.Osservata -= SuOsservazione;
        }

        void Update()
        {
            if (daScoprire.Count == 0 || Time.time < prossimaScoperta) return;
            prossimaScoperta = Time.time + (config != null ? config.IntervalloScoperta : IntervalloScopertaPredefinito);
            var posizione = lucio.transform.position;
            Annuncia(Scoperte.ScopriVicini(new Vector2(posizione.x, posizione.z), daScoprire));
        }

        /// <summary>Una torre osservata scopre i luoghi che vede, col raggio della sua cima.</summary>
        void SuOsservazione(CimaTorre torre, IReadOnlyList<PuntoInteresse> nuovi)
        {
            if (torre.Raggio <= 0f) return;
            Annuncia(Scoperte.ScopriDaTorre(torre.Centro, torre.Raggio, daScoprire));
        }

        /// <summary>Scopre il luogo per id senza guardare dove sta Lucio: lo usano le prove.</summary>
        public bool Scopri(string id)
        {
            var scheda = Scheda(id);
            if (scheda == null || !Scoperte.Scopri(scheda.Id)) return false;
            Annuncia(new[] { scheda.Id });
            return true;
        }

        /// <summary>La scheda con quell'id, null se non c'è o non si è letta.</summary>
        public SchedaLuogo Scheda(string id) =>
            !string.IsNullOrWhiteSpace(id) && perId.TryGetValue(id.Trim(), out var scheda) ? scheda : null;

        public bool HaScoperto(string id) => Scoperte.Scoperto(id);

        /// <summary>La riga "Oggi puoi vedere ..." del luogo principale della missione; null se non ce n'è uno.</summary>
        public string RigaOggi(string idMissione) => RegoleTaccuino.RigaOggi(idMissione, lette);

        /// <summary>Legge e valida i file una volta sola; un file che non si legge resta fuori e lo dice in console.</summary>
        void Leggi()
        {
            lette.Clear();
            perId.Clear();
            foreach (var file in schede ?? new TextAsset[0])
            {
                if (file == null) continue;
                try
                {
                    var scheda = LettoreTaccuino.Leggi(file.text);
                    if (perId.ContainsKey(scheda.Id))
                    {
                        Debug.LogError($"Taccuino: due schede con l'id \"{scheda.Id}\", tengo la prima.");
                        continue;
                    }
                    lette.Add(scheda);
                    perId[scheda.Id] = scheda;
                }
                catch (FormatException errore)
                {
                    Debug.LogError($"Taccuino: la scheda \"{file.name}\" non si legge: {errore.Message}");
                }
            }
            AggiornaLuoghi();
        }

        /// <summary>I cerchi da controllare: ogni posto con il raggio della sua scheda; un id senza scheda si salta.</summary>
        void AggiornaLuoghi()
        {
            daScoprire.Clear();
            foreach (var posto in posti ?? new List<PostoLettura>())
            {
                if (posto == null) continue;
                var scheda = Scheda(posto.Id);
                if (scheda == null) continue;
                daScoprire.Add(new LuogoDaScoprire(scheda.Id, posto.Centro, scheda.RaggioScoperta));
            }
        }

        /// <summary>Le nuove schede: un avviso all'HUD, chi ascolta e un solo salvataggio per giro.</summary>
        void Annuncia(IReadOnlyList<string> nuovi)
        {
            var qualcuno = false;
            foreach (var id in nuovi ?? Array.Empty<string>())
            {
                var scheda = Scheda(id);
                if (scheda == null) continue;
                qualcuno = true;
                hud?.MostraAvviso($"Nel taccuino: {scheda.Nome}", config != null ? config.DurataAvviso : DurataAvvisoPredefinita);
                Scoperto?.Invoke(scheda);
            }
            if (qualcuno) Salva();
        }

        void Carica()
        {
            if (salvataggio != null && salvataggio.Carica(out var dati)) Scoperte.Carica(dati);
        }

        void Salva()
        {
            try
            {
                salvataggio?.Salva(new DatiSalvataggio { LuoghiScoperti = Scoperte.Esporta() });
            }
            catch (Exception errore)
            {
                Debug.LogWarning($"Taccuino: salvataggio dei luoghi non riuscito: {errore.Message}");
            }
        }
    }
}
