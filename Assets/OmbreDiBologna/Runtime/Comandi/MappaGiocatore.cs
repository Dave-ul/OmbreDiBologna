using UnityEngine.InputSystem;

namespace OmbreDiBologna
{
    /// <summary>
    /// Mappa "Giocatore" dell'Input System, definita in codice: tastiera e mouse più gamepad. Attacco e parata hanno
    /// anche il mouse (sinistro e destro), la schivata il tasto Z e la pressione dello stick sinistro, il cambio d'arma X.
    /// Nessun tasto che il browser si tiene per sé (Alt, Ctrl, Tab, F1-F12, i tasti laterali del mouse): vedi <see cref="ElencoComandi"/>.
    /// </summary>
    public static class MappaGiocatore
    {
        public const string Nome = "Giocatore";
        public const string Movimento = "Movimento";
        public const string SguardoMouse = "SguardoMouse";
        public const string SguardoStick = "SguardoStick";
        public const string CorsaLibera = "CorsaLibera";
        public const string Accovacciata = "Accovacciata";
        public const string Salto = "Salto";
        public const string LanciaSasso = "LanciaSasso";
        public const string GettaMonete = "GettaMonete";
        public const string Interagisci = "Interagisci";
        public const string Attacco = "Attacco";
        public const string Parata = "Parata";
        public const string Schivata = "Schivata";
        public const string CambiaArma = "CambiaArma";
        public const string Mappa = "Mappa";
        public const string UsaAttrezzo = "UsaAttrezzo";
        public const string Attrezzo1 = "Attrezzo1";
        public const string Attrezzo2 = "Attrezzo2";
        public const string Attrezzo3 = "Attrezzo3";
        public const string ScorreAttrezzi = "ScorreAttrezzi";
        public const string LiberaCursore = "LiberaCursore";
        public const string CatturaCursore = "CatturaCursore";

        public static InputActionMap Crea()
        {
            var mappa = new InputActionMap(Nome);
            AggiungiMovimento(mappa);
            mappa.AddAction(SguardoMouse, InputActionType.Value, "<Mouse>/delta");
            mappa.AddAction(SguardoStick, InputActionType.Value, "<Gamepad>/rightStick");
            AggiungiPulsante(mappa, CorsaLibera, "<Keyboard>/leftShift", "<Gamepad>/rightTrigger");
            AggiungiPulsante(mappa, Accovacciata, "<Keyboard>/c", "<Gamepad>/buttonEast");
            AggiungiPulsante(mappa, Salto, "<Keyboard>/space", "<Gamepad>/buttonSouth");
            AggiungiPulsante(mappa, LanciaSasso, "<Keyboard>/g", "<Gamepad>/rightShoulder");
            AggiungiPulsante(mappa, GettaMonete, "<Keyboard>/q", "<Gamepad>/leftShoulder");
            AggiungiPulsante(mappa, Interagisci, "<Keyboard>/e", "<Gamepad>/buttonNorth");
            AggiungiPulsante(mappa, Attacco, "<Mouse>/leftButton", "<Keyboard>/f", "<Gamepad>/buttonWest");
            AggiungiPulsante(mappa, Parata, "<Mouse>/rightButton", "<Keyboard>/r", "<Gamepad>/leftTrigger");
            AggiungiPulsante(mappa, Schivata, "<Keyboard>/z", "<Gamepad>/leftStickPress");
            AggiungiPulsante(mappa, CambiaArma, "<Keyboard>/x", "<Gamepad>/dpad/up");
            AggiungiPulsante(mappa, Mappa, "<Keyboard>/m", "<Gamepad>/start");
            AggiungiPulsante(mappa, UsaAttrezzo, "<Keyboard>/v", "<Gamepad>/rightStickPress");
            AggiungiPulsante(mappa, Attrezzo1, "<Keyboard>/1", "<Gamepad>/dpad/left");
            AggiungiPulsante(mappa, Attrezzo2, "<Keyboard>/2", "<Gamepad>/dpad/down");
            AggiungiPulsante(mappa, Attrezzo3, "<Keyboard>/3", "<Gamepad>/dpad/right");
            mappa.AddAction(ScorreAttrezzi, InputActionType.Value, "<Mouse>/scroll");
            mappa.AddAction(LiberaCursore, InputActionType.Button, "<Keyboard>/escape");
            mappa.AddAction(CatturaCursore, InputActionType.Button, "<Mouse>/leftButton");
            return mappa;
        }

        static void AggiungiMovimento(InputActionMap mappa)
        {
            var azione = mappa.AddAction(Movimento, InputActionType.Value);
            azione.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            azione.AddBinding("<Gamepad>/leftStick");
        }

        static InputAction AggiungiPulsante(InputActionMap mappa, string nome, string tastiera, string gamepad)
        {
            var azione = mappa.AddAction(nome, InputActionType.Button, tastiera);
            azione.AddBinding(gamepad);
            return azione;
        }

        /// <summary>Pulsante che ha anche il mouse, oltre alla tastiera e al gamepad.</summary>
        static InputAction AggiungiPulsante(InputActionMap mappa, string nome, string mouse, string tastiera, string gamepad)
        {
            var azione = AggiungiPulsante(mappa, nome, tastiera, gamepad);
            azione.AddBinding(mouse);
            return azione;
        }
    }
}
