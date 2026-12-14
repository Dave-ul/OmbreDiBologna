using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Cubi di prova con normali per faccia. Le facce stanno una dopo l'altra, quattro vertici ognuna,
    /// nell'ordine +X, -X, +Y, -Y, +Z, -Z.
    /// </summary>
    public static class MeshDiProva
    {
        public const int VerticiPerFaccia = 4;

        public readonly struct Blocco
        {
            public readonly Vector3[] Vertici;
            public readonly Vector3[] Normali;
            public readonly int[] Triangoli;

            public Blocco(Vector3[] vertici, Vector3[] normali, int[] triangoli)
            {
                Vertici = vertici;
                Normali = normali;
                Triangoli = triangoli;
            }
        }

        /// <summary>Da +X a -X il primo vertice è sul lato minore di X, il secondo su quello maggiore.</summary>
        public static Blocco Cubo(Vector3 minimo, Vector3 massimo)
        {
            var (x0, y0, z0) = (minimo.x, minimo.y, minimo.z);
            var (x1, y1, z1) = (massimo.x, massimo.y, massimo.z);
            var vertici = new List<Vector3>();
            var normali = new List<Vector3>();
            var triangoli = new List<int>();
            Quad(vertici, normali, triangoli, Vector3.right,
                new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1));
            Quad(vertici, normali, triangoli, Vector3.left,
                new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0));
            Quad(vertici, normali, triangoli, Vector3.up,
                new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0));
            Quad(vertici, normali, triangoli, Vector3.down,
                new Vector3(x0, y0, z1), new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1));
            Quad(vertici, normali, triangoli, Vector3.forward,
                new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1));
            Quad(vertici, normali, triangoli, Vector3.back,
                new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0));
            return new Blocco(vertici.ToArray(), normali.ToArray(), triangoli.ToArray());
        }

        /// <summary>Un solo quad con la normale data; i vertici in ordine lungo il perimetro.</summary>
        public static Blocco Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normale)
        {
            var vertici = new List<Vector3>();
            var normali = new List<Vector3>();
            var triangoli = new List<int>();
            Quad(vertici, normali, triangoli, normale, a, b, c, d);
            return new Blocco(vertici.ToArray(), normali.ToArray(), triangoli.ToArray());
        }

        static void Quad(List<Vector3> vertici, List<Vector3> normali, List<int> triangoli, Vector3 normale,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var primo = vertici.Count;
            vertici.Add(a);
            vertici.Add(b);
            vertici.Add(c);
            vertici.Add(d);
            for (var i = 0; i < VerticiPerFaccia; i++) normali.Add(normale);
            triangoli.Add(primo);
            triangoli.Add(primo + 1);
            triangoli.Add(primo + 2);
            triangoli.Add(primo);
            triangoli.Add(primo + 2);
            triangoli.Add(primo + 3);
        }
    }
}
