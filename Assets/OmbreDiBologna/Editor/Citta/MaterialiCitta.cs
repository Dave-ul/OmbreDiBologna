using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Materiali della città: una tinta per facciata, pietra, coppi, legno, finestre e pavimenti.</summary>
    public sealed class MaterialiCitta
    {
        const string Prefisso = "Citta_";
        const int LatoTextureCoppi = 16;
        /// <summary>Righe in fondo a ogni coppo, in ombra sotto quello che si sovrappone.</summary>
        const int RigheInOmbra = 3;
        const float LuceCoppoPiena = 1f;
        const float LuceCoppoMinima = 0.72f;
        const float LuceOmbra = 0.6f;

        public readonly Material[] Tinte;
        public readonly Material Pietra;
        public readonly Material Coppi;
        public readonly Material Legno;
        public readonly Material Finestre;
        public readonly Material Selciato;
        public readonly Material Lastricato;

        public MaterialiCitta(ConfigCitta config)
        {
            Tinte = new Material[config.Tinte.Length];
            for (var i = 0; i < Tinte.Length; i++) Tinte[i] = MaterialiPalestra.TintaUnita($"{Prefisso}Tinta_{i}", config.Tinte[i]);
            Pietra = MaterialiPalestra.TintaUnita(Prefisso + "Pietra", config.Pietra);
            Legno = MaterialiPalestra.TintaUnita(Prefisso + "Legno", config.Legno);
            Finestre = MaterialiPalestra.TintaUnita(Prefisso + "Finestre", config.Finestre);
            Selciato = MaterialiPalestra.TintaUnita(Prefisso + "Selciato", config.Selciato);
            Lastricato = MaterialiPalestra.TintaUnita(Prefisso + "Lastricato", config.Lastricato);
            var ripetizioniCoppi = new Vector2(1f / config.PassoCoppi, 1f / config.LunghezzaCoppo);
            Coppi = MaterialiPalestra.Testurizzato(Prefisso + "Coppi", TextureCoppi(config.Coppi), ripetizioniCoppi);
        }

        /// <summary>Un coppo per ripetizione: chiaro sulla schiena, scuro ai lati e in ombra in fondo.</summary>
        static Texture2D TextureCoppi(Color colore)
        {
            var texture = new Texture2D(LatoTextureCoppi, LatoTextureCoppi, TextureFormat.RGBA32, true)
            {
                name = Prefisso + "Coppi",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
            };
            var pixel = new Color[LatoTextureCoppi * LatoTextureCoppi];
            for (var v = 0; v < LatoTextureCoppi; v++)
            for (var u = 0; u < LatoTextureCoppi; u++)
            {
                var schiena = Mathf.Sin(Mathf.PI * (u + 0.5f) / LatoTextureCoppi);
                var luce = Mathf.Lerp(LuceCoppoMinima, LuceCoppoPiena, schiena);
                if (v < RigheInOmbra) luce *= LuceOmbra;
                var tinta = colore * luce;
                tinta.a = 1f;
                pixel[v * LatoTextureCoppi + u] = tinta;
            }
            texture.SetPixels(pixel);
            texture.Apply();
            return texture;
        }
    }
}
