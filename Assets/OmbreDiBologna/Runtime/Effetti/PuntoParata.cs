using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Il punto fra due lame dove nascono le scintille della parata, senza scena.</summary>
    public static class PuntoParata
    {
        /// <summary>A metà strada fra i due combattenti, all'altezza delle lame sopra i piedi.</summary>
        public static Vector3 Tra(Vector3 a, Vector3 b, float altezzaLame) =>
            Vector3.Lerp(a, b, 0.5f) + Vector3.up * altezzaLame;
    }
}
