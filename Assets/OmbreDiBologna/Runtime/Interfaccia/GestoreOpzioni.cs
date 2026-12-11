using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le opzioni in scena: le carica da opzioni.json all'avvio e le applica subito. La sensibilità è un moltiplicatore
    /// d'istanza della telecamera (la config non si tocca), il volume va sull'AudioListener, i sottotitoli sull'HUD e la
    /// dimensione dei testi scala tutta l'interfaccia su una copia del PanelSettings, così gli asset in Editor restano puliti.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GestoreOpzioni : MonoBehaviour
    {
        [SerializeField] ConfigOpzioni config;
        [SerializeField] ControlloreLucio lucio;
        [SerializeField] HudLucio hud;

        FileOpzioni file;
        PanelSettings pannelloScalato;
        DatiOpzioni dati;

        public ConfigOpzioni Config => config;

        /// <summary>Le opzioni in vigore; senza file quelle predefinite.</summary>
        public DatiOpzioni Dati => dati ?? DatiOpzioni.Predefinite(config);

        /// <summary>
        /// La giuria apre tutti i capitoli: si legge dalle opzioni e si scrive subito in opzioni.json, così la scelta vale
        /// anche al caricamento dopo.
        /// </summary>
        public bool SbloccaTutto
        {
            get => Dati.SbloccaTutto;
            set
            {
                var nuove = Dati.Copia();
                nuove.SbloccaTutto = value;
                Salva(nuove);
            }
        }

        public void Imposta(ConfigOpzioni config, ControlloreLucio lucio, HudLucio hud)
        {
            this.config = config;
            this.lucio = lucio;
            this.hud = hud;
        }

        void Awake()
        {
            if (config == null) config = ScriptableObject.CreateInstance<ConfigOpzioni>();
            // La copia del pannello si dà ai documenti prima che leggano il loro albero (Start): una sostituzione dopo
            // ricostruirebbe i VisualElement e le schermate resterebbero appese a quelli vecchi.
            PreparaPannello();
        }

        void Start()
        {
            if (lucio == null) lucio = FindAnyObjectByType<ControlloreLucio>();
            if (hud == null) hud = FindAnyObjectByType<HudLucio>();
            Applica(Carica());
        }

        /// <summary>Legge opzioni.json; se manca o è rotto si parte dalle predefinite.</summary>
        public DatiOpzioni Carica()
        {
            file = new FileOpzioni(FileOpzioni.PercorsoPredefinito, config);
            return file.Carica(out var letti) ? letti : DatiOpzioni.Predefinite(config);
        }

        /// <summary>Applica le opzioni a tutto il gioco senza scrivere niente su disco.</summary>
        public void Applica(DatiOpzioni nuove)
        {
            if (nuove == null) return;
            dati = nuove.Copia();
            AudioListener.volume = Mathf.Clamp01(dati.Volume);
            if (lucio != null && lucio.Telecamera != null) lucio.Telecamera.ImpostaSensibilita(dati.Sensibilita);
            if (hud != null) hud.SottotitoliAttivi = dati.Sottotitoli;
            ScalaInterfaccia(dati.DimensioneTesti);
        }

        /// <summary>Applica e scrive opzioni.json: la chiama il pannello quando si chiude.</summary>
        public void Salva(DatiOpzioni nuove)
        {
            if (nuove == null) return;
            Applica(nuove);
            file ??= new FileOpzioni(FileOpzioni.PercorsoPredefinito, config);
            file.Salva(dati);
        }

        /// <summary>La scala dei testi su una copia del pannello: l'asset originale non si sporca e le prove HUD funzionano.</summary>
        void ScalaInterfaccia(float scala)
        {
            scala = Mathf.Max(0.1f, scala);
            PreparaPannello();
            if (pannelloScalato != null) pannelloScalato.scale = scala;
        }

        /// <summary>Dà a tutti i documenti la copia del pannello, senza riassegnarla se è già la loro (non li ricostruisce).</summary>
        void PreparaPannello()
        {
            foreach (var documento in FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (documento.panelSettings == null) continue;
                if (pannelloScalato == null)
                {
                    pannelloScalato = Instantiate(documento.panelSettings);
                    pannelloScalato.name = documento.panelSettings.name + " (scalato)";
                    pannelloScalato.scale = Dati.DimensioneTesti;
                }
                if (documento.panelSettings != pannelloScalato) documento.panelSettings = pannelloScalato;
            }
        }
    }
}
