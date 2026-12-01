using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Popolano della folla: collider a capsula e NavMeshAgent, figura di primitive con spalle e anche come perni per l'andatura. Gli
    /// uomini hanno calze e berretta, le donne la gonna lunga e il velo; le vesti hanno i colori delle tinture.
    /// </summary>
    public static class CostruttorePopolano
    {
        const float DiametroPrimitivaUnity = 1f;
        const float AltezzaPrimitivaUnity = 2f;

        // Proporzioni del corpo in frazioni dell'altezza.
        const float QuotaAnche = 0.48f;
        const float QuotaSpalle = 0.81f;
        const float QuotaBusto = 0.65f;
        const float AltezzaBusto = 0.4f;
        const float QuotaTesta = 0.92f;
        const float LunghezzaBraccio = 0.37f;
        const float AltezzaGonna = 0.52f;
        /// <summary>La berretta sta sulla testa, poco sotto la sommità (frazione del diametro della testa).</summary>
        const float BerrettaSullaTesta = 0.4f;

        // Misure in metri.
        const float LarghezzaBusto = 0.44f;
        const float SpessoreBusto = 0.34f;
        const float DiametroTesta = 0.22f;
        const float DiametroGamba = 0.14f;
        const float DiametroBraccio = 0.11f;
        const float ScostamentoAnche = 0.1f;
        const float ScostamentoSpalle = 0.25f;
        const float DiametroGonna = 0.5f;
        const float DiametroVelo = 0.25f;
        static readonly Vector3 DimensioniBerretta = new(0.22f, 0.07f, 0.24f);
        static readonly Vector3 ScostamentoVelo = new(0f, 0.02f, -0.04f);

        public sealed class Materiali
        {
            public readonly Material[] Vesti =
                MaterialiPalestra.VestiPopolani.Select((c, i) => MaterialiPalestra.TintaUnita($"Popolano_Veste_{i}", c)).ToArray();
            public readonly Material[] Berrette =
                MaterialiPalestra.BerrettePopolani.Select((c, i) => MaterialiPalestra.TintaUnita($"Popolano_Berretta_{i}", c)).ToArray();
            public readonly Material Calze = MaterialiPalestra.TintaUnita("Popolano_Calze", MaterialiPalestra.CalzePopolani);
            public readonly Material Pelle = MaterialiPalestra.TintaUnita("Popolano_Pelle", MaterialiPalestra.PellePopolani);
            public readonly Material Velo = MaterialiPalestra.TintaUnita("Popolano_Velo", MaterialiPalestra.VeloPopolane);
        }

        /// <summary>Come appare un popolano: altezza, gonna e velo o calze e berretta, colori, fase del passo.</summary>
        public readonly struct Aspetto
        {
            public readonly float Altezza;
            public readonly bool Donna;
            public readonly int Veste;
            public readonly int Berretta;
            public readonly float Fase;

            public Aspetto(float altezza, bool donna, int veste, int berretta, float fase)
            {
                Altezza = altezza;
                Donna = donna;
                Veste = veste;
                Berretta = berretta;
                Fase = fase;
            }
        }

        public static Popolano Crea(string nome, Transform genitore, Vector3 piedi, float imbardata, in Aspetto aspetto, ConfigFolla config,
            Materiali materiali, int livello)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            go.transform.SetPositionAndRotation(piedi, Quaternion.Euler(0f, imbardata, 0f));
            var collider = go.AddComponent<CapsuleCollider>();
            collider.radius = config.Raggio;
            collider.height = aspetto.Altezza;
            collider.center = Vector3.up * (aspetto.Altezza * 0.5f);
            var agente = go.AddComponent<NavMeshAgent>();
            Popolano.AdattaAgente(agente, config, aspetto.Altezza);
            // Spento nella scena: si accende nello Start, dopo la NavMeshSurface (vedi AgenteNavMesh).
            agente.enabled = false;
            var popolano = go.AddComponent<Popolano>();
            var perni = CreaFigura(go.transform, aspetto, materiali);
            popolano.Imposta(config, perni.Figura, perni.SpallaSinistra, perni.SpallaDestra, perni.AncaSinistra, perni.AncaDestra, aspetto.Fase);
            LivelliFisici.ImpostaRicorsivo(go, livello);
            return popolano;
        }

        /// <summary>La figura con i perni di spalle e anche, per chi la anima.</summary>
        public readonly struct Perni
        {
            public readonly Transform Figura, SpallaSinistra, SpallaDestra, AncaSinistra, AncaDestra;

            public Perni(Transform figura, Transform spallaSinistra, Transform spallaDestra, Transform ancaSinistra, Transform ancaDestra)
            {
                Figura = figura;
                SpallaSinistra = spallaSinistra;
                SpallaDestra = spallaDestra;
                AncaSinistra = ancaSinistra;
                AncaDestra = ancaDestra;
            }
        }

        /// <summary>Solo la figura di primitive, figlia di <paramref name="genitore"/>, senza collider né NavMeshAgent (il cantastorie).</summary>
        public static Perni CreaFigura(Transform genitore, in Aspetto aspetto, Materiali materiali)
        {
            var figura = new GameObject("Figura").transform;
            figura.SetParent(genitore, false);
            var veste = materiali.Vesti[aspetto.Veste % materiali.Vesti.Length];
            CreaBustoETesta(figura, aspetto, veste, materiali);
            var gambe = aspetto.Donna ? veste : materiali.Calze;
            var ancaSinistra = Arto("Anca sinistra", "Gamba", figura, -ScostamentoAnche, QuotaAnche * aspetto.Altezza, DiametroGamba,
                QuotaAnche * aspetto.Altezza, gambe);
            var ancaDestra = Arto("Anca destra", "Gamba", figura, ScostamentoAnche, QuotaAnche * aspetto.Altezza, DiametroGamba,
                QuotaAnche * aspetto.Altezza, gambe);
            var spallaSinistra = Arto("Spalla sinistra", "Braccio", figura, -ScostamentoSpalle, QuotaSpalle * aspetto.Altezza, DiametroBraccio,
                LunghezzaBraccio * aspetto.Altezza, veste);
            var spallaDestra = Arto("Spalla destra", "Braccio", figura, ScostamentoSpalle, QuotaSpalle * aspetto.Altezza, DiametroBraccio,
                LunghezzaBraccio * aspetto.Altezza, veste);
            return new Perni(figura, spallaSinistra, spallaDestra, ancaSinistra, ancaDestra);
        }

        static void CreaBustoETesta(Transform figura, in Aspetto aspetto, Material veste, Materiali materiali)
        {
            var h = aspetto.Altezza;
            var busto = Primitiva(PrimitiveType.Capsule, "Busto", figura, veste);
            busto.localScale = new Vector3(LarghezzaBusto / DiametroPrimitivaUnity, AltezzaBusto * h / AltezzaPrimitivaUnity,
                SpessoreBusto / DiametroPrimitivaUnity);
            busto.localPosition = Vector3.up * (QuotaBusto * h);
            var testa = Primitiva(PrimitiveType.Sphere, "Testa", figura, materiali.Pelle);
            testa.localScale = Vector3.one * (DiametroTesta / DiametroPrimitivaUnity);
            testa.localPosition = Vector3.up * (QuotaTesta * h);
            if (aspetto.Donna)
            {
                var velo = Primitiva(PrimitiveType.Sphere, "Velo", figura, materiali.Velo);
                velo.localScale = Vector3.one * (DiametroVelo / DiametroPrimitivaUnity);
                velo.localPosition = testa.localPosition + ScostamentoVelo;
                var gonna = Primitiva(PrimitiveType.Cylinder, "Gonna", figura, veste);
                var larghezzaGonna = DiametroGonna / DiametroPrimitivaUnity;
                gonna.localScale = new Vector3(larghezzaGonna, AltezzaGonna * h / AltezzaPrimitivaUnity, larghezzaGonna);
                gonna.localPosition = Vector3.up * (AltezzaGonna * h * 0.5f);
                return;
            }
            var berretta = Primitiva(PrimitiveType.Cube, "Berretta", figura, materiali.Berrette[aspetto.Berretta % materiali.Berrette.Length]);
            berretta.localScale = DimensioniBerretta;
            berretta.localPosition = testa.localPosition + Vector3.up * (DiametroTesta * BerrettaSullaTesta);
        }

        /// <summary>Perno alla spalla o all'anca con l'arto che pende verso il basso, lungo <paramref name="lunghezza"/>.</summary>
        static Transform Arto(string nomePerno, string nomeArto, Transform figura, float lato, float quota, float diametro, float lunghezza,
            Material materiale)
        {
            var perno = new GameObject(nomePerno).transform;
            perno.SetParent(figura, false);
            perno.localPosition = new Vector3(lato, quota, 0f);
            var arto = Primitiva(PrimitiveType.Capsule, nomeArto, perno, materiale);
            var larghezza = diametro / DiametroPrimitivaUnity;
            arto.localScale = new Vector3(larghezza, lunghezza / AltezzaPrimitivaUnity, larghezza);
            arto.localPosition = Vector3.down * (lunghezza * 0.5f);
            return perno;
        }

        static Transform Primitiva(PrimitiveType tipo, string nome, Transform genitore, Material materiale)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            return go.transform;
        }
    }
}
