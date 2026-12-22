using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le folle che non camminano: figure in posa fuse a blocchi quadrati, ognuno con il livello medio da vicino e la sagoma da lontano,
    /// tutte con il materiale comune. Per ogni figura resta un <see cref="Popolano"/> vuoto, perché è contando quei componenti che Lucio
    /// si confonde nella folla.
    /// </summary>
    public sealed class FollaFerma
    {
        const int Livelli = 2;
        /// <summary>Quanto è frequente ogni posa: metà ferma, qualcuno parla, pochi con le braccia conserte o alzate.</summary>
        static readonly PosaFigura[] Pose =
        {
            PosaFigura.InPiedi, PosaFigura.InPiedi, PosaFigura.InPiedi, PosaFigura.InPiedi, PosaFigura.Parla, PosaFigura.Parla,
            PosaFigura.BracciaConserte, PosaFigura.BracciaAlzate,
        };

        const float MaiNascosta = 0.0001f;
        /// <summary>Non in Generati/MeshUnite: lì il builder della città cancella tutto quello che non ha salvato lui.</summary>
        public const string Cartella = CostruttoreFigure.Cartella + "/Folle";

        readonly struct Posto
        {
            public readonly Matrix4x4 Matrice;
            public readonly RuoloFigura Ruolo;
            public readonly int Seme;
            public readonly PosaFigura Posa;

            public Posto(Matrix4x4 matrice, RuoloFigura ruolo, int seme, PosaFigura posa) =>
                (Matrice, Ruolo, Seme, Posa) = (matrice, ruolo, seme, posa);
        }

        /// <summary>Un vertice da 24 byte: posizione, normale, colore di vertice e UV.</summary>
        struct Vertice
        {
            public Vector3 Posizione;
            public sbyte Nx, Ny, Nz, Nw;
            public Color32 Colore;
            public ushort U, V;

            public static readonly VertexAttributeDescriptor[] Attributi =
            {
                new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2),
            };
        }

        readonly Transform gruppo;
        readonly ConfigFolla folla;
        readonly int livelloFisico;
        readonly ConfigFigure config = CostruttoreFigure.Config();
        readonly List<Posto> posti = new();
        readonly Dictionary<(RuoloFigura, int, PosaFigura, int), Mesh> mesh = new();

        public FollaFerma(Transform gruppo, ConfigFolla folla, int livelloFisico) =>
            (this.gruppo, this.folla, this.livelloFisico) = (gruppo, folla, livelloFisico);

        public int Figure => posti.Count;

        public void Aggiungi(Vector3 piedi, float imbardata, float altezza, RuoloFigura ruolo, int seme, PosaFigura posa)
        {
            var go = new GameObject("Spettatore") { layer = livelloFisico };
            go.transform.SetParent(gruppo, false);
            go.transform.SetPositionAndRotation(piedi, Quaternion.Euler(0f, imbardata, 0f));
            go.AddComponent<Popolano>().Imposta(folla, null, null, null, null, null, 0f);
            var scala = altezza / SceltaFigura.Di(ruolo, seme, config).Altezza;
            var matrice = gruppo.worldToLocalMatrix * Matrix4x4.TRS(piedi, Quaternion.Euler(0f, imbardata, 0f), Vector3.one * scala);
            posti.Add(new Posto(matrice, ruolo, seme, posa));
        }

        /// <summary>Uno spettatore ricavato dall'aspetto dei popolani; anche la posa viene dal suo seme.</summary>
        public void Aggiungi(Vector3 piedi, float imbardata, in CostruttorePopolano.Aspetto aspetto)
        {
            var ruolo = CostruttorePopolano.RuoloDaAspetto(aspetto, out var seme);
            var posa = Pose[Mathf.FloorToInt(Mathf.Repeat(aspetto.Fase * 97f, 1f) * Pose.Length) % Pose.Length];
            Aggiungi(piedi, imbardata, aspetto.Altezza, ruolo, seme, posa);
        }

        /// <summary>Fonde le figure aggiunte e torna blocchi (draw call per livello) e vertici salvati.</summary>
        public (int Blocchi, int Vertici) Unisci(string nome)
        {
            if (posti.Count == 0) throw new System.InvalidOperationException($"{nome}: folla ferma senza figure.");
            AssetGenerati.AssicuraCartella(Cartella);
            TogliVecchie(nome);
            var blocchi = posti.GroupBy(p => Cella(p.Matrice.GetPosition())).OrderBy(g => g.Key.x).ThenBy(g => g.Key.y).ToArray();
            var vertici = 0;
            foreach (var blocco in blocchi) vertici += Blocco(nome, blocco.Key, blocco.ToArray());
            foreach (var m in mesh.Values) Object.DestroyImmediate(m);
            mesh.Clear();
            return (blocchi.Length, vertici);
        }

        /// <summary>I blocchi della costruzione di prima: se la folla si sposta, le celle cambiano nome.</summary>
        static void TogliVecchie(string nome)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { Cartella }))
            {
                var percorso = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileName(percorso).StartsWith(nome + "_", System.StringComparison.Ordinal)) AssetDatabase.DeleteAsset(percorso);
            }
        }

        Vector2Int Cella(Vector3 p) => new(Mathf.FloorToInt(p.x / config.LatoBloccoFolla), Mathf.FloorToInt(p.z / config.LatoBloccoFolla));

        int Blocco(string nome, Vector2Int cella, Posto[] figure)
        {
            var go = new GameObject($"Blocco {cella.x} {cella.y}") { layer = livelloFisico };
            go.transform.SetParent(gruppo, false);
            var materiale = AtlanteFigure.Materiale(config);
            var lod = new LOD[Livelli];
            var totale = 0;
            for (var k = 0; k < Livelli; k++)
            {
                var unita = Fondi(figure, k + 1, $"{nome}_{cella.x}_{cella.y}_lod{k}");
                totale += unita.vertexCount;
                var figlio = new GameObject("LOD" + k) { layer = livelloFisico };
                figlio.transform.SetParent(go.transform, false);
                figlio.AddComponent<MeshFilter>().sharedMesh = CostruttoreFigure.SalvaMesh(unita, $"{Cartella}/{unita.name}.asset");
                var renderer = figlio.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = materiale;
                renderer.shadowCastingMode = k == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                lod[k] = new LOD(k == 0 ? 0.5f : MaiNascosta, new Renderer[] { renderer });
            }
            var gruppoLod = go.AddComponent<LODGroup>();
            gruppoLod.SetLODs(lod);
            gruppoLod.RecalculateBounds();
            var campo = AssetGenerati.Configurazione<ConfigTelecamera>("ConfigTelecamera").CampoVisivo;
            lod[0].screenRelativeTransitionHeight = Mathf.Clamp(gruppoLod.size / (2f * config.DistanzaFollaSemplice * Mathf.Tan(campo * 0.5f * Mathf.Deg2Rad)), 0.01f, 0.99f);
            gruppoLod.SetLODs(lod);
            return totale;
        }

        Mesh Fondi(Posto[] figure, int livello, string nome)
        {
            var vertici = new List<Vertice>();
            var indici = new List<int>();
            foreach (var figura in figure)
            {
                var chiave = (figura.Ruolo, figura.Seme, figura.Posa, livello);
                if (!mesh.TryGetValue(chiave, out var posa))
                    posa = mesh[chiave] = CostruttoreFigure.InPosa(figura.Ruolo, figura.Seme, figura.Posa, livello);
                var primo = vertici.Count;
                var (posizioni, normali, colori, uv) = (posa.vertices, posa.normals, posa.colors32, posa.uv);
                for (var i = 0; i < posizioni.Length; i++)
                {
                    var n = figura.Matrice.MultiplyVector(normali[i]).normalized;
                    vertici.Add(new Vertice
                    {
                        Posizione = figura.Matrice.MultiplyPoint3x4(posizioni[i]), Nx = Norma(n.x), Ny = Norma(n.y), Nz = Norma(n.z), Colore = colori[i],
                        U = (ushort)(Mathf.Clamp01(uv[i].x) * ushort.MaxValue), V = (ushort)(Mathf.Clamp01(uv[i].y) * ushort.MaxValue),
                    });
                }
                foreach (var t in posa.triangles) indici.Add(primo + t);
            }
            var unita = new Mesh { name = nome, indexFormat = vertici.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            unita.SetVertexBufferParams(vertici.Count, Vertice.Attributi);
            unita.SetVertexBufferData(vertici, 0, 0, vertici.Count);
            unita.SetTriangles(indici, 0);
            unita.RecalculateBounds();
            unita.UploadMeshData(true);
            return unita;
        }

        static sbyte Norma(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * sbyte.MaxValue);
    }
}
