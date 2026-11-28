using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Blocchi grigi, gruppi e colonne di pioli della Palestra, condivisi dai costruttori.</summary>
    public static class BlocchiPalestra
    {
        const float PrimoPiolo = 2.4f;
        const float PassoPioli = 1.2f;
        const float LarghezzaPiolo = 1f;
        const float SporgenzaPiolo = 0.15f;
        const float SpessorePiolo = 0.12f;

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

        /// <summary>Pioli in colonna su una faccia (in <paramref name="faccia"/>, quota zero, normale <paramref name="fuori"/>), l'ultimo in cima con sommità.</summary>
        public static void Pioli(Transform genitore, Vector3 faccia, Vector3 fuori, float cima, Material legno)
        {
            var pioli = Gruppo("Pioli", genitore);
            var i = 0;
            for (var quota = PrimoPiolo; quota < cima - PassoPioli * 0.5f; quota += PassoPioli)
                Piolo($"Piolo {i++}", pioli, faccia, fuori, quota, false, legno);
            Piolo("Cornice in cima", pioli, faccia, fuori, cima, true, legno);
        }

        static void Piolo(string nome, Transform genitore, Vector3 faccia, Vector3 fuori, float quota, bool sommita, Material legno)
        {
            var presa = Gruppo(nome, genitore);
            var bordo = faccia + Vector3.up * quota;
            presa.SetPositionAndRotation(bordo + fuori * SporgenzaPiolo, Quaternion.LookRotation(fuori));
            presa.gameObject.isStatic = true;
            presa.gameObject.AddComponent<Appiglio>().Imposta(LarghezzaPiolo, sommita);
            var centro = bordo + fuori * (SporgenzaPiolo * 0.5f) + Vector3.down * (SpessorePiolo * 0.5f);
            // Gli assi locali dell'appiglio: X lungo il bordo, Z fuori dal muro.
            Decoro("Bordo", presa, centro, new Vector3(LarghezzaPiolo, SpessorePiolo, SporgenzaPiolo), legno);
        }
    }
}
