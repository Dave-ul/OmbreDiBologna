using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Prove in Play mode nella piazza delle guardie senza finestre, come <see cref="ProvaBologna"/>: mette Lucio al punto della prova,
    /// entra in Play, preme i tasti del programma e scrive Lucio e lo stato di ogni guardia su file. Si lancia con l'Editor in
    /// batchmode SENZA -quit: Unity -batchmode -projectPath . -executeMethod OmbreDiBologna.Editor.ProvaGuardie.DaRigaDiComando
    /// -prova &lt;nome&gt; -uscita &lt;file&gt;. Prove: ronda (Lucio fuori dalla piazza, le guardie girano tranquille), vista (Lucio fermo
    /// davanti alla sentinella), corsa (Lucio corre alle spalle della sentinella, fuori dal vicolo est: lei lo sente e va a vedere),
    /// folla (Lucio cammina col gruppo della sentinella verso di lei, poi si ferma e il gruppo se ne va), tenda e tenda-in-piedi
    /// (dietro un banco, accovacciato o no, mentre passano le guardie), pozzo e pozzo-androne (nel pozzo di luce, nella parte nascosta
    /// o davanti all'androne). Ogni riga ha anche la copertura di Lucio e quanto lo vedrebbero le guardie se non fosse nascosto.
    /// </summary>
    [InitializeOnLoad]
    public static class ProvaGuardie
    {
        const string ChiaveProva = "OmbreDiBologna.ProvaGuardie";
        const string ChiaveUscita = "OmbreDiBologna.ProvaGuardie.Uscita";
        const string ChiaveFine = "OmbreDiBologna.ProvaGuardie.Fine";
        const string ChiaveFoto = "OmbreDiBologna.ProvaGuardie.Foto";
        /// <summary>La telecamera delle foto dall'alto guarda Lucio da qui.</summary>
        static readonly Vector3 SopraLucio = new(0f, 14f, -12f);
        const float AltezzaMira = 1f;
        const float Passo = 0.25f;
        const float PassoFotogramma = 1f / 60f;
        const string Sentinella = "Sentinella del vicolo est";
        /// <summary>Davanti alla sentinella, dentro il cono principale e nella visibilità piena.</summary>
        static readonly Vector3 DavantiAllaSentinella = new(17.5f, 0f, 0f);
        /// <summary>Fuori dal vicolo est, alle spalle della sentinella.</summary>
        static readonly Vector3 DietroLaSentinella = new(30.5f, 0f, -3f);

        sealed class Tasti
        {
            public float Da;
            public float A;
            public Key[] Premuti;
        }

        const string Perimetro = "Guardia del perimetro";
        const string Mercato = "Guardia del mercato";
        /// <summary>Nel pozzo di luce, davanti all'androne: da qui la piazza si vede, e lui si vede dalla piazza.</summary>
        static readonly Vector3 SpostamentoVersoLAndrone = new(0f, 0f, -1.6f);

        sealed class Prova
        {
            public float Durata;
            public Func<Vector3> Partenza;
            /// <summary>Le guardie da scrivere; vuoto vuol dire tutte.</summary>
            public string[] Guardie = Array.Empty<string>();
            /// <summary>I gruppi di popolani da scrivere (guida, sosta, passo medio dei membri).</summary>
            public string[] Gruppi = Array.Empty<string>();
            public Tasti[] Programma = Array.Empty<Tasti>();
            /// <summary>Secondi a cui scattare le foto, con -foto &lt;cartella&gt;: dalla telecamera di gioco e dall'alto.</summary>
            public float[] Foto = Array.Empty<float>();
        }

        static readonly Dictionary<string, Prova> Programmi = new()
        {
            ["ronda"] = new Prova
            {
                Durata = 30f, Partenza = () => CostruttorePiazzaGuardie.PartenzaLucio,
                Gruppi = new[] { "Gruppo del portico sud", "Coppia del portico ovest", "Gruppo del mercato", FollaPiazza.GruppoDellaSentinella },
            },
            ["vista"] = new Prova { Durata = 8f, Partenza = () => DavantiAllaSentinella, Guardie = new[] { Sentinella } },
            ["corsa"] = new Prova
            {
                Durata = 14f, Partenza = () => DietroLaSentinella, Guardie = new[] { Sentinella },
                Programma = new[] { Premi(0.5f, 1.5f, Key.LeftShift, Key.W) },
            },
            ["folla"] = new Prova
            {
                Durata = 34f, Partenza = () => FollaPiazza.Partenza(FollaPiazza.GruppoDellaSentinella), Guardie = new[] { Sentinella, Perimetro },
                Gruppi = new[] { FollaPiazza.GruppoDellaSentinella }, Programma = new[] { Premi(3f, 24f, Key.D) }, Foto = new[] { 12f, 22f, 30f },
            },
            ["tenda"] = new Prova
            {
                Durata = 38f, Partenza = () => BanchiPiazza.DentroIlBanco, Guardie = new[] { Mercato, Perimetro },
                Programma = new[] { Premi(0.3f, 0.45f, Key.C) }, Foto = new[] { 8f },
            },
            ["tenda-in-piedi"] = new Prova { Durata = 38f, Partenza = () => BanchiPiazza.DentroIlBanco, Guardie = new[] { Mercato, Perimetro } },
            ["pozzo"] = new Prova { Durata = 62f, Partenza = () => EdificiPiazza.DentroIlPozzo, Guardie = new[] { Perimetro }, Foto = new[] { 2f } },
            ["pozzo-androne"] = new Prova
            {
                Durata = 62f, Partenza = () => EdificiPiazza.DentroIlPozzo + SpostamentoVersoLAndrone, Guardie = new[] { Perimetro },
            },
        };

        static float inizio = -1f;
        static Keyboard tastiera;
        static float prossimaRiga;
        static readonly List<string> righe = new();

        static Tasti Premi(float da, float a, params Key[] tasti) => new() { Da = da, A = a, Premuti = tasti };

        static ProvaGuardie()
        {
            if (SessionState.GetBool(ChiaveFine, false))
            {
                EditorApplication.delayCall += () => EditorApplication.Exit(0);
                return;
            }
            if (string.IsNullOrEmpty(SessionState.GetString(ChiaveProva, ""))) return;
            EditorApplication.update += Aggiorna;
        }

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var prova = Valore(argomenti, "-prova") ?? throw new ArgumentException("manca -prova <nome>");
                var uscita = Valore(argomenti, "-uscita") ?? throw new ArgumentException("manca -uscita <file>");
                if (!Programmi.ContainsKey(prova)) throw new ArgumentException($"prova \"{prova}\" sconosciuta: {string.Join(", ", Programmi.Keys)}");
                EditorSceneManager.OpenScene(CostruttorePiazzaGuardie.PercorsoScena, OpenSceneMode.Single);
                var lucio = Object.FindAnyObjectByType<ControlloreLucio>() ?? throw new InvalidOperationException("Lucio non c'è nella scena");
                var partenza = Programmi[prova].Partenza();
                lucio.transform.SetPositionAndRotation(partenza, Quaternion.identity);
                File.WriteAllText(uscita, $"prova {prova}: partenza {F(partenza)}\n");
                SessionState.SetString(ChiaveProva, prova);
                SessionState.SetString(ChiaveUscita, uscita);
                SessionState.SetString(ChiaveFoto, Valore(argomenti, "-foto") ?? "");
                EditorApplication.isPlaying = true;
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

        static void Aggiorna()
        {
            if (!EditorApplication.isPlaying) return;
            var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            if (lucio == null) return;
            if (inizio < 0f) Inizia();
            var t = Time.time - inizio;
            var prova = Programmi[SessionState.GetString(ChiaveProva, "")];
            EditorApplication.QueuePlayerLoopUpdate();
            if (t >= prossimaRiga)
            {
                prossimaRiga = t + Passo;
                righe.Add(Riga(t, lucio, prova, Premuti(prova.Programma, t)));
            }
            ScattaSeEOra(prova, t, lucio);
            if (t < prova.Durata) return;
            File.AppendAllLines(SessionState.GetString(ChiaveUscita, ""), righe);
            EditorApplication.update -= Aggiorna;
            InputSystem.onBeforeUpdate -= PremiTasti;
            SessionState.EraseString(ChiaveProva);
            SessionState.SetBool(ChiaveFine, true);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
        }

        static void Inizia()
        {
            Time.captureDeltaTime = PassoFotogramma;
            inizio = Time.time;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            tastiera = InputSystem.AddDevice<Keyboard>("Tastiera di prova");
            InputSystem.onBeforeUpdate += PremiTasti;
        }

        static int prossimaFoto;

        /// <summary>Le foto della prova, quando arriva il loro secondo: dalla telecamera di gioco e dall'alto alle spalle di Lucio.</summary>
        static void ScattaSeEOra(Prova prova, float t, ControlloreLucio lucio)
        {
            var cartella = SessionState.GetString(ChiaveFoto, "");
            if (string.IsNullOrEmpty(cartella) || prossimaFoto >= prova.Foto.Length || t < prova.Foto[prossimaFoto]) return;
            Directory.CreateDirectory(cartella);
            var nome = $"{SessionState.GetString(ChiaveProva, "")}_{prova.Foto[prossimaFoto]:00}";
            if (Camera.main != null) FotografieBologna.Scatta(Camera.main, Path.Combine(cartella, $"{nome}.png"));
            var alto = new GameObject("Telecamera dall'alto").AddComponent<Camera>();
            alto.transform.position = lucio.transform.position + SopraLucio;
            alto.transform.LookAt(lucio.transform.position + Vector3.up * AltezzaMira);
            FotografieBologna.Scatta(alto, Path.Combine(cartella, $"{nome}_alto.png"));
            Object.Destroy(alto.gameObject);
            prossimaFoto++;
        }

        static string Gruppi(Prova prova) => string.Concat(Object.FindObjectsByType<GruppoFolla>(FindObjectsSortMode.None)
            .Where(g => prova.Gruppi.Contains(g.name)).OrderBy(g => g.name, StringComparer.Ordinal)
            .Select(g => string.Format(CultureInfo.InvariantCulture, " | {0}: guida {1} {2} passo {3:0.00}", g.name, F(g.Guida),
                g.InSosta ? "in sosta" : "in cammino", g.Membri.Average(m => new Vector3(m.Velocita.x, 0f, m.Velocita.z).magnitude))));

        static string Riga(float t, ControlloreLucio lucio, Prova prova, Key[] premuti)
        {
            var rumori = lucio.TryGetComponent<RumoriLucio>(out var r) ? r.Fatti : 0;
            var guardie = Object.FindObjectsByType<Guardia>(FindObjectsSortMode.None).OrderBy(g => g.name, StringComparer.Ordinal)
                .Where(g => prova.Guardie.Length == 0 || prova.Guardie.Contains(g.name))
                .Select(g => string.Format(CultureInfo.InvariantCulture, " | {0}: {1} {2:0.00} {3} vede {4:0.00} senza nascondigli {5:0.00} pos {6} imb {7:0}",
                    g.name, g.Stato, g.Sospetto, g.Azione, g.UltimaVisibilita, g.VisibilitaSenzaNascondigli, F(g.transform.position),
                    g.transform.eulerAngles.y));
            return string.Format(CultureInfo.InvariantCulture, "t {0:0.00} lucio {1} {2} {3} vicini {4} rumori {5} tasti {6}{7}", t,
                F(lucio.transform.position), lucio.Stato, lucio.Copertura, lucio.PopolaniVicini, rumori, string.Join("+", premuti),
                string.Concat(guardie) + Gruppi(prova));
        }

        static Key[] Premuti(Tasti[] programma, float t) => programma.Where(p => t >= p.Da && t < p.A).SelectMany(p => p.Premuti).ToArray();

        /// <summary>I tasti entrano nell'aggiornamento dell'Input System del gioco, non in quello dell'Editor (vedi ProvaBologna).</summary>
        static void PremiTasti()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic || tastiera == null) return;
            var prova = Programmi[SessionState.GetString(ChiaveProva, "")];
            InputSystem.QueueStateEvent(tastiera, new KeyboardState(Premuti(prova.Programma, Time.time - inizio)));
        }

        static string F(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.0}, {1:0.0}, {2:0.0})", v.x, v.y, v.z);
    }
}
