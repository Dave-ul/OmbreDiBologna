using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La mappa della città: dipinge la pianta storica come una veduta del Cinquecento, ne salva il PNG in Generati/Interfaccia
    /// (Sprite senza mipmap, leggibile), scrive il <see cref="DatiMappa"/> con texture e rettangolo di mondo e mette in scena
    /// la schermata (<see cref="MappaLucio"/> sull'oggetto con l'UIDocument). Lo chiama <see cref="CostruttoreBologna"/>.
    /// </summary>
    public static class CostruttoreMappa
    {
        public const string Cartella = AssetGenerati.Radice + "/Interfaccia";
        public const string PercorsoPng = Cartella + "/PiantaBologna.png";
        public const string PercorsoDati = Cartella + "/DatiMappa.asset";
        const string PercorsoUxml = "Assets/OmbreDiBologna/Dati/Interfaccia/Mappa.uxml";
        const int MassimoLatoTexture = 4096;

        /// <summary>Dipingi, salva e monta: torna il resoconto con i pixel di ogni categoria.</summary>
        public static string Costruisci(ControlloreLucio lucio)
        {
            var config = AssetGenerati.Configurazione<ConfigMappa>("ConfigMappa");
            var pianta = StrumentiPianta.Costruisci(StrumentiPianta.Config());
            var antica = PiantaAntica.Dipingi(pianta, config);
            SalvaPng(antica.Tela, config.LatoPianta);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(PercorsoPng)
                          ?? throw new InvalidOperationException($"Manca {PercorsoPng} dopo il salvataggio.");
            var dati = SalvaDati(texture, antica.Mondo);
            CreaSchermata(dati, config, lucio);
            var conteggi = PiantaAntica.Conta(antica, config);
            return $"{config.LatoPianta}×{config.LatoPianta} pixel, {pianta.Isolati.Count} isolati, {pianta.Strade.Count} strade, " +
                   $"{pianta.Canali.Count} canali, {pianta.Porte.Count} porte; pixel: campagna {conteggi.Campagna}, carta " +
                   $"{conteggi.Carta}, isolati {conteggi.Isolati}, canali {conteggi.Canali}, mura {conteggi.Mura}, inchiostro " +
                   $"{conteggi.Inchiostro}, rubrica {conteggi.Rubrica}, altro {conteggi.Altro}; PNG {PercorsoPng}";
        }

        /// <summary>Il PNG della tela, importato come Sprite leggibile senza mipmap: la mappa lo mostra come immagine.</summary>
        static void SalvaPng(TelaPianta tela, int lato)
        {
            AssetGenerati.AssicuraCartella(Cartella);
            var texture = new Texture2D(lato, lato, TextureFormat.RGBA32, false);
            texture.SetPixels32(tela.Pixel);
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(PercorsoPng), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(PercorsoPng, ImportAssetOptions.ForceUpdate);
            var importatore = AssetImporter.GetAtPath(PercorsoPng) as TextureImporter
                              ?? throw new InvalidOperationException($"{PercorsoPng} non è una texture.");
            importatore.textureType = TextureImporterType.Sprite;
            importatore.spriteImportMode = SpriteImportMode.Single;
            importatore.mipmapEnabled = false;
            importatore.isReadable = true;
            importatore.alphaIsTransparency = true;
            importatore.sRGBTexture = true;
            importatore.textureCompression = TextureImporterCompression.Uncompressed;
            importatore.maxTextureSize = MassimoLatoTexture;
            importatore.SaveAndReimport();
        }

        /// <summary>Il <see cref="DatiMappa"/> si aggiorna al suo posto: la mappa in scena punta sempre allo stesso asset.</summary>
        static DatiMappa SalvaDati(Texture2D texture, Rect mondo)
        {
            var dati = AssetDatabase.LoadAssetAtPath<DatiMappa>(PercorsoDati);
            if (dati == null)
            {
                dati = ScriptableObject.CreateInstance<DatiMappa>();
                dati.Imposta(texture, mondo, 0f);
                AssetDatabase.CreateAsset(dati, PercorsoDati);
                return dati;
            }
            dati.Imposta(texture, mondo, 0f);
            EditorUtility.SetDirty(dati);
            return dati;
        }

        /// <summary>La schermata in scena: UIDocument con l'albero della mappa e <see cref="MappaLucio"/> sulle sue cose.</summary>
        static void CreaSchermata(DatiMappa dati, ConfigMappa config, ControlloreLucio lucio)
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PercorsoUxml)
                       ?? throw new InvalidOperationException($"Manca {PercorsoUxml}");
            var mappa = Object.FindAnyObjectByType<MappaCitta>()
                        ?? throw new InvalidOperationException("Manca la MappaCitta: chiama CostruttoreOsservazione prima.");
            var go = new GameObject("Mappa della città");
            var documento = go.AddComponent<UIDocument>();
            documento.panelSettings = CostruttoreHud.Pannello();
            documento.visualTreeAsset = uxml;
            var mappaLucio = go.AddComponent<MappaLucio>();
            mappaLucio.Imposta(dati, config, mappa, lucio);
        }
    }
}
