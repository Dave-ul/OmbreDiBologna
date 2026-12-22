using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le particelle del Kenney Particle Pack hanno il fondo nero opaco: con la fusione normale si vedrebbero come quadrati
    /// scuri. Qui la luminosità diventa trasparenza su bianco; chi ha già la trasparenza resta com'è.
    /// </summary>
    public static class TrasparenzaParticelle
    {
        public static byte[] Se(byte[] png)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(png)) return png;
                var pixel = texture.GetPixels32();
                if (!Converti(pixel)) return png;
                var trasparente = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
                trasparente.SetPixels32(pixel);
                var risultato = trasparente.EncodeToPNG();
                Object.DestroyImmediate(trasparente);
                return risultato;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Falso, e niente cambia, se almeno un pixel è già trasparente.</summary>
        public static bool Converti(Color32[] pixel)
        {
            foreach (var p in pixel)
                if (p.a < byte.MaxValue) return false;
            for (var i = 0; i < pixel.Length; i++)
            {
                var luce = (byte)Mathf.Max(pixel[i].r, Mathf.Max(pixel[i].g, pixel[i].b));
                pixel[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, luce);
            }
            return true;
        }
    }
}
