using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Arto di due ossa (braccio e avambraccio, coscia e polpaccio) che porta la sua punta su un bersaglio. Le lunghezze
    /// restano quelle date: un bersaglio troppo lontano lascia l'arto teso verso di lui, uno troppo vicino lo lascia piegato.
    /// </summary>
    public static class IkDueOssa
    {
        const float Margine = 1e-4f;

        public readonly struct Arto
        {
            /// <summary>Gomito o ginocchio.</summary>
            public readonly Vector3 Snodo;
            /// <summary>Polso o caviglia.</summary>
            public readonly Vector3 Punta;

            public Arto(Vector3 snodo, Vector3 punta)
            {
                Snodo = snodo;
                Punta = punta;
            }
        }

        /// <param name="verso">Da che parte sporge lo snodo (direzione, non per forza perpendicolare all'arto).</param>
        public static Arto Risolvi(Vector3 radice, Vector3 bersaglio, Vector3 verso, float primo, float secondo)
        {
            var linea = bersaglio - radice;
            var distanza = linea.magnitude;
            var asse = distanza > Margine ? linea / distanza : Vector3.down;
            var raggiunta = Mathf.Clamp(distanza, Mathf.Abs(primo - secondo) + Margine, primo + secondo - Margine);
            var lungo = (primo * primo - secondo * secondo + raggiunta * raggiunta) / (2f * raggiunta);
            var fuori = Mathf.Sqrt(Mathf.Max(0f, primo * primo - lungo * lungo));
            return new Arto(radice + asse * lungo + Perpendicolare(verso, asse) * fuori, radice + asse * raggiunta);
        }

        /// <summary>La parte di <paramref name="verso"/> perpendicolare all'asse, lunga uno; se non c'è, una qualunque.</summary>
        public static Vector3 Perpendicolare(Vector3 verso, Vector3 asse)
        {
            var piano = Vector3.ProjectOnPlane(verso, asse);
            if (piano.sqrMagnitude < Margine) piano = Vector3.ProjectOnPlane(Vector3.forward, asse);
            if (piano.sqrMagnitude < Margine) piano = Vector3.ProjectOnPlane(Vector3.up, asse);
            return piano.normalized;
        }
    }
}
