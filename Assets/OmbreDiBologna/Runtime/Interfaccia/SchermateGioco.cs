using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursore = UnityEngine.Cursor;

namespace OmbreDiBologna
{
    /// <summary>
    /// La pausa e le schermate che fermano il gioco (opzioni, mappa, comandi), in tutte e tre le scene giocabili. Esc apre e
    /// chiude la pausa, dentro opzioni, mappa o comandi torna indietro di un livello; con una schermata aperta il tempo è
    /// fermo, il cursore è libero e l'HUD è nascosto, e alla chiusura tutto torna com'era. La mappa si apre anche con M dove
    /// c'è una MappaCitta.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class SchermateGioco : MonoBehaviour
    {
        public const string ScenaMenu = "MenuPrincipale";

        [SerializeField] ControlloreLucio lucio;
        [SerializeField] HudLucio hud;
        [SerializeField] MappaLucio mappa;
        [SerializeField] PannelloOpzioni opzioni;
        [SerializeField] PannelloComandi comandiPannello;
        [SerializeField] PannelloTaccuino taccuinoPannello;
        [SerializeField] SalvataggioGioco salvataggio;

        readonly StatoSchermate stato = new();

        ComandiGiocatore comandi;
        VisualElement radice;
        Button voceMappa;
        Button voceSalva;
        Label esito;

        public SchermataGioco Schermata => stato.Schermata;
        public bool Aperta => stato.Aperta;

        public void Imposta(ControlloreLucio lucio, HudLucio hud, MappaLucio mappa, PannelloOpzioni opzioni,
            PannelloComandi comandiPannello, PannelloTaccuino taccuinoPannello, SalvataggioGioco salvataggio)
        {
            this.lucio = lucio;
            this.hud = hud;
            this.mappa = mappa;
            this.opzioni = opzioni;
            this.comandiPannello = comandiPannello;
            this.taccuinoPannello = taccuinoPannello;
            this.salvataggio = salvataggio;
        }

        void Start()
        {
            // Anche entrando direttamente in una scena di gioco (prove con -misura) la misura deve partire.
            MisuraPrestazioni.AvviaSeRichiesta();
            if (lucio == null) lucio = FindAnyObjectByType<ControlloreLucio>();
            if (hud == null) hud = FindAnyObjectByType<HudLucio>();
            if (mappa == null) mappa = FindAnyObjectByType<MappaLucio>();
            if (opzioni == null) opzioni = FindAnyObjectByType<PannelloOpzioni>();
            if (comandiPannello == null) comandiPannello = FindAnyObjectByType<PannelloComandi>();
            if (taccuinoPannello == null) taccuinoPannello = FindAnyObjectByType<PannelloTaccuino>();
            if (salvataggio == null) salvataggio = FindAnyObjectByType<SalvataggioGioco>();
            comandi = lucio != null ? lucio.GetComponent<ComandiGiocatore>() : FindAnyObjectByType<ComandiGiocatore>();
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return;
            radice = albero.Q("radice");
            voceMappa = albero.Q<Button>("mappa");
            voceSalva = albero.Q<Button>("salva");
            esito = albero.Q<Label>("esito");
            if (radice == null || voceMappa == null || voceSalva == null || esito == null) return;
            albero.Q<Button>("riprendi").clicked += Indietro;
            voceMappa.clicked += ApriMappa;
            var voceComandi = albero.Q<Button>("comandi");
            if (voceComandi != null)
            {
                voceComandi.clicked += ApriComandi;
                voceComandi.style.display = comandiPannello != null ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (comandiPannello != null) comandiPannello.IndietroRichiesto += Indietro;
            var voceTaccuino = albero.Q<Button>("taccuino");
            if (voceTaccuino != null)
            {
                voceTaccuino.clicked += ApriTaccuino;
                voceTaccuino.style.display = taccuinoPannello != null ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (taccuinoPannello != null) taccuinoPannello.IndietroRichiesto += Indietro;
            if (mappa != null) mappa.TaccuinoRichiesto += ApriTaccuino;
            albero.Q<Button>("opzioni").clicked += ApriOpzioni;
            voceSalva.clicked += SuSalva;
            albero.Q<Button>("menu").clicked += TornaAlMenu;
            var esci = albero.Q<Button>("esci");
            if (Piattaforma.EsciDisponibile(Application.platform)) esci.clicked += Esci;
            else esci.style.display = DisplayStyle.None;
            voceMappa.style.display = mappa != null ? DisplayStyle.Flex : DisplayStyle.None;
            voceSalva.style.display = salvataggio != null ? DisplayStyle.Flex : DisplayStyle.None;
            NascondiPausa();
        }

        void Update()
        {
            if (comandi == null) return;
            comandi.InterfacciaAperta = stato.Aperta;
            // Nel browser Esc toglie il puntatore senza che il tasto arrivi: la pausa si apre lo stesso.
            // Il blocco c'era prima che il browser lo togliesse: Riprendi lo rimette, col clic che chiude la pausa.
            if (comandi.ConsumaCursorePerso() && stato.InGioco) ApriPausa(CursorLockMode.Locked);
            var indietro = comandi.ConsumaIndietro();
            var apriMappa = comandi.ConsumaMappa();
            switch (stato.Schermata)
            {
                case SchermataGioco.Gioco:
                    if (indietro) ApriPausa();
                    else if (apriMappa) ApriMappa();
                    break;
                case SchermataGioco.Pausa:
                    if (indietro) Indietro();
                    else if (apriMappa) ApriMappa();
                    break;
                case SchermataGioco.Mappa:
                    if (indietro || apriMappa) Indietro();
                    break;
                case SchermataGioco.Opzioni:
                case SchermataGioco.Comandi:
                case SchermataGioco.Taccuino:
                    if (indietro) Indietro();
                    break;
            }
        }

        void OnDisable()
        {
            if (stato.Aperta) RipristinaGioco();
        }

        /// <summary>Apre la pausa (Esc, o la voce Riprendi allo contrario): la usano anche le prove.</summary>
        public void ApriPausa() => ApriPausa(Cursore.lockState);

        /// <summary>
        /// Apre la pausa col cursore da rimettere: quello che c'è ora, oppure Catturato quando a toglierlo è stato il
        /// browser (così Riprendi lo riprende con il clic che l'ha chiusa).
        /// </summary>
        void ApriPausa(CursorLockMode cursoreDaRipristinare)
        {
            if (!stato.Apri(SchermataGioco.Pausa, Time.timeScale, cursoreDaRipristinare, Cursore.visible)) return;
            if (esito != null) esito.text = "";
            Applica();
        }

        /// <summary>Apre la mappa, dal gioco o dalla pausa; serve una <see cref="MappaCitta"/>.</summary>
        public void ApriMappa()
        {
            if (mappa == null) return;
            var entrato = stato.InGioco
                ? stato.Apri(SchermataGioco.Mappa, Time.timeScale, Cursore.lockState, Cursore.visible)
                : stato.VaiA(SchermataGioco.Mappa);
            if (entrato) Applica();
        }

        /// <summary>
        /// Apre il taccuino dalla pausa o dalla mappa; Indietro torna da dove si è arrivati (pausa o mappa). Lo usano anche
        /// le prove.
        /// </summary>
        public void ApriTaccuino()
        {
            if (taccuinoPannello == null || !stato.VaiA(SchermataGioco.Taccuino)) return;
            Applica();
        }

        /// <summary>La scheda di quel luogo nel taccuino aperto: per le prove, dopo <see cref="TaccuinoLucio.Scopri"/>.</summary>
        public bool MostraScheda(string id) => taccuinoPannello != null && taccuinoPannello.MostraScheda(id);

        /// <summary>Apre i comandi restando sopra la pausa; Indietro torna alla pausa.</summary>
        public void ApriComandi()
        {
            if (comandiPannello == null || !stato.VaiA(SchermataGioco.Comandi)) return;
            Applica();
        }

        /// <summary>Apre il pannello delle opzioni restando sopra la pausa.</summary>
        public void ApriOpzioni()
        {
            if (opzioni == null || !stato.VaiA(SchermataGioco.Opzioni)) return;
            Applica();
        }

        /// <summary>Torna indietro di un livello: opzioni e mappa alla schermata di prima, pausa al gioco.</summary>
        public void Indietro()
        {
            if (stato.Schermata == SchermataGioco.Opzioni && opzioni != null) opzioni.Nascondi();
            if (!stato.Indietro(out _)) return;
            Applica();
        }

        void SuSalva()
        {
            if (salvataggio == null || esito == null) return;
            esito.text = salvataggio.Salva() ? "Salvato" : $"Non salvato: {salvataggio.UltimoEsito}";
        }

        static void TornaAlMenu() => SchermataCaricamento.Carica(ScenaMenu);

        static void Esci()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Ferma o riprende tutto: tempo, cursore, HUD, pausa, mappa e opzioni.</summary>
        void Applica()
        {
            if (stato.InGioco)
            {
                RipristinaGioco();
                return;
            }
            Time.timeScale = 0f;
            Cursore.lockState = CursorLockMode.None;
            Cursore.visible = true;
            if (hud != null) hud.gameObject.SetActive(false);
            if (mappa != null)
            {
                if (stato.Schermata == SchermataGioco.Mappa) mappa.Mostra();
                else mappa.Nascondi();
            }
            if (stato.Schermata == SchermataGioco.Opzioni) opzioni?.Mostra();
            else opzioni?.Nascondi();
            if (stato.Schermata == SchermataGioco.Comandi) comandiPannello?.Mostra();
            else comandiPannello?.Nascondi();
            if (stato.Schermata == SchermataGioco.Taccuino) taccuinoPannello?.Mostra();
            else taccuinoPannello?.Nascondi();
            var inPausa = stato.Schermata == SchermataGioco.Pausa;
            if (radice != null) radice.style.display = inPausa ? DisplayStyle.Flex : DisplayStyle.None;
            if (comandi != null) comandi.InterfacciaAperta = true;
        }

        void RipristinaGioco()
        {
            Time.timeScale = stato.TimeScaleDaRipristinare;
            Cursore.lockState = stato.CursoreDaRipristinare;
            Cursore.visible = stato.CursoreVisibileDaRipristinare;
            if (hud != null) hud.gameObject.SetActive(true);
            mappa?.Nascondi();
            opzioni?.Nascondi();
            comandiPannello?.Nascondi();
            taccuinoPannello?.Nascondi();
            NascondiPausa();
            if (comandi != null) comandi.InterfacciaAperta = false;
        }

        void NascondiPausa()
        {
            if (radice != null) radice.style.display = DisplayStyle.None;
        }
    }
}
