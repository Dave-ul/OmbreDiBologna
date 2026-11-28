using UnityEngine;
using UnityEngine.AI;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Panni stesi nel vicolo est della piazza di prova, alle spalle della sentinella: una corda da muro a muro a 5 m con i panni appesi,
    /// che passa da una carrucola sul muro sud, gira l'angolo della casa e scende al gancio sulla facciata di fuori, ad altezza di mano.
    /// Da lì Lucio la taglia senza farsi vedere dalla piazza. I panni cadono in un mucchio che chiude il vicolo (<see cref="PanniStesi"/>).
    /// Il mucchio parte spento, così non entra nella NavMesh: la scava a runtime.
    /// </summary>
    public static class PanniPiazza
    {
        const float MezzoVicolo = 2f;
        /// <summary>La corda attraversa il vicolo est qui, poco dentro dalla piazza.</summary>
        const float XCorda = 26.4f;
        const float QuotaCorda = 5f;
        const float SpessoreCorda = 0.03f;
        /// <summary>La faccia di fuori delle case est (la piazza più la profondità delle case), e quanto ne stanno staccati corda e gancio.</summary>
        const float FacciaDiFuori = EdificiPiazza.MezzaPiazza + 4f;
        const float StaccoDalMuro = 0.03f;
        /// <summary>Lo spigolo di fuori della casa a sud del vicolo, dove la corda gira verso il gancio.</summary>
        static readonly Vector3 Spigolo = new(FacciaDiFuori + StaccoDalMuro, 3f, -MezzoVicolo + StaccoDalMuro);
        static readonly Vector3 Gancio = new(FacciaDiFuori + StaccoDalMuro, 1.3f, -3f);
        const float LatoGancio = 0.08f;
        const float SpessorePanno = 0.02f;
        const float StaccoPanni = 0.15f;
        /// <summary>I panni sulla corda: centro in z, larghezza, altezza e indice del telo.</summary>
        static readonly (float Z, float Larghezza, float Altezza, int Telo)[] Panni =
        {
            (-1.35f, 0.8f, 1.2f, 0), (-0.45f, 0.7f, 0.9f, 1), (0.4f, 0.8f, 1.3f, 0), (1.3f, 0.6f, 0.8f, 2),
        };

        /// <summary>Dove sta Lucio per tagliare la corda: fuori, dietro l'angolo, dove dalla piazza non si vede.</summary>
        public static Vector3 AlGancio => new(FacciaDiFuori + 0.9f, 0f, -3.6f);
        /// <summary>Un punto della piazza davanti al vicolo est e uno fuori: la prova misura il cammino tra i due.</summary>
        public static readonly Vector3 DavantiAlVicolo = new(20f, 0f, 0f);
        public static readonly Vector3 FuoriDalVicolo = new(33f, 0f, 0f);

        public static PanniStesi Crea(Transform radice, ConfigDistrazioni config, Material legno, Material[] teli)
        {
            var gruppo = Gruppo("Panni stesi del vicolo est", radice);
            var capoA = Punto("Carrucola sud", gruppo, new Vector3(XCorda, QuotaCorda, -MezzoVicolo));
            var capoB = Punto("Anello nord", gruppo, new Vector3(XCorda, QuotaCorda, MezzoVicolo));
            var gancio = Punto("Gancio", gruppo, Gancio);
            Mobile(Decoro("Gancio di ferro", gancio, Gancio, Vector3.one * LatoGancio, legno));
            var appesi = Gruppo("Corda e panni", gruppo);
            Corda("Corda", appesi, capoA.position, capoB.position, legno);
            Corda("Corda lungo il muro", appesi, capoA.position, Spigolo, legno);
            Corda("Corda al gancio", appesi, Spigolo, Gancio, legno);
            foreach (var (z, larghezza, altezza, telo) in Panni)
            {
                var centro = new Vector3(XCorda, QuotaCorda - StaccoPanni - altezza * 0.5f, z);
                Mobile(Decoro("Panno", appesi, centro, new Vector3(SpessorePanno, altezza, larghezza), teli[telo % teli.Length]));
            }
            var mucchio = CreaMucchio(gruppo, CordaPanni.Mucchio(capoA.position, capoB.position, 0f, config), teli[0]);
            var panni = gruppo.gameObject.AddComponent<PanniStesi>();
            panni.Imposta(config, capoA, capoB, gancio, appesi, mucchio, 0f);
            return panni;
        }

        static Transform Punto(string nome, Transform genitore, Vector3 posizione)
        {
            var punto = Gruppo(nome, genitore);
            punto.position = posizione;
            return punto;
        }

        static void Corda(string nome, Transform genitore, Vector3 da, Vector3 a, Material materiale)
        {
            var corda = Decoro(nome, genitore, (da + a) * 0.5f, new Vector3(SpessoreCorda, SpessoreCorda, Vector3.Distance(da, a)), materiale);
            corda.rotation = Quaternion.LookRotation(a - da);
            Mobile(corda);
        }

        /// <summary>Il mucchio: collider da scavalcare e ostacolo che scava la NavMesh, spento finché la corda è tesa.</summary>
        static GameObject CreaMucchio(Transform genitore, MucchioPanni forma, Material telo)
        {
            var mucchio = Blocco("Mucchio di panni", genitore, forma.Centro, forma.Dimensioni, telo);
            mucchio.rotation = Quaternion.Euler(0f, forma.Imbardata, 0f);
            Mobile(mucchio);
            var ostacolo = mucchio.gameObject.AddComponent<NavMeshObstacle>();
            ostacolo.shape = NavMeshObstacleShape.Box;
            ostacolo.size = Vector3.one;
            ostacolo.carving = true;
            ostacolo.carveOnlyStationary = false;
            mucchio.gameObject.SetActive(false);
            return mucchio.gameObject;
        }

        /// <summary>Si muove o si accende a runtime: niente batching statico.</summary>
        static Transform Mobile(Transform pezzo)
        {
            pezzo.gameObject.isStatic = false;
            return pezzo;
        }
    }
}
