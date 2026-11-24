using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Movimento a durata fissa lungo una curva di Bézier quadratica, usato per passi, salti e scavalchi.</summary>
    public readonly struct Tragitto
    {
        public readonly Vector3 Da;
        public readonly Vector3 Controllo;
        public readonly Vector3 A;
        public readonly float Durata;

        public Tragitto(Vector3 da, Vector3 controllo, Vector3 a, float durata)
        {
            Da = da;
            Controllo = controllo;
            A = a;
            Durata = Mathf.Max(0f, durata);
        }

        public static Tragitto Dritto(Vector3 da, Vector3 a, float durata) => new(da, (da + a) * 0.5f, a, durata);

        /// <summary>A metà tempo passa <paramref name="altezza"/> sopra il punto medio.</summary>
        public static Tragitto AdArco(Vector3 da, Vector3 a, float altezza, float durata) =>
            new(da, (da + a) * 0.5f + Vector3.up * (2f * altezza), a, durata);

        /// <summary>Sale quasi in verticale sopra l'arrivo di <paramref name="sollevamento"/>, poi avanza.</summary>
        public static Tragitto Scavalco(Vector3 da, Vector3 a, float sollevamento, float durata) =>
            new(da, new Vector3(da.x, a.y + sollevamento, da.z), a, durata);

        public bool Finito(float tempo) => tempo >= Durata;

        public Vector3 Punto(float tempo)
        {
            if (Finito(tempo)) return A;
            var t = Mathf.Clamp01(tempo / Durata);
            var u = 1f - t;
            return u * u * Da + 2f * u * t * Controllo + t * t * A;
        }
    }
}
