using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>La posa della statua di Giulio II a un angolo dato della caduta.</summary>
    public readonly struct PosaStatua
    {
        public readonly Vector3 Posizione;
        public readonly Quaternion Rotazione;

        public PosaStatua(Vector3 posizione, Quaternion rotazione)
        {
            Posizione = posizione;
            Rotazione = rotazione;
        }
    }

    /// <summary>Una scatola del volume della statua, nello spazio locale del gruppo.</summary>
    public readonly struct ScatolaStatua
    {
        public readonly Vector3 Centro;
        public readonly Vector3 Dimensioni;

        public ScatolaStatua(Vector3 centro, Vector3 dimensioni)
        {
            Centro = centro;
            Dimensioni = dimensioni;
        }

        public bool Contiene(Vector3 punto) =>
            Mathf.Abs(punto.x - Centro.x) <= Dimensioni.x * 0.5f + 1e-4f &&
            Mathf.Abs(punto.y - Centro.y) <= Dimensioni.y * 0.5f + 1e-4f &&
            Mathf.Abs(punto.z - Centro.z) <= Dimensioni.z * 0.5f + 1e-4f;
    }

    /// <summary>
    /// La statua di Giulio II come volume, senza scena: le quattro scatole di seggio, corpo, testa e braccio (le stesse che
    /// monta il builder) e la posa durante la caduta. Serve a <see cref="StatuaCheCade"/> e alla prova pura che la statua
    /// non attraversi più i ponteggi.
    /// </summary>
    public static class VolumeStatua
    {
        /// <summary>Gradi dalla verticale a terra: la statua si è rovesciata sulla piazza.</summary>
        public const float AngoloATerra = 90f;

        /// <summary>La posa della statua all'angolo dato, come la muove la scena.</summary>
        public static PosaStatua Posa(Vector3 baseIniziale, Quaternion baseRotazione, Vector3 puntoATerra, float angolo)
        {
            var verso = puntoATerra - baseIniziale;
            verso.y = 0f;
            if (verso.sqrMagnitude < 1e-6f) verso = Vector3.forward;
            verso.Normalize();
            var asse = Vector3.Cross(Vector3.up, verso);
            var discesa = Mathf.Clamp01(angolo / AngoloATerra);
            var piede = new Vector3(baseIniziale.x, 0f, baseIniziale.z);
            return new PosaStatua(Vector3.Lerp(baseIniziale, piede, discesa),
                Quaternion.AngleAxis(angolo, asse) * baseRotazione);
        }

        /// <summary>Le scatole della statua, nelle proporzioni con cui la monta <c>MissioneRitornoStatua</c>.</summary>
        public static ScatolaStatua[] Pezzi(float altezza)
        {
            var h = Mathf.Max(0.1f, altezza);
            return new[]
            {
                new ScatolaStatua(new Vector3(0f, h * 0.18f, 0f), new Vector3(h * 0.5f, h * 0.36f, h * 0.45f)),
                new ScatolaStatua(new Vector3(0f, h * 0.55f, 0f), new Vector3(h * 0.42f, h * 0.44f, h * 0.32f)),
                new ScatolaStatua(new Vector3(0f, h * 0.86f, 0f), new Vector3(h * 0.18f, h * 0.2f, h * 0.18f)),
                new ScatolaStatua(new Vector3(h * 0.24f, h * 0.66f, h * 0.1f),
                    new Vector3(h * 0.09f, h * 0.32f, h * 0.09f)),
            };
        }

        /// <summary>
        /// Campiona il volume della statua nella posa data: i vertici e l'interno di ogni scatola, su una griglia di
        /// <paramref name="passi"/> intervalli per lato. La lista la prepara chi chiama, così non si allocca a ogni passo.
        /// </summary>
        public static void Campiona(PosaStatua posa, float altezza, List<Vector3> punti, int passi = 3)
        {
            if (punti == null) return;
            punti.Clear();
            var n = Mathf.Max(1, passi);
            foreach (var scatola in Pezzi(altezza))
                for (var ix = 0; ix <= n; ix++)
                    for (var iy = 0; iy <= n; iy++)
                        for (var iz = 0; iz <= n; iz++)
                        {
                            var locale = scatola.Centro + new Vector3(
                                (ix / (float)n - 0.5f) * scatola.Dimensioni.x,
                                (iy / (float)n - 0.5f) * scatola.Dimensioni.y,
                                (iz / (float)n - 0.5f) * scatola.Dimensioni.z);
                            punti.Add(posa.Posizione + posa.Rotazione * locale);
                        }
        }
    }
}
