using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le soglie del conto di Nerina: da dove un totale è alto e fino a dove è basso, e le stesse due soglie per le battute di
    /// una singola missione. L'asset lo crea il builder in Generati/Config, come gli altri Config.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config conto", fileName = "ConfigConto")]
    public sealed class ConfigConto : ScriptableObject
    {
        [Header("Totale della partita")]
        [Tooltip("Da questo totale in su Nerina dà un giudizio alto.")]
        public int SogliaAlto = 8;
        [Tooltip("Fino a questo totale il giudizio è basso.")]
        public int SogliaBasso = 0;

        [Header("Battuta dopo una missione")]
        [Tooltip("Da questo valore in su la battuta della missione è quella alta.")]
        public int SogliaMomentoAlto = 2;
        [Tooltip("Fino a questo valore la battuta della missione è quella bassa.")]
        public int SogliaMomentoBasso = -1;

        [Header("Battuta a missione riuscita")]
        [Tooltip("Secondi che la battuta del conto resta sull'HUD prima del ricaricamento; il messaggio di riuscita non la copre.")]
        [Min(0.5f)] public float DurataBattutaConto = 8f;
    }
}
