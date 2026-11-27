using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Fotografa Bologna 1506 senza aprire l'Editor: apre la scena comune con i quartieri, punta una telecamera su alcune opere
    /// cercate per nome e salva un PNG per ognuna. In batchmode:
    /// -executeMethod OmbreDiBologna.Editor.FotografieBologna.DaRigaDiComando -uscita &lt;cartella&gt; [-soggetti "A|B"] [-dallalto].
    /// </summary>
    public static class FotografieBologna
    {
        const string ArgomentoUscita = "-uscita";
        const string ArgomentoSoggetti = "-soggetti";
        const string ArgomentoDallAlto = "-dallalto";
        const int Larghezza = 1600;
        const int Altezza = 900;
        const int Profondita = 24;
        const float CampoVisivo = 50f;
        const float LontanoMassimo = 5000f;
        /// <summary>Quota della veduta dall'alto, in parti della diagonale della città.</summary>
        const float QuotaVeduta = 0.9f;
        /// <summary>Distanza dalla quale si guarda un'opera, in parti del suo ingombro, e minimo in metri.</summary>
        const float DistanzaOpera = 1.6f;
        const float DistanzaMinima = 30f;
        const float AltezzaOpera = 1.6f;

        static readonly string[] Predefiniti =
        {
            "Porta Maggiore", "Porta Galliera", "Porta Peradelli", "Grada", "Mulino 0", "Tintoria 0", "Torresotto di San Vitale",
            "Serraglio del Poggiale",
        };

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var uscita = Valore(argomenti, ArgomentoUscita) ?? throw new ArgumentException($"manca {ArgomentoUscita} <cartella>");
                var soggetti = Valore(argomenti, ArgomentoSoggetti)?.Split('|') ?? Predefiniti;
                Debug.Log(Fotografa(uscita, soggetti, Array.IndexOf(argomenti, ArgomentoDallAlto) >= 0));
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

        public static string Fotografa(string cartella, IEnumerable<string> soggetti, bool dallAlto)
        {
            Directory.CreateDirectory(cartella);
            EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoScena, OpenSceneMode.Single);
            foreach (var quartiere in Quartieri.Tutti)
                EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoQuartiere(quartiere), OpenSceneMode.Additive);
            var camera = new GameObject("Fotografo").AddComponent<Camera>();
            camera.fieldOfView = CampoVisivo;
            camera.farClipPlane = LontanoMassimo;
            var fatte = new List<string> { Veduta(camera, cartella) };
            foreach (var soggetto in soggetti)
            {
                var opera = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == soggetto);
                if (opera == null)
                {
                    fatte.Add($"{soggetto}: non trovato");
                    continue;
                }
                fatte.Add(Opera(camera, opera, cartella, dallAlto));
            }
            Object.DestroyImmediate(camera.gameObject);
            return "Fotografie: " + string.Join("; ", fatte);
        }

        static string Veduta(Camera camera, string cartella)
        {
            var confini = Ingombro(Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Select(r => r.bounds).ToList());
            var diagonale = confini.size.magnitude;
            camera.transform.SetPositionAndRotation(confini.center + Vector3.up * (diagonale * QuotaVeduta), Quaternion.Euler(90f, 0f, 0f));
            return Scatta(camera, Path.Combine(cartella, "veduta.png"));
        }

        /// <summary>Da sud-ovest e dall'alto, sopra i tetti, a una distanza che lo fa stare tutto nell'inquadratura.</summary>
        static string Opera(Camera camera, Transform opera, string cartella, bool dallAlto)
        {
            var renderer = opera.GetComponentsInChildren<Renderer>();
            var collider = opera.GetComponentsInChildren<Collider>();
            var confini = renderer.Length > 0 ? Ingombro(renderer.Select(r => r.bounds).ToList())
                : collider.Length > 0 ? Ingombro(collider.Select(c => c.bounds).ToList())
                : new Bounds(opera.position, Vector3.one * DistanzaMinima);
            var distanza = Mathf.Max(DistanzaMinima, confini.size.magnitude * DistanzaOpera);
            var direzione = dallAlto ? new Vector3(0f, 1f, -0.05f).normalized : new Vector3(-1f, AltezzaOpera, -1f).normalized;
            camera.transform.position = confini.center + direzione * distanza;
            camera.transform.LookAt(confini.center);
            var nome = opera.name.Replace(' ', '_') + (dallAlto ? "_dall_alto" : "");
            return Scatta(camera, Path.Combine(cartella, nome + ".png"));
        }

        static Bounds Ingombro(IReadOnlyList<Bounds> tutti)
        {
            var confini = tutti[0];
            foreach (var b in tutti) confini.Encapsulate(b);
            return confini;
        }

        static string Scatta(Camera camera, string percorso)
        {
            var bersaglio = new RenderTexture(Larghezza, Altezza, Profondita);
            camera.targetTexture = bersaglio;
            camera.Render();
            RenderTexture.active = bersaglio;
            var immagine = new Texture2D(Larghezza, Altezza, TextureFormat.RGB24, false);
            immagine.ReadPixels(new Rect(0, 0, Larghezza, Altezza), 0, 0);
            immagine.Apply();
            File.WriteAllBytes(percorso, immagine.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(bersaglio);
            Object.DestroyImmediate(immagine);
            return Path.GetFileName(percorso);
        }
    }
}
