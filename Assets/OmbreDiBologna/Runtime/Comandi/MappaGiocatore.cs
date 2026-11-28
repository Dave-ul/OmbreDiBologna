using UnityEngine.InputSystem;

namespace OmbreDiBologna
{
    /// <summary>Mappa "Giocatore" dell'Input System, definita in codice: tastiera e mouse più gamepad.</summary>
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

        static void AggiungiPulsante(InputActionMap mappa, string nome, string tastiera, string gamepad)
        {
            var azione = mappa.AddAction(nome, InputActionType.Button, tastiera);
            azione.AddBinding(gamepad);
        }
    }
}
