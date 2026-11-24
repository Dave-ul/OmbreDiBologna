using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Fila di tetti verso +X per la corsa libera: tre gradoni da salire, salti alla pari, in salita e in
    /// discesa, un salto troppo lungo che finisce aggrappati al bordo, un tetto più alto da prendere al volo
    /// e una falda inclinata su cui si scivola.
    /// </summary>
    public static class PercorsoTetti
    {
        const float CentroZ = -32f;
        const float Profondita = 6f;

        /// <summary>Tetti in fila: inizio e fine lungo X, quota del tetto.</summary>
        static readonly Vector3[] Tetti =
        {
            new(-34f, -31f, 1f),
            new(-31f, -28f, 2f),
            new(-28f, -25f, 3f),
            new(-25f, -19f, 4f),
            new(-16.5f, -11.5f, 4f),
            new(-8f, -3f, 4.5f),
            new(0f, 5f, 3.5f),
            new(10.5f, 16.5f, 4f),
            new(19f, 23f, 6f),
            new(23f, 31f, 3f),
        };

        const float PendenzaFalda = 40f;
        const float SpessoreFalda = 0.3f;
        /// <summary>La falda scende dal penultimo tetto all'ultimo.</summary>
        const int TettoSottoLaFalda = 9;

        public static void Crea(Transform radice, Material chiaro, Material medio, Material coppi)
        {
            var gruppo = Gruppo("Percorso dei tetti", radice);
            for (var i = 0; i < Tetti.Length; i++)
            {
                var tetto = Tetti[i];
                var lunghezza = tetto.y - tetto.x;
                var piede = new Vector3((tetto.x + tetto.y) * 0.5f, 0f, CentroZ);
                Appoggiato($"Tetto {i} ({tetto.z} m)", gruppo, piede, new Vector3(lunghezza, tetto.z, Profondita),
                    i % 2 == 0 ? chiaro : medio);
            }
            CreaFalda(gruppo, coppi);
        }

        static void CreaFalda(Transform genitore, Material coppi)
        {
            var alto = Tetti[TettoSottoLaFalda - 1];
            var basso = Tetti[TettoSottoLaFalda];
            var dislivello = alto.z - basso.z;
            var radianti = PendenzaFalda * Mathf.Deg2Rad;
            var lunghezza = dislivello / Mathf.Sin(radianti);
            var cimaMedia = new Vector3(alto.y + lunghezza * 0.5f * Mathf.Cos(radianti), basso.z + dislivello * 0.5f, CentroZ);
            var rotazione = Quaternion.Euler(0f, 0f, -PendenzaFalda);
            var normale = rotazione * Vector3.up;
            var falda = Blocco($"Falda {PendenzaFalda}°", genitore, cimaMedia - normale * (SpessoreFalda * 0.5f),
                new Vector3(lunghezza, SpessoreFalda, Profondita), coppi);
            falda.rotation = rotazione;
        }
    }
}
