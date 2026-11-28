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
    /// davanti alla sentinella), corsa (Lucio corre alle spalle della sentinella, fuori dal vicolo est: lei lo sente e va a vedere).
    /// </summary>
    [InitializeOnLoad]
    public static class ProvaGuardie
    {
        const string ChiaveProva = "OmbreDiBologna.ProvaGuardie";
        const string ChiaveUscita = "OmbreDiBologna.ProvaGuardie.Uscita";
        const string ChiaveFine = "OmbreDiBologna.ProvaGuardie.Fine";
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

        static readonly Dictionary<string, (float Durata, Tasti[] Programma)> Programmi = new()
        {
            ["ronda"] = (30f, Array.Empty<Tasti>()),
            ["vista"] = (8f, Array.Empty<Tasti>()),
            ["corsa"] = (14f, new[] { Premi(0.5f, 1.5f, Key.LeftShift, Key.W) }),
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
                var partenza = prova switch
                {
                    "vista" => DavantiAllaSentinella,
                    "corsa" => DietroLaSentinella,
                    _ => CostruttorePiazzaGuardie.PartenzaLucio,
                };
                lucio.transform.SetPositionAndRotation(partenza, Quaternion.identity);
                File.WriteAllText(uscita, $"prova {prova}: partenza {F(partenza)}\n");
                SessionState.SetString(ChiaveProva, prova);
                SessionState.SetString(ChiaveUscita, uscita);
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
            var (durata, programma) = Programmi[SessionState.GetString(ChiaveProva, "")];
            EditorApplication.QueuePlayerLoopUpdate();
            if (t >= prossimaRiga)
            {
                prossimaRiga = t + Passo;
                righe.Add(Riga(t, lucio, Premuti(programma, t)));
            }
            if (t < durata) return;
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

        static string Riga(float t, ControlloreLucio lucio, Key[] premuti)
        {
            var rumori = lucio.TryGetComponent<RumoriLucio>(out var r) ? r.Fatti : 0;
            var guardie = Object.FindObjectsByType<Guardia>(FindObjectsSortMode.None).OrderBy(g => g.name, StringComparer.Ordinal)
                .Where(g => SessionState.GetString(ChiaveProva, "") == "ronda" || g.name == Sentinella)
                .Select(g => string.Format(CultureInfo.InvariantCulture, " | {0}: {1} {2:0.00} {3} vede {4:0.00} pos {5} imb {6:0}",
                    g.name, g.Stato, g.Sospetto, g.Azione, g.UltimaVisibilita, F(g.transform.position), g.transform.eulerAngles.y));
            return string.Format(CultureInfo.InvariantCulture, "t {0:0.00} lucio {1} {2} rumori {3} tasti {4}{5}", t, F(lucio.transform.position),
                lucio.Stato, rumori, string.Join("+", premuti), string.Concat(guardie));
        }

        static Key[] Premuti(Tasti[] programma, float t) => programma.Where(p => t >= p.Da && t < p.A).SelectMany(p => p.Premuti).ToArray();

        /// <summary>I tasti entrano nell'aggiornamento dell'Input System del gioco, non in quello dell'Editor (vedi ProvaBologna).</summary>
        static void PremiTasti()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic || tastiera == null) return;
            var (_, programma) = Programmi[SessionState.GetString(ChiaveProva, "")];
            InputSystem.QueueStateEvent(tastiera, new KeyboardState(Premuti(programma, Time.time - inizio)));
        }

        static string F(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.0}, {1:0.0}, {2:0.0})", v.x, v.y, v.z);
    }
}
