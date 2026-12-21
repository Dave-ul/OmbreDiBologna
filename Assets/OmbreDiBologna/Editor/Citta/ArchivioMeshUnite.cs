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

        public Mesh Salva(UnioneMesh unione, string nome) => Salva(unione, nome, false);

        /// <summary>
        /// Salva la mesh unita. Le mesh solo visive (<c>leggibile = false</c>: "Aspetto", le folle ferme, le piazze) si
        /// salvano senza la copia dei vertici per la CPU, che in Play mode sarebbe memoria sprecata; le mesh dei
        /// MeshCollider e il suolo, visibile e collider insieme, vogliono <c>leggibile = true</c>.
        /// </summary>
        public Mesh Salva(UnioneMesh unione, string nome, bool leggibile) => Salva(unione, nome, leggibile, false);

        /// <summary>Come <see cref="Salva(UnioneMesh,string,bool)"/> ma con UV a 32 bit, per il suolo e le mesh piatte lontane dal centro.</summary>
        public Mesh Salva(UnioneMesh unione, string nome, bool leggibile, bool uvFloat32)
        {
            var percorso = $"{Cartella}/{nome}.asset";
            if (!scritte.Add(percorso)) throw new InvalidOperationException($"Mesh unita {nome} già scritta in questa costruzione.");
            return AssetGenerati.Salva(Converti(unione, nome, leggibile, uvFloat32), percorso);
        }

        /// <summary>
        /// Le mesh dei collider di un isolato in un asset solo: la prima è l'asset principale, le altre sue sotto-asset.
        /// Restano leggibili: la fisica ne ha bisogno. L'asset vecchio si cancella prima: i collider della scena
        /// puntano alle mesh nuove.
        /// </summary>
        public void SalvaCollisioni(IReadOnlyList<Mesh> mesh, string nome)
        {
            if (mesh.Count == 0) return;
            var percorso = $"{Cartella}/{nome}.asset";
            if (!scritte.Add(percorso)) throw new InvalidOperationException($"Collisioni {nome} già scritte in questa costruzione.");
            if (AssetDatabase.LoadMainAssetAtPath(percorso) != null && !AssetDatabase.DeleteAsset(percorso))
                throw new InvalidOperationException($"Non riesco a cancellare {percorso}.");
            AssetDatabase.CreateAsset(mesh[0], percorso);
            for (var i = 1; i < mesh.Count; i++) AssetDatabase.AddObjectToAsset(mesh[i], mesh[0]);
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
        /// il doppio dei suoi byte, e così ogni vertice ne occupa 20 invece di 44. Se la mesh non serve alla CPU si
        /// carica sulla scheda e si butta la copia (m_IsReadable 0 nell'asset).
        /// </summary>
        static Mesh Converti(UnioneMesh unione, string nome, bool leggibile, bool uvFloat32 = false)
        {
            var mesh = new Mesh
            {
                name = nome,
                indexFormat = unione.ServonoIndiciA32Bit ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            if (uvFloat32)
            {
                var vertici = new VerticeUv32[unione.Vertici.Count];
                for (var i = 0; i < vertici.Length; i++) vertici[i] = new VerticeUv32(unione.Vertici[i], unione.Normali[i], unione.Uv[i]);
                mesh.SetVertexBufferParams(vertici.Length, VerticeUv32.Attributi);
                mesh.SetVertexBufferData(vertici, 0, 0, vertici.Length);
            }
            else
            {
                var vertici = new VerticeCompatto[unione.Vertici.Count];
                for (var i = 0; i < vertici.Length; i++) vertici[i] = new VerticeCompatto(unione.Vertici[i], unione.Normali[i], unione.Uv[i]);
                mesh.SetVertexBufferParams(vertici.Length, VerticeCompatto.Attributi);
                mesh.SetVertexBufferData(vertici, 0, 0, vertici.Length);
            }
            mesh.subMeshCount = unione.SottoMesh;
            for (var i = 0; i < unione.SottoMesh; i++) mesh.SetTriangles(unione.Triangoli(i).ToList(), i);
            mesh.RecalculateBounds();
            if (!leggibile) mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
