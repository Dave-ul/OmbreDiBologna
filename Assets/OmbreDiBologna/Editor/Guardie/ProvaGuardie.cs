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
    /// due bandi dietro le case sud) e cantastorie (lo paga due volte: la seconda mentre canta ancora, la terza dopo).
    /// Le prove di combattimento mettono Lucio davanti alla sentinella: duello (attacchi semplici con F), parata e spada (un
    /// giocatore finto para appena una guardia carica e contrattacca, col pugnale o con la spada), schivata (schiva con Z all'ultimo
    /// momento), turni (già ricercato, più guardie che si danno il turno mentre lui para) e sconfitta (non si difende e la salute
    /// finisce). Ogni riga ha la notorietà, i soldi, i bandi affissi e la caccia comune; anche la copertura di Lucio e quanto lo
    /// vedrebbero le guardie se non fosse nascosto; con le distrazioni, la scorta, l'ultimo lancio, i popolani alle monete, la corda
    /// e il cammino sulla NavMesh dalla piazza a fuori del vicolo est. Le prove di combattimento aggiungono fase e arma di Lucio,
    /// salute, sconfitte, colpi dati, bloccati e a vuoto, parate, schivate, subiti, abbattute, contrattacco, il turno e, per ogni
    /// guardia, la sua fase, la salute, l'ingaggio, la distanza, gli attacchi e i colpi inferti. Le prove degli attacchi silenziosi
    /// (<see cref="ProvaGuardie.Furtivi"/>) aggiungono la sequenza di Lucio, attacchi e attacchi visti, i testimoni e, per ogni guardia,
    /// se è afferrata o abbattuta e se il suo corpo è stato trovato.
    /// </summary>
    [InitializeOnLoad]
    public static partial class ProvaGuardie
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
        /// <summary>Quanto prima del colpo in arrivo il giocatore finto schiva (s).</summary>
        const float AnticipoSchivata = 0.12f;
        /// <summary>Il giocatore finto para quando il colpo arriva entro questa frazione della finestra di parata dell'arma.</summary>
        const float FrazioneFinestraParata = 0.5f;
        static readonly Key[] NessunTasto = Array.Empty<Key>();
        /// <summary>Il giocatore finto: para, para e contrattacca, o schiva da solo quando una guardia carica.</summary>
        enum Riflessi { Nessuno, Para, ParaEContrattacca, Schiva }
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
            /// <summary>Scrive anche il combattimento: fase e arma di Lucio, salute, colpi e turni, e ogni guardia che combatte.</summary>
            public bool Combattimento;
            /// <summary>Il giocatore finto che reagisce alle guardie, se c'è.</summary>
            public Riflessi Riflessi;
            /// <summary>L'arma con cui parte Lucio.</summary>
            public Arma Arma = Arma.Pugnale;
            /// <summary>Scrive anche la sequenza furtiva, i testimoni e lo stato dei corpi delle guardie.</summary>
            public bool Furtivo;
            /// <summary>La guardia di cui si scrive la distanza in pianta da Lucio, se non è vuoto.</summary>
            public string DistanzaDa;
            /// <summary>Scrive la parte degli attrezzi: scelta, scorta, soldi, accecate, arrampicata.</summary>
            public bool Attrezzi;
            /// <summary>Beccheggio iniziale della telecamera; NaN lascia quello di partenza.</summary>
            public float Beccheggio = float.NaN;
            /// <summary>Giri della telecamera a tempi dati, per mirare in su o cambiare bersaglio.</summary>
            public Giro[] Giri = System.Array.Empty<Giro>();
            /// <summary>Soldi di partenza, se non negativo.</summary>
            public int Soldi = -1;
            /// <summary>Scrive i valori letti dal pannello dell'HUD e scatta le foto con il pannello dentro.</summary>
            public bool Hud;
            /// <summary>La scena da aprire, se non è la piazza delle guardie.</summary>
            public string Scena;
            /// <summary>Secondo a cui ferire Lucio, per la prova della barra della salute; negativo non ferisce.</summary>
            public float DannoA = -1f;
            public float Danno;
            /// <summary>Il caso delle schermate (menu, pausa, opzioni, mappa, salvataggio, sottotitoli): lo guida ProvaGuardie.Schermate.</summary>
            public string Caso = "";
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
            ["duello"] = new Prova
            {
                Durata = 20f, Partenza = () => DavantiAllaSentinella, Imbardata = Est, Combattimento = true, Guardie = new[] { Sentinella },
                Programma = Ripeti(2f, 18f, 0.6f, 0.1f, Key.F), Foto = new[] { 3f, 3.5f, 4f },
            },
            ["parata"] = new Prova
            {
                Durata = 20f, Partenza = () => DavantiAllaSentinella, Imbardata = Est, Combattimento = true,
                Riflessi = Riflessi.ParaEContrattacca, Guardie = new[] { Sentinella }, Foto = new[] { 3f, 4f },
            },
            ["spada"] = new Prova
            {
                Durata = 20f, Partenza = () => DavantiAllaSentinella, Imbardata = Est, Combattimento = true,
                Riflessi = Riflessi.ParaEContrattacca, Arma = Arma.Spada, Guardie = new[] { Sentinella },
            },
            ["schivata"] = new Prova
            {
                Durata = 20f, Partenza = () => DavantiAllaSentinella, Imbardata = Est, Combattimento = true,
                Riflessi = Riflessi.Schiva, Guardie = new[] { Sentinella },
            },
            ["turni"] = new Prova
            {
                Durata = 40f, Partenza = () => DavantiAllaSentinella, Imbardata = Est, Combattimento = true, Notorieta = Ricercato,
                Riflessi = Riflessi.Para, Guardie = Array.Empty<string>(),
            },
            ["sconfitta"] = new Prova
            {
                Durata = 25f, Partenza = () => DavantiAllaSentinella, Imbardata = Est, Combattimento = true, Notorieta = Ricercato,
                Guardie = Array.Empty<string>(),
            },
            ["furtivo-dietro"] = new Prova
            {
                Durata = 40f, Partenza = () => NelVicoloDietroLaSentinella, Furtivo = true,
                Programma = Unisci(new[]
                    { Premi(0.2f, 0.35f, Key.C), Premi(0.4f, 3.2f, Key.A), Premi(3.6f, 6.5f, Key.D), Premi(6.6f, 9.6f, Key.S) },
                    Ripeti(1.8f, 3.4f, 0.4f, 0.15f, Key.F)),
            },
            ["furtivo-alto"] = new Prova
            {
                Durata = 20f, Partenza = () => SulTettoDelleCaseEstNord, Furtivo = true,
                Programma = Unisci(new[] { Premi(0.1f, 2.4f, Key.A), Premi(2.6f, 5f, Key.D) }, Ripeti(0.9f, 2.4f, 0.15f, 0.1f, Key.F)),
            },
            ["furtivo-nascondiglio"] = new Prova
            {
                Durata = 30f, Partenza = () => BanchiPiazza.DentroIlBanco, Furtivo = true, DistanzaDa = Mercato,
                Programma = Unisci(new[] { Premi(0.2f, 0.35f, Key.C) }, new[] { Premi(7.2f, 7.35f, Key.F) }),
            },
            ["furtivo-visto"] = new Prova
            {
                Durata = 30f, Partenza = () => BanchiPiazza.DentroIlBanco, Furtivo = true, DistanzaDa = Mercato,
                Programma = Unisci(new[] { Premi(0.2f, 0.35f, Key.C) }, new[] { Premi(8.15f, 8.3f, Key.F) }),
            },
        };

        static float inizio = -1f;
        static Keyboard tastiera;
        static float prossimaRiga;
        static readonly List<string> righe = new();

        static Tasti Premi(float da, float a, params Key[] tasti) => new() { Da = da, A = a, Premuti = tasti };

        /// <summary>Il tasto premuto per <paramref name="durata"/> secondi ogni <paramref name="ogni"/> secondi, da <paramref name="da"/> ad <paramref name="a"/>.</summary>
        static Tasti[] Ripeti(float da, float a, float ogni, float durata, Key tasto)
        {
            var tasti = new List<Tasti>();
            for (var t = da; t < a; t += ogni) tasti.Add(Premi(t, t + durata, tasto));
            return tasti.ToArray();
        }

        static ProvaGuardie()
        {
            AggiungiProgrammiAttrezzi();
            AggiungiProgrammiHud();
            AggiungiProgrammiSchermate();
            AggiungiProgrammiCapitoli();
            AggiungiProgrammiTaccuino();
            AggiungiProgrammiCaricamento();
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
                // La prova del caricamento scrive salvataggio e opzioni: senza la sua cartella userebbe la partita vera.
                if (prova == CasoCaricamento && Valore(argomenti, PercorsiDati.ArgomentoCartella) == null)
                    throw new ArgumentException($"{prova} vuole {PercorsiDati.ArgomentoCartella} <cartella temporanea>");
                var daAprire = Programmi[prova].Scena ?? Valore(argomenti, "-scena") ?? CostruttorePiazzaGuardie.PercorsoScena;
                EditorSceneManager.OpenScene(daAprire, OpenSceneMode.Single);
                var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
                var partenza = Programmi[prova].Partenza != null ? Programmi[prova].Partenza() : Vector3.zero;
                if (lucio != null) lucio.transform.SetPositionAndRotation(partenza, Quaternion.identity);
                File.WriteAllText(uscita, $"prova {prova}: partenza {F(partenza)}\n");
                SessionState.SetString(ChiaveProva, prova);
                SessionState.SetString(ChiaveUscita, uscita);
                SessionState.SetString(ChiaveFoto, Valore(argomenti, "-foto") ?? "");
                // Le foto dei casi (pausa, mappa, taccuino) vanno dove dice -foto, come quelle delle missioni.
                ImpostaCartellaFoto(Valore(argomenti, "-foto"));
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
            var prova = Programmi[SessionState.GetString(ChiaveProva, "")];
            var scenario = !string.IsNullOrEmpty(prova.Caso);
            var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            if (lucio == null && !scenario) return;
            if (inizio < 0f) Inizia(lucio, prova);
            var t = (scenario ? Time.unscaledTime : Time.time) - inizio;
            EditorApplication.QueuePlayerLoopUpdate();
            if (lucio != null) ApplicaGiri(lucio, prova, t);
            if (prova.DannoA > 0f && !dannoApplicato && t >= prova.DannoA)
            {
                dannoApplicato = true;
                lucio.Ferisci(prova.Danno);
            }
            if (!scenario && t >= prossimaRiga)
            {
                prossimaRiga = t + Passo;
                righe.Add(Riga(t, lucio, prova, Premuti(prova, t)));
            }
            if (scenario) PassoCaso(prova, t);
            ScattaSeEOra(prova, t, lucio);
            if (t < prova.Durata) return;
            ChiudiHudProva();
            var esitoCaso = EsitoCaso(prova);
            if (esitoCaso != null) righe.Add(esitoCaso);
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
            var scenario = !string.IsNullOrEmpty(prova.Caso);
            if (lucio != null && lucio.Telecamera != null)
            {
                if (float.IsNaN(prova.Beccheggio)) lucio.Telecamera.Orienta(prova.Imbardata);
                else lucio.Telecamera.Orienta(prova.Imbardata, prova.Beccheggio);
            }
            var notorietaLucio = lucio != null ? lucio.GetComponent<NotorietaLucio>() : null;
            if (notorietaLucio != null && prova.Notorieta > 0f) notorietaLucio.ImpostaPunti(prova.Notorieta);
            if (notorietaLucio != null && prova.Soldi >= 0) notorietaLucio.ImpostaSoldi(prova.Soldi);
            if (lucio != null) PreparaAttrezzi(prova);
            dannoApplicato = false;
            if (prova.Hud) PreparaHudProva();
            if (scenario) PreparaCaso(prova);
            if (prova.Combattimento && lucio != null) lucio.GetComponent<CombattimentoLucio>().Combattente.ImpostaArma(prova.Arma);
            Time.captureDeltaTime = PassoFotogramma;
            inizio = scenario ? Time.unscaledTime : Time.time;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            tastiera = InputSystem.AddDevice<Keyboard>("Tastiera di prova");
            InputSystem.onBeforeUpdate += PremiTasti;
        }

        static int prossimaFoto;

        /// <summary>Le foto della prova, quando arriva il loro secondo: dalla telecamera di gioco e dall'alto alle spalle di Lucio.</summary>
        static void ScattaSeEOra(Prova prova, float t, ControlloreLucio lucio)
        {
            FotoDaVicino.Scatta(SessionState.GetString(ChiaveProva, ""), t, lucio);
            if (prossimaFoto >= prova.Foto.Length || t < prova.Foto[prossimaFoto]) return;
            if (prova.Hud)
            {
                FotografiaHud(SessionState.GetString(ChiaveProva, ""), prossimaFoto + 1);
                prossimaFoto++;
                return;
            }
            var cartella = SessionState.GetString(ChiaveFoto, "");
            if (string.IsNullOrEmpty(cartella)) return;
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
            var guardie = GuardieDellaProva(prova)
                .Select(g => string.Format(CultureInfo.InvariantCulture, " | {0}: {1} {2:0.00} {3} vede {4:0.00} senza nascondigli {5:0.00} pos {6} imb {7:0}",
                    g.name, g.Stato, g.Sospetto, g.Azione, g.UltimaVisibilita, g.VisibilitaSenzaNascondigli, F(g.transform.position),
                    g.transform.eulerAngles.y));
            return string.Format(CultureInfo.InvariantCulture, "t {0:0.00} lucio {1} {2} {3} vicini {4} rumori {5} tasti {6}{7}", t,
                F(lucio.transform.position), lucio.Stato, lucio.Copertura, lucio.PopolaniVicini, rumori, string.Join("+", premuti),
                RigaNotorieta(lucio) + string.Concat(guardie) + Gruppi(prova) + (prova.Distrazioni ? Distrazioni(lucio) : "") +
                RigaCombattimento(lucio, prova) + (prova.Furtivo ? RigaFurtiva(lucio, prova) : "") +
                (prova.Attrezzi ? RigaAttrezzi(lucio, prova) : "") + (prova.Hud ? RigaHud() : ""));
        }

        static IEnumerable<Guardia> GuardieDellaProva(Prova prova) =>
            Object.FindObjectsByType<Guardia>(FindObjectsSortMode.None).OrderBy(g => g.name, StringComparer.Ordinal)
                .Where(g => prova.Guardie.Length == 0 || prova.Guardie.Contains(g.name));

        /// <summary>Fase e arma di Lucio, salute, colpi e turni, e per ogni guardia della prova la sua parte di combattimento.</summary>
        static string RigaCombattimento(ControlloreLucio lucio, Prova prova)
        {
            if (!prova.Combattimento || !lucio.TryGetComponent<CombattimentoLucio>(out var combattimento)) return "";
            var gestore = GestoreCombattimento.Attivo;
            var turno = gestore == null || gestore.DiTurno == null ? "nessuno" : gestore.DiTurno.name;
            var dati = gestore != null && gestore.Turni != null ? gestore.Turni.TurniDati : 0;
            var combattente = combattimento.Combattente;
            var testo = string.Format(CultureInfo.InvariantCulture,
                " | combattimento {0} arma {1} salute {2:0} sconfitte {3} dati {4} bloccati {5} vuoto {6} parate {7} schivate {8} subiti {9} " +
                "abbattute {10} contrattacco {11} turno {12} turni dati {13}",
                combattente.Fase, combattente.Arma, lucio.SaluteAttuale, lucio.Sconfitte, combattimento.ColpiDati, combattimento.ColpiBloccati,
                combattimento.ColpiAVuoto, combattimento.Parate, combattimento.Schivate, combattimento.ColpiSubiti, combattimento.Abbattute,
                combattente.ContrattaccoPronto, turno, dati);
            return testo + string.Concat(GuardieDellaProva(prova).Select(g => RigaGuardiaCheCombatte(g)));
        }

        static string RigaGuardiaCheCombatte(Guardia guardia)
        {
            var combattente = guardia.Combattente;
            return string.Format(CultureInfo.InvariantCulture, " | {0} combatte: {1} salute {2:0} ingaggio {3} distanza {4:0.0} attacchi {5} inferti {6}",
                guardia.name, combattente == null ? "senza config" : combattente.Fase.ToString(), combattente == null ? 0f : combattente.Salute,
                guardia.InCombattimento, guardia.DistanzaDaLucio, guardia.Attacchi, guardia.ColpiInferti);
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

        /// <summary>I tasti del programma più quelli del giocatore finto.</summary>
        static Key[] Premuti(Prova prova, float t) =>
            Premuti(prova.Programma, t).Concat(TastiRiflessi(prova)).Distinct().ToArray();

        /// <summary>Il giocatore finto para o schiva quando il colpo di una guardia sta per arrivare, e contrattacca appena può.</summary>
        static Key[] TastiRiflessi(Prova prova)
        {
            var combattimento = Object.FindAnyObjectByType<CombattimentoLucio>();
            if (prova.Riflessi == Riflessi.Nessuno || combattimento == null) return NessunTasto;
            var arrivo = ColpoInArrivo();
            if (prova.Riflessi == Riflessi.Schiva) return arrivo <= AnticipoSchivata ? new[] { Key.Z } : NessunTasto;
            var para = arrivo <= combattimento.Combattente.Parametri.FinestraParata * FrazioneFinestraParata;
            if (prova.Riflessi == Riflessi.Para) return para ? new[] { Key.R } : NessunTasto;
            if (combattimento.Combattente.ContrattaccoPronto) return para ? new[] { Key.R, Key.F } : new[] { Key.F };
            return para ? new[] { Key.R } : NessunTasto;
        }

        /// <summary>Secondi al colpo di guardia in arrivo più vicino; infinito se nessuna sta caricando.</summary>
        static float ColpoInArrivo()
        {
            var minimo = float.PositiveInfinity;
            var attive = Guardia.Attive;
            for (var i = 0; i < attive.Count; i++)
            {
                var guardia = attive[i];
                var combattente = guardia.Combattente;
                if (!guardia.InCombattimento || combattente == null || combattente.Fase != FaseCombattimento.Anticipo) continue;
                var resta = combattente.DurataFase - combattente.TempoNellaFase;
                if (resta < minimo) minimo = resta;
            }
            return minimo;
        }

        /// <summary>I tasti entrano nell'aggiornamento dell'Input System del gioco, non in quello dell'Editor (vedi ProvaBologna).</summary>
        static void PremiTasti()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic || tastiera == null) return;
            var prova = Programmi[SessionState.GetString(ChiaveProva, "")];
            var t = (!string.IsNullOrEmpty(prova.Caso) ? Time.unscaledTime : Time.time) - inizio;
            InputSystem.QueueStateEvent(tastiera, new KeyboardState(Premuti(prova, t)));
        }

        static string F(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.0}, {1:0.0}, {2:0.0})", v.x, v.y, v.z);
    }
}
