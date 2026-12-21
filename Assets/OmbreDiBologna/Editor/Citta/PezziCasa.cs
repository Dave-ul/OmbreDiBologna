using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Pezzi posati nello spazio locale di una casa: blocchi, mesh e appigli con la loro cornice.</summary>
    public static class PezziCasa
    {
        /// <summary>Blocco di dimensioni date centrato in <paramref name="centro"/>; senza collider se non è solido.</summary>
        public static Transform Blocco(string nome, Transform casa, Vector3 centro, Vector3 dimensioni, Material materiale, bool solido)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            go.isStatic = true;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            if (!solido) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(casa, false);
            go.transform.localPosition = centro;
            go.transform.localScale = dimensioni;
            return go.transform;
        }

        /// <summary>Oggetto con una mesh dell'archivio; il collider, se c'è, è convesso.</summary>
        public static Transform ConMesh(string nome, Transform casa, Vector3 posizione, Mesh mesh, Material materiale, bool solido)
        {
            var go = new GameObject(nome) { isStatic = true };
            go.transform.SetParent(casa, false);
            go.transform.localPosition = posizione;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = materiale;
            if (solido)
            {
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = true;
            }
            return go.transform;
        }

        /// <summary>
        /// Appiglio con le mani sul bordo in <paramref name="bordo"/> e il muro alle spalle, girato di
        /// <paramref name="imbardata"/> gradi rispetto alla facciata. Se c'è un materiale, sotto il bordo sporge
        /// una cornice senza collider larga quanto l'appiglio.
        /// </summary>
        public static void Appiglio(string nome, Transform casa, Vector3 bordo, float imbardata, float larghezza, bool sommita,
            ConfigCitta config, Material cornice = null, bool dettaglio = false)
        {
            var presa = new GameObject(nome) { isStatic = true }.transform;
            presa.SetParent(casa, false);
            presa.SetLocalPositionAndRotation(bordo, Quaternion.Euler(0f, imbardata, 0f));
            presa.gameObject.AddComponent<Appiglio>().Imposta(larghezza, sommita);
            if (cornice == null) return;
            var sporgenza = config.SporgenzaCornice;
            var spessore = config.SpessoreCornice;
            var blocco = Blocco("Cornice", presa, new Vector3(0f, -spessore * 0.5f, -sporgenza * 0.5f),
                new Vector3(larghezza, spessore, sporgenza), cornice, false);
            if (!dettaglio) return;
            blocco.gameObject.AddComponent<AspettoPezzo>().Dettaglio = true;
            var livello = LayerMask.NameToLayer(LivelliGioco.Dettagli);
            if (livello >= 0) blocco.gameObject.layer = livello;
            blocco.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
