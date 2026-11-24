using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Materiali URP a tinta unita della Palestra e di Nerina.</summary>
    public static class MaterialiPalestra
    {
        const string ShaderLit = "Universal Render Pipeline/Lit";
        const string ColoreBase = "_BaseColor";
        const string TextureBase = "_BaseMap";
        const string Levigatezza = "_Smoothness";
        const float LevigatezzaOpaca = 0.15f;
        const int LatoScacchiera = 2;

        public static readonly Color PavimentoChiaro = new(0.62f, 0.62f, 0.6f);
        public static readonly Color PavimentoScuro = new(0.5f, 0.5f, 0.49f);
        public static readonly Color BloccoChiaro = new(0.72f, 0.72f, 0.7f);
        public static readonly Color BloccoMedio = new(0.55f, 0.55f, 0.54f);
        public static readonly Color BloccoScuro = new(0.38f, 0.38f, 0.38f);
        public static readonly Color Robbia = new(0.62f, 0.16f, 0.12f);
        public static readonly Color Ocra = new(0.82f, 0.6f, 0.22f);
        public static readonly Color Legno = new(0.42f, 0.28f, 0.16f);

        public static Material TintaUnita(string nome, Color colore)
        {
            var materiale = new Material(Shader.Find(ShaderLit)) { name = nome };
            materiale.SetColor(ColoreBase, colore);
            materiale.SetFloat(Levigatezza, LevigatezzaOpaca);
            return AssetGenerati.Salva(materiale, Percorso(nome));
        }

        /// <summary>Pavimento a scacchi: una casella ogni <paramref name="lato"/> metri su una superficie di <paramref name="estensione"/> metri.</summary>
        public static Material Scacchiera(string nome, float estensione, float lato)
        {
            var texture = AssetGenerati.Salva(CreaTextureScacchi(nome), $"{AssetGenerati.CartellaMateriali}/{nome}_Texture.asset");
            var materiale = new Material(Shader.Find(ShaderLit)) { name = nome };
            materiale.SetColor(ColoreBase, Color.white);
            materiale.SetFloat(Levigatezza, LevigatezzaOpaca);
            materiale.SetTexture(TextureBase, texture);
            var ripetizioni = estensione / (lato * LatoScacchiera);
            materiale.SetTextureScale(TextureBase, Vector2.one * ripetizioni);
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
