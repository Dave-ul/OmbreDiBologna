using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La texture della nebbia: il colore dato (la carta) con l'alfa che segue la copertura, campionata dalla griglia con
    /// interpolazione lineare, così il bordo scoperto resta sfumato e non a scalini.
    /// </summary>
    public static class TessituraNebbia
    {
        public static Color32[] Crea(NebbiaMappa nebbia, int larghezza, int altezza, Color colore, float opacitaMassima)
        {
            if (nebbia == null) throw new ArgumentNullException(nameof(nebbia));
            if (larghezza <= 0) throw new ArgumentOutOfRangeException(nameof(larghezza), larghezza, "servono almeno un pixel");
            if (altezza <= 0) throw new ArgumentOutOfRangeException(nameof(altezza), altezza, "servono almeno un pixel");
            var tinta = (Color32)colore;
            var opacita = Mathf.Clamp01(opacitaMassima) * 255f;
            var pixel = new Color32[larghezza * altezza];
            for (var y = 0; y < altezza; y++)
                for (var x = 0; x < larghezza; x++)
                {
                    var uv = new Vector2((x + 0.5f) / larghezza, (y + 0.5f) / altezza);
                    var valore = Mathf.Clamp01(Copertura(nebbia, uv));
                    pixel[y * larghezza + x] = new Color32(tinta.r, tinta.g, tinta.b, (byte)Mathf.RoundToInt(valore * opacita));
                }
            return pixel;
        }

        /// <summary>La copertura nel punto, interpolata tra i centri delle quattro celle vicine.</summary>
        static float Copertura(NebbiaMappa nebbia, Vector2 uv)
        {
            var lato = nebbia.Lato;
            var griglia = new Vector2(uv.x * lato - 0.5f, uv.y * lato - 0.5f);
            var x0 = Mathf.Clamp(Mathf.FloorToInt(griglia.x), 0, lato - 1);
            var y0 = Mathf.Clamp(Mathf.FloorToInt(griglia.y), 0, lato - 1);
            var x1 = Mathf.Clamp(x0 + 1, 0, lato - 1);
            var y1 = Mathf.Clamp(y0 + 1, 0, lato - 1);
            var fx = Mathf.Clamp01(griglia.x - x0);
            var fy = Mathf.Clamp01(griglia.y - y0);
            var basso = Mathf.Lerp(nebbia.Copertura(x0, y0), nebbia.Copertura(x1, y0), fx);
            var alto = Mathf.Lerp(nebbia.Copertura(x0, y1), nebbia.Copertura(x1, y1), fx);
            return Mathf.Lerp(basso, alto, fy);
        }
    }
}
