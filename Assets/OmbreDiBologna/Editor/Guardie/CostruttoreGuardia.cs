using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Guardia dell'Ordine: figura del 9.4, braccio con la spada, NavMeshAgent, collider e barra del sospetto sopra la testa.
    /// </summary>
    public static class CostruttoreGuardia
    {
        /// <summary>Lo sfondo sta appena dietro il riempimento, visto dalla telecamera.</summary>
        const float DistaccoSfondo = 0.005f;

        public sealed class Materiali
        {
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
            ConfigAttrezzi attrezzi = null, RuoloFigura ruolo = RuoloFigura.GuardiaOrdine)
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
            var figura = CreaFigura(go.transform, config, seme, ruolo);
            ArmiCombattimento.ArmaGuardia(guardia, figura, config, materiali.Ferro, materiali.Elsa);
            var animatore = FigureInScena.Animatore(figura);
            if (animatore != null) figura.gameObject.AddComponent<AnimaGuardia>().Imposta(guardia, animatore);
            CreaBarra(go.transform, guardia, config, materiali);
            LivelliFisici.ImpostaRicorsivo(go, livello);
            return guardia;
        }

        static Transform CreaFigura(Transform guardia, ConfigGuardie config, int seme, RuoloFigura ruolo) =>
            FigureInScena.Metti(guardia, ruolo, seme, config.Altezza);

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
