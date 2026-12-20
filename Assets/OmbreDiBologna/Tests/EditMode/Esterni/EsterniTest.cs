using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OmbreDiBologna.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I controlli sugli asset esterni del 9.2: elenco TSV valido, ogni file con la sua riga nei crediti, texture
    /// dentro i limiti con le impostazioni WebGL, materiali URP Simple Lit, rig umanoide e animazioni ridotte.
    /// </summary>
    public class EsterniTest
    {
        const string CartellaEsterni = "Assets/OmbreDiBologna/Esterni";
        const string CartellaMateriali = "Assets/OmbreDiBologna/Generati/Esterni/Materiali";
        const string FileTsv = "Assets/OmbreDiBologna/Dati/esterni-1506.tsv";
        const string FileCrediti = "Docs/crediti.md";
        const string Config = "Assets/OmbreDiBologna/Generati/Config/ConfigEsterni.asset";

        static readonly string[] ShaderAmmessi =
        {
            "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit",
            "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit",
            "Skybox/Panoramic",
        };

        static readonly string[] FileDel91 =
        {
            "PolyHaven/red_brick_03.png", "PolyHaven/wood_planks.png", "PolyHaven/sandstone_blocks_05.png",
            "PolyHaven/cobblestone_floor_04.png", "ambientCG/Plaster001.png", "ambientCG/RoofingTiles013A.png",
        };

        const string Intestazione = "fonte\tzip\tpercorso\tdestinazione\ttipo\tlicenza\tautore\turl\n";

        static string RigaValida(string destinazione = "Quaternius/Oggetti/Barrel.fbx") =>
            Intestazione + $"Quaternius\tQuaternius/Prova.zip\tExports/FBX/Barrel.fbx\t{destinazione}\toggetto\tQAL-1.0\tQuaternius\thttps://quaternius.com\n";

        [Test]
        public void Lettore_LeggeUnaRigaValida()
        {
            var righe = LettoreEsterni.Leggi(RigaValida());
            Assert.AreEqual(1, righe.Count);
            Assert.AreEqual("Quaternius", righe[0].Fonte);
            Assert.AreEqual("Quaternius/Oggetti/Barrel.fbx", righe[0].Destinazione);
            Assert.AreEqual("oggetto", righe[0].Tipo);
        }

        [Test]
        public void Lettore_RifiutaCampiVuoti()
        {
            var testo = RigaValida().Replace("\tQuaternius\thttps", "\t\thttps");
            Assert.Throws<FormatException>(() => LettoreEsterni.Leggi(testo));
        }

        [Test]
        public void Lettore_RifiutaDestinazioniDoppie()
        {
            var testo = RigaValida() + "Quaternius\tQuaternius/Prova.zip\tExports/FBX/Barrel.fbx\tQuaternius/Oggetti/Barrel.fbx\toggetto\tQAL-1.0\tQuaternius\thttps://quaternius.com\n";
            Assert.Throws<FormatException>(() => LettoreEsterni.Leggi(testo));
        }

        [Test]
        public void Lettore_RifiutaLicenzeNonAmmesse()
        {
            var testo = RigaValida().Replace("\tQAL-1.0\t", "\tCraftpix\t");
            Assert.Throws<FormatException>(() => LettoreEsterni.Leggi(testo));
        }

        [Test]
        public void Lettore_RifiutaDestinazioniFuoriDallaFonte()
        {
            var testo = RigaValida("Kenney/Barrel.fbx");
            Assert.Throws<FormatException>(() => LettoreEsterni.Leggi(testo));
        }

        [Test]
        public void Lettore_RifiutaTipoSconosciuto()
        {
            var testo = RigaValida().Replace("\toggetto\t", "\tvaso\t");
            Assert.Throws<FormatException>(() => LettoreEsterni.Leggi(testo));
        }

        [Test]
        public void Elenco_ContieneLeRigheDel91()
        {
            Assert.IsTrue(File.Exists(FileTsv), $"Manca {FileTsv}.");
            var righe = LettoreEsterni.LeggiFile(FileTsv);
            Assert.IsNotEmpty(righe);
            var destinazioni = righe.Select(r => r.Destinazione).ToList();
            foreach (var file in FileDel91) CollectionAssert.Contains(destinazioni, file, $"manca la riga 9.1 per {file}");
        }

        [Test]
        public void Esterni_OgniFileHaLaRigaNeiCreditiELaFonte()
        {
            Assert.IsTrue(File.Exists(FileTsv), $"Manca {FileTsv}.");
            var righe = LettoreEsterni.LeggiFile(FileTsv);
            var destinazioni = new HashSet<string>(righe.Select(r => r.Destinazione), StringComparer.OrdinalIgnoreCase);
            var crediti = File.ReadAllText(FileCrediti);
            Assert.IsTrue(Directory.Exists(CartellaEsterni), $"Manca {CartellaEsterni}.");
            var file = Directory.GetFiles(CartellaEsterni, "*", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                .ToList();
            Assert.IsNotEmpty(file, "La cartella Esterni è vuota.");
            foreach (var percorso in file)
            {
                var relativo = percorso.Replace('\\', '/').Substring(CartellaEsterni.Length + 1);
                Assert.IsTrue(destinazioni.Contains(relativo), $"manca la riga TSV per {relativo}");
                var nome = Path.GetFileName(percorso);
                Assert.IsTrue(crediti.Contains(nome, StringComparison.Ordinal), $"manca {nome} in {FileCrediti}");
            }
            foreach (var fonte in righe.Select(r => r.Fonte).Distinct())
                Assert.IsTrue(crediti.Contains($"Esterni/{fonte}/", StringComparison.Ordinal),
                    $"manca la cartella di destinazione Esterni/{fonte}/ in {FileCrediti}");
        }

        [Test]
        public void TextureEsterni_DentroLimiteEImpostazioniWeb()
        {
            var config = Configurazione();
            var righe = LettoreEsterni.LeggiFile(FileTsv).ToDictionary(r => r.Destinazione, StringComparer.OrdinalIgnoreCase);
            var file = Texture();
            Assert.IsNotEmpty(file, "Nessuna texture in Esterni.");
            foreach (var percorso in file)
            {
                var relativo = percorso.Replace('\\', '/').Substring(CartellaEsterni.Length + 1);
                Assert.IsTrue(righe.TryGetValue(relativo, out var riga), $"manca la riga TSV per {relativo}");
                var limite = config.Limite(riga.Tipo);
                var larghezza = LarghezzaVera(percorso);
                Assert.LessOrEqual(larghezza, limite, $"{relativo}: {larghezza} px contro {limite}");
                var importatore = AssetImporter.GetAtPath(percorso) as TextureImporter;
                Assert.IsNotNull(importatore, $"manca l'importer di {relativo}");
                Assert.LessOrEqual(importatore.maxTextureSize, limite, $"{relativo}: maxTextureSize {importatore.maxTextureSize}");
                var web = importatore.GetPlatformTextureSettings("WebGL");
                Assert.IsTrue(web.overridden, $"{relativo}: manca l'override WebGL");
                Assert.AreEqual(TextureImporterCompression.Compressed, web.textureCompression, $"{relativo}: WebGL non compresso");
            }
        }

        [Test]
        public void Alleggeriti_Lod0DentroITettiDellaCategoria()
        {
            var config = Configurazione();
            var materiali = AssetDatabase.LoadAssetAtPath<ConfigMateriali>(
                "Assets/OmbreDiBologna/Generati/Config/ConfigMateriali.asset");
            Assert.IsNotNull(materiali, "Manca ConfigMateriali.");
            var tetti = TettiEsterni.Da(materiali, config);
            var righe = LettoreEsterni.LeggiFile(FileTsv).Where(r =>
                r.Tipo is LettoreEsterni.TipoPersonaggio or LettoreEsterni.TipoOggetto or LettoreEsterni.TipoDettaglio);
            var controllati = 0;
            foreach (var riga in righe)
            {
                var percorso = AlleggeritiEsterni.Percorso(riga.Destinazione);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(percorso);
                Assert.IsNotNull(prefab, $"manca il prefab alleggerito {percorso}");
                Assert.IsNotNull(prefab.GetComponent<LODGroup>(), $"{riga.Destinazione}: manca il LODGroup");
                var lodi = LodiDelPrefab(prefab);
                Assert.IsNotEmpty(lodi, $"{riga.Destinazione}: nessuna mesh");
                var tetto = AlleggeritiEsterni.TettoLod0(riga.Tipo, tetti);
                Assert.LessOrEqual(lodi[0], tetto, $"{riga.Destinazione}: LOD0 {lodi[0]} contro {tetto}");
                controllati++;
            }
            Assert.Greater(controllati, 50, "pochi prefab alleggeriti controllati");
        }

        [Test]
        public void PersonaggiComposti_PezziGiustiEStessoLod()
        {
            var config = Configurazione();
            var materiali = AssetDatabase.LoadAssetAtPath<ConfigMateriali>(
                "Assets/OmbreDiBologna/Generati/Config/ConfigMateriali.asset");
            var tetti = TettiEsterni.Da(materiali, config);
            var tetto = AlleggeritiEsterni.TettoLod0(LettoreEsterni.TipoPersonaggio, tetti);
            foreach (var figura in PersonaggiEsterni.Figure)
            {
                var composto = PersonaggiEsterni.ComponiFigura(figura.Abito);
                try
                {
                    var smr = composto.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    var nomi = smr.Select(s => s.sharedMesh.name).ToList();
                    var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CartellaEsterni}/{figura.Base}");
                    var corpoBase = basePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s =>
                        s.sharedMaterials.Any(m => m != null && m.name.IndexOf("Superhero", StringComparison.OrdinalIgnoreCase) >= 0));
                    var nomeTesta = corpoBase.sharedMesh.name + "_Testa";
                    CollectionAssert.Contains(nomi, nomeTesta, $"{figura.Abito}: manca la testa dal corpo base");
                    CollectionAssert.DoesNotContain(nomi, corpoBase.sharedMesh.name,
                        $"{figura.Abito}: il corpo base intero è rimasto sotto i vestiti");
                    foreach (var s in basePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s != corpoBase))
                        CollectionAssert.Contains(nomi, s.sharedMesh.name, $"{figura.Abito}: manca {s.sharedMesh.name} dal corpo base");
                    var abito = AssetDatabase.LoadAssetAtPath<GameObject>($"{CartellaEsterni}/{figura.Abito}");
                    foreach (var s in abito.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        CollectionAssert.Contains(nomi, s.sharedMesh.name,
                            $"{figura.Abito}: manca il pezzo {s.sharedMesh.name} dell'abito");
                    var accessorio = AssetDatabase.LoadAssetAtPath<GameObject>($"{CartellaEsterni}/{figura.Accessorio}");
                    foreach (var s in accessorio.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        CollectionAssert.Contains(nomi, s.sharedMesh.name,
                            $"{figura.Abito}: manca l'accessorio {s.sharedMesh.name}");
                    var testa = smr.First(s => s.sharedMesh.name == nomeTesta).sharedMesh;
                    var lodiBase = AlleggeritiEsterni.Lodi(corpoBase.sharedMesh);
                    var lodiTesta = AlleggeritiEsterni.Lodi(testa);
                    Assert.AreEqual(lodiBase.Length, lodiTesta.Length,
                        $"{figura.Abito}: LOD della testa diversi dal corpo base");
                    for (var lod = 0; lod < lodiBase.Length; lod++)
                        Assert.Less(lodiTesta[lod], lodiBase[lod], $"{figura.Abito}: testa al LOD {lod} non più leggera");
                    var smrTesta = smr.First(s => s.sharedMesh.name == nomeTesta);
                    var ossiBase = OssiDominanti(corpoBase.sharedMesh, corpoBase.bones);
                    var ossiTesta = OssiDominanti(testa, smrTesta.bones);
                    var ossiAbito = OssiConPeso(abito);
                    var copreMani = ossiAbito.Any(n => n.StartsWith("hand_", StringComparison.Ordinal) ||
                        n.StartsWith("thumb_", StringComparison.Ordinal) ||
                        n.StartsWith("index_", StringComparison.Ordinal) ||
                        n.StartsWith("middle_", StringComparison.Ordinal) ||
                        n.StartsWith("ring_", StringComparison.Ordinal) ||
                        n.StartsWith("pinky_", StringComparison.Ordinal));
                    var coprePiedi = ossiAbito.Any(n => n.StartsWith("foot_", StringComparison.Ordinal) ||
                        n.StartsWith("ball_", StringComparison.Ordinal) ||
                        n.StartsWith("toe_", StringComparison.Ordinal));
                    foreach (var osso in ossiBase)
                    {
                        var braccio = osso.StartsWith("upperarm_", StringComparison.Ordinal) ||
                                      osso.StartsWith("lowerarm_", StringComparison.Ordinal) ||
                                      osso.StartsWith("hand_", StringComparison.Ordinal) ||
                                      osso.StartsWith("thumb_", StringComparison.Ordinal) ||
                                      osso.StartsWith("index_", StringComparison.Ordinal) ||
                                      osso.StartsWith("middle_", StringComparison.Ordinal) ||
                                      osso.StartsWith("ring_", StringComparison.Ordinal) ||
                                      osso.StartsWith("pinky_", StringComparison.Ordinal);
                        var gamba = osso.StartsWith("thigh_", StringComparison.Ordinal) ||
                                    osso.StartsWith("calf_", StringComparison.Ordinal) ||
                                    osso.StartsWith("foot_", StringComparison.Ordinal) ||
                                    osso.StartsWith("ball_", StringComparison.Ordinal) ||
                                    osso.StartsWith("toe_", StringComparison.Ordinal);
                        if (!braccio && !gamba) continue;
                        var atteso = braccio ? !copreMani : !coprePiedi;
                        Assert.AreEqual(atteso, ossiTesta.Contains(osso),
                            $"{figura.Abito}: {osso} dal corpo base atteso={atteso}");
                    }
                    if (figura.Abito.EndsWith("Male_Peasant.fbx", StringComparison.Ordinal))
                    {
                        Assert.IsTrue(ossiTesta.Any(n => n.StartsWith("lowerarm_", StringComparison.Ordinal)),
                            "Male_Peasant: manca l'avambraccio dal corpo base");
                        Assert.IsTrue(ossiTesta.Any(n => n.StartsWith("hand_", StringComparison.Ordinal)),
                            "Male_Peasant: manca la mano dal corpo base");
                    }
                    var inizio = AlleggeritiEsterni.LivelloDiPartenza(composto, tetto);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AlleggeritiEsterni.Percorso(figura.Abito));
                    Assert.IsNotNull(prefab, $"{figura.Abito}: manca il prefab alleggerito");
                    var copie = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Select(s => s.sharedMesh).Where(m => m != null).ToList();
                    foreach (var originale in smr.Select(s => s.sharedMesh).Distinct())
                    {
                        var attesi = LodiAttesi(AlleggeritiEsterni.Lodi(originale), inizio);
                        var copia = copie.FirstOrDefault(m => m.name.StartsWith(originale.name + "_", StringComparison.Ordinal));
                        Assert.IsNotNull(copia, $"{figura.Abito}: manca la copia di {originale.name}");
                        CollectionAssert.AreEqual(attesi, AlleggeritiEsterni.Lodi(copia),
                            $"{figura.Abito}: {originale.name} non allo stesso LOD degli altri pezzi");
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(composto);
                }
            }
        }

        static HashSet<string> OssiDominanti(Mesh mesh, Transform[] ossa)
        {
            var risultato = new HashSet<string>(StringComparer.Ordinal);
            if (mesh == null || ossa == null || !mesh.isReadable) return risultato;
            var pesi = new List<BoneWeight>();
            mesh.GetBoneWeights(pesi);
            var triangoli = new List<int>();
            mesh.GetTriangles(triangoli, 0, 0, false);
            var usati = new HashSet<int>(triangoli);
            foreach (var i in usati)
            {
                if (i < 0 || i >= pesi.Count) continue;
                var bw = pesi[i];
                var indice = bw.boneIndex0;
                var massimo = bw.weight0;
                if (bw.weight1 > massimo) { massimo = bw.weight1; indice = bw.boneIndex1; }
                if (bw.weight2 > massimo) { massimo = bw.weight2; indice = bw.boneIndex2; }
                if (bw.weight3 > massimo) indice = bw.boneIndex3;
                if (indice < 0 || indice >= ossa.Length || ossa[indice] == null) continue;
                risultato.Add(ossa[indice].name);
            }
            return risultato;
        }

        static HashSet<string> OssiConPeso(GameObject oggetto)
        {
            var risultato = new HashSet<string>(StringComparer.Ordinal);
            foreach (var smr in oggetto.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var pesi = new List<BoneWeight>();
                mesh.GetBoneWeights(pesi);
                var ossa = smr.bones;
                foreach (var bw in pesi)
                {
                    AggiungiOsso(risultato, bw.boneIndex0, bw.weight0, ossa);
                    AggiungiOsso(risultato, bw.boneIndex1, bw.weight1, ossa);
                    AggiungiOsso(risultato, bw.boneIndex2, bw.weight2, ossa);
                    AggiungiOsso(risultato, bw.boneIndex3, bw.weight3, ossa);
                }
            }
            return risultato;
        }

        static void AggiungiOsso(HashSet<string> ossi, int indice, float peso, Transform[] ossa)
        {
            if (peso <= 0.1f || ossa == null || indice < 0 || indice >= ossa.Length || ossa[indice] == null) return;
            ossi.Add(ossa[indice].name);
        }

        static int[] LodiAttesi(int[] lodi, int inizio)
        {
            var da = Mathf.Min(inizio, lodi.Length - 1);
            if (da == 0) return lodi;
            var rimaste = lodi.Length - da;
            var nuovo = Mathf.Max(2, rimaste);
            var attesi = new int[nuovo];
            for (var j = 0; j < nuovo; j++) attesi[j] = lodi[Mathf.Min(da + j, lodi.Length - 1)];
            return attesi;
        }

        [Test]
        public void Bilancio_PartiSingoleSoloInformazioneSenzaFuori()
        {
            var tetti = new TettiEsterni(3000f, 800f, 150f, 1500f, 350f, 8f);
            var righe = new[]
            {
                new RigaMisuraEsterno
                {
                    Asset = "Quaternius/Personaggi/Parts/Prova.fbx", Tipo = LettoreEsterni.TipoPersonaggio,
                    TriangoliLod = new[] { 1500, 1200 }, SoloInformazione = true,
                },
                new RigaMisuraEsterno
                {
                    Asset = "Quaternius/Personaggi/Outfits/Prova.fbx", Tipo = LettoreEsterni.TipoPersonaggio,
                    TriangoliLod = new[] { 2000, 900 },
                },
            };
            var esito = BilancioEsterni.Calcola(righe, tetti);
            Assert.IsFalse(esito.Confronti[0].Fuori, "la parte singola non deve risultare fuori");
            Assert.IsEmpty(esito.Confronti[0].Voci, "la parte singola non deve avere voci di bilancio");
            Assert.AreEqual(1, esito.RigheAsset.Count(r => r.Contains("Parts/Prova.fbx", StringComparison.Ordinal)),
                "la parte singola deve restare nel TSV come informazione");
            Assert.IsFalse(esito.RigheOrdinate.Any(r => r.Contains("Parts/Prova.fbx", StringComparison.Ordinal)),
                "la parte singola non deve entrare nelle righe del bilancio");
            Assert.IsTrue(esito.Confronti[1].Fuori, "il personaggio composto fuori deve restare segnalato");
        }

        static int[] LodiDelPrefab(GameObject prefab)
        {
            var lodi = new System.Collections.Generic.List<int[]>();
            var viste = new HashSet<Mesh>();
            foreach (var filtro in prefab.GetComponentsInChildren<MeshFilter>(true))
                if (filtro.sharedMesh != null && viste.Add(filtro.sharedMesh))
                    lodi.Add(AlleggeritiEsterni.Lodi(filtro.sharedMesh));
            foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null && viste.Add(smr.sharedMesh))
                    lodi.Add(AlleggeritiEsterni.Lodi(smr.sharedMesh));
            if (lodi.Count == 0) return Array.Empty<int>();
            var livelli = lodi.Max(l => l.Length);
            var risultato = new int[livelli];
            for (var lod = 0; lod < livelli; lod++)
                risultato[lod] = lodi.Sum(l => l[Mathf.Min(lod, l.Length - 1)]);
            return risultato;
        }

        [Test]
        public void Cieli_TreCubemapSottoITreMegabyteNelWeb()
        {
            var config = Configurazione();
            var righe = LettoreEsterni.LeggiFile(FileTsv).Where(r => r.Tipo == LettoreEsterni.TipoCielo).ToList();
            Assert.AreEqual(3, righe.Count, "servono i tre cieli: giorno, alba e notte");
            var totale = 0f;
            foreach (var riga in righe)
            {
                var percorso = $"{CartellaEsterni}/{riga.Destinazione}";
                Assert.IsTrue(File.Exists(percorso), $"manca {percorso}");
                var importatore = AssetImporter.GetAtPath(percorso) as TextureImporter;
                Assert.IsNotNull(importatore, $"manca l'importer di {riga.Destinazione}");
                Assert.AreEqual(TextureImporterShape.TextureCube, importatore.textureShape, $"{riga.Destinazione}: non è un cubemap");
                Assert.LessOrEqual(importatore.maxTextureSize, config.LatoCieli, $"{riga.Destinazione}: maxTextureSize {importatore.maxTextureSize}");
                var web = importatore.GetPlatformTextureSettings("WebGL");
                Assert.IsTrue(web.overridden, $"{riga.Destinazione}: manca l'override WebGL");
                Assert.AreEqual(TextureImporterCompression.Compressed, web.textureCompression, $"{riga.Destinazione}: WebGL non compresso");
                Assert.AreEqual(TextureImporterFormat.DXT1, web.format, $"{riga.Destinazione}: formato WebGL non compatibile (DXT1)");
                Assert.LessOrEqual(web.maxTextureSize, config.LatoCieliWeb, $"{riga.Destinazione}: maxTextureSize WebGL {web.maxTextureSize}");
                var texture = AssetDatabase.LoadAssetAtPath<Texture>(percorso);
                Assert.IsNotNull(texture, $"manca la texture importata {riga.Destinazione}");
                Assert.IsInstanceOf<Cubemap>(texture, $"{riga.Destinazione}: non è un cubemap importato");
                var lato = Mathf.Max(texture.width, texture.height);
                Assert.LessOrEqual(lato, config.LatoCieli, $"{riga.Destinazione}: {lato} px contro {config.LatoCieli}");
                var latoWeb = Mathf.Max(web.maxTextureSize, 1);
                totale += BilancioTexture.Megabyte(latoWeb, false) * 6;
            }
            Assert.Less(totale, config.MegabyteCieliMassimi, $"cieli: {totale:0.00} MB contro {config.MegabyteCieliMassimi} MB");
        }

        [Test]
        public void MaterialiEsterni_ShaderUrpSenzaStandard()
        {
            var config = Configurazione();
            var materiali = Materiali();
            Assert.IsNotEmpty(materiali, "Nessun materiale degli asset esterni.");
            foreach (var materiale in materiali)
            {
                var percorso = AssetDatabase.GetAssetPath(materiale);
                Assert.IsNotNull(materiale.shader, percorso);
                CollectionAssert.Contains(ShaderAmmessi, materiale.shader.name, $"{percorso}: {materiale.shader.name}");
                Assert.AreNotEqual("Standard", materiale.shader.name, $"{materiale.name} ({percorso})");
                if (percorso.StartsWith(CartellaMateriali, StringComparison.Ordinal))
                    Assert.AreEqual(config.ShaderMateriale, materiale.shader.name, materiale.name);
            }
            foreach (var fbx in Fbx())
            {
                var radice = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (radice == null) continue;
                foreach (var renderer in radice.GetComponentsInChildren<Renderer>(true))
                foreach (var materiale in renderer.sharedMaterials)
                {
                    if (materiale == null) continue;
                    CollectionAssert.Contains(ShaderAmmessi, materiale.shader.name, $"{fbx}: {materiale.name} {materiale.shader.name}");
                    Assert.AreNotEqual("Standard", materiale.shader.name, $"{fbx}: {materiale.name}");
                }
            }
        }

        [Test]
        public void Personaggi_RigHumanoidConAvatarValidoELod()
        {
            var righe = LettoreEsterni.LeggiFile(FileTsv);
            var personaggi = righe.Where(r => r.Tipo == LettoreEsterni.TipoPersonaggio).ToList();
            Assert.IsNotEmpty(personaggi, "Nessun personaggio nell'elenco.");
            foreach (var riga in personaggi)
            {
                var percorso = $"{CartellaEsterni}/{riga.Destinazione}";
                Assert.IsTrue(File.Exists(percorso), $"manca {percorso}");
                var importatore = AssetImporter.GetAtPath(percorso) as ModelImporter;
                Assert.IsNotNull(importatore, $"manca il ModelImporter di {percorso}");
                Assert.AreEqual(ModelImporterAnimationType.Human, importatore.animationType, $"{percorso}: rig non Humanoid");
                Assert.IsTrue(importatore.generateMeshLods, $"{percorso}: generazione LOD spenta");
                var avatar = AssetDatabase.LoadAllAssetsAtPath(percorso).OfType<Avatar>().FirstOrDefault();
                Assert.IsNotNull(avatar, $"{percorso}: manca l'Avatar");
                Assert.IsTrue(avatar.isValid, $"{percorso}: Avatar non valido");
                Assert.IsTrue(avatar.isHuman, $"{percorso}: Avatar non umanoide");
            }
        }

        [Test]
        public void Animazioni_SoloClipElencateELoop()
        {
            var config = Configurazione();
            var righe = LettoreEsterni.LeggiFile(FileTsv).Where(r => r.Tipo == LettoreEsterni.TipoAnimazione).ToList();
            Assert.IsNotEmpty(righe, "Nessuna animazione nell'elenco.");
            var clip = new List<AnimationClip>();
            foreach (var riga in righe)
            {
                var percorso = $"{CartellaEsterni}/{riga.Destinazione}";
                Assert.IsTrue(File.Exists(percorso), $"manca {percorso}");
                var importatore = AssetImporter.GetAtPath(percorso) as ModelImporter;
                Assert.IsNotNull(importatore, $"manca il ModelImporter di {percorso}");
                Assert.AreEqual(ModelImporterAnimationType.Human, importatore.animationType, $"{percorso}: rig non Humanoid");
                var avatar = AssetDatabase.LoadAllAssetsAtPath(percorso).OfType<Avatar>().FirstOrDefault();
                Assert.IsNotNull(avatar, $"{percorso}: manca l'Avatar");
                Assert.IsTrue(avatar.isValid, $"{percorso}: Avatar non valido");
                clip.AddRange(AssetDatabase.LoadAllAssetsAtPath(percorso).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal)));
            }
            var nomi = clip.Select(c => c.name).OrderBy(n => n, StringComparer.Ordinal).ToList();
            var attesi = config.ClipAnimazioni.OrderBy(n => n, StringComparer.Ordinal).ToList();
            Assert.AreEqual(attesi.Count, nomi.Count, "clip: " + string.Join(", ", nomi));
            CollectionAssert.AreEqual(attesi, nomi);
            foreach (var c in clip)
                Assert.AreEqual(c.name.EndsWith("_Loop", StringComparison.Ordinal), c.isLooping, $"{c.name}: loop");
        }

        static ConfigEsterni Configurazione()
        {
            var config = AssetDatabase.LoadAssetAtPath<ConfigEsterni>(Config);
            Assert.IsNotNull(config, $"Manca {Config}: lancia prima l'importatore.");
            return config;
        }

        static IEnumerable<string> Texture() => Directory.Exists(CartellaEsterni)
            ? Directory.GetFiles(CartellaEsterni, "*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".hdr", StringComparison.OrdinalIgnoreCase))
            : Array.Empty<string>();

        static IEnumerable<string> Fbx() => Directory.Exists(CartellaEsterni)
            ? Directory.GetFiles(CartellaEsterni, "*.fbx", SearchOption.AllDirectories)
            : Array.Empty<string>();

        static List<Material> Materiali()
        {
            var materiali = new List<Material>();
            foreach (var cartella in new[] { CartellaMateriali, CartellaEsterni })
            {
                if (!Directory.Exists(cartella)) continue;
                foreach (var percorso in Directory.GetFiles(cartella, "*.mat", SearchOption.AllDirectories))
                {
                    var materiale = AssetDatabase.LoadAssetAtPath<Material>(percorso);
                    if (materiale != null) materiali.Add(materiale);
                }
            }
            foreach (var fbx in Fbx())
                materiali.AddRange(AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>());
            return materiali;
        }

        /// <summary>Lato più grande letto dall'intestazione del file, senza passare dall'importer.</summary>
        static int LarghezzaVera(string percorso)
        {
            var byteFile = File.ReadAllBytes(percorso);
            if (percorso.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Greater(byteFile.Length, 24, $"PNG troncato: {percorso}");
                return Mathf.Max(Int32Grande(byteFile, 16), Int32Grande(byteFile, 20));
            }
            var testo = System.Text.Encoding.ASCII.GetString(byteFile, 0, Mathf.Min(byteFile.Length, 512));
            var trovato = Regex.Match(testo, @"-Y\s+(\d+)\s+\+X\s+(\d+)");
            Assert.IsTrue(trovato.Success, $"HDR senza risoluzione: {percorso}");
            return Mathf.Max(int.Parse(trovato.Groups[1].Value), int.Parse(trovato.Groups[2].Value));
        }

        static int Int32Grande(byte[] b, int i) => (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];
    }
}
