using System;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Braccio e armi visibili delle figure: il perno della spalla destra che, con <see cref="OssaDaPerni"/>, guida il
    /// braccio vero, più l'elsa e la lama di ferro impugnate nella mano. Lucio ha pugnale e spada (una accesa alla volta);
    /// le guardie una spada sola, più lunga.
    /// </summary>
    public static class ArmiCombattimento
    {
        const string NomeFigura = "Figura";
        const string NomeBraccio = "Braccio";
        const string NomePugnale = "Pugnale";
        const string NomeSpada = "Spada";
        const string NomeElsa = "Elsa";
        const string NomeLama = "Lama";
        const string NomeMano = "Mano";
        /// <summary>La spalla sta a questa quota dell'altezza della figura, se manca il perno.</summary>
        const float QuotaSpalla = 0.78f;
        /// <summary>Tanto verso destra, in frazioni del raggio, se manca il perno.</summary>
        const float SpallaVersoDestra = 0.85f;
        const float SpallaAvanti = 0.05f;
        /// <summary>Lunghezza del braccio in frazioni dell'altezza, se manca lo scheletro.</summary>
        const float LunghezzaBraccioRelativa = 0.34f;
        const float LamaPugnale = 0.28f;
        const float LamaSpada = 0.62f;
        const float LamaGuardia = 0.75f;
        const float SpessorePugnale = 0.03f;
        const float SpessoreSpada = 0.045f;
        const float SpessoreGuardia = 0.05f;
        static readonly Vector3 DimensioniElsa = new(0.14f, 0.03f, 0.03f);

        /// <summary>Figlio vuoto "Braccio" (il perno della spalla destra) con la "Mano" in fondo.</summary>
        public static Transform CreaBraccio(Transform figura, float raggio, float altezza)
        {
            var spalla = figura.Find("Spalla destra");
            Transform braccio;
            if (spalla != null)
            {
                braccio = spalla;
                braccio.name = NomeBraccio;
            }
            else
            {
                braccio = new GameObject(NomeBraccio).transform;
                braccio.SetParent(figura, false);
                braccio.localPosition = new Vector3(raggio * SpallaVersoDestra, altezza * QuotaSpalla, SpallaAvanti);
            }
            var upperarm = Cerca(figura, "upperarm_r");
            var lowerarm = Cerca(figura, "lowerarm_r");
            var polso = Cerca(figura, "hand_r");
            var lunghezza = upperarm != null && polso != null
                ? Vector3.Distance(figura.InverseTransformPoint(upperarm.position), figura.InverseTransformPoint(polso.position))
                : altezza * LunghezzaBraccioRelativa;
            if (lunghezza < 0.05f) lunghezza = altezza * LunghezzaBraccioRelativa;
            if (spalla != null && lowerarm != null && figura.TryGetComponent<OssaDaPerni>(out var guida))
            {
                // L'avambraccio dritto: un perno figlio di Braccio, così il gomito non resta piegato di 12 gradi.
                var avambraccio = new GameObject("Avambraccio").transform;
                avambraccio.SetParent(braccio, false);
                avambraccio.localPosition = braccio.InverseTransformPoint(lowerarm.position);
                avambraccio.localRotation = Quaternion.identity;
                avambraccio.localScale = Vector3.one;
                guida.Aggiungi(avambraccio, lowerarm);
            }
            var mano = new GameObject(NomeMano).transform;
            mano.SetParent(braccio, false);
            mano.localPosition = Vector3.down * lunghezza;
            mano.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return braccio;
        }

        /// <summary>Arma impugnata: un figlio vuoto con l'elsa sulla mano e la lama lungo +Z.</summary>
        public static GameObject CreaArma(string nome, Transform braccio, float lunghezza, float spessore, Material ferro, Material elsa)
        {
            var supporto = braccio.Find(NomeMano) ?? braccio;
            var arma = new GameObject(nome).transform;
            arma.SetParent(supporto, false);
            Cubo(NomeElsa, arma, Vector3.zero, DimensioniElsa, elsa);
            Cubo(NomeLama, arma, Vector3.forward * (lunghezza * 0.5f), new Vector3(spessore, spessore, lunghezza), ferro);
            return arma.gameObject;
        }

        /// <summary>Braccio, pugnale e spada di Lucio, con l'aspetto che accende l'arma in mano e le scurisce coi nascondigli.</summary>
        public static void ArmaLucio(ControlloreLucio lucio, CombattimentoLucio combattimento, ConfigMovimento movimento,
            ConfigOccultamento occultamento, Material ferro, Material elsa)
        {
            var figura = lucio.transform.Find(NomeFigura) ?? throw new InvalidOperationException("Lucio senza figura");
            var braccio = CreaBraccio(figura, movimento.Raggio, movimento.AltezzaInPiedi);
            var pugnale = CreaArma(NomePugnale, braccio, LamaPugnale, SpessorePugnale, ferro, elsa);
            var spada = CreaArma(NomeSpada, braccio, LamaSpada, SpessoreSpada, ferro, elsa);
            spada.SetActive(false);
            figura.gameObject.AddComponent<AspettoCombattimento>().ImpostaLucio(combattimento, braccio, pugnale, spada);
            // Le armi sono nuove: le parti da scurire vanno rifatte, armi comprese.
            figura.GetComponent<AspettoOccultamento>().Imposta(lucio, occultamento, figura.GetComponentsInChildren<Renderer>(true));
            LivelliFisici.ImpostaRicorsivo(braccio.gameObject, lucio.gameObject.layer);
        }

        /// <summary>Braccio e spada di una guardia, con l'aspetto che la sdraia quando è abbattuta.</summary>
        public static void ArmaGuardia(Guardia guardia, Transform figura, ConfigGuardie config, Material ferro, Material elsa)
        {
            var braccio = CreaBraccio(figura, config.Raggio, config.Altezza);
            CreaArma(NomeSpada, braccio, LamaGuardia, SpessoreGuardia, ferro, elsa);
            figura.gameObject.AddComponent<AspettoCombattimento>().ImpostaGuardia(guardia, braccio, config.Raggio);
        }

        static Transform Cerca(Transform radice, string nome)
        {
            foreach (var t in radice.GetComponentsInChildren<Transform>(true))
                if (t.name == nome) return t;
            return null;
        }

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
