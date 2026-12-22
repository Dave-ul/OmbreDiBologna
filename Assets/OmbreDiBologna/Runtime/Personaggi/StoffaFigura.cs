using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Mette una griglia di punti in un capo: righe dall'alto in basso, colonne per angolo crescente, facce verso fuori.
    /// Ogni faccia ha la sua zona di colore: i vertici si duplicano ai confini, così il colore è netto, ma la normale resta liscia.
    /// </summary>
    public static class StoffaFigura
    {
        const float AreaMinima = 1e-7f;

        public static void Griglia(DatiCapo d, Vector3[,] p, Func<int, int, float> tono, Func<int, int, ZonaFigura> zona,
            Func<Vector3, PesoOsso[]> pesi, bool chiusa, bool doppia = false)
        {
            var righe = p.GetLength(0);
            var colonne = p.GetLength(1);
            var vertici = new Dictionary<(int, int, ZonaFigura, bool), int>();

            int Vertice(int r, int c, ZonaFigura z, bool rovescio)
            {
                c %= colonne;
                if (vertici.TryGetValue((r, c, z, rovescio), out var pronto)) return pronto;
                var indice = d.Aggiungi(p[r, c], z, pesi(p[r, c]));
                var v = d.Vertici[indice];
                v.Normale = Normale(p, r, c, chiusa) * (rovescio ? -1f : 1f);
                v.Tono = tono(r, c) * (rovescio ? 0.7f : 1f);
                return vertici[(r, c, z, rovescio)] = indice;
            }

            void Faccia((int r, int c) a, (int r, int c) b, (int r, int c) e, ZonaFigura z)
            {
                var pa = p[a.r, a.c % colonne];
                if (Vector3.Cross(p[b.r, b.c % colonne] - pa, p[e.r, e.c % colonne] - pa).magnitude < AreaMinima) return;
                d.Triangolo(Vertice(a.r, a.c, z, false), Vertice(b.r, b.c, z, false), Vertice(e.r, e.c, z, false));
                if (doppia) d.Triangolo(Vertice(a.r, a.c, z, true), Vertice(e.r, e.c, z, true), Vertice(b.r, b.c, z, true));
            }

            for (var r = 0; r + 1 < righe; r++)
            for (var c = 0; c < (chiusa ? colonne : colonne - 1); c++)
            {
                var z = zona(r, c);
                Faccia((r + 1, c), (r, c + 1), (r, c), z);
                Faccia((r + 1, c), (r + 1, c + 1), (r, c + 1), z);
            }
        }

        static Vector3 Normale(Vector3[,] p, int r, int c, bool chiusa)
        {
            var righe = p.GetLength(0);
            var colonne = p.GetLength(1);
            var prima = chiusa ? (c + colonne - 1) % colonne : Mathf.Max(0, c - 1);
            var dopo = chiusa ? (c + 1) % colonne : Mathf.Min(colonne - 1, c + 1);
            var lungo = p[r, dopo] - p[r, prima];
            var giu = p[Mathf.Min(righe - 1, r + 1), c] - p[Mathf.Max(0, r - 1), c];
            var n = Vector3.Cross(giu, lungo);
            return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
        }

        /// <summary>Un poligono convesso posato sulla superficie: punti in metri (destra, alto) attorno a un angolo e a una quota, in senso antiorario.</summary>
        public static void Toppa(DatiCapo d, SuperficieFigura superficie, float angolo, float quota, float fuori, ZonaFigura zona,
            Func<Vector3, PesoOsso[]> pesi, params Vector2[] punti)
        {
            var raggio = Mathf.Max(0.05f, superficie.Raggio(quota, angolo));
            var primo = d.Vertici.Count;
            foreach (var u in punti)
            {
                var a = angolo + u.x / raggio;
                var p = superficie.Punto(quota + u.y, a, fuori);
                d.Vertici[d.Aggiungi(p, zona, pesi(p))].Normale = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            }
            for (var i = 1; i + 1 < punti.Length; i++) d.Triangolo(primo, primo + i, primo + i + 1);
        }

        /// <summary>Una striscia lungo una linea di punti, larga secondo la mezza larghezza di ogni riga.</summary>
        public static void Nastro(DatiCapo d, IReadOnlyList<Vector3> linea, Func<int, Vector3> mezza, ZonaFigura zona,
            Func<Vector3, PesoOsso[]> pesi, bool doppia)
        {
            var p = new Vector3[linea.Count, 2];
            for (var r = 0; r < linea.Count; r++)
            {
                p[r, 0] = linea[r] - mezza(r);
                p[r, 1] = linea[r] + mezza(r);
            }
            Griglia(d, p, (r, c) => c == 0 ? 0.85f : 1f, (r, c) => zona, pesi, false, doppia);
        }
    }
}
