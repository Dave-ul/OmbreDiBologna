using System;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le armi visibili delle figure (passo B): l'elsa e la lama di ferro sono figlie dell'osso della mano destra
    /// (<see cref="ManoFigura.Attacca"/>), quindi seguono lo scheletro animato. Lucio ha pugnale e spada (una accesa
    /// alla volta); le guardie una spada sola, più lunga.
    /// </summary>
    public static class ArmiCombattimento
    {
        const string NomeFigura = "Figura";
        const string NomePugnale = "Pugnale";
        const string NomeSpada = "Spada";
        const string NomeElsa = "Elsa";
        const string NomeLama = "Lama";
        const float LamaPugnale = 0.28f;
        const float LamaSpada = 0.62f;
        const float LamaGuardia = 0.75f;
        const float SpessorePugnale = 0.03f;
        const float SpessoreSpada = 0.045f;
        const float SpessoreGuardia = 0.05f;
        static readonly Vector3 DimensioniElsa = new(0.14f, 0.03f, 0.03f);

        /// <summary>Arma impugnata: un figlio vuoto con l'elsa e la lama lungo +Z, attaccato alla mano destra.</summary>
        public static GameObject CreaArma(string nome, Transform figura, float lunghezza, float spessore, Material ferro, Material elsa)
        {
            var arma = new GameObject(nome).transform;
            Cubo(NomeElsa, arma, Vector3.zero, DimensioniElsa, elsa);
            Cubo(NomeLama, arma, Vector3.forward * (lunghezza * 0.5f), new Vector3(spessore, spessore, lunghezza), ferro);
            if (!ManoFigura.Attacca(arma, figura))
                Debug.LogWarning($"{nome}: la figura non ha la mano destra ({ManoFigura.NomeOssoMano}).");
            return arma.gameObject;
        }

        /// <summary>Pugnale e spada di Lucio, con l'aspetto che accende l'arma in mano.</summary>
        public static void ArmaLucio(ControlloreLucio lucio, CombattimentoLucio combattimento, ConfigMovimento movimento,
            ConfigOccultamento occultamento, Material ferro, Material elsa)
        {
            var figura = lucio.transform.Find(NomeFigura) ?? throw new InvalidOperationException("Lucio senza figura");
            var pugnale = CreaArma(NomePugnale, figura, LamaPugnale, SpessorePugnale, ferro, elsa);
            var spada = CreaArma(NomeSpada, figura, LamaSpada, SpessoreSpada, ferro, elsa);
            spada.SetActive(false);
            figura.gameObject.AddComponent<AspettoCombattimento>().ImpostaLucio(combattimento, pugnale, spada);
            // Le armi sono nuove: le parti da scurire vanno rifatte, armi comprese.
            figura.GetComponent<AspettoOccultamento>().Imposta(lucio, occultamento, figura.GetComponentsInChildren<Renderer>(true));
            LivelliFisici.ImpostaRicorsivo(pugnale, lucio.gameObject.layer);
            LivelliFisici.ImpostaRicorsivo(spada, lucio.gameObject.layer);
        }

        /// <summary>La spada di una guardia, attaccata alla mano destra.</summary>
        public static void ArmaGuardia(Guardia guardia, Transform figura, ConfigGuardie config, Material ferro, Material elsa) =>
            CreaArma(NomeSpada, figura, LamaGuardia, SpessoreGuardia, ferro, elsa);

        static void Cubo(string nome, Transform genitore, Vector3 posizione, Vector3 dimensioni, Material materiale)
        {
            var cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubo.name = nome;
            UnityEngine.Object.DestroyImmediate(cubo.GetComponent<Collider>());
            cubo.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            cubo.transform.SetParent(genitore, false);
            cubo.transform.localPosition = posizione;
            cubo.transform.localScale = dimensioni;
        }
    }
}
