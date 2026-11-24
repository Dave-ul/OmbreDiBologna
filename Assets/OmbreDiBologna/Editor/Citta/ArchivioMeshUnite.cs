using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Mesh unite degli isolati, salvate come asset in Generati/MeshUnite (fuori da Generati/Mesh, che
    /// <see cref="CatalogoMesh"/> ripulisce). A fine costruzione si tolgono quelle che nessuno ha riscritto.
    /// </summary>
    public sealed class ArchivioMeshUnite
    {
        public const string Cartella = AssetGenerati.Radice + "/MeshUnite";

        readonly HashSet<string> scritte = new();

        public ArchivioMeshUnite() => AssetGenerati.AssicuraCartella(Cartella);

        public Mesh Salva(UnioneMesh unione, string nome)
        {
            var percorso = $"{Cartella}/{nome}.asset";
            if (!scritte.Add(percorso)) throw new InvalidOperationException($"Mesh unita {nome} già scritta in questa costruzione.");
            return AssetGenerati.Salva(Converti(unione, nome), percorso);
        }

        /// <summary>Byte su disco delle mesh unite scritte in questa costruzione.</summary>
        public long Byte() => scritte.Sum(p => new System.IO.FileInfo(p).Length);

        public int RimuoviNonUsate()
        {
            var vecchie = AssetDatabase.FindAssets("t:Mesh", new[] { Cartella })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(percorso => !scritte.Contains(percorso))
                .ToList();
            foreach (var percorso in vecchie)
                if (!AssetDatabase.DeleteAsset(percorso)) throw new InvalidOperationException($"Non riesco a cancellare {percorso}.");
            return vecchie.Count;
        }

        /// <summary>
        /// Vertici compatti e senza tangenti (i materiali della città non hanno mappe normali): un asset in testo pesa
        /// il doppio dei suoi byte, e così ogni vertice ne occupa 20 invece di 44.
        /// </summary>
        static Mesh Converti(UnioneMesh unione, string nome)
        {
            var mesh = new Mesh
            {
                name = nome,
                indexFormat = unione.ServonoIndiciA32Bit ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            var vertici = new VerticeCompatto[unione.Vertici.Count];
            for (var i = 0; i < vertici.Length; i++) vertici[i] = new VerticeCompatto(unione.Vertici[i], unione.Normali[i], unione.Uv[i]);
            mesh.SetVertexBufferParams(vertici.Length, VerticeCompatto.Attributi);
            mesh.SetVertexBufferData(vertici, 0, 0, vertici.Length);
            mesh.subMeshCount = unione.SottoMesh;
            for (var i = 0; i < unione.SottoMesh; i++) mesh.SetTriangles(unione.Triangoli(i).ToList(), i);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
