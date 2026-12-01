using UnityEngine;
using UnityEngine.InputSystem;

namespace OmbreDiBologna
{
    /// <summary>
    /// Legge la mappa "Giocatore" e gestisce il cursore: Esc lo libera, il clic lo riprende (e quel clic non è un attacco).
    /// Le pressioni di salto, accovacciata, lanci, interazione e combattimento restano in attesa finché qualcuno le
    /// consuma, così non si perdono se l'evento arriva tra due fotogrammi.
    /// </summary>
    public sealed class ComandiGiocatore : MonoBehaviour
    {
        /// <summary>Sotto questo scatto la rotella non cambia attrezzo.</summary>
        const float SogliaScorrimento = 0.1f;
        InputActionMap mappa;
        InputAction movimento;
        InputAction sguardoMouse;
        Vector2 sguardoDiProva;
        InputAction sguardoStick;
        InputAction corsaLibera;
        InputAction accovacciata;
        InputAction salto;
        InputAction lanciaSasso;
        InputAction gettaMonete;
        InputAction interagisci;
        InputAction attacco;
        InputAction parata;
        InputAction schivata;
        InputAction cambiaArma;
        InputAction usaAttrezzo;
        InputAction[] scelteAttrezzo;
        InputAction scorreAttrezzi;
        InputAction liberaCursore;
        InputAction catturaCursore;
        InputAction apriMappa;
        bool mappaInAttesa;
        bool indietroInAttesa;
        bool accovacciataInAttesa;
        bool saltoInAttesa;
        bool sassoInAttesa;
        bool moneteInAttesa;
        bool interazioneInAttesa;
        bool attaccoInAttesa;
        bool parataInAttesa;
        bool schivataInAttesa;
        bool cambioArmaInAttesa;
        bool usoAttrezzoInAttesa;
        readonly bool[] scelteAttrezzoInAttesa = new bool[3];
        int scorrimentoInAttesa;

        public Vector2 Movimento => movimento.ReadValue<Vector2>();
        /// <summary>Pixel del mouse in questo fotogramma, zero se il cursore è libero.</summary>
        /// <summary>Il delta del mouse del fotogramma; con il cursore libero non gira lo sguardo.</summary>
        public Vector2 SguardoMouse
        {
            get
            {
                if (sguardoDiProva == Vector2.zero) return CursoreCatturato ? sguardoMouse.ReadValue<Vector2>() : Vector2.zero;
                var delta = sguardoDiProva;
                sguardoDiProva = Vector2.zero;
                return delta;
            }
        }

        /// <summary>Per le prove senza mouse: il prossimo fotogramma legge questo delta al posto di quello vero.</summary>
        public void ImpostaSguardoDiProva(Vector2 delta) => sguardoDiProva = delta;
        public Vector2 SguardoStick => sguardoStick.ReadValue<Vector2>();
        /// <summary>Tasto tenuto della corsa libera: corre, scavalca, salta tra i tetti e si aggrappa ai bordi.</summary>
        public bool CorsaLibera => corsaLibera.IsPressed();
        public bool CursoreCatturato => Cursor.lockState == CursorLockMode.Locked;

        /// <summary>Vero mentre è aperta un'interfaccia a tutto schermo: il gioco non riprende il cursore da solo.</summary>
        public bool InterfacciaAperta { get; set; }

        CursorLockMode ultimoCursore = CursorLockMode.None;
        bool toltoDaNoi;
        bool cursorePerso;

        /// <summary>Vero una volta sola se il browser ha tolto il blocco del puntatore mentre si giocava.</summary>
        public bool ConsumaCursorePerso()
        {
            var valore = cursorePerso;
            cursorePerso = false;
            return valore;
        }

        void Awake()
        {
            mappa = MappaGiocatore.Crea();
            movimento = mappa.FindAction(MappaGiocatore.Movimento, true);
            sguardoMouse = mappa.FindAction(MappaGiocatore.SguardoMouse, true);
            sguardoStick = mappa.FindAction(MappaGiocatore.SguardoStick, true);
            corsaLibera = mappa.FindAction(MappaGiocatore.CorsaLibera, true);
            accovacciata = mappa.FindAction(MappaGiocatore.Accovacciata, true);
            salto = mappa.FindAction(MappaGiocatore.Salto, true);
            liberaCursore = mappa.FindAction(MappaGiocatore.LiberaCursore, true);
            catturaCursore = mappa.FindAction(MappaGiocatore.CatturaCursore, true);
            apriMappa = mappa.FindAction(MappaGiocatore.Mappa, true);
            apriMappa.performed += _ => mappaInAttesa = true;
            liberaCursore.performed += _ => indietroInAttesa = true;
            accovacciata.performed += _ => accovacciataInAttesa = true;
            salto.performed += _ => saltoInAttesa = true;
            lanciaSasso = mappa.FindAction(MappaGiocatore.LanciaSasso, true);
            gettaMonete = mappa.FindAction(MappaGiocatore.GettaMonete, true);
            interagisci = mappa.FindAction(MappaGiocatore.Interagisci, true);
            lanciaSasso.performed += _ => sassoInAttesa = true;
            gettaMonete.performed += _ => moneteInAttesa = true;
            interagisci.performed += _ => interazioneInAttesa = true;
            PreparaCombattimento();
            PreparaAttrezzi();
        }

        /// <summary>Uso dell'attrezzo, scelta con 1/2/3 e rotella del mouse per girare la ruota.</summary>
        void PreparaAttrezzi()
        {
            usaAttrezzo = mappa.FindAction(MappaGiocatore.UsaAttrezzo, true);
            usaAttrezzo.performed += _ => usoAttrezzoInAttesa = true;
            scelteAttrezzo = new[]
            {
                mappa.FindAction(MappaGiocatore.Attrezzo1, true),
                mappa.FindAction(MappaGiocatore.Attrezzo2, true),
                mappa.FindAction(MappaGiocatore.Attrezzo3, true),
            };
            for (var i = 0; i < scelteAttrezzo.Length; i++)
            {
                var indice = i;
                scelteAttrezzo[i].performed += _ => scelteAttrezzoInAttesa[indice] = true;
            }
            scorreAttrezzi = mappa.FindAction(MappaGiocatore.ScorreAttrezzi, true);
            scorreAttrezzi.performed += contesto => Scorri(contesto.ReadValue<Vector2>());
        }

        void Scorri(Vector2 rotella)
        {
            if (Mathf.Abs(rotella.y) < SogliaScorrimento) return;
            scorrimentoInAttesa = rotella.y > 0f ? 1 : -1;
        }

        /// <summary>Attacco, parata e cambio d'arma; il clic sinistro che riprende il cursore non deve attaccare.</summary>
        void PreparaCombattimento()
        {
            attacco = mappa.FindAction(MappaGiocatore.Attacco, true);
            parata = mappa.FindAction(MappaGiocatore.Parata, true);
            schivata = mappa.FindAction(MappaGiocatore.Schivata, true);
            cambiaArma = mappa.FindAction(MappaGiocatore.CambiaArma, true);
            // Le prove premono F da una tastiera finta col cursore libero: la tastiera vale sempre.
            attacco.performed += contesto =>
            {
                if (!(contesto.control.device is Mouse) || CursoreCatturato) attaccoInAttesa = true;
            };
            parata.performed += _ => parataInAttesa = true;
            schivata.performed += _ => schivataInAttesa = true;
            cambiaArma.performed += _ => cambioArmaInAttesa = true;
        }

        /// <summary>Vero una sola volta per ogni pressione del tasto della mappa.</summary>
        public bool ConsumaMappa() => Consuma(ref mappaInAttesa);

        /// <summary>Vero una sola volta per ogni Esc premuto: apre la pausa, o torna indietro di un livello.</summary>
        public bool ConsumaIndietro() => Consuma(ref indietroInAttesa);

        /// <summary>Vero una sola volta per ogni pressione di accovacciata.</summary>
        public bool ConsumaAccovacciata() => Consuma(ref accovacciataInAttesa);

        /// <summary>Vero una sola volta per ogni pressione di salto.</summary>
        public bool ConsumaSalto() => Consuma(ref saltoInAttesa);

        /// <summary>Vero una sola volta per ogni pressione del lancio di un sasso.</summary>
        public bool ConsumaSasso() => Consuma(ref sassoInAttesa);

        /// <summary>Vero una sola volta per ogni pressione del getto di monete.</summary>
        public bool ConsumaMonete() => Consuma(ref moneteInAttesa);

        /// <summary>Vero una sola volta per ogni pressione di interazione (tagliare una corda).</summary>
        public bool ConsumaInterazione() => Consuma(ref interazioneInAttesa);

        /// <summary>Vero una sola volta per ogni pressione di attacco.</summary>
        public bool ConsumaAttacco() => Consuma(ref attaccoInAttesa);

        /// <summary>Vero una sola volta per ogni pressione di parata.</summary>
        public bool ConsumaParata() => Consuma(ref parataInAttesa);

        /// <summary>Vero una sola volta per ogni pressione di schivata.</summary>
        public bool ConsumaSchivata() => Consuma(ref schivataInAttesa);

        /// <summary>Vero una sola volta per ogni pressione del cambio d'arma.</summary>
        public bool ConsumaCambioArma() => Consuma(ref cambioArmaInAttesa);

        /// <summary>Vero una sola volta per ogni pressione dell'uso dell'attrezzo.</summary>
        public bool ConsumaUsoAttrezzo() => Consuma(ref usoAttrezzoInAttesa);

        /// <summary>Indice 0..2 dell'attrezzo scelto con 1/2/3, o -1; una pressione sola alla volta.</summary>
        public int ConsumaSceltaAttrezzo()
        {
            for (var i = 0; i < scelteAttrezzoInAttesa.Length; i++)
            {
                if (!scelteAttrezzoInAttesa[i]) continue;
                scelteAttrezzoInAttesa[i] = false;
                return i;
            }
            return -1;
        }

        /// <summary>+1 o -1 per uno scatto di rotella, zero se non c'è stato.</summary>
        public int ConsumaScorrimento()
        {
            var valore = scorrimentoInAttesa;
            scorrimentoInAttesa = 0;
            return valore;
        }

        static bool Consuma(ref bool inAttesa)
        {
            var valore = inAttesa;
            inAttesa = false;
            return valore;
        }

        void OnEnable()
        {
            mappa.Enable();
            CatturaCursore(true);
        }

        void OnDisable()
        {
            mappa.Disable();
            CatturaCursore(false);
        }

        void OnDestroy() => mappa.Dispose();

        void Update()
        {
            SorvegliaCursore();
            if (!InterfacciaAperta && catturaCursore.WasPressedThisFrame()) CatturaCursore(true);
        }

        /// <summary>
        /// Nel browser Esc toglie il blocco senza che il tasto arrivi al gioco: se il blocco cade da solo lo segnala a
        /// chi apre la pausa. Sul desktop, e quando il blocco l'abbiamo tolto noi, non succede niente.
        /// </summary>
        void SorvegliaCursore()
        {
            var adesso = Cursor.lockState;
            if (adesso == ultimoCursore) return;
            if (RegoleCursore.ApriPausa(ultimoCursore, adesso, toltoDaNoi, InterfacciaAperta, Piattaforma.Browser))
                cursorePerso = true;
            ultimoCursore = adesso;
            toltoDaNoi = false;
        }

        void CatturaCursore(bool cattura)
        {
            toltoDaNoi = !cattura;
            Cursor.lockState = cattura ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !cattura;
            ultimoCursore = Cursor.lockState;
        }
    }
}
