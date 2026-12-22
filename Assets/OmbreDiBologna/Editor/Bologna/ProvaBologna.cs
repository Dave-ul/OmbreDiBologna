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
    /// Prove in Play mode su Bologna 1506 senza finestre: mette Lucio davanti a un'opera, entra in Play, preme i tasti secondo un
    /// programma e scrive posizione, acqua e salute su file. Il ricaricamento del dominio all'ingresso in Play cancella tutto,
    /// quindi la prova riparte da <see cref="SessionState"/>. Si lancia con l'Editor in batchmode SENZA -quit:
    /// Unity -batchmode -projectPath . -executeMethod OmbreDiBologna.Editor.ProvaBologna.DaRigaDiComando -prova &lt;nome&gt; -uscita &lt;file&gt;.
    /// Prove: fossato (tuffo dalle mura e nuoto verso la riva esterna), mulino, vasca, porta (dalla città, per il varco e il ponte
    /// della porta che guarda più a nord, fino alla barriera), torre (in cima all'Asinelli: osservazione, giro della telecamera e W
    /// premuto mentre Lucio è fermo, poi di nuovo dopo il giro), ciclo (Lucio fermo in Piazza Maggiore dalle 16:30 a notte fonda,
    /// col tempo accelerato: sole, lumi e nebbia).
    /// </summary>
    [InitializeOnLoad]
    public static class ProvaBologna
    {
        const string ChiaveProva = "OmbreDiBologna.Prova";
        const string ChiaveUscita = "OmbreDiBologna.Prova.Uscita";
        const string ChiaveFine = "OmbreDiBologna.Prova.Fine";
        const string ChiavePartenza = "OmbreDiBologna.Prova.Partenza";
        const string ChiaveAvanti = "OmbreDiBologna.Prova.Avanti";
        /// <summary>AvvioMissione porta Lucio alla partenza della missione nello Start: la prova lo sposta dopo.</summary>
        const float AttesaAvvio = 0.5f;
        /// <summary>Oltre il centro della porta, verso fuori: il varco è passato.</summary>
        const float OltreIlVarco = 4f;
        const float Passo = 0.1f;
        /// <summary>Lucio parte così dietro il punto di tuffo, girato verso il salto.</summary>
        const float DietroIlTuffo = 0.4f;
        const float DentroLaPorta = 12f;
        const string TorreProvata = "Torre degli Asinelli";
        /// <summary>Lucio parte così dentro l'angolo della terrazza opposto al pennone.</summary>
        const float DentroLAngolo = 0.8f;
        /// <summary>In batchmode i fotogrammi corrono a migliaia al secondo: il tempo di gioco avanza a passo fisso.</summary>
        const float PassoFotogramma = 1f / 60f;
        const string ProvaCiclo = "ciclo";
        /// <summary>Mezz'ora prima del tramonto di fine ottobre (giuliano), poi 30 minuti di gioco al secondo: alle 2 di notte in 19 s.</summary>
        const float OraProvaCiclo = 16.5f;
        const float AccelerazioneCiclo = 30f;

        sealed class Tasti
        {
            public float Da;
            public float A;
            public Key[] Premuti;
        }

        static readonly Dictionary<string, (float Durata, Tasti[] Programma)> Programmi = new()
        {
            ["fossato"] = (14f, new[] { Premi(0.5f, 0.7f, Key.Space), Premi(4f, 14f, Key.W) }),
            ["mulino"] = (6f, new[] { Premi(0.5f, 0.7f, Key.Space) }),
            ["vasca"] = (6f, new[] { Premi(0.5f, 0.7f, Key.Space) }),
            ["porta"] = (16f, new[] { Premi(0.5f, 16f, Key.W) }),
            ["torre"] = (11f, new[] { Premi(2f, 4f, Key.W), Premi(9.5f, 10.5f, Key.W) }),
            [ProvaCiclo] = (19f, Array.Empty<Tasti>()),
        };

        static float inizio = -1f;
        static float avvio = -1f;
        static bool vistoAcqua;
        static bool vistoGiro;
        static Keyboard tastiera;
        static float prossimaRiga;
        static readonly List<string> righe = new();

        static Tasti Premi(float da, float a, params Key[] tasti) => new() { Da = da, A = a, Premuti = tasti };

        static ProvaBologna()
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
                // Senza una cartella sua la prova scriverebbe nel salvataggio vero del giocatore.
                if (Valore(argomenti, PercorsiDati.ArgomentoCartella) == null)
                    throw new ArgumentException($"manca {PercorsiDati.ArgomentoCartella} <cartella>");
                if (!Programmi.ContainsKey(prova)) throw new ArgumentException($"prova \"{prova}\" sconosciuta: {string.Join(", ", Programmi.Keys)}");
                EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoScena, OpenSceneMode.Single);
                var (posizione, avanti, descrizione) = Partenza(prova);
                var lucio = Object.FindAnyObjectByType<ControlloreLucio>() ?? throw new InvalidOperationException("Lucio non c'è nella scena");
                lucio.transform.SetPositionAndRotation(posizione, Quaternion.LookRotation(avanti, Vector3.up));
                File.WriteAllText(uscita, $"prova {prova}: {descrizione}, partenza {F(posizione)}\n");
                SessionState.SetString(ChiaveProva, prova);
                SessionState.SetString(ChiaveUscita, uscita);
                SessionState.SetVector3(ChiavePartenza, posizione);
                SessionState.SetVector3(ChiaveAvanti, avanti);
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

        static (Vector3, Vector3, string) Partenza(string prova)
        {
            if (prova == "torre") return SullaTorre();
            if (prova == ProvaCiclo)
            {
                var lucio = Object.FindAnyObjectByType<ControlloreLucio>().transform;
                return (lucio.position, lucio.forward, "Piazza Maggiore");
            }
            if (prova == "porta")
            {
                var (mura, canali) = AltezzeBologna.Carica().Opere();
                var opere = OpereBologna.Calcola(StrumentiPianta.Costruisci(StrumentiPianta.Config()), StrumentiPianta.Config(), mura, canali);
                // La telecamera parte con imbardata zero e W spinge verso nord: si prova la porta che guarda più a nord.
                var porta = opere.Porte.Where(p => p.Tipo == TipoPorta.Porta).OrderByDescending(p => p.Avanti.y).First();
                var avanti = new Vector3(porta.Avanti.x, 0f, porta.Avanti.y);
                return (PezziOrientati.In3D(porta.Centro, 0.1f) - Vector3.forward * DentroLaPorta, Vector3.forward,
                    $"{porta.Nome}, centro {F(PezziOrientati.In3D(porta.Centro, 0f))}, verso fuori {F(avanti)}");
            }
            var prefisso = prova switch { "fossato" => "Tuffo nel fossato", "mulino" => "Tuffo dal mulino", _ => "Tuffo nel robbia" };
            var tuffo = Object.FindObjectsByType<PuntoTuffo>(FindObjectsSortMode.None).Where(t => t.name.StartsWith(prefisso, StringComparison.Ordinal))
                            .OrderBy(t => t.name, StringComparer.Ordinal).FirstOrDefault()
                        ?? throw new InvalidOperationException($"nessun punto \"{prefisso}\"");
            var dati = tuffo.Dati;
            var orizzontale = new Vector3(dati.Avanti.x, 0f, dati.Avanti.z).normalized;
            return (dati.Partenza - orizzontale * DietroIlTuffo, orizzontale, $"{tuffo.name}, bersaglio {F(dati.Bersaglio)}");
        }

        static (Vector3, Vector3, string) SullaTorre()
        {
            var torre = Object.FindObjectsByType<TorreOsservazione>(FindObjectsSortMode.None).FirstOrDefault(t => t.Cima.Nome == TorreProvata)
                        ?? throw new InvalidOperationException($"\"{TorreProvata}\" non è una torre di osservazione della scena");
            var cima = torre.Cima;
            var angolo = new Vector3(-(cima.Larghezza * 0.5f - DentroLAngolo), 0.05f, -(cima.Profondita * 0.5f - DentroLAngolo));
            return (torre.transform.TransformPoint(angolo), torre.transform.forward, $"{cima.Nome}, quota {cima.Quota:0.0}, raggio {cima.Raggio:0}");
        }

        static void Aggiorna()
        {
            if (!EditorApplication.isPlaying) return;
            var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            if (lucio == null) return;
            if (inizio < 0f)
            {
                Time.captureDeltaTime = PassoFotogramma;
                if (avvio < 0f) avvio = Time.time;
                if (Time.time - avvio < AttesaAvvio)
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    return;
                }
                Posa(lucio);
                inizio = Time.time;
                // Senza finestra a fuoco l'Input System scarterebbe gli eventi della tastiera finta.
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                tastiera = InputSystem.AddDevice<Keyboard>("Tastiera di prova");
                InputSystem.onBeforeUpdate += PremiTasti;
                if (SessionState.GetString(ChiaveProva, "") == ProvaCiclo && CicloGiornoNotte.Corrente is { } ciclo)
                {
                    ciclo.PortaAllOra(OraProvaCiclo);
                    ciclo.Accelerazione = AccelerazioneCiclo;
                }
            }
            var t = Time.time - inizio;
            var (durata, programma) = Programmi[SessionState.GetString(ChiaveProva, "")];
            var premuti = Premuti(programma, t);
            // In batchmode il player loop non gira da solo: ogni aggiornamento dell'Editor ne chiede un giro.
            EditorApplication.QueuePlayerLoopUpdate();
            FotoDaVicino.Scatta(SessionState.GetString(ChiaveProva, ""), t, lucio);
            vistoAcqua |= lucio.InAcqua;
            vistoGiro |= lucio.TryGetComponent<OsservatoreLucio>(out var giro) && giro.InCorso;
            if (t >= prossimaRiga)
            {
                prossimaRiga = t + Passo;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.0} pos {1} acqua {2} tuffo {3} salute {4:0} stato {5} tasti {6}{7}",
                    t, F(lucio.transform.position), lucio.InAcqua, lucio.InTuffo, lucio.SaluteAttuale, lucio.Stato, string.Join("+", premuti),
                    Osservazione(lucio) + Atmosfera()));
            }
            if (t < durata) return;
            righe.Add(Esito(SessionState.GetString(ChiaveProva, ""), lucio));
            File.AppendAllLines(SessionState.GetString(ChiaveUscita, ""), righe);
            EditorApplication.update -= Aggiorna;
            InputSystem.onBeforeUpdate -= PremiTasti;
            SessionState.EraseString(ChiaveProva);
            SessionState.SetBool(ChiaveFine, true);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
        }

        /// <summary>Lucio al punto della prova, con la telecamera a nord: W spinge sempre verso nord.</summary>
        static void Posa(ControlloreLucio lucio)
        {
            if (SessionState.GetString(ChiaveProva, "") == ProvaCiclo) return;
            var avanti = SessionState.GetVector3(ChiaveAvanti, Vector3.forward);
            lucio.PortaA(SessionState.GetVector3(ChiavePartenza, lucio.transform.position), Mathf.Atan2(avanti.x, avanti.z) * Mathf.Rad2Deg);
            var telecamera = Object.FindAnyObjectByType<TelecameraLucio>();
            if (telecamera != null) telecamera.Orienta(0f);
        }

        /// <summary>Tuffi: acqua vista e salute intera. Porta: varco passato verso nord. Torre: giro visto.</summary>
        static string Esito(string prova, ControlloreLucio lucio)
        {
            var salute = lucio.SaluteAttuale;
            var oltre = lucio.transform.position.z - SessionState.GetVector3(ChiavePartenza, Vector3.zero).z - DentroLaPorta;
            var riuscita = prova switch
            {
                "porta" => oltre >= OltreIlVarco,
                "torre" => vistoGiro,
                ProvaCiclo => true,
                _ => vistoAcqua && salute >= 100f,
            };
            return string.Format(CultureInfo.InvariantCulture, "ESITO {0}: {1}, acqua {2}, giro {3}, salute {4:0}, oltre la porta {5:0.0} m",
                riuscita ? "ok" : "no", prova, vistoAcqua, vistoGiro, salute, oltre);
        }

        static string Osservazione(ControlloreLucio lucio)
        {
            var mappa = Object.FindAnyObjectByType<MappaCitta>();
            if (mappa == null || !lucio.TryGetComponent<OsservatoreLucio>(out var osservatore)) return "";
            return string.Format(CultureInfo.InvariantCulture, " osserva {0} fermo {1} telecamera {2:0.0} m imbardata {3:0} scoperti {4}",
                osservatore.InCorso, lucio.Fermo, lucio.Telecamera.Distanza, Object.FindAnyObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>()
                    .HorizontalAxis.Value, mappa.Scoperte.Punti.Count);
        }

        static string Atmosfera()
        {
            var ciclo = CicloGiornoNotte.Corrente;
            if (ciclo == null || SessionState.GetString(ChiaveProva, "") != ProvaCiclo) return "";
            var stato = ciclo.Stato;
            var accese = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled && l.type == LightType.Point);
            return string.Format(CultureInfo.InvariantCulture, " ora {0:0.00} sole {1:0.0}° luce {2:0.00} luna {3:0.00} lumi {4:0.00} nebbia {5:0.0000} " +
                "notte {6:0.00} punti accesi {7} nebbia scena {8:0.0000}", ciclo.Ora, ciclo.Sole.Elevazione, stato.IntensitaSole, stato.IntensitaLuna,
                stato.LuciNotturne, stato.DensitaNebbia, stato.PesoNotte, accese, RenderSettings.fogDensity);
        }

        static Key[] Premuti(Tasti[] programma, float t) => programma.Where(p => t >= p.Da && t < p.A).SelectMany(p => p.Premuti).ToArray();

        /// <summary>
        /// I tasti del programma entrano nell'aggiornamento dell'Input System del gioco: l'Editor ha buffer suoi, e uno stato
        /// cambiato dal suo aggiornamento il gioco non lo vede.
        /// </summary>
        static void PremiTasti()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic || tastiera == null) return;
            var (_, programma) = Programmi[SessionState.GetString(ChiaveProva, "")];
            InputSystem.QueueStateEvent(tastiera, new KeyboardState(Premuti(programma, Time.time - inizio)));
        }

        static string F(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00}, {2:0.00})", v.x, v.y, v.z);
    }
}
