using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le figure fisse delle missioni, del costruttore unico del 9.4 (vedi <see cref="FigureInScena"/>): ser Anselmo con il
    /// registro aperto in mano, Nerina, i gentiluomini, la serva, Michelangelo e gli altri ruoli. Non hanno collider né
    /// animazione: chi cammina lo fa per il suo <see cref="PersonaggioMissione"/>.
    /// </summary>
    public static class FigureMissione
    {
        const float DiametroCapsula = 1f;
        const float AltezzaCapsula = 2f;
        const float AltezzaNotaio = 1.8f;
        const float AltezzaNerina = 1.66f;
        const float DiametroTonaca = 0.52f;
        const float AltezzaTonaca = 1.3f;
        const float DiametroTesta = 0.24f;
        const float DiametroBraccio = 0.12f;
        const float LunghezzaBraccio = 0.58f;
        static readonly Vector3 DimensioniCappello = new(0.36f, 0.1f, 0.36f);
        static readonly Vector3 DimensioniTesa = new(0.5f, 0.03f, 0.5f);
        static readonly Vector3 DimensioniRegistro = new(0.26f, 0.05f, 0.18f);
        static readonly Vector3 DimensioniInchiostro = new(0.06f, 0.04f, 0.06f);
        static readonly Vector3 DimensioniGonna = new(0.55f, 0.95f, 0.55f);

        public sealed class Materiali
        {
            public readonly Material Carta = MaterialiPalestra.TintaUnita("Missione_Carta", MaterialiPalestra.Carta);
            public readonly Material Inchiostro = MaterialiPalestra.TintaUnita("Missione_Inchiostro", MaterialiPalestra.Inchiostro);
            public readonly Material Robbia = MaterialiPalestra.TintaUnita("Missione_Robbia", MaterialiPalestra.Robbia);
            public readonly Material Legno = MaterialiPalestra.TintaUnita("Missione_Legno", MaterialiPalestra.Legno);
        }

        /// <summary>Notaio in nero, con il registro in mano: si riconosce da lontano fra i popolani colorati.</summary>
        public static Transform Notaio(Transform genitore, Materiali materiali, RuoloFigura ruolo = RuoloFigura.Notaio, int seme = 0,
            float altezza = 0f)
        {
            var figura = Gentiluomo(genitore, materiali, ruolo, seme, altezza);
            var mano = Trova(figura, "hand_r");
            var punto = mano != null ? figura.InverseTransformPoint(mano.position) : new Vector3(0.2f, 0.9f, 0.16f);
            var registro = Cubo("Registro", figura, materiali.Carta, DimensioniRegistro, 0f);
            registro.localPosition = punto + new Vector3(0f, 0.02f, 0.12f);
            var inchiostro = Cubo("Inchiostro", figura, materiali.Inchiostro, DimensioniInchiostro, 0f);
            inchiostro.localPosition = registro.localPosition + new Vector3(-0.06f, DimensioniRegistro.y * 0.5f, 0f);
            if (mano != null)
            {
                // In mano davvero: col braccio che cammina o gesticola il registro va con lui.
                registro.SetParent(mano, true);
                inchiostro.SetParent(mano, true);
            }
            return figura;
        }

        /// <summary>Nerina (o la serva): gonna e velo delle tintore, la figura che aspetta sui tetti.</summary>
        public static Transform Nerina(Transform genitore, Materiali materiali, RuoloFigura ruolo = RuoloFigura.Nerina, int seme = 0,
            float altezza = 0f) => FigureInScena.Metti(genitore, ruolo, seme, altezza);

        /// <summary>
        /// Dà alla figura il suo <see cref="AnimaPersonaggio"/> con l'id con cui la chiamano i dialoghi ("nerina", "bice",
        /// "michelangelo"...): chi parla fa Parla, chi ascolta sta in Idle.
        /// </summary>
        public static Transform Animato(Transform figura, string id, RegistaDialoghi regista,
            PersonaggioMissione personaggio = null, Cantastorie cantastorie = null)
        {
            var animatore = FigureInScena.Animatore(figura);
            if (animatore == null) return figura;
            if (!figura.TryGetComponent<AnimaPersonaggio>(out var anima)) anima = figura.gameObject.AddComponent<AnimaPersonaggio>();
            anima.Imposta(animatore, regista, id, personaggio, cantastorie);
            return figura;
        }

        public static Transform Capsula(string nome, Transform genitore, Material materiale, float diametro, float altezza, float quota)
        {
            var scala = new Vector3(diametro / DiametroCapsula, altezza / AltezzaCapsula, diametro / DiametroCapsula);
            return Primitiva(PrimitiveType.Capsule, nome, genitore, materiale, scala, Vector3.up * quota);
        }

        public static Transform Sfera(string nome, Transform genitore, Material materiale, float diametro, float quota) =>
            Primitiva(PrimitiveType.Sphere, nome, genitore, materiale, Vector3.one * diametro, Vector3.up * quota);

        public static Transform Cubo(string nome, Transform genitore, Material materiale, Vector3 dimensioni, float quota) =>
            Primitiva(PrimitiveType.Cube, nome, genitore, materiale, dimensioni, Vector3.up * quota);

        public static Transform Gentiluomo(Transform genitore, Materiali materiali, RuoloFigura ruolo = RuoloFigura.Gentiluomo, int seme = 0,
            float altezza = 0f) => FigureInScena.Metti(genitore, ruolo, seme, altezza);

        static Transform Trova(Transform radice, string nome)
        {
            foreach (var t in radice.GetComponentsInChildren<Transform>(true))
                if (t.name == nome) return t;
            return null;
        }

        static Transform Braccio(string nome, Transform genitore, Material materiale, float lato, float quota)
        {
            var braccio = Primitiva(PrimitiveType.Capsule, nome, genitore, materiale,
                new Vector3(DiametroBraccio, LunghezzaBraccio / AltezzaCapsula, DiametroBraccio), new Vector3(lato, quota, 0f));
            braccio.localRotation = Quaternion.Euler(0f, 0f, lato > 0f ? -12f : 12f);
            return braccio;
        }

        static Transform Primitiva(PrimitiveType tipo, string nome, Transform genitore, Material materiale, Vector3 scala, Vector3 posizione)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            var pezzo = go.transform;
            pezzo.SetParent(genitore, false);
            pezzo.localScale = scala;
            pezzo.localPosition = posizione;
            return pezzo;
        }
    }
}
