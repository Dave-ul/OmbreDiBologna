using System.Runtime.InteropServices;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Vertice del suolo e delle mesh piatte: posizione a 32 bit, normale a 8 bit con segno e coordinate di texture a
    /// 32 bit (24 byte). Le UV restano precise anche lontano dal centro, dove Float16 farebbe strisce nel selciato.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct VerticeUv32
    {
        const float MassimoSNorm8 = sbyte.MaxValue;

        readonly Vector3 posizione;
        readonly sbyte nx, ny, nz, vuoto;
        readonly float u, v;

        public VerticeUv32(Vector3 posizione, Vector3 normale, Vector2 uv)
        {
            this.posizione = posizione;
            nx = Componente(normale.x);
            ny = Componente(normale.y);
            nz = Componente(normale.z);
            vuoto = 0;
            u = uv.x;
            v = uv.y;
        }

        public static readonly UnityEngine.Rendering.VertexAttributeDescriptor[] Attributi =
        {
            new(UnityEngine.Rendering.VertexAttribute.Position),
            new(UnityEngine.Rendering.VertexAttribute.Normal, UnityEngine.Rendering.VertexAttributeFormat.SNorm8, 4),
            new(UnityEngine.Rendering.VertexAttribute.TexCoord0, UnityEngine.Rendering.VertexAttributeFormat.Float32, 2),
        };

        public Vector3 Posizione => posizione;
        public Vector3 Normale => new Vector3(nx, ny, nz) / MassimoSNorm8;
        public Vector2 Uv => new(u, v);

        static sbyte Componente(float valore) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(valore, -1f, 1f) * MassimoSNorm8);
    }
}
