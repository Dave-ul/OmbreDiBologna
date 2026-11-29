using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il coltello da lancio: parte verso la mira con la velocità della configurazione, cade con la gravità (un passo esatto
    /// della parabola) e colpisce se il segmento del passo attraversa il corpo della guardia.
    /// </summary>
    public static class VoloColtello
    {
        /// <summary>Sotto questa lunghezza al quadrato (m²) il segmento è un punto fermo.</summary>
        const float LunghezzaTrascurabile = 1e-8f;

        /// <summary>Velocità iniziale lungo la direzione di mira; senza direzione non parte.</summary>
        public static Vector3 VelocitaIniziale(Vector3 direzione, ConfigAttrezzi config) =>
            direzione.sqrMagnitude < LunghezzaTrascurabile ? Vector3.zero : direzione.normalized * config.Coltello.Velocita;

        /// <summary>La posizione dopo <paramref name="dt"/> secondi di caduta libera (moto uniformemente accelerato).</summary>
        public static Vector3 Avanza(Vector3 posizione, Vector3 velocita, float dt, ConfigAttrezzi config) =>
            posizione + velocita * dt + Vector3.down * (0.5f * config.Coltello.Gravita * dt * dt);

        /// <summary>Vero se il segmento da <paramref name="prima"/> a <paramref name="dopo"/> tocca la sfera del bersaglio (bordo compreso).</summary>
        public static bool ColpisceBersaglio(Vector3 prima, Vector3 dopo, Vector3 centroBersaglio, float raggio)
        {
            var segmento = dopo - prima;
            var lunghezza = segmento.sqrMagnitude;
            var t = lunghezza < LunghezzaTrascurabile
                ? 0f
                : Mathf.Clamp01(Vector3.Dot(centroBersaglio - prima, segmento) / lunghezza);
            return (prima + segmento * t - centroBersaglio).sqrMagnitude <= raggio * raggio;
        }
    }
}
