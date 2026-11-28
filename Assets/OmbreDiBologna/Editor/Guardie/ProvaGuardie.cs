using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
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
    /// o davanti all'androne), sasso (da fuori del vicolo est lancia un sasso in piazza oltre la sentinella), monete (in mezzo al gruppo
    /// della sentinella getta monete verso di lei), panni (dietro l'angolo del vicolo est taglia la corda dei panni stesi), fuga (già
    /// ricercato, si fa vedere dalla sentinella, che chiama rinforzi, e scappa nel pozzo di luce finché la fuga riesce), bando (strappa i
    /// due bandi dietro le case sud) e cantastorie (lo paga due volte: la seconda mentre canta ancora, la terza dopo). Ogni riga ha
    /// la notorietà, i soldi, i bandi affissi e la caccia comune; e
    /// anche la copertura di Lucio e quanto lo vedrebbero le guardie se non fosse nascosto; con le distrazioni, la scorta, l'ultimo
    /// lancio, i popolani alle monete, la corda e il cammino sulla NavMesh dalla piazza a fuori del vicolo est.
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
        /// <summary>Fuori dal vicolo est, sulla sua linea: un sasso tirato verso ovest passa sopra la sentinella.</summary>
        static readonly Vector3 InLineaColVicolo = new(30.5f, 0f, 0f);
        /// <summary>Le foto dei panni guardano il vicolo est da fuori, dall'alto lungo il suo asse.</summary>
        static readonly Vector3 LungoIlVicoloEst = new(26.4f, 1f, 0f);
        static readonly Vector3 DaFuoriDelVicolo = new(9f, 8f, 0f);
        const float Ovest = 270f;
        const float Est = 90f;

        sealed class Tasti
        {
            public float Da;
            public float A;
            public Key[] Premuti;
        }

        const string Perimetro = "Guardia del perimetro";
        /// <summary>In piazza sulla linea dell'androne del pozzo di luce, nel campo visivo della sentinella quando guarda a nord-ovest.</summary>
        static readonly Vector3 VersoLAndrone = new(17.5f, 0f, 9.6f);
        /// <summary>Notorietà di partenza: livello 2, due rinforzi; e quella di due bandi.</summary>
        const float Ricercato = 60f;
        const float DueBandi = 30f;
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
            /// <summary>Imbardata della telecamera alla partenza: dice dove spingono i tasti e dove vanno i lanci.</summary>
            public float Imbardata;
            /// <summary>Scrive scorta, lanci, popolani alle monete, corda dei panni e cammino nel vicolo est.</summary>
            public bool Distrazioni;
            /// <summary>Il punto guardato dalla foto dall'alto, se non è Lucio, e da dove lo si guarda.</summary>
            public Vector3? MiraFoto;
            public Vector3 DaFoto = SopraLucio;
            /// <summary>Punti di notorietà con cui parte Lucio.</summary>
            public float Notorieta;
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
            ["sasso"] = new Prova
            {
                Durata = 30f, Partenza = () => InLineaColVicolo, Imbardata = Ovest, Guardie = new[] { Sentinella }, Distrazioni = true,
                Programma = new[] { Premi(1f, 1.15f, Key.G), Premi(2.5f, 4.5f, Key.A) }, Foto = new[] { 2f, 6f },
            },
            ["monete"] = new Prova
            {
                Durata = 60f, Partenza = () => FollaPiazza.Partenza(FollaPiazza.GruppoDellaSentinella), Imbardata = Est,
                Guardie = new[] { Sentinella }, Gruppi = new[] { FollaPiazza.GruppoDellaSentinella }, Distrazioni = true,
                Programma = new[] { Premi(3f, 33.5f, Key.W), Premi(34.5f, 34.65f, Key.Q), Premi(35f, 38.5f, Key.W) }, Foto = new[] { 34f, 38f, 42f },
            },
            ["panni"] = new Prova
            {
                Durata = 30f, Partenza = () => PanniPiazza.AlGancio, Guardie = new[] { Sentinella }, Distrazioni = true,
                Programma = new[] { Premi(1f, 1.15f, Key.E) }, Foto = new[] { 0.5f, 5f }, MiraFoto = LungoIlVicoloEst, DaFoto = DaFuoriDelVicolo,
            },
            ["fuga"] = new Prova
            {
                Durata = 24f, Partenza = () => VersoLAndrone, Notorieta = Ricercato, Guardie = Array.Empty<string>(),
                Programma = new[] { Premi(3f, 7.5f, Key.D), Premi(7.5f, 8f, Key.W) }, Foto = new[] { 2f, 9f },
            },
            ["bando"] = new Prova
            {
                Durata = 12f, Partenza = () => NotorietaPiazza.DavantiAlBando(0), Notorieta = DueBandi, Guardie = new[] { Perimetro },
                Programma = new[] { Premi(1f, 1.15f, Key.E), Premi(2f, 6.5f, Key.D), Premi(7.5f, 7.65f, Key.E) }, Foto = new[] { 0.5f, 8.5f },
            },
            ["cantastorie"] = new Prova
            {
                Durata = 12f, Partenza = () => NotorietaPiazza.DavantiAlCantastorie, Notorieta = Ricercato, Guardie = new[] { Perimetro },
                Programma = new[] { Premi(1f, 1.15f, Key.E), Premi(3f, 3.15f, Key.E), Premi(8f, 8.15f, Key.E) }, Foto = new[] { 2f },
                Imbardata = 180f,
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
            if (inizio < 0f) Inizia(lucio, Programmi[SessionState.GetString(ChiaveProva, "")]);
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

        static void Inizia(ControlloreLucio lucio, Prova prova)
        {
            lucio.Telecamera.Orienta(prova.Imbardata);
            if (prova.Notorieta > 0f) lucio.GetComponent<NotorietaLucio>().ImpostaPunti(prova.Notorieta);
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
            var mira = prova.MiraFoto ?? lucio.transform.position + Vector3.up * AltezzaMira;
            alto.transform.position = mira + prova.DaFoto;
            alto.transform.LookAt(mira);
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
                RigaNotorieta(lucio) + string.Concat(guardie) + Gruppi(prova) + (prova.Distrazioni ? Distrazioni(lucio) : ""));
        }

        static string RigaNotorieta(ControlloreLucio lucio)
        {
            if (!lucio.TryGetComponent<NotorietaLucio>(out var notorieta)) return "";
            var gestore = Object.FindAnyObjectByType<GestoreCaccia>();
            var albo = Object.FindAnyObjectByType<AlboBandi>();
            var cantastorie = Object.FindAnyObjectByType<Cantastorie>();
            var interazioni = lucio.GetComponent<InterazioniLucio>();
            var caccia = gestore == null ? "nessuna" : string.Format(CultureInfo.InvariantCulture, "{0} fuori vista {1:0.0} cacce {2} fughe {3} chiamate {4}",
                gestore.Caccia.InCorso ? "in corso" : "no", gestore.Caccia.FuoriVista, gestore.Caccia.Cacce, gestore.Caccia.FugheRiuscite, gestore.Chiamate);
            return string.Format(CultureInfo.InvariantCulture,
                " | notorieta {0:0.0} livello {1} reati {2} soldi {3} bandi {4}/{5} caccia {6} interazioni {7} {8} cantastorie {9} pagato {10}",
                notorieta.Punti, notorieta.Livello, notorieta.ReatiVisti, notorieta.Soldi, albo != null ? albo.Affissi : 0, albo != null ? albo.Totale : 0,
                caccia, interazioni != null ? interazioni.Fatte : 0, interazioni != null ? interazioni.Ultima : "",
                cantastorie != null && cantastorie.Canta ? "canta" : "zitto", cantastorie != null ? cantastorie.Pagato : 0);
        }

        static string Distrazioni(ControlloreLucio lucio)
        {
            var scorta = lucio.GetComponent<DistrazioniLucio>().Scorta;
            var lancio = Lanciato.Ultimo == null ? "nessuno" : $"{Lanciato.Ultimo.Tipo} a {F(Lanciato.Ultimo.transform.position)} richiamati {Lanciato.Ultimo.Richiamati}";
            var attratti = Popolano.Attivi.Where(p => p.Attratto).ToArray();
            var raccolgono = attratti.Count(p => p.FaseMonete == FaseRaccolta.Raccoglie);
            var panni = PanniStesi.Attivi.Count > 0 ? PanniStesi.Attivi[0].Stato.ToString() : "nessuno";
            return string.Format(CultureInfo.InvariantCulture, " | sassi {0} manciate {1} ultimo lancio {2} attratti {3} raccolgono {4} panni {5} cammino {6}",
                scorta.Sassi, scorta.Manciate, lancio, attratti.Length, raccolgono, panni, Cammino());
        }

        /// <summary>Lunghezza del cammino sulla NavMesh dalla piazza a fuori del vicolo est, o il suo stato se non arriva.</summary>
        static string Cammino()
        {
            const float Campionamento = 1f;
            var cammino = new NavMeshPath();
            if (!NavMesh.SamplePosition(PanniPiazza.DavantiAlVicolo, out var da, Campionamento, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(PanniPiazza.FuoriDalVicolo, out var a, Campionamento, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(da.position, a.position, NavMesh.AllAreas, cammino)) return "nessuno";
            var lunghezza = 0f;
            for (var i = 1; i < cammino.corners.Length; i++) lunghezza += Vector3.Distance(cammino.corners[i - 1], cammino.corners[i]);
            return string.Format(CultureInfo.InvariantCulture, "{0:0.0} m {1}", lunghezza, cammino.status);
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
