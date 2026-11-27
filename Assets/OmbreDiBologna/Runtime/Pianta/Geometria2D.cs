using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Poligoni e segmenti sul piano della pianta (x est, y nord). I poligoni non ripetono il primo punto.</summary>
    public static class Geometria2D
    {
        const float Parallele = 1e-9f;

        public static float AreaConSegno(IReadOnlyList<Vector2> poligono)
        {
            if (poligono.Count < 3) return 0f;
            var o = poligono[0];
            double doppia = 0;
            for (var i = 1; i < poligono.Count - 1; i++)
            {
                var a = poligono[i] - o;
                var b = poligono[i + 1] - o;
                doppia += (double)a.x * b.y - (double)b.x * a.y;
            }
            return (float)(doppia * 0.5);
        }

        public static float Area(IReadOnlyList<Vector2> poligono) => Mathf.Abs(AreaConSegno(poligono));

        public static Vector2 Baricentro(IReadOnlyList<Vector2> poligono)
        {
            var o = poligono[0];
            double area = 0, x = 0, y = 0;
            for (var i = 1; i < poligono.Count - 1; i++)
            {
                var a = poligono[i] - o;
                var b = poligono[i + 1] - o;
                var doppia = (double)a.x * b.y - (double)b.x * a.y;
                area += doppia;
                x += (a.x + b.x) * doppia;
                y += (a.y + b.y) * doppia;
            }
            if (System.Math.Abs(area) < Parallele) return Media(poligono);
            return o + new Vector2((float)(x / (3 * area)), (float)(y / (3 * area)));
        }

        /// <summary>Un punto sicuramente dentro: il baricentro se ci cade, altrimenti il centro del tratto più largo alla sua quota.</summary>
        public static Vector2 PuntoInterno(IReadOnlyList<Vector2> poligono)
        {
            var baricentro = Baricentro(poligono);
            if (Contiene(poligono, baricentro)) return baricentro;
            var y = baricentro.y;
            var tagli = new List<float>();
            for (int i = 0, j = poligono.Count - 1; i < poligono.Count; j = i++)
            {
                var a = poligono[i];
                var b = poligono[j];
                if ((a.y > y) != (b.y > y)) tagli.Add(a.x + (y - a.y) / (b.y - a.y) * (b.x - a.x));
            }
            tagli.Sort();
            var migliore = baricentro;
            var larghezza = 0f;
            for (var k = 0; k + 1 < tagli.Count; k += 2)
            {
                if (tagli[k + 1] - tagli[k] <= larghezza) continue;
                larghezza = tagli[k + 1] - tagli[k];
                migliore = new Vector2((tagli[k] + tagli[k + 1]) * 0.5f, y);
            }
            return migliore;
        }

        public static bool Contiene(IReadOnlyList<Vector2> poligono, Vector2 punto)
        {
            var dentro = false;
            for (int i = 0, j = poligono.Count - 1; i < poligono.Count; j = i++)
            {
                var a = poligono[i];
                var b = poligono[j];
                if ((a.y > punto.y) != (b.y > punto.y) &&
                    punto.x < a.x + (punto.y - a.y) / (b.y - a.y) * (b.x - a.x))
                    dentro = !dentro;
            }
            return dentro;
        }

        /// <summary>Incrocio dei segmenti ab e cd: t lungo ab, u lungo cd, entrambi tra 0 e 1.</summary>
        public static bool Incrocio(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out float t, out float u)
        {
            var r = b - a;
            var s = d - c;
            var denominatore = Croce(r, s);
            t = u = 0f;
            if (Mathf.Abs(denominatore) < Parallele) return false;
            var ac = c - a;
            t = Croce(ac, s) / denominatore;
            u = Croce(ac, r) / denominatore;
            return t is >= 0f and <= 1f && u is >= 0f and <= 1f;
        }

        /// <summary>Parametro della proiezione di p su ab (0 in a, 1 in b) e distanza dal segmento.</summary>
        public static float Proiezione(Vector2 a, Vector2 b, Vector2 p, out float distanza)
        {
            var ab = b - a;
            var lunghezza2 = ab.sqrMagnitude;
            var t = lunghezza2 < Parallele ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / lunghezza2);
            distanza = Vector2.Distance(a + ab * t, p);
            return t;
        }

        /// <summary>Le parti della linea che stanno dentro il poligono, tagliate esattamente sul bordo.</summary>
        public static List<List<Vector2>> Ritaglia(IReadOnlyList<Vector2> linea, IReadOnlyList<Vector2> poligono) =>
            Pezzi(linea, poligono, true);

        /// <summary>Le parti della linea che stanno fuori dal poligono, tagliate esattamente sul bordo.</summary>
        public static List<List<Vector2>> RitagliaFuori(IReadOnlyList<Vector2> linea, IReadOnlyList<Vector2> poligono) =>
            Pezzi(linea, poligono, false);

        static List<List<Vector2>> Pezzi(IReadOnlyList<Vector2> linea, IReadOnlyList<Vector2> poligono, bool dentro)
        {
            var pezzi = new List<List<Vector2>>();
            List<Vector2> corrente = null;
            for (var i = 0; i + 1 < linea.Count; i++)
            {
                var tagli = TagliSulBordo(linea[i], linea[i + 1], poligono);
                for (var k = 0; k + 1 < tagli.Count; k++)
                {
                    var da = Vector2.Lerp(linea[i], linea[i + 1], tagli[k]);
                    var a = Vector2.Lerp(linea[i], linea[i + 1], tagli[k + 1]);
                    if (Contiene(poligono, (da + a) * 0.5f) != dentro)
                    {
                        corrente = null;
                        continue;
                    }
                    if (corrente == null)
                    {
                        corrente = new List<Vector2> { da };
                        pezzi.Add(corrente);
                    }
                    corrente.Add(a);
                }
            }
            return pezzi;
        }

        static List<float> TagliSulBordo(Vector2 a, Vector2 b, IReadOnlyList<Vector2> poligono)
        {
            var tagli = new List<float> { 0f, 1f };
            for (int i = 0, j = poligono.Count - 1; i < poligono.Count; j = i++)
                if (Incrocio(a, b, poligono[j], poligono[i], out var t, out _) && t > 0f && t < 1f)
                    tagli.Add(t);
            tagli.Sort();
            return tagli;
        }

        public static float Croce(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static Vector2 Media(IReadOnlyList<Vector2> punti) =>
            punti.Aggregate(Vector2.zero, (somma, p) => somma + p) / punti.Count;
    }
}
