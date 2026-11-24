using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Unisce pezzi di mesh in una sola, con una sotto-mesh per materiale, senza toccare UnityEngine.Mesh.
    /// Le normali passano per l'inversa trasposta (restano giuste con la scala non uniforme) e con una
    /// trasformazione specchiata i triangoli si girano, così restano orientati verso la normale.
    /// </summary>
    public sealed class UnioneMesh
    {
        const int VerticiPerTriangolo = 3;

        readonly List<Vector3> vertici = new();
        readonly List<Vector3> normali = new();
        readonly List<Vector2> uv = new();
        readonly List<List<int>> triangoli = new();

        public IReadOnlyList<Vector3> Vertici => vertici;
        public IReadOnlyList<Vector3> Normali => normali;
        public IReadOnlyList<Vector2> Uv => uv;
        public int SottoMesh => triangoli.Count;
        /// <summary>Gli indici a 16 bit arrivano a 65535: oltre serve il formato a 32 bit.</summary>
        public bool ServonoIndiciA32Bit => vertici.Count > ushort.MaxValue;

        public IReadOnlyList<int> Triangoli(int sottoMesh) => triangoli[sottoMesh];

        /// <summary>Aggiunge un pezzo nello spazio dell'unione; <paramref name="trasformazione"/> va dal pezzo all'unione.</summary>
        public void Aggiungi(int sottoMesh, IReadOnlyList<Vector3> vertici, IReadOnlyList<Vector3> normali,
            IReadOnlyList<Vector2> uv, IReadOnlyList<int> triangoli, Matrix4x4 trasformazione)
        {
            if (sottoMesh < 0) throw new ArgumentOutOfRangeException(nameof(sottoMesh), sottoMesh, "La sotto-mesh non può essere negativa.");
            Controlla(vertici, normali, uv, triangoli);
            var primo = this.vertici.Count;
            var perNormali = trasformazione.inverse.transpose;
            for (var i = 0; i < vertici.Count; i++)
            {
                this.vertici.Add(trasformazione.MultiplyPoint3x4(vertici[i]));
                this.normali.Add(perNormali.MultiplyVector(normali[i]).normalized);
                this.uv.Add(uv[i]);
            }
            var destinazione = SottoMeshDa(sottoMesh);
            var specchiata = trasformazione.determinant < 0f;
            for (var t = 0; t < triangoli.Count; t += VerticiPerTriangolo)
            {
                destinazione.Add(primo + triangoli[t]);
                destinazione.Add(primo + triangoli[specchiata ? t + 2 : t + 1]);
                destinazione.Add(primo + triangoli[specchiata ? t + 1 : t + 2]);
            }
        }

        static void Controlla(IReadOnlyList<Vector3> vertici, IReadOnlyList<Vector3> normali, IReadOnlyList<Vector2> uv,
            IReadOnlyList<int> triangoli)
        {
            if (normali.Count != vertici.Count) throw new ArgumentException($"{normali.Count} normali per {vertici.Count} vertici.");
            if (uv.Count != vertici.Count) throw new ArgumentException($"{uv.Count} coordinate di texture per {vertici.Count} vertici.");
            if (triangoli.Count % VerticiPerTriangolo != 0)
                throw new ArgumentException($"{triangoli.Count} indici non fanno triangoli interi.");
            foreach (var indice in triangoli)
                if (indice < 0 || indice >= vertici.Count)
                    throw new ArgumentException($"Indice {indice} fuori dai {vertici.Count} vertici.");
        }

        List<int> SottoMeshDa(int sottoMesh)
        {
            while (triangoli.Count <= sottoMesh) triangoli.Add(new List<int>());
            return triangoli[sottoMesh];
        }
    }
}
