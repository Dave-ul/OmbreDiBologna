using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Dove disegnare l'indicatore di una guardia fuori schermo. Le posizioni sono in pixel dal basso a sinistra, come le
    /// viewport di Unity: l'interfaccia le converte in alto a sinistra e ruota di <c>-Angolo</c>.
    /// </summary>
    public struct Indicatore
    {
        public bool Visibile;
        public Vector2 Posizione;
        /// <summary>Gradi in senso antiorario da destra: 0 = destra, 90 = alto.</summary>
        public float Angolo;
    }

    /// <summary>L'indicatore di sospetto delle guardie fuori schermo: bordo del rettangolo ridotto dal margine e angolo.</summary>
    public static class IndicatoreFuoriSchermo
    {
        /// <summary>
        /// Dalla posizione in viewport (x e y in 0..1, <paramref name="profondita"/> = z della telecamera, negativa se la
        /// guardia è dietro) dice se serve un indicatore: dentro lo schermo non serve, altrimenti va sul bordo del rettangolo
        /// ridotto dal margine, sulla retta che va dal centro alla guardia. Dietro la camera il punto si ribalta rispetto al
        /// centro prima di agganciarlo: se così cade dentro viene spinto lo stesso al bordo.
        /// </summary>
        public static Indicatore Calcola(Vector2 viewport, float profondita, Vector2 schermo, float margine)
        {
            if (Dentro(viewport, profondita)) return default;
            var centro = schermo * 0.5f;
            var punto = new Vector2(viewport.x * schermo.x, viewport.y * schermo.y);
            if (profondita < 0f) punto = centro * 2f - punto;
            var verso = punto - centro;
            var meta = Vector2.Max(Vector2.zero, centro - Vector2.one * margine);
            return new Indicatore
            {
                Visibile = true,
                Posizione = centro + VersoIlBordo(verso, meta),
                Angolo = Mathf.Atan2(verso.y, verso.x) * Mathf.Rad2Deg,
            };
        }

        /// <summary>
        /// Allunga o accorcia il vettore dal centro finché tocca il lato del rettangolo (±meta): l'indicatore resta sulla
        /// stessa direzione della guardia, anche quando il punto di partenza era già dentro (punto dietro la camera).
        /// </summary>
        static Vector2 VersoIlBordo(Vector2 verso, Vector2 meta)
        {
            var orizzontale = Mathf.Abs(verso.x) > Mathf.Epsilon ? meta.x / Mathf.Abs(verso.x) : float.PositiveInfinity;
            var verticale = Mathf.Abs(verso.y) > Mathf.Epsilon ? meta.y / Mathf.Abs(verso.y) : float.PositiveInfinity;
            var scala = Mathf.Min(orizzontale, verticale);
            // Esattamente al centro (guardia dritta dietro): non c'è una direzione, si sceglie il bordo in basso.
            if (float.IsPositiveInfinity(scala)) return new Vector2(0f, -meta.y);
            return verso * scala;
        }

        static bool Dentro(Vector2 viewport, float profondita) =>
            profondita >= 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
    }
}
