using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Blocchi grigi e gruppi della Palestra, condivisi dai costruttori.</summary>
    public static class BlocchiPalestra
    {
        public static Transform Gruppo(string nome, Transform genitore)
        {
            var gruppo = new GameObject(nome).transform;
            gruppo.SetParent(genitore, false);
            return gruppo;
        }

        /// <summary>Blocco con la base sul pavimento in <paramref name="piede"/>.</summary>
        public static Transform Appoggiato(string nome, Transform genitore, Vector3 piede, Vector3 dimensioni, Material materiale) =>
            Blocco(nome, genitore, piede + Vector3.up * (dimensioni.y * 0.5f), dimensioni, materiale);

        public static Transform Blocco(string nome, Transform genitore, Vector3 centro, Vector3 dimensioni, Material materiale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            go.isStatic = true;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.position = centro;
            go.transform.localScale = dimensioni;
            return go.transform;
        }

        /// <summary>Blocco solo da vedere, senza collider.</summary>
        public static Transform Decoro(string nome, Transform genitore, Vector3 centro, Vector3 dimensioni, Material materiale)
        {
            var blocco = Blocco(nome, genitore, centro, dimensioni, materiale);
            Object.DestroyImmediate(blocco.GetComponent<Collider>());
            return blocco;
        }
    }
}
