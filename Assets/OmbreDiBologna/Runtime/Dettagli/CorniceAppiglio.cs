using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Segmenti della cornice vista di un appiglio: la cornice si interrompe dove passa una finestra o un
    /// portone, lasciando un piccolo margine. L'appiglio resta intero: cambia solo il pezzo da vedere.
    /// </summary>
    public static class CorniceAppiglio
    {
        public static List<(float da, float a)> Segmenti(float centro, float larghezza,
            IReadOnlyList<(float da, float a)> fori, float margine, float minima = 0.15f)
        {
            if (larghezza <= 0f) throw new ArgumentOutOfRangeException(nameof(larghezza), larghezza, "larghezza non positiva");
            if (margine < 0f) throw new ArgumentOutOfRangeException(nameof(margine), margine, "margine negativo");
            var x0 = centro - larghezza * 0.5f;
            var x1 = centro + larghezza * 0.5f;
            var tagli = new List<(float da, float a)>();
            if (fori != null)
                foreach (var (da, a) in fori)
                {
                    var inizio = Mathf.Max(x0, Mathf.Min(da, a) - margine);
                    var fine = Mathf.Min(x1, Mathf.Max(da, a) + margine);
                    if (fine > x0 && inizio < x1 && fine > inizio) tagli.Add((inizio, fine));
                }
            tagli.Sort((x, y) => x.da.CompareTo(y.da));
            var segmenti = new List<(float da, float a)>();
            var cursore = x0;
            var uniti = new List<(float da, float a)>();
            foreach (var t in tagli)
            {
                if (uniti.Count == 0 || t.da > uniti[^1].a) uniti.Add(t);
                else if (t.a > uniti[^1].a) uniti[^1] = (uniti[^1].da, t.a);
            }
            foreach (var t in uniti)
            {
                if (t.da - cursore >= minima) segmenti.Add((cursore, t.da));
                cursore = Mathf.Max(cursore, t.a);
            }
            if (x1 - cursore >= minima) segmenti.Add((cursore, x1));
            return segmenti;
        }
    }
}
