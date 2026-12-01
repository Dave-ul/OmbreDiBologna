using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Guardia dell'Ordine: tabarro grigio e cappello di feltro, braccio con la spada, NavMeshAgent, collider e barra del
    /// sospetto sopra la testa.
    /// </summary>
    public static class CostruttoreGuardia
    {
        const float DiametroCapsulaUnity = 1f;
        const float AltezzaCapsulaUnity = 2f;
        static readonly Vector3 DimensioniCappello = new(0.42f, 0.14f, 0.46f);
        static readonly Vector3 DimensioniFibbia = new(0.12f, 0.12f, 0.06f);
        const float QuotaFibbiaSullAltezza = 0.72f;
        /// <summary>Lo sfondo sta appena dietro il riempimento, visto dalla telecamera.</summary>
        const float DistaccoSfondo = 0.005f;

        public sealed class Materiali
        {
            public readonly Material Tabarro = MaterialiPalestra.TintaUnita("Guardia_Tabarro", MaterialiPalestra.Tabarro);
            public readonly Material Feltro = MaterialiPalestra.TintaUnita("Guardia_Feltro", MaterialiPalestra.Feltro);
            public readonly Material Fibbia = MaterialiPalestra.TintaUnita("Guardia_Fibbia", MaterialiPalestra.Ocra);
            public readonly Material Ferro = MaterialiPalestra.TintaUnita("Arma_Ferro", MaterialiPalestra.Ferro);
            public readonly Material Elsa = MaterialiPalestra.TintaUnita("Arma_Elsa", MaterialiPalestra.Legno);
            public readonly Material SfondoBarra;
            public readonly Material Barra;

            public Materiali(ConfigGuardie config)
            {
                SfondoBarra = MaterialiPalestra.NonIlluminato("Guardia_SfondoBarra", config.SfondoBarra);
                Barra = MaterialiPalestra.NonIlluminato("Guardia_Barra", Color.white);
            }
        }

        public static Guardia Crea(string nome, Transform genitore, TappaRonda[] tappe, ConfigGuardie config,
            ConfigCombattimento combattimento, Materiali materiali, ControlloreLucio lucio, LayerMask ostacoli, int livello, int seme,
            ConfigAttrezzi attrezzi = null)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            var prima = tappe[0];
            go.transform.SetPositionAndRotation(prima.Posizione, Quaternion.Euler(0f, prima.Orienta ? prima.Imbardata : 0f, 0f));
            var collider = go.AddComponent<CapsuleCollider>();
            collider.radius = config.Raggio;
            collider.height = config.Altezza;
            collider.center = Vector3.up * (config.Altezza * 0.5f);
            var agente = go.AddComponent<NavMeshAgent>();
            Guardia.AdattaAgente(agente, config);
            // Spento nella scena: l'agente nativo deve nascere nello Start, quando la NavMeshSurface ha già i dati
            // (altrimenti nella build "Failed to create agent because there is no valid NavMesh", vedi AgenteNavMesh).
            agente.enabled = false;
            var guardia = go.AddComponent<Guardia>();
            guardia.Imposta(config, tappe, lucio, ostacoli, seme);
            guardia.ImpostaCombattimento(combattimento);
            guardia.ImpostaAttrezzi(attrezzi);
            var figura = CreaFigura(go.transform, config, materiali);
            ArmiCombattimento.ArmaGuardia(guardia, figura, config, materiali.Ferro, materiali.Elsa);
            CreaBarra(go.transform, guardia, config, materiali);
            LivelliFisici.ImpostaRicorsivo(go, livello);
            return guardia;
        }

        static Transform CreaFigura(Transform guardia, ConfigGuardie config, Materiali materiali)
        {
            var figura = new GameObject("Figura").transform;
            figura.SetParent(guardia, false);
            var diametro = config.Raggio * 2f / DiametroCapsulaUnity;
            var corpo = Primitiva(PrimitiveType.Capsule, "Tabarro", figura, materiali.Tabarro);
            corpo.localScale = new Vector3(diametro, config.Altezza / AltezzaCapsulaUnity, diametro);
            corpo.localPosition = Vector3.up * (config.Altezza * 0.5f);
            var cappello = Primitiva(PrimitiveType.Cube, "Cappello", figura, materiali.Feltro);
            cappello.localScale = DimensioniCappello;
            cappello.localPosition = Vector3.up * (config.Altezza + DimensioniCappello.y * 0.5f);
            var fibbia = Primitiva(PrimitiveType.Cube, "Fibbia", figura, materiali.Fibbia);
            fibbia.localScale = DimensioniFibbia;
            fibbia.localPosition = new Vector3(0f, config.Altezza * QuotaFibbiaSullAltezza, config.Raggio);
            return figura;
        }

        static void CreaBarra(Transform guardia, Guardia logica, ConfigGuardie config, Materiali materiali)
        {
            var barra = new GameObject("Barra del sospetto").transform;
            barra.SetParent(guardia, false);
            barra.localPosition = Vector3.up * config.AltezzaBarra;
            var sfondo = Primitiva(PrimitiveType.Quad, "Sfondo", barra, materiali.SfondoBarra);
            sfondo.localScale = new Vector3(config.DimensioniBarra.x, config.DimensioniBarra.y, 1f);
            sfondo.localPosition = Vector3.forward * DistaccoSfondo;
            var riempimento = Primitiva(PrimitiveType.Quad, "Riempimento", barra, materiali.Barra);
            riempimento.localScale = new Vector3(0f, config.DimensioniBarra.y, 1f);
            var renderSfondo = sfondo.GetComponent<MeshRenderer>();
            var renderRiempimento = riempimento.GetComponent<MeshRenderer>();
            foreach (var r in new[] { renderSfondo, renderRiempimento })
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.enabled = false;
            }
            barra.gameObject.AddComponent<BarraSospetto>().Imposta(logica, renderSfondo, renderRiempimento);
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
