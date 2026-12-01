using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le due figure fisse della missione 1, di primitive: ser Anselmo in tonaca nera con il cappello di feltro e il registro
    /// aperto in mano, Nerina con la gonna e il velo delle tintore. Non hanno collider né animazione: il notaio cammina per il
    /// suo <see cref="PersonaggioMissione"/>, Nerina sta ferma sul tetto.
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
            public readonly Material Nero = MaterialiPalestra.TintaUnita("Missione_Nero", new Color(0.09f, 0.08f, 0.08f));
            public readonly Material Pelle = MaterialiPalestra.TintaUnita("Missione_Pelle", MaterialiPalestra.PellePopolani);
            public readonly Material Carta = MaterialiPalestra.TintaUnita("Missione_Carta", MaterialiPalestra.Carta);
            public readonly Material Inchiostro = MaterialiPalestra.TintaUnita("Missione_Inchiostro", MaterialiPalestra.Inchiostro);
            public readonly Material Robbia = MaterialiPalestra.TintaUnita("Missione_Robbia", MaterialiPalestra.Robbia);
            public readonly Material Velo = MaterialiPalestra.TintaUnita("Missione_Velo", MaterialiPalestra.VeloPopolane);
            public readonly Material Legno = MaterialiPalestra.TintaUnita("Missione_Legno", MaterialiPalestra.Legno);
        }

        /// <summary>Notaio in nero, con il registro davanti: si riconosce da lontano fra i popolani colorati.</summary>
        public static Transform Notaio(Transform genitore, Materiali materiali)
        {
            var figura = new GameObject("Ser Anselmo").transform;
            figura.SetParent(genitore, false);
            var tonaca = Capsula("Tonaca", figura, materiali.Nero, DiametroTonaca, AltezzaTonaca, AltezzaNotaio * 0.4f);
            tonaca.localRotation = Quaternion.identity;
            Sfera("Testa", figura, materiali.Pelle, DiametroTesta, AltezzaNotaio * 0.82f);
            Cubo("Tesa", figura, materiali.Nero, DimensioniTesa, AltezzaNotaio * 0.9f);
            Cubo("Cappello", figura, materiali.Nero, DimensioniCappello, AltezzaNotaio * 0.93f);
            Braccio("Braccio destro", figura, materiali.Nero, 0.16f, AltezzaNotaio * 0.56f);
            Braccio("Braccio sinistro", figura, materiali.Nero, -0.16f, AltezzaNotaio * 0.56f);
            var registro = Cubo("Registro", figura, materiali.Carta, DimensioniRegistro, AltezzaNotaio * 0.46f);
            registro.localPosition += new Vector3(0.2f, 0f, 0.16f);
            var inchiostro = Cubo("Inchiostro", figura, materiali.Inchiostro, DimensioniInchiostro, AltezzaNotaio * 0.46f);
            inchiostro.localPosition = registro.localPosition + new Vector3(-0.06f, DimensioniRegistro.y * 0.5f, 0f);
            return figura;
        }

        /// <summary>Nerina: gonna robbia e velo chiaro, la tintora che aspetta sui tetti.</summary>
        public static Transform Nerina(Transform genitore, Materiali materiali)
        {
            var figura = new GameObject("Figura").transform;
            figura.SetParent(genitore, false);
            Primitiva(PrimitiveType.Cylinder, "Gonna", figura, materiali.Robbia,
                new Vector3(DimensioniGonna.x, DimensioniGonna.y / AltezzaCapsula, DimensioniGonna.z),
                Vector3.up * (DimensioniGonna.y * 0.5f));
            Capsula("Busto", figura, materiali.Robbia, 0.44f, 0.7f, AltezzaNerina * 0.69f);
            Sfera("Testa", figura, materiali.Pelle, DiametroTesta, AltezzaNerina * 0.88f);
            Sfera("Velo", figura, materiali.Velo, DiametroTesta + 0.03f, AltezzaNerina * 0.88f);
            Braccio("Braccio destro", figura, materiali.Robbia, 0.15f, AltezzaNerina * 0.62f);
            Braccio("Braccio sinistro", figura, materiali.Robbia, -0.15f, AltezzaNerina * 0.62f);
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

        public static Transform Gentiluomo(Transform genitore, Materiali materiali)
        {
            var figura = new GameObject("Messer Raimondo").transform;
            figura.SetParent(genitore, false);
            Capsula("Veste", figura, materiali.Robbia, 0.5f, 1.2f, AltezzaNotaio * 0.4f);
            Sfera("Testa", figura, materiali.Pelle, DiametroTesta, AltezzaNotaio * 0.82f);
            Cubo("Tesa", figura, materiali.Nero, DimensioniTesa, AltezzaNotaio * 0.9f);
            Cubo("Cappello", figura, materiali.Nero, DimensioniCappello, AltezzaNotaio * 0.93f);
            Braccio("Braccio destro", figura, materiali.Robbia, 0.16f, AltezzaNotaio * 0.56f);
            Braccio("Braccio sinistro", figura, materiali.Robbia, -0.16f, AltezzaNotaio * 0.56f);
            return figura;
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
