using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I candidati CC0 della guida di stile: dalla cartella degli asset scaricati (fuori dal repo) copia solo la mappa
    /// diffusa, la riduce al lato della voce e la mette in Esterni/&lt;fonte&gt;/&lt;nome&gt;.png con le impostazioni comuni.
    /// I file sorgente sono di Poly Haven (JPG nella cartella della texture) o di ambientCG (ZIP con la Color).
    /// </summary>
    public static class ImportaCc0
    {
        public const string FontePolyHaven = "PolyHaven";
        public const string FonteAmbientCg = "ambientCG";
        /// <summary>La cartella degli asset scaricati, fuori dal repo: libera, non finisce nella build.</summary>
        static string CartellaSorgenti => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Unity/Progetti/Ombre di Bologna/Asset scaricati");

        public static string Percorso(string nome)
        {
            var polihaven = Percorso(FontePolyHaven, nome);
            if (File.Exists(polihaven)) return polihaven;
            var ambient = Percorso(FonteAmbientCg, nome);
            if (File.Exists(ambient)) return ambient;
            return ScegliFonte(nome) == FontePolyHaven ? polihaven : ambient;
        }

        public static string Percorso(string fonte, string nome) => $"{TextureMateriali.Esterni}/{fonte}/{nome}.png";

        /// <summary>Copia i candidati CC0 che la configurazione chiede; un file già copiato resta com'è.</summary>
        public static void Prepara(ConfigMateriali config)
        {
            foreach (var voce in config.Superfici)
            {
                if (string.IsNullOrWhiteSpace(voce.FileCc0)) continue;
                var destinazione = Percorso(voce.FileCc0);
                if (File.Exists(destinazione)) continue;
                var sorgente = ScegliFonte(voce.FileCc0);
                var pixel = Sorgente(voce.FileCc0, sorgente, out var lato);
                Scrivi(destinazione, pixel, lato, voce.Lato);
            }
        }

        static string ScegliFonte(string nome) =>
            Directory.Exists(Path.Combine(CartellaSorgenti, FontePolyHaven, "texture", nome)) ? FontePolyHaven : FonteAmbientCg;

        static Color32[] Sorgente(string nome, string fonte, out int lato)
        {
            var testura = Leggi(nome, fonte);
            lato = testura.width;
            var pixel = testura.GetPixels32();
            UnityEngine.Object.DestroyImmediate(testura);
            return pixel;
        }

        static Texture2D Leggi(string nome, string fonte)
        {
            var bytes = fonte == FontePolyHaven ? ImmaginePolyHaven(nome) : ImmagineAmbientCg(nome);
            var testura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!testura.LoadImage(bytes)) throw new InvalidDataException($"Non riesco a leggere l'immagine CC0 {nome}.");
            return testura;
        }

        static byte[] ImmaginePolyHaven(string nome)
        {
            var cartella = Path.Combine(CartellaSorgenti, FontePolyHaven, "texture", nome);
            var file = Path.Combine(cartella, $"{nome}_diff_1k.jpg");
            if (File.Exists(file)) return File.ReadAllBytes(file);
            var trovati = Directory.Exists(cartella) ? Directory.GetFiles(cartella, "*diff*.jpg") : Array.Empty<string>();
            if (trovati.Length == 0) throw new FileNotFoundException($"Manca la mappa diffusa CC0 di {nome} in {cartella}.");
            return File.ReadAllBytes(trovati[0]);
        }

        static byte[] ImmagineAmbientCg(string nome)
        {
            var file = Path.Combine(CartellaSorgenti, FonteAmbientCg, $"{nome}.zip");
            if (!File.Exists(file)) throw new FileNotFoundException($"Manca lo ZIP CC0 di {nome}: {file}.");
            using var archivio = ZipFile.OpenRead(file);
            var voce = archivio.Entries.FirstOrDefault(e => e.Name.EndsWith("_Color.jpg", StringComparison.OrdinalIgnoreCase))
                       ?? throw new FileNotFoundException($"Nello ZIP di {nome} non c'è la mappa Color.");
            using var flusso = voce.Open();
            using var memoria = new MemoryStream();
            flusso.CopyTo(memoria);
            return memoria.ToArray();
        }

        /// <summary>Riduce alla potenza di due data con campionamento bilineare, poi scrive la PNG e le impostazioni.</summary>
        static void Scrivi(string percorso, Color32[] sorgente, int latoSorgente, int lato)
        {
            var cartella = Path.GetDirectoryName(percorso);
            if (!string.IsNullOrEmpty(cartella)) AssetGenerati.AssicuraCartella(cartella);
            var scalata = new Color32[lato * lato];
            for (var y = 0; y < lato; y++)
            for (var x = 0; x < lato; x++)
                scalata[y * lato + x] = Campiona(sorgente, latoSorgente, (x + 0.5f) * latoSorgente / lato - 0.5f,
                    (y + 0.5f) * latoSorgente / lato - 0.5f);
            var testura = new Texture2D(lato, lato, TextureFormat.RGBA32, false);
            testura.SetPixels32(scalata);
            testura.Apply();
            File.WriteAllBytes(percorso, testura.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(testura);
            AssetDatabase.ImportAsset(percorso, ImportAssetOptions.ForceUpdate);
            TextureMateriali.ApplicaImpostazioni(percorso, lato);
        }

        static Color32 Campiona(Color32[] pixel, int lato, float x, float y)
        {
            var x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, lato - 1);
            var y0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, lato - 1);
            var x1 = Mathf.Min(x0 + 1, lato - 1);
            var y1 = Mathf.Min(y0 + 1, lato - 1);
            var fx = Mathf.Clamp01(x - Mathf.Floor(x));
            var fy = Mathf.Clamp01(y - Mathf.Floor(y));
            var a = Color.Lerp(pixel[y0 * lato + x0], pixel[y0 * lato + x1], fx);
            var b = Color.Lerp(pixel[y1 * lato + x0], pixel[y1 * lato + x1], fx);
            return Color.Lerp(a, b, fy);
        }
    }
}
