using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La tela della pianta antica: pixel Color32 con origine in basso a sinistra e primitive di disegno pure, che il builder
    /// userà per dipingere strade, isolati, mura, canali e tratteggi. Tutto quello che esce dalla tela si taglia, senza errori.
    /// </summary>
    public sealed class TelaPianta
    {
        const float QuasiZero = 1e-8f;

        readonly Color32[] pixel;

        public TelaPianta(int larghezza, int altezza)
        {
            if (larghezza <= 0)
                throw new ArgumentOutOfRangeException(nameof(larghezza), larghezza, "la tela vuole almeno un pixel");
            if (altezza <= 0) throw new ArgumentOutOfRangeException(nameof(altezza), altezza, "la tela vuole almeno un pixel");
            Larghezza = larghezza;
            Altezza = altezza;
            pixel = new Color32[larghezza * altezza];
        }

        public int Larghezza { get; }
        public int Altezza { get; }
        public Color32[] Pixel => pixel;

        public Color32 Leggi(int x, int y)
        {
            if (x < 0 || x >= Larghezza) throw new ArgumentOutOfRangeException(nameof(x), x, $"la tela è larga {Larghezza}");
            if (y < 0 || y >= Altezza) throw new ArgumentOutOfRangeException(nameof(y), y, $"la tela è alta {Altezza}");
            return pixel[y * Larghezza + x];
        }

        public void Riempi(Color32 colore)
        {
            for (var i = 0; i < pixel.Length; i++) pixel[i] = colore;
        }

        /// <summary>Colora un pixel se sta nella tela; fuori non fa niente (chi disegna non deve controllare i bordi).</summary>
        public void Colora(int x, int y, Color32 colore)
        {
            if (x < 0 || x >= Larghezza || y < 0 || y >= Altezza) return;
            pixel[y * Larghezza + x] = colore;
        }

        /// <summary>Segmento spesso <paramref name="spessore"/> pixel, con i capi tondi.</summary>
        public void Linea(Vector2 da, Vector2 a, float spessore, Color32 colore)
        {
            if (spessore <= 0f) throw new ArgumentOutOfRangeException(nameof(spessore), spessore, "lo spessore deve essere positivo");
            var raggio = spessore * 0.5f;
            Limiti(Mathf.Min(da.x, a.x) - raggio, Mathf.Max(da.x, a.x) + raggio,
                Mathf.Min(da.y, a.y) - raggio, Mathf.Max(da.y, a.y) + raggio, out var daX, out var aX, out var daY, out var aY);
            for (var y = daY; y <= aY; y++)
                for (var x = daX; x <= aX; x++)
                    if (DistanzaDalSegmento(Centro(x, y), da, a) <= raggio) pixel[y * Larghezza + x] = colore;
        }

        /// <summary>Poligono pieno (regola pari-dispari), con i vertici in pixel.</summary>
        public void Poligono(IReadOnlyList<Vector2> vertici, Color32 colore)
        {
            if (vertici == null) throw new ArgumentNullException(nameof(vertici));
            if (vertici.Count < 3) return;
            Limiti(vertici, out var daX, out var aX, out var daY, out var aY);
            for (var y = daY; y <= aY; y++)
                for (var x = daX; x <= aX; x++)
                    if (Dentro(vertici, Centro(x, y))) pixel[y * Larghezza + x] = colore;
        }

        /// <summary>
        /// Tratteggio a 45° dentro il poligono: una banda di <paramref name="spessore"/> pixel ogni <paramref name="passo"/>,
        /// misurati lungo la diagonale (il conteggio è su x + y).
        /// </summary>
        public void Tratteggio(IReadOnlyList<Vector2> vertici, float passo, float spessore, Color32 colore)
        {
            if (vertici == null) throw new ArgumentNullException(nameof(vertici));
            if (passo <= 0f) throw new ArgumentOutOfRangeException(nameof(passo), passo, "il passo deve essere positivo");
            if (spessore <= 0f) throw new ArgumentOutOfRangeException(nameof(spessore), spessore, "lo spessore deve essere positivo");
            if (vertici.Count < 3) return;
            var larghezzaBanda = Mathf.Min(spessore, passo);
            Limiti(vertici, out var daX, out var aX, out var daY, out var aY);
            for (var y = daY; y <= aY; y++)
                for (var x = daX; x <= aX; x++)
                    if ((x + y) % passo < larghezzaBanda && Dentro(vertici, Centro(x, y))) pixel[y * Larghezza + x] = colore;
        }

        /// <summary>Cerchio pieno.</summary>
        public void Cerchio(Vector2 centro, float raggio, Color32 colore)
        {
            if (raggio <= 0f) throw new ArgumentOutOfRangeException(nameof(raggio), raggio, "il raggio deve essere positivo");
            Limiti(centro.x - raggio, centro.x + raggio, centro.y - raggio, centro.y + raggio,
                out var daX, out var aX, out var daY, out var aY);
            for (var y = daY; y <= aY; y++)
                for (var x = daX; x <= aX; x++)
                    if (Vector2.Distance(Centro(x, y), centro) <= raggio) pixel[y * Larghezza + x] = colore;
        }

        /// <summary>Il centro del pixel in coordinate della tela.</summary>
        static Vector2 Centro(int x, int y) => new(x + 0.5f, y + 0.5f);

        void Limiti(IReadOnlyList<Vector2> vertici, out int daX, out int aX, out int daY, out int aY)
        {
            var minX = float.MaxValue;
            var maxX = float.MinValue;
            var minY = float.MaxValue;
            var maxY = float.MinValue;
            foreach (var vertice in vertici)
            {
                minX = Mathf.Min(minX, vertice.x);
                maxX = Mathf.Max(maxX, vertice.x);
                minY = Mathf.Min(minY, vertice.y);
                maxY = Mathf.Max(maxY, vertice.y);
            }
            Limiti(minX, maxX, minY, maxY, out daX, out aX, out daY, out aY);
        }

        /// <summary>L'ingombro in pixel, già ritagliato sulla tela.</summary>
        void Limiti(float minX, float maxX, float minY, float maxY, out int daX, out int aX, out int daY, out int aY)
        {
            daX = Mathf.Max(0, Mathf.FloorToInt(minX));
            aX = Mathf.Min(Larghezza - 1, Mathf.FloorToInt(maxX));
            daY = Mathf.Max(0, Mathf.FloorToInt(minY));
            aY = Mathf.Min(Altezza - 1, Mathf.FloorToInt(maxY));
        }

        static float DistanzaDalSegmento(Vector2 punto, Vector2 da, Vector2 a)
        {
            var segmento = a - da;
            var quadrato = segmento.sqrMagnitude;
            if (quadrato <= QuasiZero) return Vector2.Distance(punto, da);
            var t = Mathf.Clamp01(Vector2.Dot(punto - da, segmento) / quadrato);
            return Vector2.Distance(punto, da + segmento * t);
        }

        /// <summary>Dentro un poligono con la regola pari-dispari.</summary>
        static bool Dentro(IReadOnlyList<Vector2> vertici, Vector2 punto)
        {
            var dentro = false;
            for (int i = 0, j = vertici.Count - 1; i < vertici.Count; j = i++)
            {
                var a = vertici[i];
                var b = vertici[j];
                if (a.y > punto.y == b.y > punto.y) continue;
                if (punto.x < (b.x - a.x) * (punto.y - a.y) / (b.y - a.y) + a.x) dentro = !dentro;
            }
            return dentro;
        }
    }
}
