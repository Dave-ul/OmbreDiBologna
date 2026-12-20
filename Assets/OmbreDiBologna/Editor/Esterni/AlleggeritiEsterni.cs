using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I prefab alleggeriti degli asset esterni (prompt 9.2 D): copiano le mesh in Generati/Esterni/Alleggeriti,
    /// tagliano i LOD della mesh fino al primo che sta nel tetto della sua categoria e montano un LODGroup.
    /// Gli asset generati stanno fuori da git e si rifanno con l'importazione.
    /// </summary>
    public static class AlleggeritiEsterni
    {
        public const string Cartella = AssetGenerati.Radice + "/Esterni/Alleggeriti";
        public const string CartellaMesh = Cartella + "/Mesh";

        public static string Percorso(string destinazioneRelativa) => $"{Cartella}/{destinazioneRelativa}.prefab";

        public static int TettoLod0(string tipo, TettiEsterni tetti) => tipo switch
        {
            LettoreEsterni.TipoPersonaggio => Mathf.RoundToInt(tetti.FiguraVicina),
            LettoreEsterni.TipoOggetto => Mathf.RoundToInt(tetti.Oggetto),
            LettoreEsterni.TipoDettaglio => Mathf.RoundToInt(tetti.Dettaglio),
            _ => int.MaxValue,
        };

        public static bool Esiste(string destinazioneRelativa) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Percorso(destinazioneRelativa)) != null;

        /// <summary>
        /// Crea il prefab alleggerito dalla radice data (già istanziata, non asset): restituisce il percorso del prefab.
        /// La prima LOD della mesh copiata è il primo LOD del modello che sta nel tetto della categoria.
        /// </summary>
        public static string Crea(GameObject radice, string destinazioneRelativa, string tipo, TettiEsterni tetti)
        {
            var tetto = TettoLod0(tipo, tetti);
            var renderer = radice.GetComponentsInChildren<Renderer>(true)
                .Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
            if (renderer.Length == 0)
                throw new InvalidOperationException($"Nessun renderer in {destinazioneRelativa}.");

            var lodiPerMesh = new Dictionary<Mesh, int[]>();
            foreach (var r in renderer)
            {
                var mesh = MeshDi(r);
                if (mesh == null || lodiPerMesh.ContainsKey(mesh)) continue;
                lodiPerMesh[mesh] = Lodi(mesh);
            }
            if (lodiPerMesh.Count == 0)
                throw new InvalidOperationException($"Nessuna mesh in {destinazioneRelativa}.");

            var inizio = LivelloDiPartenza(lodiPerMesh.Values, tetto);

            var copie = new Dictionary<Mesh, Mesh>();
            var indice = 0;
            foreach (var coppia in lodiPerMesh)
            {
                var originale = coppia.Key;
                var lodi = coppia.Value;
                var da = Mathf.Min(inizio, lodi.Length - 1);
                var copia = UnityEngine.Object.Instantiate(originale);
                copia.name = $"{originale.name}_{indice + 1}";
                if (originale.lodCount > 1) copia.lodCount = originale.lodCount;
                var cartellaMesh = $"{CartellaMesh}/{Sanifica(destinazioneRelativa)}";
                AssetGenerati.AssicuraCartella(cartellaMesh);
                var percorso = $"{cartellaMesh}/{Sanifica(originale.name)}_{++indice}.asset";
                AssetDatabase.DeleteAsset(percorso);
                if (da > 0)
                {
                    // SetLods vuole almeno due livelli: con un solo LOD rimasto si ripete l'ultimo.
                    var rimaste = lodi.Length - da;
                    var nuovo = Mathf.Max(2, rimaste);
                    copia.lodCount = nuovo;
                    for (var sotto = 0; sotto < copia.subMeshCount; sotto++)
                    {
                        var intervalli = originale.GetLods(sotto);
                        if (intervalli == null || intervalli.Length == 0) continue;
                        var nuovi = new MeshLodRange[nuovo];
                        for (var j = 0; j < nuovo; j++)
                            nuovi[j] = intervalli[Mathf.Min(da + j, intervalli.Length - 1)];
                        copia.SetLods(nuovi, sotto, MeshUpdateFlags.Default);
                    }
                }
                AssetDatabase.CreateAsset(copia, percorso);
                copie[originale] = copia;
            }

            foreach (var r in renderer)
            {
                var mesh = MeshDi(r);
                if (mesh == null || !copie.TryGetValue(mesh, out var copia)) continue;
                if (r is SkinnedMeshRenderer smr) smr.sharedMesh = copia;
                else r.GetComponent<MeshFilter>().sharedMesh = copia;
            }

            var gruppo = radice.GetComponent<LODGroup>();
            if (gruppo == null) gruppo = radice.AddComponent<LODGroup>();
            gruppo.SetLODs(new[] { new LOD(0.01f, renderer) });
            gruppo.RecalculateBounds();

            var destinazione = Percorso(destinazioneRelativa);
            AssetGenerati.AssicuraCartella(Path.GetDirectoryName(destinazione));
            PrefabUtility.SaveAsPrefabAsset(radice, destinazione);
            return destinazione;
        }

        /// <summary>Il primo indice di LOD in cui la somma delle mesh (i LOD mancanti ripetono l'ultimo) sta nel tetto.</summary>
        public static int LivelloDiPartenza(GameObject radice, int tetto)
        {
            var lodi = new List<int[]>();
            foreach (var r in radice.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = MeshDi(r);
                if (mesh != null) lodi.Add(Lodi(mesh));
            }
            return LivelloDiPartenza(lodi, tetto);
        }

        static int LivelloDiPartenza(IEnumerable<int[]> lodiPerMesh, int tetto)
        {
            var elenco = lodiPerMesh.ToList();
            if (elenco.Count == 0) return 0;
            var massimo = elenco.Max(l => l.Length);
            var inizio = 0;
            for (; inizio < massimo - 1; inizio++)
            {
                var totale = 0;
                foreach (var lodi in elenco) totale += lodi[Mathf.Min(inizio, lodi.Length - 1)];
                if (totale <= tetto) break;
            }
            return inizio;
        }

        static Mesh MeshDi(Renderer r)
        {
            if (r is SkinnedMeshRenderer smr) return smr.sharedMesh;
            if (r is MeshRenderer) return r.GetComponent<MeshFilter>()?.sharedMesh;
            return null;
        }

        /// <summary>I triangoli di ogni LOD di una mesh, sommando le sotto-mesh; i LOD mancanti ripetono l'ultimo.</summary>
        public static int[] Lodi(Mesh mesh)
        {
            if (mesh == null) return Array.Empty<int>();
            var livelli = Mathf.Max(1, mesh.lodCount);
            var lodi = new int[livelli];
            for (var lod = 0; lod < livelli; lod++)
            {
                var triangoli = 0;
                for (var sotto = 0; sotto < mesh.subMeshCount; sotto++)
                    triangoli += (int)(mesh.GetIndexCount(sotto, lod) / 3);
                lodi[lod] = triangoli;
            }
            return lodi;
        }

        static string Sanifica(string nome)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) nome = nome.Replace(c, '_');
            return nome.Replace('/', '_').Replace('\\', '_').Replace('.', '_').Replace('[', '_').Replace(']', '_')
                .Replace(' ', '_');
        }
    }
}
