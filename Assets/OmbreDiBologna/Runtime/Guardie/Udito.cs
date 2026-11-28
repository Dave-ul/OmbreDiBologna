using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Un rumore: dove e fin dove si sente senza muri in mezzo.</summary>
    public struct Rumore
    {
        public Vector3 Posizione;
        public float Raggio;
        /// <summary>Non è Lucio ma una distrazione (un sasso, monete, panni caduti): in caccia le guardie non ci badano.</summary>
        public bool Distrazione;
    }

    /// <summary>Una guardia sente un rumore entro il suo raggio, accorciato se un muro sta in mezzo.</summary>
    public static class Udito
    {
        public static bool Sente(Vector3 orecchie, Rumore rumore, bool muroInMezzo, ConfigGuardie config)
        {
            var raggio = rumore.Raggio * (muroInMezzo ? config.FattoreMuri : 1f);
            return (rumore.Posizione - orecchie).sqrMagnitude <= raggio * raggio;
        }
    }

    /// <summary>I rumori di Lucio e delle sue distrazioni arrivano a tutte le guardie in ascolto.</summary>
    public static class CanaleRumori
    {
        public static event Action<Rumore> Emesso;

        public static void Emetti(Rumore rumore) => Emesso?.Invoke(rumore);
    }
}
