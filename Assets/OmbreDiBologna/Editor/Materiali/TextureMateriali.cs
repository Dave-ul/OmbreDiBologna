using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Da dove prendono le texture i materiali della città: solo generate, solo CC0 o come dice la configurazione.</summary>
    public enum FonteMateriali
    {
        Config,
        Generate,
        Cc0,
    }

    /// <summary>
    /// Le texture della guida di stile: una PNG deterministica per ogni superficie generata, più trim sheet e atlante.
    /// Gli asset si riscrivono a ogni costruzione (stesso seme, stessi byte), e le impostazioni d'import si danno da codice.
    /// </summary>
    public static class TextureMateriali
    {
        public const string Cartella = AssetGenerati.Radice + "/Texture";
        public const string Esterni = "Assets/OmbreDiBologna/Esterni";
        public const int LatoPannelli = 512;
        public const string NomeTrimSheet = "TrimSheet";
        public const string NomeAtlante = "AtlanteEdifici";
        public const string NomeIntonacoTinta = "IntonacoTinta";
        const string Config = AssetGenerati.CartellaConfig + "/ConfigMateriali.asset";
        const int SemeIntonacoTinta = 1601;
        const int SemeTrimSheet = 1602;
        const int SemeAtlante = 1603;

        /// <summary>La configurazione, creata con le fonti CC0 scelte se manca; le regolazioni fatte a mano restano.</summary>
        public static ConfigMateriali Configura()
        {
            var esistente = AssetDatabase.LoadAssetAtPath<ConfigMateriali>(Config);
            if (esistente != null)
            {
                AggiungiVociMancanti(esistente);
                return esistente;
            }
            AssetGenerati.AssicuraCartella(AssetGenerati.CartellaConfig);
            var nuova = ConfigMateriali.PredefinitaCc0();
            AssetDatabase.CreateAsset(nuova, Config);
            return nuova;
        }

        /// <summary>Le superficie nuove entrano anche nella configurazione già salvata, senza toccare le regolazioni a mano.</summary>
        static void AggiungiVociMancanti(ConfigMateriali config)
        {
            var predefinita = ConfigMateriali.Predefinita();
            var voci = new List<VoceSuperficie>(config.Superfici ?? new VoceSuperficie[0]);
            var aggiunte = false;
            foreach (var voce in predefinita.Superfici)
            {
                if (voci.Exists(v => v.Tipo == voce.Tipo)) continue;
                voci.Add(voce);
                aggiunte = true;
            }
            if (aggiunte)
            {
                config.Superfici = voci.ToArray();
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
            Object.DestroyImmediate(predefinita);
        }

        /// <summary>Prepara le texture che la fonte richiesta userà davvero, e importa i candidati CC0.</summary>
        public static void Prepara(ConfigMateriali config, FonteMateriali fonte)
        {
            AssetGenerati.AssicuraCartella(Cartella);
            foreach (var voce in config.Superfici)
            {
                if (Serve(voce, fonte)) Scrivi(Nome(voce), GeneratoreTexture.Genera(voce.Tipo, voce.Lato, voce.Seme, config.Palette), voce.Lato);
            }
            Scrivi(NomeTrimSheet, GeneratoreTexture.GeneraTrimSheet(LatoPannelli, LatoPannelli, SemeTrimSheet, config.Palette, config.Fasce), LatoPannelli);
            Scrivi(NomeAtlante, GeneratoreTexture.GeneraAtlante(LatoPannelli, SemeAtlante, config.Palette), LatoPannelli);
            Scrivi(NomeIntonacoTinta, GeneratoreTexture.Genera(TipoSuperficie.Intonaco, 256, SemeIntonacoTinta, PaletteChiarra(config.Palette)), 256);
            Scrivi(GeneratoreTexture.NomeStemmi, GeneratoreTexture.GeneraStemmi(GeneratoreTexture.LatoStemmi, config.Palette), GeneratoreTexture.LatoStemmi);
            if (fonte != FonteMateriali.Generate) ImportaCc0.Prepara(config);
        }

        /// <summary>La texture che il materiale della superficie deve usare con la fonte data.</summary>
        public static Texture2D Texture(ConfigMateriali config, TipoSuperficie tipo, FonteMateriali fonte)
        {
            var voce = config.Voce(tipo);
            var percorso = Scegli(voce, fonte) == FonteSuperficie.Cc0 ? ImportaCc0.Percorso(voce.FileCc0) : Percorso(Nome(voce));
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(percorso);
            if (texture == null) throw new FileNotFoundException($"Manca la texture {percorso}: lancia prima TextureMateriali.Prepara.");
            return texture;
        }

        public static Texture2D TexturePannello(string nome) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(Percorso(nome));

        public static string Percorso(string nome) => $"{Cartella}/{nome}.png";

        public static string Nome(VoceSuperficie voce) => voce.Tipo.ToString();

        static bool Serve(VoceSuperficie voce, FonteMateriali fonte) => Scegli(voce, fonte) == FonteSuperficie.Generata;

        /// <summary>La fonte effettiva: la riga di comando vince sulla configurazione, ma solo per le superfici che una fonte ce l'hanno.</summary>
        public static FonteSuperficie Scegli(VoceSuperficie voce, FonteMateriali fonte) => fonte switch
        {
            FonteMateriali.Generate => FonteSuperficie.Generata,
            FonteMateriali.Cc0 when !string.IsNullOrWhiteSpace(voce.FileCc0) => FonteSuperficie.Cc0,
            _ => voce.Fonte,
        };

        static PaletteStile PaletteChiarra(PaletteStile palette)
        {
            // L'intonaco delle tinte sta in chiaro: il colore della casa lo dà la tinta del materiale.
            palette.Ocra = new Color32(226, 222, 212, 255);
            return palette;
        }

        static void Scrivi(string nome, Color32[] pixel, int lato)
        {
            var texture = new Texture2D(lato, lato, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixel);
            texture.Apply();
            var percorso = Percorso(nome);
            File.WriteAllBytes(percorso, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(percorso, ImportAssetOptions.ForceUpdate);
            ApplicaImpostazioni(percorso, lato);
        }

        /// <summary>Ripetizione, mipmap, bilineare, aniso 2, lato massimo uguale al lato, compressione normale, sRGB.</summary>
        public static void ApplicaImpostazioni(string percorso, int lato)
        {
            var importatore = AssetImporter.GetAtPath(percorso) as TextureImporter;
            if (importatore == null) return;
            importatore.textureType = TextureImporterType.Default;
            importatore.sRGBTexture = true;
            importatore.mipmapEnabled = true;
            importatore.wrapMode = TextureWrapMode.Repeat;
            importatore.filterMode = FilterMode.Bilinear;
            importatore.anisoLevel = 2;
            importatore.maxTextureSize = lato;
            importatore.npotScale = TextureImporterNPOTScale.None;
            importatore.textureCompression = TextureImporterCompression.Compressed;
            importatore.SaveAndReimport();
        }
    }
}
