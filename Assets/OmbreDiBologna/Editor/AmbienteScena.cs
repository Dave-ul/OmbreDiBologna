using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>Cielo, sole e elenco delle scene della build, condivisi dai costruttori di scene.</summary>
    public static class AmbienteScena
    {
        static readonly Vector3 DirezioneSole = new(50f, -35f, 0f);
        const float IntensitaSole = 1.3f;
        static readonly Color ColoreSole = new(1f, 0.96f, 0.88f);

        public static Light CreaCieloESole()
        {
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            var sole = new GameObject("Sole").AddComponent<Light>();
            sole.type = LightType.Directional;
            sole.intensity = IntensitaSole;
            sole.color = ColoreSole;
            sole.shadows = LightShadows.Soft;
            sole.transform.rotation = Quaternion.Euler(DirezioneSole);
            RenderSettings.sun = sole;
            return sole;
        }

        /// <summary>Mette la scena nella build: in testa se <paramref name="inTesta"/>, altrimenti in coda se manca.</summary>
        public static void AggiungiAllaBuild(string percorso, bool inTesta)
        {
            var scene = EditorBuildSettings.scenes;
            if (!inTesta && scene.Any(s => s.path == percorso)) return;
            var altre = scene.Where(s => s.path != percorso);
            var questa = new[] { new EditorBuildSettingsScene(percorso, true) };
            EditorBuildSettings.scenes = (inTesta ? questa.Concat(altre) : altre.Concat(questa)).ToArray();
        }
    }
}
