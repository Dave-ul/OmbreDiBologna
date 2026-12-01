using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Su che cosa sta girando il gioco. Nel browser l'applicazione non si può chiudere (Application.Quit non fa nulla)
    /// e il puntatore lo governa la pagina: due cose che sul desktop restano come prima.
    /// </summary>
    public static class Piattaforma
    {
        /// <summary>Vero quando gira in una pagina Web (WebGL): il pulsante Esci non ha senso.</summary>
        public static bool Browser => Application.platform == RuntimePlatform.WebGLPlayer;

        /// <summary>Il pulsante Esci si mostra solo dove l'applicazione sa chiudersi.</summary>
        public static bool EsciDisponibile(RuntimePlatform piattaforma) => piattaforma != RuntimePlatform.WebGLPlayer;
    }
}
