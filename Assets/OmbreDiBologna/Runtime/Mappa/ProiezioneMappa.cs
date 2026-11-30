using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La corrispondenza tra il rettangolo di mondo della mappa (metri di gioco: x est, y nord) e le uv 0..1 della tela:
    /// il rettangolo si allarga di un margine, così la città non tocca i bordi del disegno.
    /// </summary>
    public readonly struct ProiezioneMappa
    {
        public ProiezioneMappa(Rect mondo, float margine)
        {
            if (mondo.width <= 0f)
                throw new ArgumentOutOfRangeException(nameof(mondo), mondo.width, "la larghezza del mondo deve essere positiva");
            if (mondo.height <= 0f)
                throw new ArgumentOutOfRangeException(nameof(mondo), mondo.height, "l'altezza del mondo deve essere positiva");
            if (margine < 0f)
                throw new ArgumentOutOfRangeException(nameof(margine), margine, "il margine non può essere negativo");
            Mondo = mondo;
            Interno = new Rect(mondo.xMin - margine, mondo.yMin - margine, mondo.width + margine * 2f,
                mondo.height + margine * 2f);
        }

        /// <summary>Il rettangolo della città, in metri di gioco.</summary>
        public Rect Mondo { get; }

        /// <summary>Il rettangolo che finisce nella tela: <see cref="Mondo"/> più il margine.</summary>
        public Rect Interno { get; }

        public Vector2 InUv(Vector2 mondo) => new(
            (mondo.x - Interno.xMin) / Interno.width,
            (mondo.y - Interno.yMin) / Interno.height);

        public Vector2 InMondo(Vector2 uv) => new(
            Interno.xMin + uv.x * Interno.width,
            Interno.yMin + uv.y * Interno.height);
    }
}
