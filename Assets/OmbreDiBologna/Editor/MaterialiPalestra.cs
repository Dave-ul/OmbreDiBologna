using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>Materiali URP a tinta unita della Palestra e di Lucio.</summary>
    public static class MaterialiPalestra
    {
        const string ShaderLit = "Universal Render Pipeline/Lit";
        const string ShaderUnlit = "Universal Render Pipeline/Unlit";
        const string ShaderParticelle = "Universal Render Pipeline/Particles/Unlit";
        const string ColoreBase = "_BaseColor";
        const string TextureBase = "_BaseMap";
        const string Levigatezza = "_Smoothness";
        const float LevigatezzaOpaca = 0.15f;
        const int LatoScacchiera = 2;
        const string ParolaTrasparente = "_SURFACE_TYPE_TRANSPARENT";
        const string TipoSuperficie = "_Surface";
        const string ModoFusione = "_Blend";
        const string FusioneSorgente = "_SrcBlend";
        const string FusioneDestinazione = "_DstBlend";
        const string FusioneSorgenteAlfa = "_SrcBlendAlpha";
        const string FusioneDestinazioneAlfa = "_DstBlendAlpha";
        const string ScritturaProfondita = "_ZWrite";
        const float LevigatezzaAcqua = 0.85f;
        const float SuperficieTrasparente = 1f;
        const float FusioneAlfa = 0f;
        const string ColoreEmissione = "_EmissionColor";
        const string ParolaEmissione = "_EMISSION";

        public static readonly Color PavimentoChiaro = new(0.62f, 0.62f, 0.6f);
        public static readonly Color PavimentoScuro = new(0.5f, 0.5f, 0.49f);
        public static readonly Color BloccoChiaro = new(0.72f, 0.72f, 0.7f);
        public static readonly Color BloccoMedio = new(0.55f, 0.55f, 0.54f);
        public static readonly Color BloccoScuro = new(0.38f, 0.38f, 0.38f);
        public static readonly Color Robbia = new(0.62f, 0.16f, 0.12f);
        public static readonly Color Ocra = new(0.82f, 0.6f, 0.22f);
        public static readonly Color Legno = new(0.42f, 0.28f, 0.16f);
        public static readonly Color Tabarro = new(0.42f, 0.42f, 0.44f);
        public static readonly Color Feltro = new(0.1f, 0.1f, 0.11f);
        /// <summary>Ferro delle armi: lame grigie e lucide.</summary>
        public static readonly Color Ferro = new(0.7f, 0.72f, 0.75f);
        public static readonly Color AcquaCanale = new(0.16f, 0.34f, 0.36f, 0.6f);
        public static readonly Color VascaRobbia = new(0.55f, 0.08f, 0.07f, 0.93f);
        public static readonly Color VascaGuado = new(0.1f, 0.18f, 0.45f, 0.93f);

        /// <summary>Teli dei banchi: canapa chiara, robbia e guado.</summary>
        public static readonly Color[] Teli = { new(0.86f, 0.82f, 0.72f), new(0.66f, 0.22f, 0.16f), new(0.24f, 0.33f, 0.55f) };
        /// <summary>Vesti dei popolani, nei colori delle tinture di Bologna: guado, robbia, gualda, verde, bruno, lana grezza.</summary>
        public static readonly Color[] VestiPopolani =
        {
            new(0.27f, 0.34f, 0.5f), new(0.55f, 0.22f, 0.16f), new(0.72f, 0.6f, 0.32f),
            new(0.38f, 0.44f, 0.3f), new(0.38f, 0.27f, 0.18f), new(0.62f, 0.58f, 0.5f),
        };
        public static readonly Color CalzePopolani = new(0.22f, 0.19f, 0.17f);
        public static readonly Color PellePopolani = new(0.82f, 0.64f, 0.5f);
        public static readonly Color[] BerrettePopolani = { new(0.12f, 0.11f, 0.1f), new(0.5f, 0.14f, 0.12f) };
        public static readonly Color VeloPopolane = new(0.9f, 0.88f, 0.82f);
        /// <summary>Bandi: carta di stracci e inchiostro di galla.</summary>
        public static readonly Color Carta = new(0.88f, 0.84f, 0.72f);
        public static readonly Color Inchiostro = new(0.13f, 0.11f, 0.1f);

        public static Material TintaUnita(string nome, Color colore)
        {
            var materiale = new Material(Shader.Find(ShaderLit)) { name = nome };
            materiale.SetColor(ColoreBase, colore);
            materiale.SetFloat(Levigatezza, LevigatezzaOpaca);
            return AssetGenerati.Salva(materiale, Percorso(nome));
        }

        /// <summary>Unlit a tinta unita, senza ombre né luce: per segni sopra la scena come la barra del sospetto.</summary>
        public static Material NonIlluminato(string nome, Color colore)
        {
            var materiale = new Material(Shader.Find(ShaderUnlit)) { name = nome };
            materiale.SetColor(ColoreBase, colore);
            return AssetGenerati.Salva(materiale, Percorso(nome));
        }

        /// <summary>Fiamma: Lit con emissione HDR (colore per <paramref name="intensita"/>), che il bloom fa brillare.</summary>
        public static Material Emissivo(string nome, Color colore, float intensita)
        {
            var materiale = new Material(Shader.Find(ShaderLit)) { name = nome };
            materiale.SetColor(ColoreBase, colore);
            materiale.SetColor(ColoreEmissione, colore * intensita);
            materiale.EnableKeyword(ParolaEmissione);
            materiale.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            // Nel salvataggio la parola chiave si perde: va rimessa sull'asset salvato.
            var salvato = AssetGenerati.Salva(materiale, Percorso(nome));
            salvato.EnableKeyword(ParolaEmissione);
            EditorUtility.SetDirty(salvato);
            return salvato;
        }

        /// <summary>
        /// Particelle: shader Unlit delle particelle URP, trasparente (o additivo per le fiamme), senza scrittura nel buffer di
        /// profondità. Il colore del vertex color delle particelle si moltiplica al colore di base, quindi il fumo può sfumare.
        /// </summary>
        public static Material Particellare(string nome, Color colore, bool additivo = false)
        {
            var materiale = new Material(Shader.Find(ShaderParticelle)) { name = nome };
            materiale.SetColor(ColoreBase, colore);
            materiale.SetFloat(TipoSuperficie, SuperficieTrasparente);
            materiale.SetFloat(ModoFusione, additivo ? 2f : FusioneAlfa);
            materiale.SetFloat(FusioneSorgente, (float)BlendMode.SrcAlpha);
            materiale.SetFloat(FusioneDestinazione, additivo ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            materiale.SetFloat(FusioneSorgenteAlfa, (float)BlendMode.One);
            materiale.SetFloat(FusioneDestinazioneAlfa, additivo ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            materiale.SetFloat(ScritturaProfondita, 0f);
            materiale.SetOverrideTag("RenderType", "Transparent");
            materiale.EnableKeyword(ParolaTrasparente);
            materiale.renderQueue = (int)RenderQueue.Transparent;
            return AssetGenerati.Salva(materiale, Percorso(nome));
        }

        /// <summary>
        /// Acqua: Lit trasparente con fusione alfa, lucida e senza scrittura nel buffer di profondità. Con una texture
        /// (l'acqua generata) il colore della tinta dà solo l'alfa e la superficie porta le onde.
        /// </summary>
        public static Material Trasparente(string nome, Color colore, Texture texture = null)
        {
            var materiale = new Material(Shader.Find(ShaderLit)) { name = nome };
            materiale.SetColor(ColoreBase, colore);
            materiale.SetFloat(Levigatezza, LevigatezzaAcqua);
            if (texture != null) materiale.SetTexture(TextureBase, texture);
            materiale.SetFloat(TipoSuperficie, SuperficieTrasparente);
            materiale.SetFloat(ModoFusione, FusioneAlfa);
            materiale.SetFloat(FusioneSorgente, (float)BlendMode.SrcAlpha);
            materiale.SetFloat(FusioneDestinazione, (float)BlendMode.OneMinusSrcAlpha);
            materiale.SetFloat(FusioneSorgenteAlfa, (float)BlendMode.One);
            materiale.SetFloat(FusioneDestinazioneAlfa, (float)BlendMode.OneMinusSrcAlpha);
            materiale.SetFloat(ScritturaProfondita, 0f);
            materiale.SetOverrideTag("RenderType", "Transparent");
            materiale.EnableKeyword(ParolaTrasparente);
            materiale.renderQueue = (int)RenderQueue.Transparent;
            return AssetGenerati.Salva(materiale, Percorso(nome));
        }

        /// <summary>Pavimento a scacchi: una casella ogni <paramref name="lato"/> metri su una superficie di <paramref name="estensione"/> metri.</summary>
        public static Material Scacchiera(string nome, float estensione, float lato)
        {
            var ripetizioni = estensione / (lato * LatoScacchiera);
            return Testurizzato(nome, CreaTextureScacchi(nome), Vector2.one * ripetizioni);
        }

        /// <summary>Lit opaco con una texture generata, salvata accanto al materiale, ripetuta come indicato.</summary>
        public static Material Testurizzato(string nome, Texture2D texture, Vector2 ripetizioni)
        {
            AssetGenerati.AssicuraCartella(AssetGenerati.CartellaMateriali);
            texture.name = $"{nome}_Texture";
            var salvata = AssetGenerati.Salva(texture, $"{AssetGenerati.CartellaMateriali}/{texture.name}.asset");
            var materiale = new Material(Shader.Find(ShaderLit)) { name = nome };
            materiale.SetColor(ColoreBase, Color.white);
            materiale.SetFloat(Levigatezza, LevigatezzaOpaca);
            materiale.SetTexture(TextureBase, salvata);
            materiale.SetTextureScale(TextureBase, ripetizioni);
            return AssetGenerati.Salva(materiale, Percorso(nome));
        }

        static Texture2D CreaTextureScacchi(string nome)
        {
            var texture = new Texture2D(LatoScacchiera, LatoScacchiera, TextureFormat.RGBA32, false)
            {
                name = nome,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
            };
            texture.SetPixels(new[] { PavimentoChiaro, PavimentoScuro, PavimentoScuro, PavimentoChiaro });
            texture.Apply();
            return texture;
        }

        static string Percorso(string nome)
        {
            AssetGenerati.AssicuraCartella(AssetGenerati.CartellaMateriali);
            return $"{AssetGenerati.CartellaMateriali}/{nome}.mat";
        }
    }
}
