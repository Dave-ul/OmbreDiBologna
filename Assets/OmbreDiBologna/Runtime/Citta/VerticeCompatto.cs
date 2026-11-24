using System.Runtime.InteropServices;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Vertice in 20 byte invece di 32: posizione a 32 bit, normale a 8 bit con segno (più un byte vuoto, perché
    /// gli attributi vanno a multipli di 4 byte) e coordinate di texture a 16 bit. Va con <see cref="Attributi"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct VerticeCompatto
    {
        const float MassimoSNorm8 = sbyte.MaxValue;

        readonly Vector3 posizione;
        readonly sbyte nx, ny, nz, vuoto;
        readonly ushort u, v;

        public VerticeCompatto(Vector3 posizione, Vector3 normale, Vector2 uv)
        {
            this.posizione = posizione;
            nx = Componente(normale.x);
            ny = Componente(normale.y);
            nz = Componente(normale.z);
            vuoto = 0;
            u = Mathf.FloatToHalf(uv.x);
            v = Mathf.FloatToHalf(uv.y);
        }

        /// <summary>Descrizione per Mesh.SetVertexBufferParams, nello stesso ordine dei campi.</summary>
        public static readonly UnityEngine.Rendering.VertexAttributeDescriptor[] Attributi =
        {
            new(UnityEngine.Rendering.VertexAttribute.Position),
            new(UnityEngine.Rendering.VertexAttribute.Normal, UnityEngine.Rendering.VertexAttributeFormat.SNorm8, 4),
            new(UnityEngine.Rendering.VertexAttribute.TexCoord0, UnityEngine.Rendering.VertexAttributeFormat.Float16, 2),
        };

        public Vector3 Posizione => posizione;
        public Vector3 Normale => new Vector3(nx, ny, nz) / MassimoSNorm8;
        public Vector2 Uv => new(Mathf.HalfToFloat(u), Mathf.HalfToFloat(v));

        static sbyte Componente(float valore) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(valore, -1f, 1f) * MassimoSNorm8);
    }
}
