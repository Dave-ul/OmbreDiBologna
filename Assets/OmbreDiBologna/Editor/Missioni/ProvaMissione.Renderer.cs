using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il resoconto dei renderer della prova profilo: a metà misura la prova legge la scena e scrive
    /// <c>&lt;uscita&gt;.renderer.tsv</c>, con le luci accese, la pipeline e la qualità in testa, poi le famiglie dei
    /// renderer dal peso maggiore e ogni renderer con triangoli, sotto-mesh, ombre, visibilità e ingombro. La somma e
    /// l'ordine stanno in <see cref="ResocontoRenderer"/>, che è logica pura.
    /// </summary>
    public static partial class ProvaMissione
    {
        static bool resocontoScritto;

        /// <summary>Scrive il resoconto una volta sola, a metà della durata chiesta dalla configurazione.</summary>
        static void ForseScriviResoconto()
        {
            if (resocontoScritto || profilo.SecondiTotali < configProfilo.DurataSecondi * 0.5) return;
            resocontoScritto = true;
            ScriviResoconto();
        }

        static void ScriviResoconto()
        {
            var percorso = profiloUscita + ".renderer.tsv";
            var renderer = RendererDellaScena();
            var testo = ResocontoRenderer.Documento(PipelineInUso(), LuciDellaScena(), renderer);
            File.WriteAllText(percorso, testo);
            Debug.Log($"prova profilo: resoconto di {renderer.Count} renderer in {percorso}");
        }

        /// <summary>I MeshRenderer e gli SkinnedMeshRenderer accesi del gioco, non quelli della prova stessa.</summary>
        static List<DatoRenderer> RendererDellaScena()
        {
            var elenco = new List<DatoRenderer>();
            var visti = new List<Renderer>();
            visti.AddRange(Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None));
            visti.AddRange(Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None));
            foreach (var corrente in visti)
            {
                if (corrente == null || !corrente.enabled || !corrente.gameObject.activeInHierarchy) continue;
                var mesh = MeshDi(corrente);
                if (mesh == null) continue;
                var limiti = corrente.bounds;
                elenco.Add(new DatoRenderer(
                    PercorsoDi(corrente.transform),
                    TriangoliDi(mesh),
                    mesh.subMeshCount,
                    corrente.sharedMaterials.Length,
                    corrente.shadowCastingMode != ShadowCastingMode.Off,
                    corrente.isVisible,
                    limiti.center.x, limiti.center.y, limiti.center.z,
                    limiti.size.x, limiti.size.y, limiti.size.z));
            }
            return elenco;
        }

        static Mesh MeshDi(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer pelle) return pelle.sharedMesh;
            var filtro = renderer.GetComponent<MeshFilter>();
            return filtro != null ? filtro.sharedMesh : null;
        }

        /// <summary>I triangoli della mesh da tutti gli indici delle sue sotto-mesh (senza copiare l'array).</summary>
        static long TriangoliDi(Mesh mesh)
        {
            long indici = 0;
            for (var i = 0; i < mesh.subMeshCount; i++) indici += mesh.GetIndexCount(i);
            return indici / 3;
        }

        /// <summary>Il percorso nella gerarchia dalla radice, con i nomi separati da barra.</summary>
        static string PercorsoDi(Transform trasformazione)
        {
            var pezzi = new List<string>();
            for (var corrente = trasformazione; corrente != null; corrente = corrente.parent) pezzi.Add(corrente.name);
            pezzi.Reverse();
            return string.Join("/", pezzi);
        }

        /// <summary>Le luci accese che illuminano qualcosa: tipo, ombre, portata e intensità.</summary>
        static List<DatoLuce> LuciDellaScena() =>
            Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(luce => luce != null && luce.enabled && luce.gameObject.activeInHierarchy && luce.intensity > 0f)
                .Select(luce => new DatoLuce(luce.name, luce.type.ToString(), luce.shadows != LightShadows.None,
                    luce.range, luce.intensity))
                .ToList();

        /// <summary>La pipeline in uso con distanza, cascate e risoluzione delle ombre, e il livello di qualità attivo.</summary>
        static DatoPipeline PipelineInUso()
        {
            var qualita = QualitySettings.GetQualityLevel() >= 0 && QualitySettings.GetQualityLevel() < QualitySettings.names.Length
                ? QualitySettings.names[QualitySettings.GetQualityLevel()]
                : "nd";
            var asset = QualitySettings.renderPipeline != null
                ? QualitySettings.renderPipeline
                : GraphicsSettings.defaultRenderPipeline;
            if (asset == null) return new DatoPipeline("Built-in", QualitySettings.shadowDistance, QualitySettings.shadowCascades, 0, qualita);
            if (asset is UniversalRenderPipelineAsset urp)
                return new DatoPipeline(asset.name, urp.shadowDistance, urp.shadowCascadeCount, urp.mainLightShadowmapResolution, qualita);
            return new DatoPipeline(asset.name, QualitySettings.shadowDistance, QualitySettings.shadowCascades, 0, qualita);
        }
    }
}
