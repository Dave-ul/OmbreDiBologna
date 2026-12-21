using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// UV del suolo: i rettangoli lunghi si spezzano e ogni pezzo toglie il numero intero di ripetizioni del
    /// proprio centro, così le coordinate restano piccole (stanno in Float16) e la trama resta continua.
    /// </summary>
    public static class UvSuolo
    {
        public const float LunghezzaMassima = 60f;

        /// <summary>Spezza un rettangolo più lungo del massimo lungo il lato lungo.</summary>
        public static List<RettangoloSuolo> Spezza(RettangoloSuolo r, float massimo = LunghezzaMassima)
        {
            if (massimo <= 0f) throw new ArgumentOutOfRangeException(nameof(massimo), massimo, "massimo non positivo");
            var pezzi = new List<RettangoloSuolo>();
            var dimensione = r.Massimo - r.Minimo;
            var colonne = Mathf.Max(1, Mathf.CeilToInt(dimensione.x / massimo));
            var righe = Mathf.Max(1, Mathf.CeilToInt(dimensione.y / massimo));
            for (var c = 0; c < colonne; c++)
            for (var rg = 0; rg < righe; rg++)
            {
                var x0 = r.Minimo.x + dimensione.x * c / colonne;
                var x1 = r.Minimo.x + dimensione.x * (c + 1) / colonne;
                var y0 = r.Minimo.y + dimensione.y * rg / righe;
                var y1 = r.Minimo.y + dimensione.y * (rg + 1) / righe;
                pezzi.Add(new RettangoloSuolo(new Vector2(x0, y0), new Vector2(x1, y1)));
            }
            return pezzi;
        }

        /// <summary>Il numero intero di ripetizioni da togliere per il punto dato.</summary>
        public static Vector2 Spostamento(Vector2 centro, float passo)
        {
            if (passo <= 0f) throw new ArgumentOutOfRangeException(nameof(passo), passo, "passo non positivo");
            return new Vector2(Mathf.Floor(centro.x / passo), Mathf.Floor(centro.y / passo));
        }

        /// <summary>UF di un quadrato: metri divisi il passo, meno lo spostamento del suo centro.</summary>
        public static Vector2[] UvQuadrato(Vector2 minimo, Vector2 massimo, float passo)
        {
            var spostamento = Spostamento((minimo + massimo) * 0.5f, passo);
            return new[]
            {
                new Vector2(minimo.x, minimo.y) / passo - spostamento,
                new Vector2(minimo.x, massimo.y) / passo - spostamento,
                new Vector2(massimo.x, massimo.y) / passo - spostamento,
                new Vector2(massimo.x, minimo.y) / passo - spostamento,
            };
        }

        /// <summary>UV in metri spostate del numero intero di ripetizioni del centro del poligono.</summary>
        public static Vector2[] UvCentrate(IReadOnlyList<Vector2> punti, float passo, out Vector2 spostamento)
        {
            if (punti == null || punti.Count == 0) throw new ArgumentException("Servono i punti.", nameof(punti));
            var centro = Vector2.zero;
            foreach (var p in punti) centro += p;
            centro /= punti.Count;
            spostamento = Spostamento(centro, passo);
            var uv = new Vector2[punti.Count];
            for (var i = 0; i < punti.Count; i++) uv[i] = punti[i] / passo - spostamento;
            return uv;
        }

        /// <summary>Spezza un poligono con linee orizzontali e verticali ogni <paramref name="massimo"/> metri.</summary>
        public static List<List<Vector2>> PoligoniSpezzati(IReadOnlyList<Vector2> poligono, float massimo = LunghezzaMassima)
        {
            if (poligono == null || poligono.Count < 3) return new List<List<Vector2>>();
            if (massimo <= 0f) throw new ArgumentOutOfRangeException(nameof(massimo), massimo, "massimo non positivo");
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in poligono) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            var massimi = new List<List<Vector2>> { new(poligono) };
            var passoX = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / massimo));
            var passoY = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / massimo));
            for (var i = 1; i < passoX; i++) massimi = Taglia(massimi, min.x + (max.x - min.x) * i / passoX, true);
            for (var i = 1; i < passoY; i++) massimi = Taglia(massimi, min.y + (max.y - min.y) * i / passoY, false);
            return massimi.FindAll(p => p.Count >= 3);
        }

        static List<List<Vector2>> Taglia(List<List<Vector2>> poligoni, float coordinata, bool verticale)
        {
            var risultati = new List<List<Vector2>>();
            foreach (var poligono in poligoni)
            {
                var sinistra = Clip(poligono, coordinata, verticale, true);
                var destra = Clip(poligono, coordinata, verticale, false);
                if (sinistra.Count >= 3) risultati.Add(sinistra);
                if (destra.Count >= 3) risultati.Add(destra);
            }
            return risultati;
        }

        /// <summary>Una metà del poligono tagliato da una retta (coordinata minore o maggiore).</summary>
        static List<Vector2> Clip(IReadOnlyList<Vector2> poligono, float coordinata, bool verticale, bool minore)
        {
            var risultato = new List<Vector2>();
            for (var i = 0; i < poligono.Count; i++)
            {
                var a = poligono[i];
                var b = poligono[(i + 1) % poligono.Count];
                var da = (verticale ? a.x : a.y) - coordinata;
                var db = (verticale ? b.x : b.y) - coordinata;
                var dentroA = minore ? da <= 0f : da >= 0f;
                var dentroB = minore ? db <= 0f : db >= 0f;
                if (dentroA) risultato.Add(a);
                if (dentroA != dentroB && Mathf.Abs(da - db) > 1e-6f)
                {
                    var t = -da / (db - da);
                    risultato.Add(Vector2.Lerp(a, b, t));
                }
            }
            return risultato;
        }
    }
}
