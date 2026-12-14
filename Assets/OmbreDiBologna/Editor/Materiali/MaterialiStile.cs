using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I materiali vestiti con la guida di stile per mura, porte, opifici e luoghi: URP Lit con la texture della
    /// superficie e la tinta della configurazione moltiplicata sopra. Gli UV portano i metri, la ripetizione la divide
    /// <see cref="UnioneIsolato"/>; gli shader sono quelli compatibili con lo SRP Batcher di <see cref="MaterialiCitta"/>.
    /// </summary>
    public static class MaterialiStile
    {
        public const string ShaderLit = "Universal Render Pipeline/Lit";
        public const string ColoreBase = "_BaseColor";
        public const string TextureBase = "_BaseMap";
        public const string Levigatezza = "_Smoothness";
        public const float LevigatezzaOpaca = 0.15f;

        /// <summary>Lit opaco con la texture ripetuta una volta: la scala la danno gli UV divisi per la ripetizione.</summary>
        public static Material Lit(string nome, Texture texture, Color colore)
        {
            var materiale = new Material(Shader.Find(ShaderLit)) { name = nome };
            materiale.SetColor(ColoreBase, colore);
            materiale.SetFloat(Levigatezza, LevigatezzaOpaca);
            if (texture != null) materiale.SetTexture(TextureBase, texture);
            materiale.SetTextureScale(TextureBase, Vector2.one);
            return AssetGenerati.Salva(materiale, $"{AssetGenerati.CartellaMateriali}/{nome}.mat");
        }

        /// <summary>La superficie della guida di stile con la sua texture e la tinta data.</summary>
        public static Material Superficie(string nome, ConfigMateriali stile, TipoSuperficie tipo, FonteMateriali fonte, Color tinta) =>
            Lit(nome, MaterialiCitta.Texture(stile, tipo, fonte), tinta);

        /// <summary>
        /// Il rapporto fra due tinte della configurazione, componente per componente: veste una superficie con la
        /// texture del colore di base e la distingue con la sua. Mai sopra 1: la texture non si schiarisce.
        /// </summary>
        public static Color Rapporto(Color colore, Color baseColore) => new(
            Rapporto(colore.r, baseColore.r), Rapporto(colore.g, baseColore.g), Rapporto(colore.b, baseColore.b), colore.a);

        static float Rapporto(float colore, float baseColore) =>
            baseColore <= 1e-5f ? 1f : Mathf.Clamp01(colore / baseColore);
    }
}
