using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Pezzi posati sulla pianta (x est, y nord, che nella scena diventa z) e girati lungo una direzione: scatole, acqua,
    /// scale a pioli, appigli e punti di tuffo. Il genitore sta nell'origine senza rotazione, quindi locale e mondo coincidono.
    /// </summary>
    public static class PezziOrientati
    {
        public static Vector3 In3D(Vector2 punto, float quota) => new(punto.x, quota, punto.y);

        /// <summary>Rotazione che porta l'asse Z locale lungo la direzione sulla pianta.</summary>
        public static Quaternion Lungo(Vector2 direzione) => Quaternion.LookRotation(new Vector3(direzione.x, 0f, direzione.y), Vector3.up);

        /// <summary>Imbardata in gradi di una direzione sulla pianta, come quella degli appigli.</summary>
        public static float Imbardata(Vector2 direzione) => Mathf.Atan2(direzione.x, direzione.y) * Mathf.Rad2Deg;

        /// <summary>Scatola centrata sulla pianta in <paramref name="centro"/>, tra due quote, lunga lungo <paramref name="lungo"/>.</summary>
        public static Transform Scatola(string nome, Transform genitore, Vector2 centro, Vector2 lungo, float lunghezza, float larghezza,
            float da, float a, Material materiale, bool solido)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            go.isStatic = true;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            if (!solido) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(genitore, false);
            go.transform.SetPositionAndRotation(In3D(centro, (da + a) * 0.5f), Lungo(lungo));
            go.transform.localScale = new Vector3(larghezza, a - da, lunghezza);
            return go.transform;
        }

        /// <summary>Scatola tra due punti sulla pianta, larga <paramref name="larghezza"/>, allungata di <paramref name="allungo"/> per capo.</summary>
        public static Transform Tra(string nome, Transform genitore, Vector2 a, Vector2 b, float larghezza, float da, float aQuota,
            Material materiale, bool solido, float allungo = 0f)
        {
            var lungo = (b - a).normalized;
            return Scatola(nome, genitore, (a + b) * 0.5f, lungo, Vector2.Distance(a, b) + 2f * allungo, larghezza, da, aQuota, materiale, solido);
        }

        /// <summary>Collider senza niente da vedere: per la barriera ai bordi della città.</summary>
        public static void Invisibile(string nome, Transform genitore, Vector2 a, Vector2 b, float spessore, float altezza)
        {
            var go = new GameObject(nome) { isStatic = true };
            go.transform.SetParent(genitore, false);
            go.transform.SetPositionAndRotation(In3D((a + b) * 0.5f, altezza * 0.5f), Lungo((b - a).normalized));
            go.AddComponent<BoxCollider>().size = new Vector3(spessore, altezza, Vector2.Distance(a, b) + spessore);
        }

        /// <summary>Acqua tra fondo e superficie: si vede, non ha collider e ha il componente <see cref="Acqua"/>.</summary>
        public static void Specchio(string nome, Transform genitore, Vector2 centro, Vector2 lungo, float lunghezza, float larghezza,
            float fondo, float superficie, Material materiale, bool nasconde)
        {
            var acqua = Scatola(nome, genitore, centro, lungo, lunghezza, larghezza, fondo, superficie, materiale, false);
            acqua.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            acqua.gameObject.AddComponent<Acqua>().Imposta(nasconde);
        }

        /// <summary>
        /// Appiglio con le mani sul bordo, sporgente di una cornice dalla faccia in <paramref name="faccia"/> con normale
        /// <paramref name="fuori"/> sulla pianta.
        /// </summary>
        public static void Presa(string nome, Transform genitore, Vector2 faccia, Vector2 fuori, float quota, float larghezza, bool sommita,
            ConfigCitta citta, Material cornice = null)
        {
            if (larghezza <= 0f) return;
            PezziCasa.Appiglio(nome, genitore, In3D(faccia + fuori * citta.SporgenzaCornice, quota), Imbardata(fuori), larghezza, sommita,
                citta, cornice);
        }

        /// <summary>Scala a pioli su una faccia, dal primo piolo alla cima; l'ultimo ha la sommità per salire sopra.</summary>
        public static void Pioli(string nome, Transform genitore, Vector2 faccia, Vector2 fuori, float primo, float passo, float cima,
            float larghezza, ConfigCitta citta, Material legno)
        {
            var scala = new GameObject(nome) { isStatic = true }.transform;
            scala.SetParent(genitore, false);
            var i = 0;
            for (var quota = primo; quota < cima - passo * 0.5f; quota += passo)
                Presa($"Piolo {i++}", scala, faccia, fuori, quota, larghezza, false, citta, legno);
            Presa("Cima", scala, faccia, fuori, cima, larghezza, true, citta, legno);
        }

        /// <summary>Punto di tuffo: piedi in partenza, salto verso <paramref name="avanti"/>, entrata nell'acqua al bersaglio.</summary>
        public static void Tuffo(string nome, Transform genitore, Vector3 partenza, Vector2 avanti, Vector3 bersaglio)
        {
            var punto = new GameObject(nome).transform;
            punto.SetParent(genitore, false);
            punto.SetPositionAndRotation(partenza, Lungo(avanti));
            var arrivo = new GameObject("Bersaglio").transform;
            arrivo.SetParent(punto, false);
            arrivo.position = bersaglio;
            punto.gameObject.AddComponent<PuntoTuffo>().Imposta(arrivo);
        }
    }
}
