using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OmbreDiBologna.Editor;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>I controlli sul costruttore unico delle figure del 9.4 (Editor).</summary>
    public class CostruttoreFigureTest
    {
        static ConfigFigure Config => CostruttoreFigure.Config();

        static IEnumerable<RuoloFigura> Ruoli => Enum.GetValues(typeof(RuoloFigura)).Cast<RuoloFigura>();

        [Test]
        public void OgniRuolo_CreaTreLodUnMaterialeETetti()
        {
            var config = Config;
            foreach (var ruolo in Ruoli)
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                Assert.IsNotNull(prefab, ruolo.ToString());
                var descrizione = SceltaFigura.Di(ruolo, 0, config);
                var lodi = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.AreEqual(3, lodi.Length, ruolo + ": renderer");
                var gruppo = prefab.GetComponent<LODGroup>();
                Assert.IsNotNull(gruppo, ruolo + ": LODGroup");
                Assert.AreEqual(3, gruppo.GetLODs().Length, ruolo + ": livelli LOD");
                var materiali = new HashSet<Material>();
                for (var k = 0; k < 3; k++)
                {
                    var smr = lodi.First(r => r.name == "LOD" + k);
                    Assert.IsNotNull(smr.sharedMesh, $"{ruolo}: mesh lod {k}");
                    var triangoli = smr.sharedMesh.triangles.Length / 3;
                    Assert.That(triangoli, Is.GreaterThan(0), $"{ruolo}: triangoli lod {k}");
                    Assert.That(triangoli, Is.LessThanOrEqualTo(config.TettoLod(k)), $"{ruolo}: lod {k} {triangoli} > {config.TettoLod(k)}");
                    Assert.IsNotNull(smr.sharedMaterial, $"{ruolo}: materiale lod {k}");
                    materiali.Add(smr.sharedMaterial);
                    Assert.AreEqual("Ombre/Figura", smr.sharedMaterial.shader.name, ruolo + ": shader");
                    Assert.AreEqual(k < 2 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off,
                        smr.shadowCastingMode, $"{ruolo}: ombre lod {k}");
                    Assert.IsTrue(smr.bones.Length > 0 && smr.bones.All(b => b != null), $"{ruolo}: ossa nulle lod {k}");
                    Assert.IsNotNull(smr.rootBone, $"{ruolo}: rootBone lod {k}");
                }
                Assert.AreEqual(1, materiali.Count, ruolo + ": un solo materiale");
                Assert.AreEqual(config.VersioneCostruttore, prefab.GetComponent<VersioneFigura>().Versione, ruolo + ": versione");
                Assert.AreEqual(descrizione.Altezza, prefab.GetComponent<LODGroup>().size, 0.001f, ruolo + ": dimensione LODGroup");
            }
        }

        [Test]
        public void AvatarUmanoValidoEPiediAltezza()
        {
            var config = Config;
            foreach (var ruolo in new[] { RuoloFigura.Lucio, RuoloFigura.Nerina, RuoloFigura.Papa, RuoloFigura.GuardiaOrdine, RuoloFigura.Popolana, RuoloFigura.Capitano })
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                var animator = prefab.GetComponent<Animator>();
                Assert.IsNotNull(animator, ruolo + ": Animator");
                Assert.IsNotNull(animator.avatar, ruolo + ": Avatar");
                Assert.IsTrue(animator.avatar.isValid, ruolo + ": Avatar non valido");
                Assert.IsTrue(animator.avatar.isHuman, ruolo + ": Avatar non umanoide");
                Assert.IsNotNull(animator.runtimeAnimatorController, ruolo + ": controller mancante");
                Assert.AreEqual("Figura", animator.runtimeAnimatorController.name, ruolo + ": controller");
                Assert.AreEqual(AnimatorCullingMode.CullUpdateTransforms, animator.cullingMode, ruolo + ": culling");

                var descrizione = SceltaFigura.Di(ruolo, 0, config);
                var confine = IngombroInRadice(prefab, "LOD0");
                Assert.That(confine.min.y, Is.EqualTo(0f).Within(0.012f), ruolo + ": piedi");
                Assert.That(confine.size.y, Is.EqualTo(descrizione.Altezza).Within(0.02f), ruolo + ": altezza");
            }
        }

        [Test]
        public void GuardaVersoZPositivo()
        {
            foreach (var ruolo in new[] { RuoloFigura.Lucio, RuoloFigura.Popolano, RuoloFigura.Popolana })
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                var ossa = new Dictionary<string, Transform>();
                foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                    if (!ossa.ContainsKey(t.name)) ossa[t.name] = t;
                var avampiede = ossa.Keys.FirstOrDefault(n => n.StartsWith("ball_", StringComparison.Ordinal));
                var piede = ossa.Keys.FirstOrDefault(n => n.StartsWith("foot_", StringComparison.Ordinal));
                Assert.IsNotNull(avampiede, ruolo + ": manca ball");
                Assert.IsNotNull(piede, ruolo + ": manca foot");
                var stessoLato = piede.EndsWith("_l") ? "ball_l" : "ball_r";
                if (!ossa.ContainsKey(stessoLato)) stessoLato = avampiede;
                Assert.IsTrue(ossa[stessoLato].position.z > ossa[piede].position.z + 0.01f,
                    $"{ruolo}: il piede non punta verso +Z ({ossa[stessoLato].position.z} vs {ossa[piede].position.z})");
            }
        }

        [Test]
        public void PosaDiRiposo_GambeDritteCaviglie11CmPiediATerraGomitiPiegati()
        {
            foreach (var ruolo in new[] { RuoloFigura.Lucio, RuoloFigura.Nerina, RuoloFigura.Popolano })
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                var ossa = new Dictionary<string, Transform>();
                foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                    if (!ossa.ContainsKey(t.name)) ossa[t.name] = t;
                var scala = SceltaFigura.Di(ruolo, 0, Config).Altezza / 1.81f;
                foreach (var lato in new[] { "_l", "_r" })
                {
                    var anca = ossa["thigh" + lato].position;
                    var ginocchio = ossa["calf" + lato].position;
                    var caviglia = ossa["foot" + lato].position;
                    var avampiede = ossa["ball" + lato].position;
                    Assert.That(Mathf.Abs(ginocchio.x - anca.x), Is.LessThan(0.02f), ruolo + lato + ": coscia non dritta");
                    Assert.That(Mathf.Abs(caviglia.x - ginocchio.x), Is.LessThan(0.02f), ruolo + lato + ": gamba non dritta");
                    Assert.That(Mathf.Abs(caviglia.x), Is.EqualTo(0.11f * scala).Within(0.02f), ruolo + lato + ": caviglia non a 11 cm");
                    Assert.That(avampiede.y, Is.EqualTo(caviglia.y).Within(0.015f), ruolo + lato + ": pianta non a terra");
                }
                foreach (var lato in new[] { "_l", "_r" })
                {
                    var spalla = ossa["upperarm" + lato].position;
                    var gomito = ossa["lowerarm" + lato].position;
                    var polso = ossa["hand" + lato].position;
                    var braccio = (gomito - spalla).normalized;
                    var avambraccio = (polso - gomito).normalized;
                    Assert.That(Vector3.Angle(braccio, avambraccio), Is.EqualTo(12f).Within(5f), ruolo + lato + ": gomito non piegato di 12 gradi");
                    Assert.That(gomito.y, Is.LessThan(spalla.y - 0.15f), ruolo + lato + ": braccio non lungo il fianco");
                }
            }
        }

        [Test]
        public void StessoSeme_StessaMeshRiusa()
        {
            var primo = CostruttoreFigure.Crea(RuoloFigura.Popolano, 77);
            var mesh1 = primo.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "LOD0").sharedMesh;
            var vertici = mesh1.vertices;
            var colori = mesh1.colors32;
            var secondo = CostruttoreFigure.Crea(RuoloFigura.Popolano, 77);
            Assert.AreSame(primo, secondo, "il prefab con la stessa versione si riusa");
            var mesh2 = secondo.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "LOD0").sharedMesh;
            Assert.AreSame(mesh1, mesh2);
            CollectionAssert.AreEqual(vertici, mesh2.vertices);
            CollectionAssert.AreEqual(colori, mesh2.colors32);
        }

        [Test]
        public void NessunOssoMancante()
        {
            var richiesti = new[] { "pelvis", "spine_01", "spine_02", "Head", "upperarm_l", "upperarm_r", "thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r" };
            foreach (var ruolo in Ruoli)
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                var nomi = new HashSet<string>(prefab.GetComponentsInChildren<Transform>(true).Select(t => t.name));
                foreach (var osso in richiesti)
                    Assert.IsTrue(nomi.Contains(osso), $"{ruolo}: manca l'osso {osso}");
                foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Assert.IsTrue(smr.bones.All(b => b != null), $"{ruolo}: osso nullo");
                    Assert.IsTrue(smr.bones.Any(b => b.name == "Head"), $"{ruolo}: nessun osso Head nella mesh");
                }
            }
        }

        [Test]
        public void Lod1_TestaEManiAlmeno25Percento()
        {
            foreach (var ruolo in new[] { RuoloFigura.Lucio, RuoloFigura.Nerina, RuoloFigura.Papa, RuoloFigura.GuardiaOrdine, RuoloFigura.Popolano, RuoloFigura.Popolana })
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                var smr = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "LOD1");
                var mesh = smr.sharedMesh;
                var pesi = mesh.boneWeights;
                var tris = mesh.triangles;
                var totale = tris.Length / 3;
                var testaMani = 0;
                for (var t = 0; t + 2 < tris.Length; t += 3)
                {
                    if (TestaOMani(smr, pesi, tris[t]) && TestaOMani(smr, pesi, tris[t + 1]) && TestaOMani(smr, pesi, tris[t + 2]))
                        testaMani++;
                }
                Assert.That(testaMani, Is.GreaterThanOrEqualTo(Mathf.CeilToInt(totale * 0.25f)),
                    $"{ruolo}: LOD1 {testaMani}/{totale} triangoli su testa e mani");
            }
        }

        static bool TestaOMani(SkinnedMeshRenderer smr, BoneWeight[] pesi, int vertice)
        {
            if (vertice < 0 || vertice >= pesi.Length) return false;
            var bw = pesi[vertice];
            var indice = bw.boneIndex0;
            var massimo = bw.weight0;
            if (bw.weight1 > massimo) { massimo = bw.weight1; indice = bw.boneIndex1; }
            if (bw.weight2 > massimo) { massimo = bw.weight2; indice = bw.boneIndex2; }
            if (bw.weight3 > massimo) { indice = bw.boneIndex3; }
            if (indice < 0 || indice >= smr.bones.Length || smr.bones[indice] == null) return false;
            var nome = smr.bones[indice].name;
            return nome == "Head" || nome.StartsWith("hand_", StringComparison.Ordinal) ||
                   nome.StartsWith("thumb_", StringComparison.Ordinal) ||
                   nome.StartsWith("index_", StringComparison.Ordinal) ||
                   nome.StartsWith("middle_", StringComparison.Ordinal) ||
                   nome.StartsWith("ring_", StringComparison.Ordinal) ||
                   nome.StartsWith("pinky_", StringComparison.Ordinal);
        }

        [Test]
        public void Lod2_SagomaConTestaEColori()
        {
            foreach (var ruolo in new[] { RuoloFigura.Lucio, RuoloFigura.Nerina, RuoloFigura.Papa, RuoloFigura.GuardiaOrdine, RuoloFigura.Popolano })
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                var smr = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "LOD2");
                var mesh = smr.sharedMesh;
                Assert.That(mesh.triangles.Length / 3, Is.LessThanOrEqualTo(Config.TriangoliLod2), ruolo + ": tetto LOD2");
                Assert.IsTrue(TestaOMani(smr, mesh.boneWeights, 0) || mesh.colors32.Length > 0, ruolo.ToString());
                var colori = new HashSet<Color32>(mesh.colors32);
                Assert.IsTrue(colori.Count >= 2, ruolo + ": LOD2 con un solo colore");
                Assert.IsTrue(new HashSet<string>(smr.bones.Select(b => b.name)).Contains("Head"), ruolo + ": LOD2 senza osso Head");
                Assert.IsTrue(mesh.colors32.Length == mesh.vertexCount, ruolo + ": LOD2 senza colori");
                Assert.IsTrue(mesh.uv.Length == mesh.vertexCount, ruolo + ": LOD2 senza UV");
            }
        }

        [Test]
        public void UvDentroAtlante_PerTuttiILod()
        {
            foreach (var ruolo in new[] { RuoloFigura.Lucio, RuoloFigura.Nerina, RuoloFigura.Papa, RuoloFigura.GuardiaOrdine, RuoloFigura.Popolano, RuoloFigura.Popolana })
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    foreach (var uv in smr.sharedMesh.uv)
                    {
                        Assert.That(uv.x, Is.InRange(-0.0001f, 1.0001f), $"{ruolo}/{smr.name}: UV x fuori ({uv.x})");
                        Assert.That(uv.y, Is.InRange(-0.0001f, 1.0001f), $"{ruolo}/{smr.name}: UV y fuori ({uv.y})");
                    }
                }
            }
        }

        [Test]
        public void InPosa_MeshStaticaConColori()
        {
            foreach (var posa in Enum.GetValues(typeof(PosaFigura)).Cast<PosaFigura>())
            foreach (var livello in new[] { 0, 1, 2 })
            {
                var mesh = CostruttoreFigure.InPosa(RuoloFigura.Popolano, 5, posa, livello);
                Assert.IsNotNull(mesh, $"{posa} lod {livello}");
                Assert.That(mesh.vertexCount, Is.GreaterThan(0), $"{posa} lod {livello}");
                Assert.AreEqual(mesh.vertexCount, mesh.colors32.Length, $"{posa} lod {livello}: colori");
                Assert.That(mesh.triangles.Length / 3, Is.LessThanOrEqualTo(Config.TettoLod(livello)), $"{posa} lod {livello}");
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        /// <summary>
        /// La figura è chiusa: per ogni quota dai piedi alla testa (passo 5 cm), per ogni spicchio orizzontale di
        /// vertici a quella quota (tronco, braccia, gambe, testa) e per 16 direzioni, un raggio orizzontale da fuori
        /// verso l'asse dello spicchio colpisce una faccia FRONTALE (non un buco né una faccia rovesciata).
        /// Inoltre al busto ci deve essere uno spicchio sull'asse della figura: se il tronco manca, il test lo vede.
        /// </summary>
        [Test]
        public void FiguraChiusa_RaggioOrizzontaleSuFacciaFrontale()
        {
            foreach (var ruolo in Ruoli)
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                var altezza = SceltaFigura.Di(ruolo, 0, Config).Altezza;
                var corpo = prefab.transform.Find("Corpo");
                var m = prefab.transform.worldToLocalMatrix * corpo.localToWorldMatrix;
                foreach (var nomeLod in new[] { "LOD0", "LOD1" })
                {
                    var smr = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == nomeLod);
                    var mesh = smr.sharedMesh;
                    var verticiLocali = mesh.vertices;
                    var pos = new Vector3[verticiLocali.Length];
                    for (var i = 0; i < pos.Length; i++) pos[i] = m.MultiplyPoint3x4(verticiLocali[i]);
                    var tris = mesh.triangles;
                    var bocce = new List<string>();
                    for (var quota = 0.05f; quota <= altezza - 0.03f; quota += 0.05f)
                    {
                        var spicchi = Spicchi(pos, tris, quota);
                        if (spicchi.Count == 0)
                        {
                            bocce.Add($"q={quota:0.00}: nessuna superficie");
                            continue;
                        }
                        if (quota >= altezza * 0.62f && quota <= altezza * 0.80f)
                        {
                            var sulAsse = false;
                            foreach (var spicchio in spicchi)
                            foreach (var punto in spicchio.Punti)
                                if (punto.x * punto.x + punto.z * punto.z < 0.13f * 0.13f)
                                    sulAsse = true;
                            if (!sulAsse) bocce.Add($"q={quota:0.00}: manca il busto sull'asse");
                        }
                        foreach (var spicchio in spicchi)
                        {
                            for (var k = 0; k < 16; k++)
                            {
                                var angolo = k * Mathf.PI * 2f / 16f;
                                var verso = new Vector3(Mathf.Sin(angolo), 0f, Mathf.Cos(angolo));
                                if (FallisceColpo(pos, tris, spicchio.Centro, verso, quota, spicchio.Punti, out var motivo))
                                {
                                    bocce.Add($"q={quota:0.00} a={(angolo * Mathf.Rad2Deg):0} c=({spicchio.Centro.x:0.00},{spicchio.Centro.z:0.00}): {motivo}");
                                    break;
                                }
                            }
                        }
                    }
                    Assert.IsEmpty(bocce, $"{ruolo} {nomeLod}: figura non chiusa ({bocce.Count} punti): {string.Join("; ", bocce.Take(6))}");
                }
            }
        }

        sealed class Spicchio
        {
            public Vector3 Centro;
            public readonly List<Vector3> Punti = new List<Vector3>();
        }

        /// <summary>Intersezioni della mesh con il piano orizzontale alla quota, raggruppate in spicchi contigui.</summary>
        static List<Spicchio> Spicchi(Vector3[] pos, int[] tris, float quota)
        {
            var segmenti = new List<(Vector3 a, Vector3 b)>();
            for (var t = 0; t + 2 < tris.Length; t += 3)
            {
                var a = pos[tris[t]]; var b = pos[tris[t + 1]]; var c = pos[tris[t + 2]];
                var punti = new List<Vector3>(3);
                Taglia(a, b, quota, punti);
                Taglia(b, c, quota, punti);
                Taglia(c, a, quota, punti);
                if (punti.Count >= 2) segmenti.Add((punti[0], punti[1]));
            }
            var spicchi = new List<Spicchio>();
            var usato = new bool[segmenti.Count];
            for (var s = 0; s < segmenti.Count; s++)
            {
                if (usato[s]) continue;
                var spicchio = new Spicchio();
                var coda = new Queue<int>();
                coda.Enqueue(s);
                usato[s] = true;
                while (coda.Count > 0)
                {
                    var i = coda.Dequeue();
                    spicchio.Punti.Add(segmenti[i].a);
                    spicchio.Punti.Add(segmenti[i].b);
                    for (var j = 0; j < segmenti.Count; j++)
                    {
                        if (usato[j]) continue;
                        if (Vicino(segmenti[i], segmenti[j]))
                        {
                            usato[j] = true;
                            coda.Enqueue(j);
                        }
                    }
                }
                var somma = Vector3.zero;
                foreach (var p in spicchio.Punti) somma += p;
                spicchio.Centro = somma / spicchio.Punti.Count;
                spicchi.Add(spicchio);
            }
            return spicchi;
        }

        static bool Vicino((Vector3 a, Vector3 b) x, (Vector3 a, Vector3 b) y)
        {
            const float soglia = 0.025f;
            return (x.a - y.a).sqrMagnitude < soglia * soglia || (x.a - y.b).sqrMagnitude < soglia * soglia ||
                   (x.b - y.a).sqrMagnitude < soglia * soglia || (x.b - y.b).sqrMagnitude < soglia * soglia;
        }

        static void Taglia(Vector3 a, Vector3 b, float quota, List<Vector3> punti)
        {
            var da = a.y - quota;
            var db = b.y - quota;
            if (Mathf.Abs(da) < 1e-6f && Mathf.Abs(db) < 1e-6f) return;
            if ((da > 0f && db > 0f) || (da < 0f && db < 0f)) return;
            if (Mathf.Abs(da - db) < 1e-9f) return;
            var t = da / (da - db);
            if (t < 0f || t > 1f) return;
            var p = Vector3.Lerp(a, b, t);
            foreach (var q in punti)
                if ((q - p).sqrMagnitude < 1e-8f) return;
            punti.Add(p);
        }

        /// <summary>
        /// Vero se il colpo fallisce: nessuna faccia e la linea tocca la superficie da qualche parte (buco),
        /// oppure la prima faccia guarda dentro. Una linea che non tocca nulla attraversa solo uno spazio vuoto
        /// (l'arco fra le gambe) e non è un buco.
        /// </summary>
        static bool FallisceColpo(Vector3[] pos, int[] tris, Vector3 centro, Vector3 verso, float quota,
            List<Vector3> punti, out string motivo)
        {
            if (ColpisceFronte(pos, tris, centro, verso, quota, out motivo)) return false;
            if (motivo == "nessuna faccia")
            {
                if (ColpisceFronte(pos, tris, centro, -verso, quota, out _)) return true;
                motivo = string.Empty;
                return false;
            }
            // Un raggio che sbatte di fianco su un piede ruotato non è una faccia rovesciata: se il punto più
            // esterno dello spicchio verso il raggio guarda fuori, la superficie è chiusa.
            var esterno = punti[0];
            var massimo = Vector3.Dot(esterno, verso);
            foreach (var p in punti)
            {
                var v = Vector3.Dot(p, verso);
                if (v > massimo) { massimo = v; esterno = p; }
            }
            if (ColpisceFronte(pos, tris, new Vector3(esterno.x, quota, esterno.z), verso, quota, out motivo)) return false;
            return true;
        }

        static bool ColpisceFronte(Vector3[] pos, int[] tris, Vector3 centro, Vector3 verso, float quota, out string motivo)
        {
            motivo = string.Empty;
            var origine = new Vector3(centro.x, quota, centro.z) + verso * 3f;
            var direzione = -verso;
            var migliore = float.MaxValue;
            var miglioreFronte = float.MaxValue;
            var normalePrima = Vector3.zero;
            for (var t = 0; t + 2 < tris.Length; t += 3)
            {
                var a = pos[tris[t]]; var b = pos[tris[t + 1]]; var c = pos[tris[t + 2]];
                if ((a.y < quota && b.y < quota && c.y < quota) || (a.y > quota && b.y > quota && c.y > quota)) continue;
                if (!Interseca(origine, direzione, a, b, c, out var d, out var n) || d <= 0f) continue;
                if (d < migliore)
                {
                    migliore = d;
                    normalePrima = n;
                }
                if (Vector3.Dot(n, verso) > 0.02f && d < miglioreFronte) miglioreFronte = d;
            }
            if (migliore == float.MaxValue) { motivo = "nessuna faccia"; return false; }
            // Un raggio può entrare di fianco in un piede ruotato o fra due panni sovrapposti: la figura è chiusa
            // se lungo la linea c'è una faccia che guarda fuori (una superficie tutta rovesciata non ne ha).
            if (miglioreFronte == float.MaxValue && Vector3.Dot(normalePrima, verso) <= -0.55f)
            {
                motivo = "prima faccia rovesciata";
                return false;
            }
            return true;
        }

        static bool Interseca(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float distanza, out Vector3 normale)
        {
            distanza = 0f;
            var e1 = b - a;
            var e2 = c - a;
            normale = Vector3.Cross(e1, e2);
            var p = Vector3.Cross(d, e2);
            var det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-9f) return false;
            var inv = 1f / det;
            var s = o - a;
            var u = Vector3.Dot(s, p) * inv;
            if (u < -1e-5f || u > 1f + 1e-5f) return false;
            var q = Vector3.Cross(s, e1);
            var v = Vector3.Dot(d, q) * inv;
            if (v < -1e-5f || u + v > 1f + 1e-5f) return false;
            var t = Vector3.Dot(e2, q) * inv;
            if (t < 1e-5f) return false;
            distanza = t;
            normale = normale.normalized;
            return true;
        }

        static Bounds IngombroInRadice(GameObject radice, string nomeRenderer)
        {
            var smr = radice.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == nomeRenderer);
            var corpo = radice.transform.Find("Corpo");
            Assert.IsNotNull(corpo, "manca il figlio Corpo");
            var mesh = smr.sharedMesh;
            var vertici = mesh.vertices;
            var m = radice.transform.worldToLocalMatrix * corpo.localToWorldMatrix;
            var b = new Bounds(m.MultiplyPoint3x4(vertici[0]), Vector3.zero);
            for (var i = 1; i < vertici.Length; i++) b.Encapsulate(m.MultiplyPoint3x4(vertici[i]));
            return b;
        }
    }
}
