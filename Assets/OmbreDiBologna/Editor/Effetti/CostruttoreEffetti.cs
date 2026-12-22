using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>I materiali condivisi degli effetti, salvati in <c>Generati/Effetti</c>.</summary>
    public sealed class MaterialiEffetti
    {
        public Material Fumo;
        public Material FumoGrigio;
        public Material FumoNero;
        public Material Fiamma;
        public Material FiammaDue;
        public Material Polvere;
        public Material Scintille;
        public Material Schizzo;
        public Material Cerchio;
    }

    /// <summary>
    /// Crea i materiali URP Particles/Unlit condivisi dagli effetti (texture Kenney) in <c>Generati/Effetti</c> e monta il
    /// gestore <see cref="EffettiScena"/> con le costanti di <c>ConfigEffetti</c>. I materiali stanno negli asset e sono
    /// riferiti dai componenti, così la build Web non cerca niente con AssetDatabase.
    /// </summary>
    public static class CostruttoreEffetti
    {
        public const string CartellaEffetti = AssetGenerati.Radice + "/Effetti";
        const string CartellaParticelle = "Assets/OmbreDiBologna/Esterni/Kenney/Particelle";
        const string ShaderParticelle = "Universal Render Pipeline/Particles/Unlit";
        const string ColoreBase = "_BaseColor";
        const string TextureBase = "_BaseMap";
        const string TipoSuperficie = "_Surface";
        const string ModoFusione = "_Blend";
        const string FusioneSorgente = "_SrcBlend";
        const string FusioneDestinazione = "_DstBlend";
        const string FusioneSorgenteAlfa = "_SrcBlendAlpha";
        const string FusioneDestinazioneAlfa = "_DstBlendAlpha";
        const string ScritturaProfondita = "_ZWrite";
        const string ParolaTrasparente = "_SURFACE_TYPE_TRANSPARENT";
        const float SuperficieTrasparente = 1f;

        static MaterialiEffetti materiali;

        /// <summary>Carica o crea una volta i materiali degli effetti e la configurazione.</summary>
        public static MaterialiEffetti Prepara()
        {
            AssetGenerati.Configurazione<ConfigEffetti>("ConfigEffetti");
            if (materiali != null && materiali.Fumo != null && materiali.Polvere != null) return materiali;
            AssetGenerati.AssicuraCartella(CartellaEffetti);
            materiali = new MaterialiEffetti
            {
                Fumo = Materiale("Effetti_Fumo", "whitePuff00", new Color(0.78f, 0.78f, 0.76f, 0.82f), false),
                FumoGrigio = Materiale("Effetti_FumoGrigio", "smoke_07", new Color(0.6f, 0.6f, 0.6f, 0.72f), false),
                FumoNero = Materiale("Effetti_FumoNero", "blackSmoke00", new Color(0.28f, 0.28f, 0.28f, 0.78f), false),
                Fiamma = Materiale("Effetti_Fiamma", "flame_01", new Color(1f, 0.82f, 0.52f, 1f), true),
                FiammaDue = Materiale("Effetti_FiammaDue", "flame_03", new Color(1f, 0.72f, 0.42f, 1f), true),
                Polvere = Materiale("Effetti_Polvere", "smoke_07", new Color(0.76f, 0.7f, 0.59f, 0.9f), false),
                Scintille = Materiale("Effetti_Scintille", "spark_01", new Color(1f, 0.9f, 0.55f, 1f), true),
                Schizzo = Materiale("Effetti_Schizzo", "whitePuff00", new Color(0.78f, 0.9f, 0.98f, 0.88f), false),
                Cerchio = Materiale("Effetti_Cerchio", "circle_02", new Color(0.85f, 0.94f, 1f, 0.7f), false),
            };
            return materiali;
        }

        static Material Materiale(string nome, string texture, Color colore, bool additivo)
        {
            var percorso = $"{CartellaEffetti}/{nome}.mat";
            var esistente = AssetDatabase.LoadAssetAtPath<Material>(percorso);
            if (esistente != null) return esistente;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CartellaParticelle}/{texture}.png");
            if (tex == null) throw new System.InvalidOperationException($"Manca la texture di particella {texture}.");
            var shader = Shader.Find(ShaderParticelle) ??
                         throw new System.InvalidOperationException($"Manca lo shader {ShaderParticelle}.");
            var materiale = new Material(shader) { name = nome };
            materiale.SetTexture(TextureBase, tex);
            materiale.SetColor(ColoreBase, colore);
            materiale.SetFloat(TipoSuperficie, SuperficieTrasparente);
            materiale.SetFloat(ModoFusione, additivo ? 2f : 0f);
            materiale.SetFloat(FusioneSorgente, (float)BlendMode.SrcAlpha);
            materiale.SetFloat(FusioneDestinazione, additivo ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            materiale.SetFloat(FusioneSorgenteAlfa, (float)BlendMode.One);
            materiale.SetFloat(FusioneDestinazioneAlfa, additivo ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            materiale.SetFloat(ScritturaProfondita, 0f);
            materiale.EnableKeyword(ParolaTrasparente);
            materiale.SetOverrideTag("RenderType", "Transparent");
            materiale.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(materiale, percorso);
            return materiale;
        }

        /// <summary>Monta il gestore degli effetti sotto la radice della scena, con configurazione e materiali salvati.</summary>
        public static EffettiScena Monta(Transform radice)
        {
            var m = Prepara();
            var config = AssetGenerati.Configurazione<ConfigEffetti>("ConfigEffetti");
            var esistente = radice.GetComponentInChildren<EffettiScena>(true);
            if (esistente == null)
            {
                var go = new GameObject("Effetti");
                go.transform.SetParent(radice, false);
                esistente = go.AddComponent<EffettiScena>();
            }
            esistente.Imposta(config, m.Fumo, m.Polvere, m.Scintille, m.Schizzo, m.Cerchio);
            return esistente;
        }
    }
}
