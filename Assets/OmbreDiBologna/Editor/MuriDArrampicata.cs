using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Due muri della Palestra rivolti verso il centro (-X): uno con appigli in griglia, raggiungibili a
    /// passi, e uno con appigli sparsi, dove molti passaggi chiedono un salto. Entrambi hanno in cima una
    /// cornice con sommità per scavalcare.
    /// </summary>
    public static class MuriDArrampicata
    {
        const float FacciaX = 28f;
        const float AltezzaMuro = 8f;
        const float SpessoreMuro = 1f;

        const float CentroGrigliaZ = -6f;
        const float LunghezzaGriglia = 10f;
        const int ColonneGriglia = 7;
        const float PassoColonne = 1.2f;
        const float PrimaFila = 2f;
        const int FileGriglia = 5;
        const float PassoFile = 1.2f;
        const float LarghezzaAppiglioGriglia = 0.4f;

        const float CentroSparsiZ = 8f;
        const float LunghezzaSparsi = 12f;

        /// <summary>Appigli sparsi: z rispetto al centro del muro, quota del bordo, larghezza.</summary>
        static readonly Vector3[] Sparsi =
        {
            new(-4.5f, 2f, 1.2f),
            new(-3.2f, 3.3f, 0.4f),
            new(-1.5f, 4f, 0.4f),
            new(0.5f, 4.6f, 2f),
            new(2.8f, 5.4f, 0.4f),
            new(4.5f, 6.7f, 0.8f),
            new(4f, 2.2f, 0.6f),
            new(3f, 3.6f, 0.4f),
            new(-4.8f, 5.5f, 0.4f),
            new(-2f, 6.8f, 1f),
        };

        const float SporgenzaBordo = 0.15f;
        const float SpessoreBordo = 0.12f;
        const float MargineCornice = 0.2f;

        public static void Crea(Transform radice, Material muro, Material legno)
        {
            var gruppo = Gruppo("Muri d'arrampicata", radice);
            CreaGriglia(gruppo, muro, legno);
            CreaSparsi(gruppo, muro, legno);
        }

        static void CreaGriglia(Transform genitore, Material muro, Material legno)
        {
            var parete = CreaParete("Muro con appigli in griglia", genitore, CentroGrigliaZ, LunghezzaGriglia, muro, legno);
            var primaColonna = -PassoColonne * (ColonneGriglia - 1) * 0.5f;
            for (var fila = 0; fila < FileGriglia; fila++)
            for (var colonna = 0; colonna < ColonneGriglia; colonna++)
            {
                var z = CentroGrigliaZ + primaColonna + colonna * PassoColonne;
                var quota = PrimaFila + fila * PassoFile;
                CreaAppiglio($"Appiglio {fila}-{colonna}", parete, z, quota, LarghezzaAppiglioGriglia, false, legno);
            }
        }

        static void CreaSparsi(Transform genitore, Material muro, Material legno)
        {
            var parete = CreaParete("Muro con appigli sparsi", genitore, CentroSparsiZ, LunghezzaSparsi, muro, legno);
            for (var i = 0; i < Sparsi.Length; i++)
            {
                var appiglio = Sparsi[i];
                CreaAppiglio($"Appiglio {i}", parete, CentroSparsiZ + appiglio.x, appiglio.y, appiglio.z, false, legno);
            }
        }

        static Transform CreaParete(string nome, Transform genitore, float centroZ, float lunghezza, Material muro, Material legno)
        {
            var parete = Gruppo(nome, genitore);
            Appoggiato("Muro", parete, new Vector3(FacciaX + SpessoreMuro * 0.5f, 0f, centroZ),
                new Vector3(SpessoreMuro, AltezzaMuro, lunghezza), muro);
            CreaAppiglio("Cornice in cima", parete, centroZ, AltezzaMuro, lunghezza - MargineCornice, true, legno);
            return parete;
        }

        /// <summary>Bordo di legno sporgente dal muro, con l'Appiglio sul suo spigolo esterno in alto.</summary>
        static void CreaAppiglio(string nome, Transform genitore, float z, float quota, float larghezza, bool sommita, Material legno)
        {
            var presa = Gruppo(nome, genitore);
            presa.SetPositionAndRotation(new Vector3(FacciaX - SporgenzaBordo, quota, z), Quaternion.LookRotation(Vector3.left));
            presa.gameObject.isStatic = true;
            presa.gameObject.AddComponent<Appiglio>().Imposta(larghezza, sommita);
            var centroBordo = new Vector3(FacciaX - SporgenzaBordo * 0.5f, quota - SpessoreBordo * 0.5f, z);
            // Gli assi locali dell'appiglio: X lungo il bordo, Z fuori dal muro.
            Decoro("Bordo", presa, centroBordo, new Vector3(larghezza, SpessoreBordo, SporgenzaBordo), legno);
        }
    }
}
