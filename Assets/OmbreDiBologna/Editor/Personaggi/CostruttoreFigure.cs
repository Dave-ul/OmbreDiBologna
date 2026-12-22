using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il costruttore unico delle figure del 9.4: una mesh skinnata per LOD, un solo materiale condiviso "Figura",
    /// colore per zona nel vertice, atlante unico, LODGroup a tre livelli con i tetti di ConfigFigure.
    /// Posa di riposo = primo fotogramma di Idle_Loop; origine ai piedi, +Z in avanti, altezza dalla descrizione.
    /// </summary>
    public static class CostruttoreFigure
    {
        public const string Cartella = AtlanteFigure.Cartella;
        public const string CartellaMesh = Cartella + "/Mesh";
        public const string CartellaCavalli = Cartella + "/Cavalli";

        public static string PercorsoPrefab(RuoloFigura ruolo, int seme) => $"{Cartella}/{ruolo}_{seme}.prefab";
        public static string PercorsoMesh(RuoloFigura ruolo, int seme, int lod) =>
            $"{CartellaMesh}/{ruolo}_{seme}_lod{lod}.asset";

        public static ConfigFigure Config()
        {
            var configurazione = AssetGenerati.Configurazione<ConfigFigure>("ConfigFigure");
            // I tetti vengono da ConfigMateriali (stessa fonte del bilancio grafico).
            var materiali = AssetDatabase.LoadAssetAtPath<ConfigMateriali>(
                AssetGenerati.CartellaConfig + "/ConfigMateriali.asset");
            if (configurazione.VersioneCostruttore < ConfigFigure.VersioneCorrente)
            {
                configurazione.VersioneCostruttore = ConfigFigure.VersioneCorrente;
                EditorUtility.SetDirty(configurazione);
            }
            if (materiali != null && configurazione.TriangoliLod0 != materiali.TriangoliPerFiguraVicina)
            {
                configurazione.TriangoliLod0 = materiali.TriangoliPerFiguraVicina;
                configurazione.TriangoliLod1 = materiali.TriangoliPerFiguraMedia;
                configurazione.TriangoliLod2 = materiali.TriangoliPerFiguraSagoma;
                EditorUtility.SetDirty(configurazione);
            }
            return configurazione;
        }

        /// <summary>Crea (o riusa, se la versione combacia) il prefab della figura e lo restituisce come asset.</summary>
        public static GameObject Crea(RuoloFigura ruolo, int seme)
        {
            var config = Config();
            var percorso = PercorsoPrefab(ruolo, seme);
            var esistente = AssetDatabase.LoadAssetAtPath<GameObject>(percorso);
            if (esistente != null)
            {
                var versione = esistente.GetComponent<VersioneFigura>();
                if (versione != null && versione.Versione == config.VersioneCostruttore) return esistente;
            }
            var materiale = AtlanteFigure.Materiale(config);
            var descrizione = SceltaFigura.Di(ruolo, seme, config);
            var radice = Costruisci(descrizione, config, materiale, seme);
            AssetGenerati.AssicuraCartella(Cartella);
            AssetGenerati.AssicuraCartella(CartellaMesh);
            var prefab = PrefabUtility.SaveAsPrefabAsset(radice, percorso);
            Object.DestroyImmediate(radice);
            return prefab;
        }

        /// <summary>Istanzia il prefab (crea se manca) e lo restituisce; chi chiama lo distrugge.</summary>
        public static GameObject Istanzia(RuoloFigura ruolo, int seme)
        {
            var prefab = Crea(ruolo, seme);
            var istanza = Object.Instantiate(prefab);
            istanza.name = $"{ruolo}_{seme}";
            istanza.transform.position = Vector3.zero;
            istanza.transform.rotation = Quaternion.identity;
            return istanza;
        }

        static AnimationClip Clip(string nome)
        {
            foreach (var percorso in new[]
                     {
                         "Assets/OmbreDiBologna/Esterni/Quaternius/Animazioni/UAL1_Standard.fbx",
                         "Assets/OmbreDiBologna/Esterni/Quaternius/Animazioni/UAL2_Standard.fbx",
                     })
            {
                var trovata = AssetDatabase.LoadAllAssetsAtPath(percorso).OfType<AnimationClip>()
                    .FirstOrDefault(c => c.name == nome);
                if (trovata != null) return trovata;
            }
            throw new InvalidOperationException($"Manca la clip {nome}.");
        }

        static GameObject Costruisci(DescrizioneFigura descrizione, ConfigFigure config, Material materiale, int seme)
        {
            // Niente più abiti Quaternius (giro A3, punto 1): solo corpo base intero, capelli, barba, occhi e sopracciglia.
            // Il vestito del 1506 si ricava dal corpo in FiguraCorpo.Vesti.
            var parti = new List<string>();
            if (!string.IsNullOrEmpty(descrizione.Acconciatura)) parti.Add(descrizione.Acconciatura);
            if (!string.IsNullOrEmpty(descrizione.Barba)) parti.Add(descrizione.Barba);
            var composto = PersonaggiEsterni.ComponiDaFile(descrizione.CorpoBase, parti.ToArray());
            composto.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            composto.transform.localScale = Vector3.one;
            var clipIdle = Clip("Idle_Loop");
            clipIdle.SampleAnimation(composto, 0f);
            composto.transform.localPosition = Vector3.zero;
            composto.transform.localRotation = Quaternion.identity;

            var ossa = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var t in composto.GetComponentsInChildren<Transform>(true))
                if (!ossa.ContainsKey(t.name)) ossa[t.name] = t;
            FiguraPosa.Metti(ossa);
            var nomiOssa = ossa.Keys.ToList();
            var indiceOsso = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < nomiOssa.Count; i++) indiceOsso[nomiOssa[i]] = i;
            var bindpose = new Dictionary<string, Matrix4x4>(StringComparer.Ordinal);
            foreach (var coppia in ossa) bindpose[coppia.Key] = coppia.Value.worldToLocalMatrix;

            var dati = RaccogliGeometria(descrizione, composto, ossa, indiceOsso, out var dominanti, out var sorgenti);
            var sorgentiOcchi = FiguraVestita.QuotaOcchi(dati, sorgenti);
            var segmenti = FiguraCorpo.Segmenti(ossa);
            FiguraCorpo.Snellisci(dati, dominanti, segmenti, descrizione, config);
            var profilo = FiguraCorpo.Profilo(dati, dominanti);
            dati = FiguraCorpo.Vesti(dati, dominanti, sorgenti, segmenti, descrizione, config, profilo, indiceOsso);
            var mesh = FiguraVestita.Livelli(descrizione, dati, sorgentiOcchi, ossa, nomiOssa, indiceOsso, config);
            dati = mesh[0];
            var ingombro = dati.Ingombro();
            var altezzaBase = Mathf.Max(0.01f, ingombro.size.y);
            var scala = descrizione.Altezza / altezzaBase;
            var quotaPiedi = -ingombro.min.y * scala;

            var usati = new SortedSet<int>();
            foreach (var livello in mesh)
            foreach (var peso in livello.Pesi)
                AggiungiUsati(usati, peso);
            var ossaRidotte = usati.ToList();
            var rimappa = new Dictionary<int, int>();
            for (var i = 0; i < ossaRidotte.Count; i++) rimappa[ossaRidotte[i]] = i;
            var trasformazioni = ossaRidotte.Select(i => ossa[nomiOssa[i]]).ToArray();
            var matrici = ossaRidotte.Select(i => bindpose[nomiOssa[i]]).ToArray();

            var avatar = composto.GetComponentInChildren<Animator>(true)?.avatar;
            var radice = new GameObject($"{descrizione.Ruolo}_{seme}");
            var animator = radice.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                CostruttoreAnimazioni.PercorsoController);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            // Il ponte con le macchine pure: la configurazione e la scala vera le dà FigureInScena a ogni figura.
            radice.AddComponent<AnimatoreFigura>();

            var radiceOsso = ossa.TryGetValue("root", out var root) ? root : ossa.Values.FirstOrDefault();
            var renderer = new SkinnedMeshRenderer[3];
            for (var k = 0; k < 3; k++)
            {
                var figlio = new GameObject("LOD" + k);
                figlio.transform.SetParent(radice.transform, false);
                var smr = figlio.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMaterial = materiale;
                smr.bones = trasformazioni;
                smr.rootBone = radiceOsso;
                smr.shadowCastingMode = k < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                smr.receiveShadows = true;
                smr.updateWhenOffscreen = true;
                smr.sharedMesh = CreaMeshAsset(descrizione.Ruolo, seme, k, mesh[k], rimappa, matrici, radiceOsso);
                renderer[k] = smr;
            }

            foreach (var smr in composto.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr);
            foreach (var filtro in composto.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(filtro);
            foreach (var mr in composto.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(mr);
            foreach (var anim in composto.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(anim);
            foreach (var lod in composto.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lod);
            composto.name = "Corpo";
            composto.transform.SetParent(radice.transform, false);
            composto.transform.localPosition = new Vector3(0f, quotaPiedi, 0f);
            composto.transform.localRotation = Quaternion.identity;
            composto.transform.localScale = Vector3.one * scala;

            var gruppo = radice.AddComponent<LODGroup>();
            gruppo.SetLODs(new[]
            {
                new LOD(config.SogliaLod0, new Renderer[] { renderer[0] }),
                new LOD(config.SogliaLod1, new Renderer[] { renderer[1] }),
                new LOD(config.SogliaLod2, new Renderer[] { renderer[2] }),
            });
            // RecalculateBounds ricalcola la dimensione dai renderer (le mesh pelle hanno bounds più alti del corpo
            // vero): la dimensione del LODGroup resta l'altezza della descrizione.
            gruppo.RecalculateBounds();
            gruppo.size = descrizione.Altezza;
            radice.AddComponent<VersioneFigura>().Versione = config.VersioneCostruttore;
            return radice;
        }

        static Mesh CreaMeshAsset(RuoloFigura ruolo, int seme, int lod, DatiMeshFigura dati,
            Dictionary<int, int> rimappa, Matrix4x4[] bindposes, Transform radiceOsso)
        {
            var mesh = new Mesh { name = $"{ruolo}_{seme}_lod{lod}" };
            if (dati.Posizioni.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(dati.Posizioni);
            mesh.SetNormals(dati.Normali);
            mesh.SetColors(dati.Colori);
            mesh.SetUVs(0, dati.Uv);
            var pesi = new BoneWeight[dati.Pesi.Count];
            for (var i = 0; i < pesi.Length; i++)
            {
                var p = dati.Pesi[i];
                pesi[i] = new BoneWeight
                {
                    boneIndex0 = Rimappa(p.boneIndex0, rimappa),
                    boneIndex1 = Rimappa(p.boneIndex1, rimappa),
                    boneIndex2 = Rimappa(p.boneIndex2, rimappa),
                    boneIndex3 = Rimappa(p.boneIndex3, rimappa),
                    weight0 = p.weight0,
                    weight1 = p.weight1,
                    weight2 = p.weight2,
                    weight3 = p.weight3,
                };
            }
            mesh.boneWeights = pesi;
            mesh.bindposes = bindposes;
            mesh.SetTriangles(dati.Triangoli, 0, false);
            mesh.RecalculateBounds();
            AssetGenerati.AssicuraCartella(CartellaMesh);
            var percorso = PercorsoMesh(ruolo, seme, lod);
            return SalvaMesh(mesh, percorso);
        }

        /// <summary>Rifà la mesh da zero: riscrivere quella esistente lascia sulla scheda video i vertici di prima.</summary>
        public static Mesh SalvaMesh(Mesh mesh, string percorso)
        {
            AssetDatabase.DeleteAsset(percorso);
            AssetDatabase.CreateAsset(mesh, percorso);
            return mesh;
        }

        static int Rimappa(int indice, Dictionary<int, int> rimappa) => rimappa.TryGetValue(indice, out var r) ? r : 0;

        static void AggiungiUsati(SortedSet<int> usati, BoneWeight peso)
        {
            if (peso.weight0 > 0f) usati.Add(peso.boneIndex0);
            if (peso.weight1 > 0f) usati.Add(peso.boneIndex1);
            if (peso.weight2 > 0f) usati.Add(peso.boneIndex2);
            if (peso.weight3 > 0f) usati.Add(peso.boneIndex3);
        }

        static DatiMeshFigura RaccogliGeometria(DescrizioneFigura descrizione, GameObject composto,
            Dictionary<string, Transform> ossa, Dictionary<string, int> indiceOsso, out List<string> dominanti,
            out List<ZonaFigura> sorgenti)
        {
            var dati = new DatiMeshFigura();
            dominanti = new List<string>();
            sorgenti = new List<ZonaFigura>();
            var smrs = composto.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var lodiPerMesh = smrs.Select(s => AlleggeritiEsterni.Lodi(s.sharedMesh)).ToArray();
            var livello = LivelloSorgente(lodiPerMesh, CostruttoreFigure.Config().TriangoliSorgente);
            foreach (var smr in smrs)
            {
                var mesh = smr.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var vertici = new List<Vector3>();
                mesh.GetVertices(vertici);
                var pesi = new List<BoneWeight>();
                mesh.GetBoneWeights(pesi);
                var uv = new List<Vector2>();
                mesh.GetUVs(0, uv);
                var materiale = smr.sharedMaterial != null ? smr.sharedMaterial.name : string.Empty;
                var regione = AtlanteFigura.RegioneDi(materiale);
                var matrici = new Matrix4x4[smr.bones.Length];
                for (var i = 0; i < matrici.Length; i++)
                {
                    var osso = smr.bones[i];
                    matrici[i] = osso != null && i < mesh.bindposes.Length
                        ? osso.localToWorldMatrix * mesh.bindposes[i]
                        : Matrix4x4.identity;
                }
                var indice = new int[vertici.Count];
                for (var i = 0; i < vertici.Count; i++)
                {
                    var bw = i < pesi.Count ? pesi[i] : new BoneWeight { boneIndex0 = 0, weight0 = 1f };
                    var mondo = MatrixPesata(matrici, bw, vertici[i]);
                    var locale = composto.transform.InverseTransformPoint(mondo);
                    var ossoDominante = OssoDominante(smr, bw);
                    var zona = ZonaDi(descrizione, smr.name, mesh.name, ossoDominante);
                    var colore = zona == ZonaFigura.ManiTinte
                        ? descrizione.Colore(ZonaFigura.ManiTinte)
                        : descrizione.Colore(zona);
                    var uvFinale = AtlanteFigura.Uv(regione, i < uv.Count ? uv[i] : Vector2.zero);
                    var bwGlobale = new BoneWeight
                    {
                        boneIndex0 = Indice(bw.boneIndex0, smr, indiceOsso),
                        boneIndex1 = bw.weight1 > 0f ? Indice(bw.boneIndex1, smr, indiceOsso) : 0,
                        boneIndex2 = bw.weight2 > 0f ? Indice(bw.boneIndex2, smr, indiceOsso) : 0,
                        boneIndex3 = bw.weight3 > 0f ? Indice(bw.boneIndex3, smr, indiceOsso) : 0,
                        weight0 = bw.weight0,
                        weight1 = bw.weight1,
                        weight2 = bw.weight2,
                        weight3 = bw.weight3,
                    };
                    indice[i] = dati.Posizioni.Count;
                    dati.Posizioni.Add(locale);
                    dati.Normali.Add(Vector3.up);
                    dati.Colori.Add(colore);
                    dati.Uv.Add(uvFinale);
                    dati.Pesi.Add(bwGlobale);
                    dominanti.Add(ossoDominante);
                    sorgenti.Add(zona);
                }
                var triangoli = new List<int>();
                mesh.GetTriangles(triangoli, 0, Mathf.Clamp(livello, 0, Mathf.Max(0, mesh.lodCount - 1)), false);
                for (var t = 0; t + 2 < triangoli.Count; t += 3)
                {
                    var a = triangoli[t];
                    var b = triangoli[t + 1];
                    var c = triangoli[t + 2];
                    if (a >= indice.Length || b >= indice.Length || c >= indice.Length) continue;
                    dati.Triangoli.Add(indice[a]);
                    dati.Triangoli.Add(indice[b]);
                    dati.Triangoli.Add(indice[c]);
                }
            }
            return dati;
        }

        static int LivelloSorgente(int[][] lodi, int tetto)
        {
            var massimo = lodi.Length == 0 ? 0 : lodi.Max(l => l.Length);
            for (var lod = 0; lod < Mathf.Max(1, massimo - 1); lod++)
            {
                var totale = 0;
                foreach (var l in lodi) totale += l[Mathf.Min(lod, l.Length - 1)];
                if (totale <= tetto) return lod;
            }
            return Mathf.Max(0, massimo - 1);
        }

        static Vector3 MatrixPesata(Matrix4x4[] matrici, BoneWeight bw, Vector3 v)
        {
            var somma = Vector3.zero;
            if (bw.weight0 > 0f && bw.boneIndex0 < matrici.Length) somma += matrici[bw.boneIndex0].MultiplyPoint3x4(v) * bw.weight0;
            if (bw.weight1 > 0f && bw.boneIndex1 < matrici.Length) somma += matrici[bw.boneIndex1].MultiplyPoint3x4(v) * bw.weight1;
            if (bw.weight2 > 0f && bw.boneIndex2 < matrici.Length) somma += matrici[bw.boneIndex2].MultiplyPoint3x4(v) * bw.weight2;
            if (bw.weight3 > 0f && bw.boneIndex3 < matrici.Length) somma += matrici[bw.boneIndex3].MultiplyPoint3x4(v) * bw.weight3;
            return somma;
        }

        static int Indice(int indiceLocale, SkinnedMeshRenderer smr, Dictionary<string, int> indiceOsso)
        {
            if (indiceLocale < 0 || indiceLocale >= smr.bones.Length || smr.bones[indiceLocale] == null) return 0;
            var nome = smr.bones[indiceLocale].name;
            return indiceOsso.TryGetValue(nome, out var i) ? i : 0;
        }

        static string OssoDominante(SkinnedMeshRenderer smr, BoneWeight bw)
        {
            var indice = bw.boneIndex0;
            var massimo = bw.weight0;
            if (bw.weight1 > massimo) { massimo = bw.weight1; indice = bw.boneIndex1; }
            if (bw.weight2 > massimo) { massimo = bw.weight2; indice = bw.boneIndex2; }
            if (bw.weight3 > massimo) { indice = bw.boneIndex3; }
            if (indice < 0 || indice >= smr.bones.Length || smr.bones[indice] == null) return "pelvis";
            return smr.bones[indice].name;
        }

        static bool ManoTinta(string osso) =>
            osso.StartsWith("hand_", StringComparison.Ordinal) ||
            osso.StartsWith("thumb_", StringComparison.Ordinal) ||
            osso.StartsWith("index_", StringComparison.Ordinal) ||
            osso.StartsWith("middle_", StringComparison.Ordinal) ||
            osso.StartsWith("ring_", StringComparison.Ordinal) ||
            osso.StartsWith("pinky_", StringComparison.Ordinal);

        static ZonaFigura ZonaDi(DescrizioneFigura descrizione, string nomeSmr, string nomeMesh, string osso)
        {
            var nome = (nomeSmr + " " + nomeMesh).ToLowerInvariant();
            if (nome.Contains("eyes")) return ZonaFigura.Occhi;
            if (nome.Contains("eyebrows")) return ZonaFigura.Capelli;
            if (nome.Contains("hair_beard")) return ZonaFigura.Barba;
            if (nome.Contains("hair")) return ZonaFigura.Capelli;
            if (nome.Contains("superhero")) return ZonaFigura.Pelle;
            if (nome.Contains("arms"))
                return ManoTinta(osso) ? (descrizione.ManiTinte ? ZonaFigura.ManiTinte : ZonaFigura.Pelle) : ZonaFigura.Veste;
            if (nome.Contains("feet"))
            {
                if (descrizione.VesteLunga && RegoleVeste.OssoCoperto(osso) && !osso.StartsWith("foot_", StringComparison.Ordinal) &&
                    !osso.StartsWith("ball_", StringComparison.Ordinal)) return ZonaFigura.Calze;
                return ZonaFigura.Scarpe;
            }
            if (nome.Contains("legs")) return ZonaFigura.Calze;
            if (nome.Contains("body"))
            {
                if (RegoleVeste.OssoCoperto(osso) || osso == "pelvis" || osso.StartsWith("spine_", StringComparison.Ordinal))
                    return ZonaFigura.Veste;
                return osso == "Head" || osso.StartsWith("neck", StringComparison.Ordinal) ? ZonaFigura.Pelle : ZonaFigura.Veste;
            }
            return ZonaFigura.Veste;
        }

        /// <summary>
        /// Mesh statica in posa (BakeMesh) con colore di vertice, per le folle ferme: in piedi, parla, braccia
        /// conserte o alzate, in sella (con il bacino nell'origine); il livello sceglie il LOD.
        /// </summary>
        public static Mesh InPosa(RuoloFigura ruolo, int seme, PosaFigura posa, int livello)
        {
            var prefab = Crea(ruolo, seme);
            var istanza = Object.Instantiate(prefab);
            istanza.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            FiguraPosa.MettiInPosa(istanza.transform, posa);
            var smrs = istanza.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var scelto = smrs[Mathf.Clamp(livello, 0, smrs.Length - 1)];
            var mesh = new Mesh { name = $"{ruolo}_{seme}_{posa}_lod{livello}" };
            scelto.BakeMesh(mesh, true);
            Object.DestroyImmediate(istanza);
            return mesh;
        }
    }
}
