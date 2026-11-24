using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Rettangolo sul piano orizzontale, allineato agli assi X e Z.</summary>
    public readonly struct Rettangolo
    {
        public readonly float MinX;
        public readonly float MinZ;
        public readonly float MaxX;
        public readonly float MaxZ;

        public Rettangolo(float minX, float minZ, float maxX, float maxZ)
        {
            MinX = Mathf.Min(minX, maxX);
            MinZ = Mathf.Min(minZ, maxZ);
            MaxX = Mathf.Max(minX, maxX);
            MaxZ = Mathf.Max(minZ, maxZ);
        }

        public static Rettangolo DaCentro(Vector2 centro, Vector2 lati) =>
            new(centro.x - lati.x * 0.5f, centro.y - lati.y * 0.5f, centro.x + lati.x * 0.5f, centro.y + lati.y * 0.5f);

        public float LatoX => MaxX - MinX;
        public float LatoZ => MaxZ - MinZ;
        public Vector3 Centro => new((MinX + MaxX) * 0.5f, 0f, (MinZ + MaxZ) * 0.5f);

        public bool Contiene(Vector3 punto, float tolleranza) =>
            punto.x >= MinX - tolleranza && punto.x <= MaxX + tolleranza &&
            punto.z >= MinZ - tolleranza && punto.z <= MaxZ + tolleranza;

        /// <summary>Area della parte in comune con l'altro rettangolo; zero se si toccano solo sul bordo.</summary>
        public float AreaComune(Rettangolo altro)
        {
            var x = Mathf.Min(MaxX, altro.MaxX) - Mathf.Max(MinX, altro.MinX);
            var z = Mathf.Min(MaxZ, altro.MaxZ) - Mathf.Max(MinZ, altro.MinZ);
            return x > 0f && z > 0f ? x * z : 0f;
        }

        public override string ToString() => $"[{MinX:0.##}, {MinZ:0.##}] - [{MaxX:0.##}, {MaxZ:0.##}]";
    }
}
