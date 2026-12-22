using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// L'atlante unico delle figure (1024, 512 nel Web) e il materiale condiviso "Figura": le texture Quaternius
    /// diventano dettaglio quasi in scala di grigi (luminanza divisa per la media della zona), gli occhi tengono
    /// il colore vero, un riquadro bianco serve i capi da codice.
    /// </summary>
    public static class AtlanteFigure
    {
        public const string Cartella = AssetGenerati.Radice + "/Personaggi";
        public const string PercorsoAtlante = Cartella + "/AtlanteFigura.png";
        public const string PercorsoMateriale = Cartella + "/Figura.mat";
        public const string NomeShader = "Ombre/Figura";
        const string CartellaTexture = "Assets/OmbreDiBologna/Esterni/Quaternius/Personaggi/Textures/";

        static readonly (RegioneAtlante Regione, string File)[] Sorgenti =
        {
            (RegioneAtlante.Abito, "T_Peasant_BaseColor.png"),
            (RegioneAtlante.PelleMaschio, "T_Superhero_Male_Ligh.png"),
            (RegioneAtlante.PelleFemmina, "T_Superhero_Female_Light_BaseColor.png"),
            (RegioneAtlante.Capelli1, "T_Hair_1_BaseColor.png"),
            (RegioneAtlante.Capelli2, "T_Hair_2_BaseColor.png"),
            (RegioneAtlante.Occhi, "T_Eye_Brown.png"),
        };

        public static Material Materiale(ConfigFigure config)
        {
            AssetGenerati.AssicuraCartella(Cartella);
            var texture = AssicuraAtlante(config);
            var shader = UnityEngine.Shader.Find(NomeShader) ?? throw new InvalidOperationException($"Manca lo shader {NomeShader}.");
            var materiale = AssetDatabase.LoadAssetAtPath<Material>(PercorsoMateriale);
            if (materiale == null)
            {
                materiale = new Material(shader) { name = "Figura" };
                Imposta(materiale, texture, config.TintaFigura);
                AssetDatabase.CreateAsset(materiale, PercorsoMateriale);
                return materiale;
            }
            if (materiale.shader != shader || materiale.GetTexture("_BaseMap") != texture || materiale.GetColor("_BaseColor") != config.TintaFigura)
            {
                materiale.shader = shader;
                Imposta(materiale, texture, config.TintaFigura);
                EditorUtility.SetDirty(materiale);
            }
            return materiale;
        }

        static void Imposta(Material materiale, Texture2D texture, Color tinta)
        {
            materiale.SetTexture("_BaseMap", texture);
            materiale.SetColor("_BaseColor", tinta);
            materiale.SetFloat("_Smoothness", 0.12f);
        }

        public static Texture2D AssicuraAtlante(ConfigFigure config)
        {
            var esistente = AssetDatabase.LoadAssetAtPath<Texture2D>(PercorsoAtlante);
            if (esistente != null && esistente.width == config.LatoAtlante) return esistente;
            AssetGenerati.AssicuraCartella(Cartella);
            var lato = config.LatoAtlante;
            var pixel = new Color32[lato * lato];
            for (var i = 0; i < pixel.Length; i++) pixel[i] = new Color32(255, 255, 255, 255);
            foreach (var (regione, file) in Sorgenti)
            {
                var sorgente = AssetDatabase.LoadAssetAtPath<Texture2D>(CartellaTexture + file);
                if (sorgente == null)
                {
                    Debug.LogWarning($"[Figure] texture mancante {file}: il riquadro resta bianco");
                    continue;
                }
                CopiaRegione(pixel, lato, regione, sorgente, config);
            }
            // Riquadro bianco esplicito per i capi da codice.
            Riempi(pixel, lato, AtlanteFigura.Riquadro(RegioneAtlante.Bianco), null, config, false);
            var grande = new Texture2D(lato, lato, TextureFormat.RGBA32, false);
            grande.SetPixels32(pixel);
            grande.Apply();
            File.WriteAllBytes(PercorsoAtlante, grande.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(grande);
            AssetDatabase.ImportAsset(PercorsoAtlante, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PercorsoAtlante);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 2;
            importer.maxTextureSize = lato;
            importer.textureCompression = TextureImporterCompression.Compressed;
            var web = importer.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = config.LatoAtlanteWeb;
            web.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(web);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(PercorsoAtlante);
        }

        static void CopiaRegione(Color32[] destinazione, int lato, RegioneAtlante regione, Texture2D sorgente,
            ConfigFigure config)
        {
            var colori = PixelDi(sorgente);
            var occhi = regione == RegioneAtlante.Occhi;
            Riempi(destinazione, lato, AtlanteFigura.Riquadro(regione), colori, config, occhi);
        }

        static void Riempi(Color32[] destinazione, int lato, Rect riquadro, Color32[] sorgente,
            ConfigFigure config, bool coloriVeri)
        {
            var x0 = Mathf.RoundToInt(riquadro.x * lato);
            var y0 = Mathf.RoundToInt(riquadro.y * lato);
            var w = Mathf.RoundToInt(riquadro.width * lato);
            var h = Mathf.RoundToInt(riquadro.height * lato);
            if (sorgente == null)
            {
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    destinazione[(y0 + y) * lato + x0 + x] = new Color32(255, 255, 255, 255);
                return;
            }
            var sw = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(sorgente.Length)));
            var luminanze = new float[sorgente.Length];
            var somma = 0.0;
            var conteggio = 0;
            for (var i = 0; i < sorgente.Length; i++)
            {
                var c = sorgente[i];
                var lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                luminanze[i] = lum;
                if (lum > 8f)
                {
                    somma += lum;
                    conteggio++;
                }
            }
            var media = conteggio > 0 ? (float)(somma / conteggio) : 128f;
            if (media < 1f) media = 128f;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var sx = Mathf.Clamp(x * sw / w, 0, sw - 1);
                var sy = Mathf.Clamp(y * sw / h, 0, sw - 1);
                var indice = sy * sw + sx;
                if (coloriVeri)
                {
                    destinazione[(y0 + y) * lato + x0 + x] = sorgente[Mathf.Clamp(indice, 0, sorgente.Length - 1)];
                    continue;
                }
                var dettaglio = Mathf.Clamp(luminanze[Mathf.Clamp(indice, 0, luminanze.Length - 1)] / media,
                    config.DettaglioMinimo, 1f);
                var v = (byte)Mathf.RoundToInt(Mathf.Clamp01(dettaglio) * 255f);
                destinazione[(y0 + y) * lato + x0 + x] = new Color32(v, v, v, 255);
            }
        }

        static Color32[] PixelDi(Texture2D sorgente)
        {
            var rt = RenderTexture.GetTemporary(sorgente.width, sorgente.height, 0, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            Graphics.Blit(sorgente, rt);
            var precedente = RenderTexture.active;
            RenderTexture.active = rt;
            var copia = new Texture2D(sorgente.width, sorgente.height, TextureFormat.RGBA32, false);
            copia.ReadPixels(new Rect(0, 0, sorgente.width, sorgente.height), 0, 0);
            copia.Apply();
            RenderTexture.active = precedente;
            RenderTexture.ReleaseTemporary(rt);
            var pixel = copia.GetPixels32();
            UnityEngine.Object.DestroyImmediate(copia);
            return pixel;
        }
    }
}
