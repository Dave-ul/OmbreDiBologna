using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Cavallo e mula dallo stesso modello di Quaternius (CC0), con lo scheletro per le animazioni, sella e gualdrappa da
    /// <see cref="SellaCavallo"/>, il materiale comune delle figure e due livelli di dettaglio (sotto i quattrocento triangoli le gambe si perdono). Il papa in sella è una mesh in posa.
    /// </summary>
    public static class CostruttoreCavalli
    {
        const string Sorgente = "Assets/OmbreDiBologna/Esterni/OpenGameArt/Horse.fbx";
        const string ClipFermo = "Armature|Idle";
        const float ZSella = 0.02f;
        const float BacinoSopraLaSella = 0.08f;
        static readonly string[] OssaTronco = { "Body", "Torso", "Hips", "Shoulders", "Back" };

        public static string PercorsoPrefab(TipoCavallo tipo) => $"{CostruttoreFigure.CartellaCavalli}/{tipo}.prefab";
        static string PercorsoMesh(string nome, int livello) => $"{CostruttoreFigure.CartellaCavalli}/{nome}_lod{livello}.asset";

        public static GameObject Crea(TipoCavallo tipo)
        {
            var config = CostruttoreFigure.Config();
            var esistente = AssetDatabase.LoadAssetAtPath<GameObject>(PercorsoPrefab(tipo));
            if (esistente != null && esistente.TryGetComponent<VersioneFigura>(out var versione) && versione.Versione == config.VersioneCostruttore)
                return esistente;
            AssetGenerati.AssicuraCartella(CostruttoreFigure.CartellaCavalli);
            var radice = Costruisci(tipo, config);
            var prefab = PrefabUtility.SaveAsPrefabAsset(radice, PercorsoPrefab(tipo));
            Object.DestroyImmediate(radice);
            return prefab;
        }

        /// <summary>Una cavalcatura nella scena, figlia di <paramref name="genitore"/>, con il muso lungo il suo +Z.</summary>
        public static Transform Metti(Transform genitore, TipoCavallo tipo)
        {
            var cavallo = (GameObject)PrefabUtility.InstantiatePrefab(Crea(tipo), genitore);
            cavallo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return cavallo.transform;
        }

        /// <summary>La mula con il papa in sella: la sua figura è una mesh in posa per livello, nello stesso LODGroup della mula.</summary>
        public static Transform MettiMulaDelPapa(Transform genitore)
        {
            var mula = Metti(genitore, TipoCavallo.Mula);
            var seduta = mula.GetComponent<SedutaCavallo>().Punto;
            var gruppo = mula.GetComponent<LODGroup>();
            var livelli = gruppo.GetLODs();
            var materiale = AtlanteFigure.Materiale(CostruttoreFigure.Config());
            for (var i = 0; i < livelli.Length; i++)
            {
                var mesh = CostruttoreFigure.InPosa(RuoloFigura.Papa, 0, PosaFigura.InSella, i);
                var vertici = mesh.vertices;
                for (var v = 0; v < vertici.Length; v++) vertici[v] += seduta + Vector3.up * BacinoSopraLaSella;
                mesh.vertices = vertici;
                mesh.RecalculateBounds();
                var papa = new GameObject("Papa LOD" + i);
                papa.transform.SetParent(mula, false);
                papa.AddComponent<MeshFilter>().sharedMesh = CostruttoreFigure.SalvaMesh(mesh, PercorsoMesh("PapaInSella", i));
                var renderer = papa.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = materiale;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                livelli[i].renderers = livelli[i].renderers.Append(renderer).ToArray();
            }
            gruppo.SetLODs(livelli);
            return mula;
        }

        static GameObject Costruisci(TipoCavallo tipo, ConfigFigure config)
        {
            var modello = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Sorgente) ?? throw new FileNotFoundException(Sorgente));
            var clip = AssetDatabase.LoadAllAssetsAtPath(Sorgente).OfType<AnimationClip>().First(c => c.name == ClipFermo);
            clip.SampleAnimation(modello, 0f);
            var pelle = modello.GetComponentInChildren<SkinnedMeshRenderer>();
            var ingombro = Leggi(pelle, config, tipo).Ingombro();
            var scala = (tipo == TipoCavallo.Mula ? config.AltezzaMula : config.AltezzaCavallo) / ingombro.size.y;
            modello.transform.localScale *= scala;
            var dati = Leggi(pelle, config, tipo);
            var giu = dati.Ingombro().min.y;
            modello.transform.position += Vector3.down * giu;
            dati = Leggi(pelle, config, tipo);

            var ossa = pelle.bones;
            var indiceOsso = new Dictionary<string, int>();
            for (var i = 0; i < ossa.Length; i++) indiceOsso[ossa[i].name] = i;
            var tronco = OssaTronco.Where(indiceOsso.ContainsKey).Select(n => indiceOsso[n]).ToHashSet();
            var sella = new SellaCavallo(dati.Posizioni.Where((_, i) => tronco.Contains(dati.Pesi[i].boneIndex0)));
            var muso = Muso(dati, indiceOsso["Head"]);
            var colori = Finimenti(tipo, config);
            var livelli = new[]
            {
                FiguraVestita.Unisci(dati, sella.Cuci(ZSella, muso, true), colori, indiceOsso),
                FiguraVestita.Unisci(SemplificaMesh.Riduci(dati, config.TriangoliLod1 / 2, config.PenalitaColore, config.PenalitaBordo),
                    sella.Cuci(ZSella, muso, false), colori, indiceOsso),
            };
            return Monta(tipo, config, modello, pelle, livelli, sella.Seduta(ZSella));
        }

        static GameObject Monta(TipoCavallo tipo, ConfigFigure config, GameObject modello, SkinnedMeshRenderer pelle, DatiMeshFigura[] livelli, Vector3 seduta)
        {
            var radice = new GameObject(tipo.ToString());
            var materiale = AtlanteFigure.Materiale(config);
            var ossa = pelle.bones;
            var matrici = ossa.Select(o => o.worldToLocalMatrix).ToArray();
            var soglie = new[] { config.SogliaLod1, config.SogliaLod2 };
            var lod = new LOD[livelli.Length];
            for (var k = 0; k < livelli.Length; k++)
            {
                var figlio = new GameObject("LOD" + k);
                figlio.transform.SetParent(radice.transform, false);
                var smr = figlio.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMaterial = materiale;
                smr.bones = ossa;
                smr.rootBone = pelle.rootBone;
                smr.sharedMesh = CostruttoreFigure.SalvaMesh(Mesh(livelli[k], matrici, $"{tipo}_lod{k}"), PercorsoMesh(tipo.ToString(), k));
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = ShadowCastingMode.On;
                lod[k] = new LOD(soglie[k], new Renderer[] { smr });
            }
            Object.DestroyImmediate(pelle.gameObject);
            foreach (var animator in modello.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(animator);
            modello.name = "Corpo";
            modello.transform.SetParent(radice.transform, true);
            var gruppo = radice.AddComponent<LODGroup>();
            gruppo.SetLODs(lod);
            gruppo.RecalculateBounds();
            gruppo.size = livelli[0].Ingombro().size.z;
            radice.AddComponent<SedutaCavallo>().Punto = seduta;
            radice.AddComponent<VersioneFigura>().Versione = config.VersioneCostruttore;
            return radice;
        }

        static Mesh Mesh(DatiMeshFigura dati, Matrix4x4[] matrici, string nome)
        {
            var mesh = new Mesh { name = nome };
            mesh.SetVertices(dati.Posizioni);
            mesh.SetNormals(dati.Normali);
            mesh.SetColors(dati.Colori);
            mesh.SetUVs(0, dati.Uv);
            mesh.boneWeights = dati.Pesi.ToArray();
            mesh.bindposes = matrici;
            mesh.SetTriangles(dati.Triangoli, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>La pelle nella posa di adesso, in coordinate del mondo, con il manto sul primo materiale e i crini sul secondo.</summary>
        static DatiMeshFigura Leggi(SkinnedMeshRenderer pelle, ConfigFigure config, TipoCavallo tipo)
        {
            var mesh = pelle.sharedMesh;
            var (vertici, normali, pesi, bindpose) = (mesh.vertices, mesh.normals, mesh.boneWeights, mesh.bindposes);
            var matrici = pelle.bones.Select((o, i) => o.localToWorldMatrix * bindpose[i]).ToArray();
            var bianco = AtlanteFigura.Centro(RegioneAtlante.Bianco);
            var dati = new DatiMeshFigura();
            var manto = tipo == TipoCavallo.Mula ? config.CavalloMulaChiara : config.CavalloBaio;
            var crini = tipo == TipoCavallo.Mula ? config.CavalloMulaBruna : config.CrinieraScura;
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                var nuovi = new Dictionary<int, int>();
                foreach (var v in mesh.GetIndices(s, 0))
                {
                    if (!nuovi.TryGetValue(v, out var indice))
                    {
                        var p = pesi[v];
                        indice = nuovi[v] = dati.Posizioni.Count;
                        dati.Posizioni.Add(Pesata(matrici, p, m => m.MultiplyPoint3x4(vertici[v])));
                        dati.Normali.Add(Pesata(matrici, p, m => m.MultiplyVector(normali[v])).normalized);
                        dati.Colori.Add(s == 0 ? manto : crini);
                        dati.Uv.Add(bianco);
                        dati.Pesi.Add(p);
                    }
                    dati.Triangoli.Add(indice);
                }
            }
            return dati;
        }

        static Vector3 Pesata(Matrix4x4[] matrici, BoneWeight p, System.Func<Matrix4x4, Vector3> applica) =>
            applica(matrici[p.boneIndex0]) * p.weight0 + applica(matrici[p.boneIndex1]) * p.weight1 +
            applica(matrici[p.boneIndex2]) * p.weight2 + applica(matrici[p.boneIndex3]) * p.weight3;

        /// <summary>Dove sta il morso: poco dietro la punta del muso.</summary>
        static Vector3 Muso(DatiMeshFigura dati, int testa)
        {
            var punta = dati.Posizioni.Where((_, i) => dati.Pesi[i].boneIndex0 == testa).OrderByDescending(p => p.z).First();
            return new Vector3(0.07f, punta.y + 0.03f, punta.z - 0.12f);
        }

        static DescrizioneFigura Finimenti(TipoCavallo tipo, ConfigFigure config) => new DescrizioneFigura
        {
            Mantello = tipo == TipoCavallo.Mula ? config.RossoPapa : config.Guado,
            Cuoio = config.Cuoio,
        };
    }
}
