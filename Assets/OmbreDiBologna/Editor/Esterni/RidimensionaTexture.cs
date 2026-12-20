using System;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Riduce una PNG al lato massimo dato con campionamento bilineare; se ci sta già la lascia com'è.</summary>
    public static class RidimensionaTexture
    {
        public static byte[] Se(byte[] sorgente, int latoMassimo, string nome)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(sorgente))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new InvalidOperationException($"Non riesco a leggere la texture {nome}.");
            }
            var larghezza = texture.width;
            var altezza = texture.height;
            if (larghezza <= latoMassimo && altezza <= latoMassimo)
            {
                UnityEngine.Object.DestroyImmediate(texture);
                return sorgente;
            }
            var fattore = latoMassimo / (float)Mathf.Max(larghezza, altezza);
            var nuovaLarghezza = Mathf.Max(1, Mathf.RoundToInt(larghezza * fattore));
            var nuovaAltezza = Mathf.Max(1, Mathf.RoundToInt(altezza * fattore));
            var pixel = texture.GetPixels32();
            UnityEngine.Object.DestroyImmediate(texture);
            var scalata = new Color32[nuovaLarghezza * nuovaAltezza];
            for (var y = 0; y < nuovaAltezza; y++)
            for (var x = 0; x < nuovaLarghezza; x++)
                scalata[y * nuovaLarghezza + x] = Campiona(pixel, larghezza, altezza,
                    (x + 0.5f) * larghezza / nuovaLarghezza - 0.5f,
                    (y + 0.5f) * altezza / nuovaAltezza - 0.5f);
            var risultato = new Texture2D(nuovaLarghezza, nuovaAltezza, TextureFormat.RGBA32, false);
            risultato.SetPixels32(scalata);
            risultato.Apply();
            var png = risultato.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(risultato);
            return png;
        }

        static Color32 Campiona(Color32[] pixel, int larghezza, int altezza, float x, float y)
        {
            var x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, larghezza - 1);
            var y0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, altezza - 1);
            var x1 = Mathf.Min(x0 + 1, larghezza - 1);
            var y1 = Mathf.Min(y0 + 1, altezza - 1);
            var fx = Mathf.Clamp01(x - Mathf.Floor(x));
            var fy = Mathf.Clamp01(y - Mathf.Floor(y));
            var a = Color.Lerp(pixel[y0 * larghezza + x0], pixel[y0 * larghezza + x1], fx);
            var b = Color.Lerp(pixel[y1 * larghezza + x0], pixel[y1 * larghezza + x1], fx);
            return Color.Lerp(a, b, fy);
        }
    }
}
