using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Misura il bilancio grafico vero della città costruita: apre Bologna 1506 e i quartieri in modo additivo, somma i
    /// triangoli per famiglia (case degli isolati diviso il numero di case, mura, porte, canali, suolo, piazze), misura a
    /// parte ogni prefab di Generati/Luoghi, le figure di popolani, guardie e Lucio e le texture di Generati/Texture e
    /// Esterni. Confronta ogni numero col tetto di ConfigMateriali con <see cref="BilancioGrafico"/> e scrive un TSV con
    /// le righe fuori bilancio in fondo. In batchmode: -executeMethod OmbreDiBologna.Editor.MisuraBilancio.DaRigaDiComando
    /// -uscita &lt;file.tsv&gt;
    /// </summary>
    public static class MisuraBilancio
    {
        const string ArgomentoUscita = "-uscita";
        const string CartellaLuoghi = "Assets/OmbreDiBologna/Generati/Luoghi";
        const string CartellaTexture = "Assets/OmbreDiBologna/Generati/Texture";
        const string CartellaEsterni = "Assets/OmbreDiBologna/Esterni";
        const string Config = "Assets/OmbreDiBologna/Generati/Config/ConfigMateriali.asset";
        const string PrefissoCasa = "Casa ";
        const string PrefissoIsolato = "Isolato ";
        const string NomeAspetto = UnioneIsolato.NomeAspetto;

        /// <summary>I gruppi della scena comune che fanno una famiglia a sé, col nome che compare nel TSV.</summary>
        static readonly Dictionary<string, string> FamiglieComuni = new()
        {
            ["Mura e porte"] = "mura",
            ["Canali e fossato"] = "canali",
            ["Suolo"] = "suolo",
            ["Piazze"] = "piazze",
            ["Orti"] = "orti",
        };

        sealed class ConteggioGrafico
        {
            public int Triangoli;
            public int Vertici;
            public int SottoMesh;
            public int Case;
            public int Isolati;
        }

        public static void DaRigaDiComando()
        {
            try
            {
                var uscita = Valore(Environment.GetCommandLineArgs(), ArgomentoUscita) ??
                             throw new ArgumentException($"manca {ArgomentoUscita} <file.tsv>");
                Debug.Log(Misura(uscita));
                EditorApplication.Exit(0);
            }
            catch (Exception errore)
            {
                Debug.LogException(errore);
                EditorApplication.Exit(1);
            }
        }

        static string Valore(string[] argomenti, string nome)
        {
            var i = Array.IndexOf(argomenti, nome);
            return i >= 0 && i + 1 < argomenti.Length ? argomenti[i + 1] : null;
        }

        public static string Misura(string percorsoUscita)
        {
            var config = AssetDatabase.LoadAssetAtPath<ConfigMateriali>(Config) ?? ConfigMateriali.Predefinita();
            EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoScena, OpenSceneMode.Single);
            foreach (var quartiere in Quartieri.Tutti)
                EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoQuartiere(quartiere), OpenSceneMode.Additive);

            var voci = new List<VoceBilancio>();
            var righe = new List<string>();
            var isolati = MisuraIsolati();
            var opere = MisuraOpere();
            var luoghi = MisuraLuoghi();
            var figure = MisuraFigure();
            var texture = MisuraTexture();

            Riga(righe, voci, "isolati", "triangoli per casa", isolati.Triangoli / (float)Mathf.Max(1, isolati.Case),
                config.TriangoliPerCasa);
            Aggiungi(righe, "isolati", "case", isolati.Case);
            Aggiungi(righe, "isolati", "isolati", isolati.Isolati);
            Aggiungi(righe, "isolati", "triangoli totali", isolati.Triangoli);
            Aggiungi(righe, "isolati", "vertici totali", isolati.Vertici);
            Aggiungi(righe, "isolati", "sotto-mesh per isolato", isolati.SottoMesh / (float)Mathf.Max(1, isolati.Isolati));
            foreach (var (nome, misura) in opere)
            {
                Aggiungi(righe, nome, "triangoli", misura.Triangoli);
                Aggiungi(righe, nome, "sotto-mesh", misura.SottoMesh);
            }
            foreach (var (nome, misura) in luoghi)
            {
                Riga(righe, voci, "luogo", nome, misura.Triangoli, config.TriangoliPerLuogo);
                Aggiungi(righe, "luogo", $"{nome} · sotto-mesh", misura.SottoMesh);
            }
            foreach (var (nome, misura) in figure)
            {
                var tetto = nome == "Lucio" || nome == "popolano" || nome == "guardia" ? config.TriangoliPerFiguraVicina : 0;
                if (tetto > 0) Riga(righe, voci, "figura", nome, misura.Triangoli, tetto);
                else Aggiungi(righe, "figura", nome, misura.Triangoli);
                Aggiungi(righe, "figura", $"{nome} · sotto-mesh", misura.SottoMesh);
            }
            foreach (var (nome, megabyte) in texture)
                Aggiungi(righe, "texture", nome, megabyte);
            Riga(righe, voci, "texture", "MB stimati", texture.Sum(t => t.megabyte), config.MegabyteTextureMassimi);

            File.WriteAllText(percorsoUscita, Testo(righe, voci, config), new UTF8Encoding(false));
            return $"Bilancio scritto in {percorsoUscita}: {isolati.Case} case, {luoghi.Count} luoghi, " +
                   $"{texture.Count} texture, {voci.Count(v => v.Fuori)} voci fuori bilancio.";
        }

        static void Aggiungi(List<string> righe, string famiglia, string voce, float valore) =>
            righe.Add($"{famiglia}\t{voce}\t{Numero(valore)}\t\tnd");

        static void Riga(List<string> righe, List<VoceBilancio> voci, string famiglia, string voce, float misurato, float tetto)
        {
            var bilancio = new VoceBilancio(voce, misurato, tetto);
            voci.Add(bilancio);
            righe.Add($"{famiglia}\t{BilancioGrafico.Riga(bilancio)}");
        }

        static string Testo(List<string> righe, List<VoceBilancio> voci, ConfigMateriali config)
        {
            var testo = new StringBuilder();
            testo.AppendLine("# famiglia\tvoce\tmisurato\ttetto\tesito");
            foreach (var riga in righe) testo.AppendLine(riga);
            testo.AppendLine();
            testo.AppendLine("# fuori bilancio");
            foreach (var voce in BilancioGrafico.Fuori(voci)) testo.AppendLine(BilancioGrafico.Riga(voce));
            testo.AppendLine();
            testo.AppendLine($"# tetti: casa {config.TriangoliPerCasa}, luogo {config.TriangoliPerLuogo}, " +
                             $"figure {config.TriangoliPerFiguraVicina}/{config.TriangoliPerFiguraMedia}/{config.TriangoliPerFiguraSagoma}, " +
                             $"texture {config.MegabyteTextureMassimi} MB");
            return testo.ToString();
        }

        static string Numero(float valore) => valore.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>Gli isolati dei quartieri: il figlio "Aspetto" porta la mesh unita, "Casa ..." restano per i collider.</summary>
        static ConteggioGrafico MisuraIsolati()
        {
            var misura = new ConteggioGrafico();
            foreach (var radice in Radici().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                         .Where(t => t.name.StartsWith(PrefissoIsolato, StringComparison.Ordinal)))
            {
                misura.Isolati++;
                foreach (var figlio in radice.Cast<Transform>())
                {
                    if (figlio.name != NomeAspetto && !figlio.name.StartsWith("Dettagli ", StringComparison.Ordinal)) continue;
                    Conta(figlio, misura, null);
                }
                misura.Case += radice.GetComponentsInChildren<Transform>(true)
                    .Count(t => t.name.StartsWith(PrefissoCasa, StringComparison.Ordinal));
            }
            return misura;
        }

        /// <summary>Mura, porte, canali, suolo e piazze: i triangoli dei gruppi della scena comune.</summary>
        static Dictionary<string, ConteggioGrafico> MisuraOpere()
        {
            var misure = new Dictionary<string, ConteggioGrafico>();
            var radice = Radici().FirstOrDefault(r => r.name == "Bologna 1506");
            if (radice == null) return misure;
            foreach (var figlio in radice.transform.Cast<Transform>())
            {
                if (!FamiglieComuni.TryGetValue(figlio.name, out var famiglia)) continue;
                var misura = new ConteggioGrafico();
                Conta(figlio, misura, null);
                misure[famiglia] = misura;
            }
            return misure;
        }

        /// <summary>Ogni prefab dei luoghi, somma dei suoi renderer (anche spenti) e delle sue sotto-mesh.</summary>
        static List<(string nome, ConteggioGrafico misura)> MisuraLuoghi()
        {
            var misure = new List<(string, ConteggioGrafico)>();
            if (!Directory.Exists(CartellaLuoghi)) return misure;
            foreach (var percorso in Directory.GetFiles(CartellaLuoghi, "*.prefab").OrderBy(p => p, StringComparer.Ordinal))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(percorso);
                if (prefab == null) throw new InvalidOperationException($"Non riesco a leggere {percorso}.");
                var misura = new ConteggioGrafico();
                Conta(prefab.transform, misura, null);
                misure.Add((Path.GetFileNameWithoutExtension(percorso), misura));
            }
            return misure;
        }

        /// <summary>
        /// Le figure nei loro costruttori veri: un popolano dalle scene (le folle ferme unite non hanno più renderer, quindi
        /// non contano), una guardia e Lucio. Ogni figura si somma sul suo figlio "Figura".
        /// </summary>
        static List<(string nome, ConteggioGrafico misura)> MisuraFigure()
        {
            var misure = new List<(string, ConteggioGrafico)>();
            var popolani = Oggetti<Popolano>().Where(p => p.transform.childCount > 0).ToList();
            if (popolani.Count > 0) misure.Add(("popolano", MisuraFigura(popolani[0].transform)));
            var guardie = Oggetti<Guardia>().ToList();
            if (guardie.Count > 0) misure.Add(("guardia", MisuraFigura(guardie[0].transform)));
            var lucio = Oggetti<ControlloreLucio>().FirstOrDefault();
            if (lucio != null) misure.Add(("Lucio", MisuraFigura(lucio.transform)));
            return misure;
        }

        /// <summary>Il livello vicino della figura, sul figlio chiamato "Figura".</summary>
        static ConteggioGrafico MisuraFigura(Transform radice)
        {
            var misura = new ConteggioGrafico();
            var figura = radice.Cast<Transform>().FirstOrDefault(t => t.name == "Figura");
            var gruppo = (figura != null ? figura : radice).GetComponentInChildren<LODGroup>(true);
            if (gruppo == null) return misura;
            foreach (var renderer in gruppo.GetLODs()[0].renderers)
            {
                if (renderer is not SkinnedMeshRenderer { sharedMesh: { } mesh }) continue;
                misura.Triangoli += (int)(mesh.GetIndexCount(0) / 3);
                misura.Vertici += mesh.vertexCount;
                misura.SottoMesh += mesh.subMeshCount;
            }
            return misura;
        }

        static IEnumerable<T> Oggetti<T>() where T : Component
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
                foreach (var radice in SceneManager.GetSceneAt(i).GetRootGameObjects())
                    foreach (var componente in radice.GetComponentsInChildren<T>(true))
                        yield return componente;
        }

        static Transform[] Radici()
        {
            var radici = new List<Transform>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
                foreach (var radice in SceneManager.GetSceneAt(i).GetRootGameObjects())
                    radici.Add(radice.transform);
            return radici.ToArray();
        }

        /// <summary>Somma triangoli e vertici di tutti i renderer sotto il pezzo e conta le sotto-mesh.</summary>
        static void Conta(Transform radice, ConteggioGrafico misura, MeshRenderer singolo)
        {
            var renderer = singolo != null ? new[] { singolo } : radice.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in renderer)
            {
                var filtro = r.GetComponent<MeshFilter>();
                var mesh = filtro != null ? filtro.sharedMesh : null;
                if (mesh == null) continue;
                for (var i = 0; i < mesh.subMeshCount; i++) misura.Triangoli += (int)(mesh.GetIndexCount(i) / 3);
                misura.Vertici += mesh.vertexCount;
                misura.SottoMesh += mesh.subMeshCount;
            }
        }

        /// <summary>Il peso stimato delle texture: lato vero del PNG, DXT1 con mipmap (BilancioTexture).</summary>
        static List<(string nome, float megabyte)> MisuraTexture()
        {
            var misure = new List<(string, float)>();
            foreach (var percorso in FileTexture())
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    texture.LoadImage(File.ReadAllBytes(percorso));
                    var lato = Mathf.Max(texture.width, texture.height);
                    misure.Add(($"{Fonte(percorso)} · {Path.GetFileNameWithoutExtension(percorso)}",
                        BilancioTexture.Megabyte(lato, false)));
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }
            }
            return misure;
        }

        static IEnumerable<string> FileTexture()
        {
            var generati = Directory.Exists(CartellaTexture)
                ? Directory.GetFiles(CartellaTexture, "*.png")
                : Array.Empty<string>();
            var esterni = Directory.Exists(CartellaEsterni)
                ? Directory.GetFiles(CartellaEsterni, "*.png", SearchOption.AllDirectories)
                : Array.Empty<string>();
            return generati.Concat(esterni).OrderBy(p => p, StringComparer.Ordinal);
        }

        static string Fonte(string percorso) => percorso.Contains("/Esterni/") ? "esterni" : "generati";
    }
}
