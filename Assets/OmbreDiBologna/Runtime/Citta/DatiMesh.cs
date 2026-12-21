using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Vertici, normali, coordinate di texture e triangoli di una mesh a facce piatte, senza toccare UnityEngine.Mesh.
    /// I triangoli sono orientati come vuole Unity: Cross(b - a, c - a) va nel verso della normale.
    /// </summary>
    public sealed class DatiMesh
    {
        readonly List<Vector3> vertici = new();
        readonly List<Vector3> normali = new();
        readonly List<Vector2> uv = new();
        readonly List<int> triangoli = new();

        public IReadOnlyList<Vector3> Vertici => vertici;
        public IReadOnlyList<Vector3> Normali => normali;
        public IReadOnlyList<Vector2> Uv => uv;
        public IReadOnlyList<int> Triangoli => triangoli;

        /// <summary>Triangolo piatto con la normale data; i vertici si riordinano se girano al contrario.</summary>
        public void Triangolo(Vector3 a, Vector3 b, Vector3 c, Vector3 normale, Vector2 uvA, Vector2 uvB, Vector2 uvC)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normale) < 0f)
            {
                (b, c) = (c, b);
                (uvB, uvC) = (uvC, uvB);
            }
            var primo = vertici.Count;
            Aggiungi(a, normale, uvA);
            Aggiungi(b, normale, uvB);
            Aggiungi(c, normale, uvC);
            triangoli.Add(primo);
            triangoli.Add(primo + 1);
            triangoli.Add(primo + 2);
        }

        /// <summary>
        /// Triangolo con le normali del modello, senza riordino: serve alle mesh esterne, già orientate verso
        /// l'esterno, di cui vanno conservate le normali.
        /// </summary>
        public void TriangoloConNormali(Vector3 a, Vector3 b, Vector3 c, Vector3 normaleA, Vector3 normaleB, Vector3 normaleC,
            Vector2 uvA, Vector2 uvB, Vector2 uvC)
        {
            var primo = vertici.Count;
            Aggiungi(a, normaleA, uvA);
            Aggiungi(b, normaleB, uvB);
            Aggiungi(c, normaleC, uvC);
            triangoli.Add(primo);
            triangoli.Add(primo + 1);
            triangoli.Add(primo + 2);
        }

        /// <summary>Quadrilatero piano a, b, c, d (in ordine lungo il perimetro), diviso in due triangoli.</summary>
        public void Quadrilatero(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normale,
            Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
        {
            Triangolo(a, b, c, normale, uvA, uvB, uvC);
            Triangolo(a, c, d, normale, uvA, uvC, uvD);
        }

        void Aggiungi(Vector3 vertice, Vector3 normale, Vector2 coordinate)
        {
            vertici.Add(vertice);
            normali.Add(normale);
            uv.Add(coordinate);
        }
    }
}
