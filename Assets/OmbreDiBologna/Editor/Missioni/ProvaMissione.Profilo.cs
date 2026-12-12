using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La prova profilo dell'8.1 (<c>-prova profilo</c>): apre la missione chiesta con <c>-missione &lt;id&gt;</c> (o il menu
    /// con <c>-missione menu</c>), aspetta il caricamento, poi per <see cref="ConfigProfilo.DurataSecondi"/> secondi gira la
    /// telecamera come la misura Web e scrive un TSV: una riga per secondo con fps, millisecondi del fotogramma, tempi CPU e
    /// GPU di FrameTimingManager (o <c>nd</c>), e i contatori di rendering e memoria. In fondo la riga ESITO con medie e
    /// massimi, che è <c>no</c> se draw call e triangoli non si sono letti (contatori a zero).
    /// <para>In batchmode non c'è una Game view e la telecamera non disegna da sola: la prova la fa rendere in una
    /// RenderTexture (con il pannello dell'HUD, come le foto) alle dimensioni di <see cref="ConfigProfilo"/> o a quelle di
    /// <c>-larghezza</c>/<c>-altezza</c>, così draw call, SetPass, batch, triangoli e ombre sono quelli veri. Se
    /// FrameTimingManager non dà i tempi GPU si prova il contatore «GPU Frame Time» e, se nemmeno quello c'è, si misura con
    /// una lettura sincrona di un pixel cronometrata (<c>gpuSyncMs</c>, dichiarata come stima). FrameTimingManager vuole le
    /// statistiche dei tempi accese nelle impostazioni del giocatore: la prova le accende da sé
    /// (<c>PlayerSettings.enableFrameTimingStats</c>) e lo scrive nel file.</para>
    /// </summary>
    public static partial class ProvaMissione
    {
        const string ProfiloCaso = "profilo";
        const string PercorsoMenu = "Assets/OmbreDiBologna/Scene/MenuPrincipale.unity";
        /// <summary>La missione della prova sopravvive al ricaricamento del dominio del Play, come il nome della prova.</summary>
        const string ChiaveMissioneProfilo = "OmbreDiBologna.ProvaMissione.Profilo.Missione";
        const string ChiaveLarghezzaProfilo = "OmbreDiBologna.ProvaMissione.Profilo.Larghezza";
        const string ChiaveAltezzaProfilo = "OmbreDiBologna.ProvaMissione.Profilo.Altezza";
        const string ArgomentoLarghezza = "-larghezza";
        const string ArgomentoAltezza = "-altezza";
        const string ChiaveLivelloQualita = "OmbreDiBologna.ProvaMissione.Profilo.LivelloQualita";
        const string ChiaveNomeQualita = "OmbreDiBologna.ProvaMissione.Profilo.NomeQualita";
        const string ChiaveNomePipeline = "OmbreDiBologna.ProvaMissione.Profilo.NomePipeline";
        const string PercorsoQualita = "ProjectSettings/QualitySettings.asset";
        /// <summary>FrameTimingManager tiene gli ultimi tempi: si leggono i più recenti di questa coda.</summary>
        const int TempiLetti = 4;

        static readonly FrameTiming[] tempiFrame = new FrameTiming[TempiLetti];

        static ConfigProfilo configProfilo;
        static ProfiloFotogrammi profilo;
        static LettoreContatori profiloLettore;
        static TelecameraLucio profiloTelecamera;
        static bool profiloInCorso;
        static float profiloAttesa;
        static int profiloRighe;
        static string profiloUscita;
        static string profiloMissione;
        static int profiloLarghezza;
        static int profiloAltezza;
        static int livelloQualita;
        static int livelloQualitaPrima = -1;
        static string nomeQualita = QualitaProfilo.SenzaNome;
        static string nomePipeline = "Built-in";
        static RenderTexture schermoProfilo;
        static RenderTexture schermoHudProfilo;
        static PanelSettings pannelloProfilo;
        static Texture2D pixelProfilo;
        static readonly System.Diagnostics.Stopwatch orologioGpu = new();

        /// <summary>La missione chiesta dalla riga di comando: un id, il menu, o null per la prima missione.</summary>
        static string MissioneDelProfilo(string[] argomenti)
        {
            foreach (var argomento in argomenti)
                if (argomento.StartsWith(AvvioMissione.ArgomentoMissione + ":", StringComparison.Ordinal))
                    return argomento[(AvvioMissione.ArgomentoMissione.Length + 1)..];
            return Valore(argomenti, AvvioMissione.ArgomentoMissione);
        }

        /// <summary>Il percorso della scena da aprire per la prova: il menu o Bologna 1506.</summary>
        static string ScenaDelProfilo() =>
            profiloMissione == MisuraRichiesta.IdMenu ? PercorsoMenu : CostruttoreBologna.PercorsoScena;

        /// <summary>La larghezza e l'altezza della RenderTexture: quelle di ConfigProfilo, o quelle chieste con -larghezza e -altezza.</summary>
        static void RisoluzioneDelProfilo(string[] argomenti, out int larghezza, out int altezza)
        {
            larghezza = configProfilo.LarghezzaRendering;
            altezza = configProfilo.AltezzaRendering;
            larghezza = Intero(argomenti, ArgomentoLarghezza, larghezza);
            altezza = Intero(argomenti, ArgomentoAltezza, altezza);
        }

        static int Intero(string[] argomenti, string nome, int predefinito)
        {
            var testo = Valore(argomenti, nome);
            return int.TryParse(testo, out var valore) && valore > 0 ? valore : predefinito;
        }

        /// <summary>
        /// Prepara la prova: cartella dati temporanea (mai la partita vera), statistiche dei tempi accese, scena aperta e
        /// Play. Il primo aggiornamento di <see cref="AggiornaProfilo"/> aspetta che la scena sia pronta.
        /// </summary>
        static void AvviaProfilo(string[] argomenti, string uscita)
        {
            configProfilo = AssetGenerati.Configurazione<ConfigProfilo>("ConfigProfilo");
            PreparaQualita(argomenti);
            profiloMissione = MissioneDelProfilo(argomenti);
            RisoluzioneDelProfilo(argomenti, out profiloLarghezza, out profiloAltezza);
            profiloUscita = uscita;
            profilo = new ProfiloFotogrammi();
            profiloLettore = null;
            profiloTelecamera = null;
            profiloInCorso = false;
            profiloAttesa = 0f;
            profiloRighe = 0;
            resocontoScritto = false;
            schermoProfilo = null;
            schermoHudProfilo = null;
            pannelloProfilo = null;
            pixelProfilo = null;
            PercorsiDati.Cartella = Path.Combine(Path.GetTempPath(), "ombre-prove-profilo");
            Directory.CreateDirectory(PercorsiDati.Cartella);
            EliminaSalvataggio();
            // GPU e CPU dei fotogrammi: senza questa impostazione FrameTimingManager non dà niente (e la riga dice nd).
            if (!PlayerSettings.enableFrameTimingStats)
            {
                PlayerSettings.enableFrameTimingStats = true;
                Debug.Log("prova profilo: accese le statistiche dei tempi (Frame Timing Stats) nelle impostazioni del giocatore");
            }
            EditorSceneManager.OpenScene(ScenaDelProfilo(), OpenSceneMode.Single);
            var cartella = Path.GetDirectoryName(uscita);
            if (!string.IsNullOrEmpty(cartella)) Directory.CreateDirectory(cartella);
            File.WriteAllText(uscita,
                $"prova profilo: {(profiloMissione == MisuraRichiesta.IdMenu ? "menu" : profiloMissione ?? "prima missione")} " +
                $"per {configProfilo.DurataSecondi:0} s, risoluzione {profiloLarghezza}x{profiloAltezza} (RenderTexture), " +
                $"telecamera che gira di {configProfilo.GradiAlSecondo:0} gradi al secondo; " +
                $"qualita {RigaQualita()}; " +
                $"tempi da FrameTimingManager (Frame Timing Stats {(PlayerSettings.enableFrameTimingStats ? "acceso" : "spento")}), " +
                "poi dal contatore GPU Frame Time, e gpuSyncMs è una stima con lettura sincrona di un pixel\n" +
                ProfiloFotogrammi.IntestazioneTsv + "\n");
            SessionState.SetInt(ChiaveFase, 1);
            SessionState.SetBool(ChiaveRiavviato, false);
            SessionState.SetString(ChiaveMissioneProfilo, profiloMissione ?? "");
            SessionState.SetInt(ChiaveLarghezzaProfilo, profiloLarghezza);
            SessionState.SetInt(ChiaveAltezzaProfilo, profiloAltezza);
            SessionState.SetString(ChiaveProva, ProfiloCaso);
            SessionState.SetString(ChiaveUscita, uscita);
            EditorApplication.isPlaying = true;
        }

        /// <summary>
        /// Sceglie il livello di qualità della prova: quello della piattaforma WebGL, letto dalle impostazioni per
        /// piattaforma, o quello chiesto con <c>-qualita &lt;nome&gt;</c>. Il livello si applica entrando in Play mode, così
        /// il progetto non resta cambiato; qui se ne ricavano nome e pipeline anche per la prima riga del TSV.
        /// </summary>
        static void PreparaQualita(string[] argomenti)
        {
            var asset = File.Exists(PercorsoQualita) ? File.ReadAllText(PercorsoQualita) : null;
            var richiesto = Valore(argomenti, QualitaProfilo.ArgomentoQualita);
            var livello = QualitaProfilo.Scegli(asset, QualitaProfilo.PiattaformaWeb, richiesto);
            if (livello < 0)
            {
                livello = QualitySettings.GetQualityLevel();
                Debug.LogWarning($"prova profilo: livello di qualita «{(string.IsNullOrWhiteSpace(richiesto) ? QualitaProfilo.PiattaformaWeb : richiesto)}» " +
                                 $"non trovato in {PercorsoQualita}, resta «{NomeDelLivello(livello, asset)}»");
            }
            livelloQualita = livello;
            nomeQualita = NomeDelLivello(livello, asset);
            nomePipeline = NomePipelineDelLivello(livello, asset);
            SessionState.SetInt(ChiaveLivelloQualita, livelloQualita);
            SessionState.SetString(ChiaveNomeQualita, nomeQualita);
            SessionState.SetString(ChiaveNomePipeline, nomePipeline);
        }

        /// <summary>Il nome di un livello, dal progetto se c'è, se no dall'asset delle impostazioni.</summary>
        static string NomeDelLivello(int livello, string asset) =>
            livello >= 0 && livello < QualitySettings.names.Length
                ? QualitySettings.names[livello]
                : QualitaProfilo.NomeDi(asset, livello);

        /// <summary>L'asset di pipeline di un livello, dal guid delle impostazioni, o «Built-in».</summary>
        static string NomePipelineDelLivello(int livello, string asset)
        {
            var guid = QualitaProfilo.GuidPipelineDi(asset, livello);
            if (string.IsNullOrEmpty(guid)) return "Built-in";
            var percorso = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(percorso) ? "Built-in" : Path.GetFileNameWithoutExtension(percorso);
        }

        /// <summary>Il livello della prova con il suo indice e l'asset di pipeline, per la prima riga del TSV.</summary>
        static string RigaQualita() =>
            $"{nomeQualita} (livello {livelloQualita} di {QualitySettings.names.Length}), pipeline {nomePipeline}";

        /// <summary>Entrando in Play porta la qualità al livello della prova: così si misura la pipeline del browser.</summary>
        static void ApplicaQualita()
        {
            livelloQualitaPrima = QualitySettings.GetQualityLevel();
            if (livelloQualita < 0 || livelloQualita == livelloQualitaPrima) return;
            QualitySettings.SetQualityLevel(livelloQualita, true);
            Debug.Log($"prova profilo: livello di qualita «{nomeQualita}» (era «{QualitySettings.names[livelloQualitaPrima]}»), " +
                      $"pipeline {nomePipeline}");
        }

        /// <summary>Rimette il livello di qualità che c'era prima della prova.</summary>
        static void RipristinaQualita()
        {
            if (livelloQualitaPrima < 0 || livelloQualitaPrima >= QualitySettings.names.Length) return;
            if (livelloQualitaPrima == QualitySettings.GetQualityLevel()) return;
            QualitySettings.SetQualityLevel(livelloQualitaPrima, true);
            Debug.Log($"prova profilo: rimesso il livello di qualita «{QualitySettings.names[livelloQualitaPrima]}»");
        }

        /// <summary>La scena è pronta quando c'è il gestore della missione, o il menu.</summary>
        static bool ScenaPronta() =>
            profiloMissione == MisuraRichiesta.IdMenu
                ? Object.FindAnyObjectByType<MenuPrincipale>() != null
                : Object.FindAnyObjectByType<GestoreMissione>() != null;

        /// <summary>Un aggiornamento della prova: aspetta la scena, gira la telecamera, legge i contatori e scrive la riga del secondo.</summary>
        static void AggiornaProfilo()
        {
            // Entrando in Play il dominio si ricarica e i campi statici spariscono: si rileggono da SessionState.
            if (profilo == null || configProfilo == null) RiprendiProfilo();
            EditorApplication.QueuePlayerLoopUpdate();
            var delta = Time.unscaledDeltaTime;
            if (delta <= 0f) return;
            if (!profiloInCorso)
            {
                if (!ScenaPronta())
                {
                    profiloAttesa = 0f;
                    return;
                }
                profiloAttesa += delta;
                if (profiloAttesa < configProfilo.AttesaCaricamento) return;
                PreparaRendering();
                profiloInCorso = true;
                profiloAttesa = 0f;
                return;
            }
            GiraTelecamera(delta);
            LeggiFrameTiming(out var cpuMs, out var gpuMs);
            var gpuSyncMs = double.NaN;
            if (!Numero.Valido(gpuMs))
            {
                gpuMs = TempoGpuDalContatore();
                // Nessun tempo GPU da Unity: resta la stima che aspetta il disegno con una lettura sincrona di un pixel.
                if (!Numero.Valido(gpuMs)) gpuSyncMs = MisuraGpuSincrona();
            }
            profilo.Aggiungi(delta, cpuMs, gpuMs, ContatoriDelFotogramma(), gpuSyncMs);
            ForseScriviResoconto();
            if (!profilo.SecondoCompleto) return;
            profiloRighe++;
            File.AppendAllText(profiloUscita, profilo.RigaSecondo(profiloRighe) + "\n");
            profilo.SvuotaSecondo();
            if (profilo.SecondiTotali + 0.0001 < configProfilo.DurataSecondi) return;
            ConcludiProfilo();
        }

        static void RiprendiProfilo()
        {
            configProfilo = AssetGenerati.Configurazione<ConfigProfilo>("ConfigProfilo");
            profilo = new ProfiloFotogrammi();
            profiloUscita = SessionState.GetString(ChiaveUscita, "");
            var missione = SessionState.GetString(ChiaveMissioneProfilo, "");
            profiloMissione = string.IsNullOrEmpty(missione) ? null : missione;
            profiloLarghezza = SessionState.GetInt(ChiaveLarghezzaProfilo, configProfilo.LarghezzaRendering);
            profiloAltezza = SessionState.GetInt(ChiaveAltezzaProfilo, configProfilo.AltezzaRendering);
            livelloQualita = SessionState.GetInt(ChiaveLivelloQualita, QualitySettings.GetQualityLevel());
            nomeQualita = SessionState.GetString(ChiaveNomeQualita, QualitaProfilo.SenzaNome);
            nomePipeline = SessionState.GetString(ChiaveNomePipeline, "Built-in");
            livelloQualitaPrima = -1;
            profiloInCorso = false;
            profiloAttesa = 0f;
            profiloRighe = 0;
            resocontoScritto = false;
            profiloLettore = null;
            profiloTelecamera = null;
            schermoProfilo = null;
            schermoHudProfilo = null;
            pannelloProfilo = null;
            pixelProfilo = null;
        }

        /// <summary>
        /// In batchmode non c'è la Game view e la telecamera non disegna da sola: le si dà una RenderTexture, come fanno le
        /// foto, e il pannello dell'HUD rende nella sua. Così i contatori di rendering sono quelli di un fotogramma vero.
        /// </summary>
        static void PreparaRendering()
        {
            ApplicaQualita();
            ChiudiRendering();
            var camera = Camera.main;
            if (camera == null)
            {
                Debug.LogWarning("prova profilo: nessuna Camera.main, i contatori di rendering resteranno a zero");
                return;
            }
            schermoProfilo = new RenderTexture(profiloLarghezza, profiloAltezza, 24, RenderTextureFormat.ARGB32)
            {
                name = "Profilo 8.1, gioco",
            };
            schermoProfilo.Create();
            camera.targetTexture = schermoProfilo;
            pixelProfilo = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Profilo 8.1, pixel" };
            var documento = Object.FindAnyObjectByType<HudLucio>()?.GetComponent<UIDocument>() ??
                            Object.FindAnyObjectByType<UIDocument>();
            if (documento == null || documento.panelSettings == null) return;
            pannelloProfilo = documento.panelSettings;
            schermoHudProfilo = new RenderTexture(profiloLarghezza, profiloAltezza, 24, RenderTextureFormat.ARGB32)
            {
                name = "Profilo 8.1, HUD",
            };
            schermoHudProfilo.Create();
            pannelloProfilo.clearColor = true;
            pannelloProfilo.colorClearValue = new Color(0f, 0f, 0f, 0f);
            pannelloProfilo.targetTexture = schermoHudProfilo;
        }

        static void ChiudiRendering()
        {
            var camera = Camera.main;
            if (camera != null) camera.targetTexture = null;
            if (pannelloProfilo != null) pannelloProfilo.targetTexture = null;
            if (schermoProfilo != null)
            {
                schermoProfilo.Release();
                Object.Destroy(schermoProfilo);
                schermoProfilo = null;
            }
            if (schermoHudProfilo != null)
            {
                schermoHudProfilo.Release();
                Object.Destroy(schermoHudProfilo);
                schermoHudProfilo = null;
            }
            if (pixelProfilo != null)
            {
                Object.Destroy(pixelProfilo);
                pixelProfilo = null;
            }
            pannelloProfilo = null;
        }

        /// <summary>Il tempo GPU dal contatore «GPU Frame Time», NaN se non c'è.</summary>
        static double TempoGpuDalContatore()
        {
            if (profiloLettore == null || !profiloLettore.HaTempoGpu) return double.NaN;
            return profiloLettore.TempoGpuMs;
        }

        /// <summary>
        /// La stima del tempo GPU: si aspetta che la scheda abbia finito il fotogramma già disegnato nella RenderTexture,
        /// leggendo un pixel in modo sincrono, e si cronometra l'attesa. Non è un tempo GPU vero: è quanto si aspetta in più.
        /// </summary>
        static double MisuraGpuSincrona()
        {
            if (schermoProfilo == null || pixelProfilo == null) return double.NaN;
            RenderTexture.active = schermoProfilo;
            GL.Flush();
            orologioGpu.Restart();
            pixelProfilo.ReadPixels(new Rect(0f, 0f, 1f, 1f), 0, 0);
            orologioGpu.Stop();
            RenderTexture.active = null;
            return orologioGpu.Elapsed.TotalMilliseconds;
        }

        static void GiraTelecamera(float delta)
        {
            if (profiloMissione == MisuraRichiesta.IdMenu) return;
            profiloTelecamera ??= Object.FindAnyObjectByType<TelecameraLucio>();
            if (profiloTelecamera == null) return;
            profiloTelecamera.Orienta(profiloTelecamera.Imbardata + configProfilo.GradiAlSecondo * delta);
        }

        /// <summary>I contatori del fotogramma; il lettore nasce al primo fotogramma e vive quanto la prova.</summary>
        static double[] ContatoriDelFotogramma()
        {
            if (profiloLettore == null)
            {
                var oggetto = new GameObject("Lettore contatori della prova");
                Object.DontDestroyOnLoad(oggetto);
                profiloLettore = oggetto.AddComponent<LettoreContatori>();
            }
            return profiloLettore.Misure();
        }

        /// <summary>I tempi CPU e GPU dei fotogrammi da FrameTimingManager; NaN quando non li dà (Editor senza GPU o statistiche spente).</summary>
        static void LeggiFrameTiming(out double cpuMs, out double gpuMs)
        {
            cpuMs = double.NaN;
            gpuMs = double.NaN;
            if (!FrameTimingManager.IsFeatureEnabled()) return;
            FrameTimingManager.CaptureFrameTimings();
            var letti = FrameTimingManager.GetLatestTimings(TempiLetti, tempiFrame);
            if (letti == 0) return;
            var tempo = tempiFrame[0];
            if (tempo.cpuFrameTime > 0.0) cpuMs = tempo.cpuFrameTime;
            if (tempo.gpuFrameTime > 0.0) gpuMs = tempo.gpuFrameTime;
        }

        /// <summary>La riga ESITO con medie e massimi; il TSV resta nel file indicato da -uscita.</summary>
        static void ConcludiProfilo()
        {
            ChiudiRendering();
            var attese = Mathf.Max(1, Mathf.FloorToInt(configProfilo.DurataSecondi) - 1);
            var drawCalls = profilo.MassimoContatore(ContatoreProfilo.DrawCalls);
            var triangoli = profilo.MassimoContatore(ContatoreProfilo.Triangoli);
            // Se draw call e triangoli non si sono letti la telecamera non ha disegnato: i numeri non dicono niente.
            var rendering = Numero.Valido(drawCalls) && drawCalls > 0 && Numero.Valido(triangoli) && triangoli > 0;
            var ok = profiloRighe >= attese && rendering;
            var motivo = "";
            if (!rendering) motivo = $"; contatori non letti: dc={Numero.Testo(drawCalls, 0)} triK={Numero.Testo(triangoli / 1000.0, 1)}";
            else if (profiloRighe < attese) motivo = $"; attese almeno {attese} righe";
            var messaggio = $"{profiloMissione ?? "prima missione"} a {profiloLarghezza}x{profiloAltezza} in {profiloRighe} righe; " +
                            profilo.Riepilogo() + motivo;
            RipristinaQualita();
            Concludi(ok, messaggio.Replace('\n', ' '));
        }
    }
}
