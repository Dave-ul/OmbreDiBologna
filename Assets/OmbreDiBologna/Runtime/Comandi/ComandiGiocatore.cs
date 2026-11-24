using UnityEngine;
using UnityEngine.InputSystem;

namespace OmbreDiBologna
{
    /// <summary>
    /// Legge la mappa "Giocatore" e gestisce il cursore: Esc lo libera, il clic lo riprende.
    /// Le pressioni di salto e accovacciata restano in attesa finché qualcuno le consuma,
    /// così non si perdono se l'evento arriva tra due fotogrammi.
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
        InputAction liberaCursore;
        InputAction catturaCursore;
        bool accovacciataInAttesa;
        bool saltoInAttesa;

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
        }

        /// <summary>Vero una sola volta per ogni pressione di accovacciata.</summary>
        public bool ConsumaAccovacciata() => Consuma(ref accovacciataInAttesa);

        /// <summary>Vero una sola volta per ogni pressione di salto.</summary>
        public bool ConsumaSalto() => Consuma(ref saltoInAttesa);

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
