using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Se un personaggio vede Lucio: dentro la distanza, dentro il cono (ampiezza da un lato all'altro) e con niente in mezzo.
    /// I muri li dicono i raggi, i nascondigli (folla, tenda, pozzo di luce, acqua) valgono come un muro. In pianta.
    /// </summary>
    public static class SguardoPersonaggio
    {
        public static bool Vede(Vector3 occhi, Vector3 avanti, Vector3 bersaglio, float distanzaMassima, float angoloVista,
            bool coperto, bool nascosto)
        {
            if (coperto || nascosto) return false;
            var verso = new Vector3(bersaglio.x - occhi.x, 0f, bersaglio.z - occhi.z);
            var distanza = verso.magnitude;
            if (distanza > distanzaMassima) return false;
            if (distanza < Mathf.Epsilon) return true;
            var guardo = new Vector3(avanti.x, 0f, avanti.z);
            if (guardo.sqrMagnitude < Mathf.Epsilon) return false;
            return Vector3.Angle(guardo, verso) <= angoloVista * 0.5f;
        }
    }
}
