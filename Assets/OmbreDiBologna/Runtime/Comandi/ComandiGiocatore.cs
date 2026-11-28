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
        InputActionMap mappa;
        InputAction movimento;
        InputAction sguardoMouse;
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
        InputAction liberaCursore;
        InputAction catturaCursore;
        bool accovacciataInAttesa;
        bool saltoInAttesa;
        bool sassoInAttesa;
        bool moneteInAttesa;
        bool interazioneInAttesa;
        bool attaccoInAttesa;
        bool parataInAttesa;
        bool schivataInAttesa;
        bool cambioArmaInAttesa;

        public Vector2 Movimento => movimento.ReadValue<Vector2>();
        /// <summary>Pixel del mouse in questo fotogramma, zero se il cursore è libero.</summary>
        public Vector2 SguardoMouse => CursoreCatturato ? sguardoMouse.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 SguardoStick => sguardoStick.ReadValue<Vector2>();
        /// <summary>Tasto tenuto della corsa libera: corre, scavalca, salta tra i tetti e si aggrappa ai bordi.</summary>
        public bool CorsaLibera => corsaLibera.IsPressed();
        public bool CursoreCatturato => Cursor.lockState == CursorLockMode.Locked;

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
            accovacciata.performed += _ => accovacciataInAttesa = true;
            salto.performed += _ => saltoInAttesa = true;
            lanciaSasso = mappa.FindAction(MappaGiocatore.LanciaSasso, true);
            gettaMonete = mappa.FindAction(MappaGiocatore.GettaMonete, true);
            interagisci = mappa.FindAction(MappaGiocatore.Interagisci, true);
            lanciaSasso.performed += _ => sassoInAttesa = true;
            gettaMonete.performed += _ => moneteInAttesa = true;
            interagisci.performed += _ => interazioneInAttesa = true;
            PreparaCombattimento();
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
            if (liberaCursore.WasPressedThisFrame()) CatturaCursore(false);
            else if (catturaCursore.WasPressedThisFrame()) CatturaCursore(true);
        }

        static void CatturaCursore(bool cattura)
        {
            Cursor.lockState = cattura ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !cattura;
        }
    }
}
