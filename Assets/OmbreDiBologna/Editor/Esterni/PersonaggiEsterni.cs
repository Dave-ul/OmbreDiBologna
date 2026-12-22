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
    /// I personaggi composti dagli asset Quaternius (prompt 9.2 D, riusato dal 9.4): il corpo base di "Universal Base
    /// Characters" dà scheletro, testa, mani e pelle; gli abiti e le acconciature si aggiungono sullo stesso scheletro
    /// rimappando le ossa per nome, così il vestito e i capelli seguono le animazioni del corpo. Genera anche i prefab
    /// alleggeriti di ogni modello in Generati/Esterni/Alleggeriti.
    /// </summary>
    public static class PersonaggiEsterni
    {
        public const string CartellaEsterni = ImportaEsterni.CartellaEsterni;

        /// <summary>I quattro personaggi della vetrina: abito, corpo base, acconciatura (tutti relativi a Esterni/).</summary>
        public static readonly (string Abito, string Base, string Accessorio)[] Figure =
        {
            ("Quaternius/Personaggi/Outfits/Male_Peasant.fbx",
                "Quaternius/Personaggi/Base/Superhero_Male_FullBody.fbx",
                "Quaternius/Personaggi/Acconciature/Hair_SimpleParted.fbx"),
            ("Quaternius/Personaggi/Outfits/Female_Peasant.fbx",
                "Quaternius/Personaggi/Base/Superhero_Female_FullBody.fbx",
                "Quaternius/Personaggi/Acconciature/Hair_Long.fbx"),
            ("Quaternius/Personaggi/Outfits/Male_Ranger.fbx",
                "Quaternius/Personaggi/Base/Superhero_Male_FullBody.fbx",
                "Quaternius/Personaggi/Acconciature/Hair_Buzzed.fbx"),
            ("Quaternius/Personaggi/Outfits/Female_Ranger.fbx",
                "Quaternius/Personaggi/Base/Superhero_Female_FullBody.fbx",
                "Quaternius/Personaggi/Acconciature/Hair_Buns.fbx"),
        };

        /// <summary>La coppia base e accessorio di un abito della vetrina, se è una figura composta.</summary>
        public static bool FiguraDi(string abito, out string corpoBase, out string accessorio)
        {
            foreach (var figura in Figure)
            {
                if (figura.Abito != abito) continue;
                corpoBase = figura.Base;
                accessorio = figura.Accessorio;
                return true;
            }
            corpoBase = null;
            accessorio = null;
            return false;
        }

        static readonly string[] PrefissiTesta = { "Head", "neck_01" };
        static readonly string[] PrefissiTronco = { "pelvis", "spine_", "clavicle_" };
        static readonly string[] PrefissiBraccia = { "upperarm_", "lowerarm_", "hand_", "thumb_", "index_", "middle_", "ring_", "pinky_" };
        static readonly string[] PrefissiMani = { "hand_", "thumb_", "index_", "middle_", "ring_", "pinky_" };
        static readonly string[] PrefissiGambe = { "thigh_", "calf_", "foot_", "ball_", "toe_" };
        static readonly string[] PrefissiPiedi = { "foot_", "ball_", "toe_" };

        /// <summary>La figura composta di un abito della vetrina (corpo base, abito e acconciatura).</summary>
        public static GameObject ComponiFigura(string abito)
        {
            if (!FiguraDi(abito, out var corpoBase, out var accessorio))
                throw new ArgumentException($"{abito} non è una figura composta della vetrina.");
            return ComponiDaFile(corpoBase, abito, accessorio);
        }

        /// <summary>
        /// Istanzia il corpo base da Esterni/ e gli unisce gli abiti o gli accessori indicati (relativi a Esterni/).
        /// Nei pacchetti modulari di Quaternius l'abito sostituisce le zone del corpo: del corpo base restano testa,
        /// occhi e sopracciglia, più ogni osso di braccia o gambe che l'abito non copre (per il contadino, che ha le
        /// maniche corte, entrano avambraccio e mano). Restituisce il GameObject composto; chi chiama lo distrugge.
        /// </summary>
        public static GameObject ComponiDaFile(string baseRelativa, params string[] partiRelative)
        {
            var basePrefab = Carica(baseRelativa);
            var radice = UnityEngine.Object.Instantiate(basePrefab);
            radice.name = Path.GetFileNameWithoutExtension(baseRelativa);
            var parti = partiRelative.Select(Carica).ToArray();
            var corpo = radice.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s =>
                s.sharedMaterials.Any(m => m != null && m.name.IndexOf("Superhero", StringComparison.OrdinalIgnoreCase) >= 0));
            if (corpo != null && corpo.sharedMesh != null)
            {
                var coperte = OssaCoperte(parti);
                // Se l'abito non copre la mano (o il piede) non ha tutta quella parte: si prende dal corpo
                // base l'intero arto scoperto (avambraccio e mano compresi, non solo le ossa della mano).
                var copreMani = coperte.Any(n => OssoConPrefisso(n, PrefissiMani));
                var coprePiedi = coperte.Any(n => OssoConPrefisso(n, PrefissiPiedi));
                corpo.sharedMesh = EstraiParti(corpo, copreMani, coprePiedi, coperte);
            }
            foreach (var parte in parti)
                AggiungiParte(radice, parte);
            return radice;
        }

        /// <summary>I nomi delle ossa su cui gli abiti hanno un peso vero: quelle zone del corpo sono coperte.</summary>
        static HashSet<string> OssaCoperte(IEnumerable<GameObject> parti)
        {
            var coperte = new HashSet<string>(StringComparer.Ordinal);
            foreach (var parte in parti)
            foreach (var smr in parte.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var pesi = new List<BoneWeight>();
                mesh.GetBoneWeights(pesi);
                var ossa = smr.bones;
                foreach (var peso in pesi)
                {
                    AggiungiPeso(coperte, peso.boneIndex0, peso.weight0, ossa);
                    AggiungiPeso(coperte, peso.boneIndex1, peso.weight1, ossa);
                    AggiungiPeso(coperte, peso.boneIndex2, peso.weight2, ossa);
                    AggiungiPeso(coperte, peso.boneIndex3, peso.weight3, ossa);
                }
            }
            return coperte;
        }

        static void AggiungiPeso(HashSet<string> coperte, int indice, float peso, Transform[] ossa)
        {
            if (peso <= 0.1f || ossa == null || indice < 0 || indice >= ossa.Length || ossa[indice] == null) return;
            coperte.Add(ossa[indice].name);
        }

        static bool OssoConPrefisso(string nome, IReadOnlyList<string> prefissi)
        {
            for (var i = 0; i < prefissi.Count; i++)
                if (nome.StartsWith(prefissi[i], StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// Copia la mesh del corpo base tenendo solo i triangoli i cui vertici hanno l'osso dominante in testa/collo,
        /// oppure in un braccio se l'abito non copre le mani (o in una gamba se non copre i piedi). Gli stessi vertici
        /// e gli stessi LOD della mesh di partenza restano, così i pezzi del personaggio si tagliano allo stesso LOD.
        /// </summary>
        static Mesh EstraiParti(SkinnedMeshRenderer smr, bool copreMani, bool coprePiedi, HashSet<string> coperte)
        {
            var originale = smr.sharedMesh;
            if (!originale.isReadable)
                throw new InvalidDataException($"La mesh {originale.name} non è leggibile: manca isReadable nell'importatore.");
            var vertici = new List<Vector3>();
            originale.GetVertices(vertici);
            var pesi = new List<BoneWeight>();
            originale.GetBoneWeights(pesi);
            var ossa = smr.bones;
            var tenuto = new bool[vertici.Count];
            for (var i = 0; i < Mathf.Min(vertici.Count, pesi.Count); i++)
            {
                var bw = pesi[i];
                var indice = bw.boneIndex0;
                var massimo = bw.weight0;
                if (bw.weight1 > massimo) { massimo = bw.weight1; indice = bw.boneIndex1; }
                if (bw.weight2 > massimo) { massimo = bw.weight2; indice = bw.boneIndex2; }
                if (bw.weight3 > massimo) { indice = bw.boneIndex3; }
                if (indice < 0 || indice >= ossa.Length || ossa[indice] == null) continue;
                var nome = ossa[indice].name;
                // Il tronco (pelvis, spine, clavicole) resta dal corpo base se nessuna parte lo copre: con i soli
                // capelli e la barba il corpo base è intero, finché non arriva un abito che copre il busto.
                tenuto[i] = OssoConPrefisso(nome, PrefissiTesta) ||
                            (!copreMani && OssoConPrefisso(nome, PrefissiBraccia)) ||
                            (!coprePiedi && OssoConPrefisso(nome, PrefissiGambe)) ||
                            (OssoConPrefisso(nome, PrefissiTronco) && !coperte.Contains(nome));
            }
            var livelli = Mathf.Max(1, originale.lodCount);
            var indici = new List<int>();
            var intervalli = new List<MeshLodRange>();
            for (var lod = 0; lod < livelli; lod++)
            {
                var triangoli = new List<int>();
                originale.GetTriangles(triangoli, 0, lod, false);
                var inizio = indici.Count;
                for (var t = 0; t + 2 < triangoli.Count; t += 3)
                {
                    var a = triangoli[t];
                    var b = triangoli[t + 1];
                    var c = triangoli[t + 2];
                    if (a < 0 || b < 0 || c < 0 || a >= tenuto.Length || b >= tenuto.Length || c >= tenuto.Length) continue;
                    if (!tenuto[a] || !tenuto[b] || !tenuto[c]) continue;
                    indici.Add(a);
                    indici.Add(b);
                    indici.Add(c);
                }
                intervalli.Add(new MeshLodRange { indexStart = (uint)inizio, indexCount = (uint)(indici.Count - inizio) });
            }
            var nuova = new Mesh { name = originale.name + "_Testa", indexFormat = originale.indexFormat };
            nuova.SetVertices(vertici);
            if (originale.HasVertexAttribute(VertexAttribute.Normal))
            {
                var norm = new List<Vector3>();
                originale.GetNormals(norm);
                nuova.SetNormals(norm);
            }
            if (originale.HasVertexAttribute(VertexAttribute.Tangent))
            {
                var tang = new List<Vector4>();
                originale.GetTangents(tang);
                nuova.SetTangents(tang);
            }
            if (originale.HasVertexAttribute(VertexAttribute.Color))
            {
                var colori = new List<Color>();
                originale.GetColors(colori);
                nuova.SetColors(colori);
            }
            for (var canale = 0; canale < 8; canale++)
            {
                if (!originale.HasVertexAttribute((VertexAttribute)((int)VertexAttribute.TexCoord0 + canale))) continue;
                var uv = new List<Vector2>();
                originale.GetUVs(canale, uv);
                if (uv.Count > 0) nuova.SetUVs(canale, uv);
            }
            nuova.boneWeights = pesi.ToArray();
            nuova.bindposes = originale.bindposes;
            nuova.SetTriangles(indici, 0, false);
            if (livelli > 1)
            {
                nuova.lodCount = livelli;
                nuova.SetLods(intervalli.ToArray(), 0, MeshUpdateFlags.Default);
            }
            nuova.RecalculateBounds();
            return nuova;
        }


        /// <summary>
        /// Aggiunge a un corpo già composto le mesh skinnate di un altro prefab (abito, parte o acconciatura) sullo
        /// stesso scheletro: ogni osso si ritrova per nome fra quelli del corpo. Il prefab di partenza non si tocca.
        /// </summary>
        public static void AggiungiParte(GameObject radice, GameObject parte)
        {
            var ossa = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var t in radice.GetComponentsInChildren<Transform>(true))
                if (!ossa.ContainsKey(t.name)) ossa[t.name] = t;
            var istanza = UnityEngine.Object.Instantiate(parte);
            istanza.name = parte.name + " (parte)";
            var mancanti = new HashSet<string>(StringComparer.Ordinal);
            foreach (var smr in istanza.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var copia = new GameObject(smr.name);
                copia.transform.SetParent(radice.transform, false);
                copia.transform.localPosition = smr.transform.position;
                copia.transform.localRotation = smr.transform.rotation;
                copia.transform.localScale = smr.transform.lossyScale;
                var nuovo = copia.AddComponent<SkinnedMeshRenderer>();
                nuovo.sharedMesh = smr.sharedMesh;
                nuovo.sharedMaterials = smr.sharedMaterials;
                nuovo.bones = Remappa(smr.bones, ossa, mancanti);
                nuovo.rootBone = smr.rootBone != null && ossa.TryGetValue(smr.rootBone.name, out var radiceOsso)
                    ? radiceOsso
                    : (smr.rootBone != null ? ossa.Values.FirstOrDefault() : null);
                nuovo.updateWhenOffscreen = true;
            }
            foreach (var filtro in istanza.GetComponentsInChildren<MeshFilter>(true))
            {
                var copia = new GameObject(filtro.name);
                copia.transform.SetParent(radice.transform, false);
                copia.transform.position = filtro.transform.position;
                copia.transform.rotation = filtro.transform.rotation;
                copia.transform.localScale = filtro.transform.lossyScale;
                copia.AddComponent<MeshFilter>().sharedMesh = filtro.sharedMesh;
                var vecchio = filtro.GetComponent<MeshRenderer>();
                if (vecchio != null) copia.AddComponent<MeshRenderer>().sharedMaterials = vecchio.sharedMaterials;
            }
            if (mancanti.Count > 0)
                Debug.LogWarning($"[Esterni] {parte.name}: ossa non trovate nel corpo base: {string.Join(", ", mancanti)}");
            UnityEngine.Object.DestroyImmediate(istanza);
        }

        static Transform[] Remappa(Transform[] ossaSorgente, IReadOnlyDictionary<string, Transform> mappa,
            HashSet<string> mancanti)
        {
            var risultato = new Transform[ossaSorgente.Length];
            for (var i = 0; i < ossaSorgente.Length; i++)
            {
                var osso = ossaSorgente[i];
                if (osso == null) continue;
                if (mappa.TryGetValue(osso.name, out var trovato)) risultato[i] = trovato;
                else
                {
                    mancanti.Add(osso.name);
                    risultato[i] = mappa.Values.FirstOrDefault();
                }
            }
            return risultato;
        }

        static GameObject Carica(string relativa)
        {
            var percorso = $"{CartellaEsterni}/{relativa}";
            return AssetDatabase.LoadAssetAtPath<GameObject>(percorso) ??
                   throw new InvalidDataException($"Manca l'asset esterno {percorso}.");
        }

        /// <summary>
        /// Genera i prefab alleggeriti di tutti i modelli esterni (figure composte, parti, oggetti, dettagli) e li
        /// scrive in Generati/Esterni/Alleggeriti. Chi esiste già resta com'è: la seconda importazione non cambia nulla.
        /// </summary>
        public static void Prepara(IReadOnlyList<RigaEsterno> righe, TettiEsterni tetti)
        {
            foreach (var figura in Figure)
            {
                if (AlleggeritiEsterni.Esiste(figura.Abito)) continue;
                var radice = ComponiFigura(figura.Abito);
                radice.name = Path.GetFileNameWithoutExtension(figura.Abito);
                AlleggeritiEsterni.Crea(radice, figura.Abito, LettoreEsterni.TipoPersonaggio, tetti);
                UnityEngine.Object.DestroyImmediate(radice);
            }
            foreach (var riga in righe)
            {
                if (riga.Tipo is not (LettoreEsterni.TipoPersonaggio or LettoreEsterni.TipoOggetto or
                    LettoreEsterni.TipoDettaglio)) continue;
                if (FiguraDi(riga.Destinazione, out _, out _)) continue;
                if (AlleggeritiEsterni.Esiste(riga.Destinazione)) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CartellaEsterni}/{riga.Destinazione}");
                if (prefab == null) continue;
                var radice = UnityEngine.Object.Instantiate(prefab);
                radice.name = Path.GetFileNameWithoutExtension(riga.Destinazione);
                AlleggeritiEsterni.Crea(radice, riga.Destinazione, riga.Tipo, tetti);
                UnityEngine.Object.DestroyImmediate(radice);
            }
        }
    }
}
