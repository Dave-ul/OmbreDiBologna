using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La vetrina fotografica delle figure del 9.4 (passo A, senza cavalli): ogni ruolo davanti e dietro, i busti,
    /// la fila di 24 popolani, i tre LOD affiancati e alla loro distanza, Lucio a 40 m fra dieci popolani.
    /// Per ogni foto controlla coi numeri che la figura sia in piedi, intera nell'inquadratura e rivolta
    /// alla telecamera (non si guarda l'immagine). Scrive un TSV con triangoli per LOD, vertici, ossa, MB e "fuori".
    /// </summary>
    public static class VetrinaFigure
    {
        const string CartellaFoto = "/tmp/claude-1000/figure";

        static readonly RuoloFigura[] RuoliFolla =
        {
            RuoloFigura.Popolano, RuoloFigura.Popolana, RuoloFigura.Anziano, RuoloFigura.Anziana,
            RuoloFigura.MestiereMercato, RuoloFigura.MestiereCanali, RuoloFigura.Demolitore, RuoloFigura.Serva,
            RuoloFigura.Compagnia, RuoloFigura.UomoPagato,
        };

        static ConfigFigure figura;
        static string[] soloRuoli;

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var foto = Valore(argomenti, "-foto") ?? CartellaFoto;
                var uscita = Valore(argomenti, "-uscita") ?? Path.Combine(foto, "figure.tsv");
                Debug.Log(Vetrina(foto, uscita, Valore(argomenti, "-ruoli")));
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

        public static string Vetrina(string cartella, string uscita) => Vetrina(cartella, uscita, null);

        /// <summary>Vetrina completa, oppure solo le foto dei ruoli elencati ("Lucio,Nerina") per le prove veloci.</summary>
        public static string Vetrina(string cartella, string uscita, string ruoli)
        {
            soloRuoli = string.IsNullOrEmpty(ruoli)
                ? null
                : ruoli.Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(r => r.Trim()).Where(r => r.Length > 0).ToArray();
            figura = CostruttoreFigure.Config();
            var contesto = new ContestoVetrina
            {
                Config = AssetGenerati.Configurazione<ConfigEsterni>("ConfigEsterni"),
                Atmosfera = AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera"),
                Stile = TextureMateriali.Configura(),
                Pianta = AssetGenerati.Configurazione<ConfigPianta>("ConfigPianta"),
                Clip = new Dictionary<string, AnimationClip>(),
            };
            Directory.CreateDirectory(cartella);
            var controlli = new List<string>();
            var fallimenti = new List<string>();
            FotoRuoli(contesto, cartella, controlli, fallimenti);
            if (soloRuoli != null)
            {
                var breve = fallimenti.Count == 0 ? "ESITO ok" : "ESITO no: " + string.Join("; ", fallimenti);
                var righe = new StringBuilder();
                foreach (var riga in controlli) righe.Append("# ").Append(riga).Append('\n');
                righe.Append('\n').Append(breve).Append('\n');
                File.WriteAllText(uscita, righe.ToString(), new UTF8Encoding(false));
                return $"Vetrina figure (solo {ruoli}): {controlli.Count} controlli; {breve}.";
            }
            FotoBusti(contesto, cartella, controlli, fallimenti);
            FotoPopolani(contesto, cartella, controlli, fallimenti);
            FotoLodAffiancati(contesto, cartella, controlli, fallimenti);
            FotoLodDistanza(contesto, cartella, controlli, fallimenti);
            FotoLucio40m(contesto, cartella, controlli, fallimenti);
            var bilancio = Bilancio(out var fuori);
            if (fuori > 0) fallimenti.Add($"{fuori} figure fuori dal tetto");
            var finale = fallimenti.Count == 0 ? "ESITO ok" : "ESITO no: " + string.Join("; ", fallimenti);
            var testo = new StringBuilder();
            testo.Append(bilancio);
            testo.Append("\n# Controlli numerici delle foto\n");
            foreach (var riga in controlli) testo.Append("# ").Append(riga).Append('\n');
            testo.Append('\n').Append(finale).Append('\n');
            var cartellaUscita = Path.GetDirectoryName(Path.GetFullPath(uscita));
            if (!string.IsNullOrEmpty(cartellaUscita)) Directory.CreateDirectory(cartellaUscita);
            File.WriteAllText(uscita, testo.ToString(), new UTF8Encoding(false));
            return $"Vetrina figure: {controlli.Count} controlli, {fallimenti.Count} fallimenti, {fuori} fuori tetto; {finale}.";
        }

        // ---------- scena e luce (come VetrinaEsterni) ----------

        static float Aspetto(ConfigEsterni config) => config.LarghezzaFoto / (float)config.AltezzaFoto;

        static void NuovaScena(ContestoVetrina contesto)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            contesto.Sole = new GameObject("Sole").AddComponent<Light>();
            contesto.Sole.type = LightType.Directional;
            contesto.Sole.shadows = LightShadows.Soft;
            RenderSettings.sun = contesto.Sole;
            contesto.Riempi = new GameObject("Riempi").AddComponent<Light>();
            contesto.Riempi.type = LightType.Directional;
            contesto.Riempi.shadows = LightShadows.None;
            contesto.Riempi.color = contesto.Config.ColoreLuceRiempi;
            contesto.Riempi.transform.rotation = Quaternion.Euler(22f, 28f, 0f);
            var oggetto = new GameObject("Telecamera");
            contesto.Telecamera = oggetto.AddComponent<Camera>();
            oggetto.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            contesto.Telecamera.fieldOfView = contesto.Config.CampoVisivo;
            contesto.Telecamera.aspect = Aspetto(contesto.Config);
            contesto.Telecamera.farClipPlane = contesto.Config.LontanoTelecamera;
            contesto.Telecamera.clearFlags = CameraClearFlags.Skybox;
            ApplicaOra(contesto, contesto.Config.OraVetrina);
        }

        static void ApplicaOra(ContestoVetrina contesto, float ora)
        {
            var config = contesto.Atmosfera;
            var data = Missioni.Di(1).Data;
            var sole = PosizioneSole.Calcola(CalendarioSolare.GiornoDellAnno(data), ora,
                (float)contesto.Pianta.OrigineLatitudine, config.ObliquitaEclittica);
            var stato = CalcoloAtmosfera.Calcola(sole, ora, CalendarioSolare.StagioneDi(data), config);
            contesto.Sole.transform.rotation = Quaternion.LookRotation(-sole.Direzione);
            contesto.Sole.intensity = stato.IntensitaSole;
            contesto.IntensitaSoleBase = stato.IntensitaSole;
            contesto.Sole.color = stato.ColoreSole;
            contesto.Sole.enabled = stato.IntensitaSole > 0f;
            var luce = contesto.Config.ColoreLuceRiempi;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(stato.AmbienteCielo, luce, 0.25f);
            RenderSettings.ambientEquatorColor = Color.Lerp(stato.AmbienteOrizzonte, luce, 0.25f);
            RenderSettings.ambientGroundColor = Color.Lerp(stato.AmbienteSuolo, luce, 0.15f);
            contesto.Riempi.intensity = contesto.Config.IntensitaLuceRiempi * Mathf.Clamp01(sole.Elevazione / 12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = stato.DensitaNebbia;
            RenderSettings.fogColor = stato.ColoreNebbia;
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>
        /// Luce a tre quarti davanti alla telecamera: ruota il sole con l'inquadratura così anche le foto da
        /// dietro non restano in controluce, e abbassa l'intensità per non bruciare il bianco papale.
        /// </summary>
        static void OrientaLuce(ContestoVetrina contesto)
        {
            var avanti = contesto.Telecamera.transform.forward;
            var orizzontale = new Vector3(avanti.x, 0f, avanti.z);
            if (orizzontale.sqrMagnitude < 1e-6f) orizzontale = Vector3.forward;
            orizzontale.Normalize();
            var lato = figura.LuceVetrinaLato > 0f ? figura.LuceVetrinaLato : 35f;
            var altezza = figura.LuceVetrinaAltezza > 0f ? figura.LuceVetrinaAltezza : 38f;
            var daCamera = Quaternion.AngleAxis(lato, Vector3.up) * orizzontale;
            var direzione = (daCamera + Vector3.down * Mathf.Tan(altezza * Mathf.Deg2Rad)).normalized;
            contesto.Sole.transform.rotation = Quaternion.LookRotation(direzione, Vector3.up);
            if (contesto.Sole.enabled)
            {
                var fattore = figura.LuceVetrinaIntensita > 0f ? figura.LuceVetrinaIntensita : 0.85f;
                var baseIntensita = contesto.IntensitaSoleBase > 0f ? contesto.IntensitaSoleBase : contesto.Sole.intensity;
                contesto.Sole.intensity = baseIntensita * fattore;
            }
            if (contesto.Riempi != null)
                contesto.Riempi.transform.rotation = Quaternion.LookRotation(direzione, Vector3.up);
        }

        // ---------- numeri della figura ----------

        /// <summary>Ingombro della figura dal LOD0 nel mondo (le mesh sono nello spazio del figlio "Corpo").</summary>
        static Bounds IngombroFigura(GameObject figuraOggetto)
        {
            var smr = figuraOggetto.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "LOD0");
            var corpo = figuraOggetto.transform.Find("Corpo");
            var mesh = smr.sharedMesh;
            var m = corpo.localToWorldMatrix;
            var vertici = mesh.vertices;
            var b = new Bounds(m.MultiplyPoint3x4(vertici[0]), Vector3.zero);
            for (var i = 1; i < vertici.Length; i++) b.Encapsulate(m.MultiplyPoint3x4(vertici[i]));
            return b;
        }

        static Transform Osso(GameObject figuraOggetto, string nome) =>
            figuraOggetto.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == nome);

        /// <summary>Controlla in piedi, altezza, sguardo in avanti, dentro l'inquadratura e rivolto alla telecamera.</summary>
        static void Controlla(string foto, GameObject figuraOggetto, DescrizioneFigura descrizione, Camera camera,
            bool fronte, List<string> controlli, List<string> fallimenti)
        {
            var b = IngombroFigura(figuraOggetto);
            var vista = string.Empty;
            var dentro = true;
            float minX = 1f, minY = 1f, maxX = 0f, maxY = 0f;
            for (var i = 0; i < 8; i++)
            {
                var angolo = b.center + Vector3.Scale(b.extents, new Vector3(
                    (i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                var v = camera.WorldToViewportPoint(angolo);
                if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) dentro = false;
                minX = Mathf.Min(minX, v.x); minY = Mathf.Min(minY, v.y);
                maxX = Mathf.Max(maxX, v.x); maxY = Mathf.Max(maxY, v.y);
            }
            vista = $"{minX:0.00},{minY:0.00}-{maxX:0.00},{maxY:0.00}";
            var piedi = Mathf.Abs(b.min.y) <= 0.02f;
            var altezzaOk = Mathf.Abs(b.size.y - descrizione.Altezza) <= 0.025f;
            var testa = Osso(figuraOggetto, "Head");
            var bacino = Osso(figuraOggetto, "pelvis");
            var dritta = testa != null && bacino != null && testa.position.y > bacino.position.y + 0.4f;
            var avampiede = Osso(figuraOggetto, "ball_l");
            var piede = Osso(figuraOggetto, "foot_l");
            var avanti = avampiede != null && piede != null && avampiede.position.z > piede.position.z + 0.01f;
            var versoCamera = camera.transform.position - b.center;
            var rivolto = Vector3.Dot(Vector3.forward, versoCamera.normalized);
            var fronteOk = fronte ? rivolto > 0.8f : rivolto < -0.8f;
            var ok = dentro && piedi && altezzaOk && dritta && avanti && fronteOk;
            var riga = $"{foto}: {(ok ? "ok" : "NO")} dentro={dentro}({vista}) piedi={b.min.y:0.000} " +
                       $"altezza={b.size.y:0.000}/{descrizione.Altezza:0.000} dritta={dritta} avanti={avanti} " +
                       $"rivolta={(fronte ? "fronte" : "dietro")}:{rivolto:0.00}";
            controlli.Add(riga);
            if (!ok) fallimenti.Add(riga);
        }

        // ---------- foto ----------

        static void FotoRuoli(ContestoVetrina contesto, string cartella, List<string> controlli, List<string> fallimenti)
        {
            NuovaScena(contesto);
            VetrinaScena.CreaSuolo(contesto, 24f);
            foreach (var ruolo in Enum.GetValues(typeof(RuoloFigura)).Cast<RuoloFigura>())
            {
                if (soloRuoli != null && !soloRuoli.Contains(ruolo.ToString())) continue;
                var descrizione = SceltaFigura.Di(ruolo, 0, figura);
                var oggetto = CostruttoreFigure.Istanzia(ruolo, 0);
                foreach (var fronte in new[] { true, false })
                {
                    var nome = $"ruolo-{ruolo}-{(fronte ? "fronte" : "dietro")}";
                    var confini = IngombroFigura(oggetto);
                    VetrinaScena.Inquadra(contesto.Telecamera, confini, new Vector3(0f, 0.06f, fronte ? 1f : -1f),
                        contesto.Config, Aspetto(contesto.Config));
                    OrientaLuce(contesto);
                    VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, nome + ".png"), contesto.Config);
                    Controlla(nome, oggetto, descrizione, contesto.Telecamera, fronte, controlli, fallimenti);
                }
                Object.DestroyImmediate(oggetto);
            }
        }

        static void FotoBusti(ContestoVetrina contesto, string cartella, List<string> controlli, List<string> fallimenti)
        {
            NuovaScena(contesto);
            VetrinaScena.CreaSuolo(contesto, 24f);
            foreach (var ruolo in new[] { RuoloFigura.Lucio, RuoloFigura.Nerina, RuoloFigura.GuardiaOrdine, RuoloFigura.Capitano, RuoloFigura.Papa })
            {
                var descrizione = SceltaFigura.Di(ruolo, 0, figura);
                var oggetto = CostruttoreFigure.Istanzia(ruolo, 0);
                var ingombro = IngombroFigura(oggetto);
                var alto = ingombro.max.y;
                var basso = alto - descrizione.Altezza * 0.42f;
                var centro = new Vector3(ingombro.center.x, (alto + basso) * 0.5f, ingombro.center.z);
                var busto = new Bounds(centro, new Vector3(descrizione.Altezza * 0.42f, alto - basso, 0.6f));
                var nome = $"busto-{ruolo}";
                VetrinaScena.Inquadra(contesto.Telecamera, busto, new Vector3(0f, 0.02f, 1f), contesto.Config, Aspetto(contesto.Config));
                OrientaLuce(contesto);
                VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, nome + ".png"), contesto.Config);
                // Controllo del busto: la testa dentro l'inquadratura e la faccia verso la telecamera.
                var testa = Osso(oggetto, "Head");
                var v = contesto.Telecamera.WorldToViewportPoint(testa.position);
                var verso = Vector3.Dot(Vector3.forward, (contesto.Telecamera.transform.position - ingombro.center).normalized);
                var dentro = v.z > 0f && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f;
                var ok = dentro && verso > 0.9f;
                var riga = $"{nome}: {(ok ? "ok" : "NO")} testa-vista={v.x:0.00},{v.y:0.00} rivolta={verso:0.00}";
                controlli.Add(riga);
                if (!ok) fallimenti.Add(riga);
                Object.DestroyImmediate(oggetto);
            }
        }

        static void FotoPopolani(ContestoVetrina contesto, string cartella, List<string> controlli, List<string> fallimenti)
        {
            NuovaScena(contesto);
            VetrinaScena.CreaSuolo(contesto, 40f);
            var oggetti = new List<(GameObject oggetto, DescrizioneFigura descrizione)>();
            for (var i = 0; i < 24; i++)
            {
                var ruolo = RuoliFolla[i % RuoliFolla.Length];
                var seme = 100 + i;
                var d = SceltaFigura.Di(ruolo, seme, figura);
                var oggetto = CostruttoreFigure.Istanzia(ruolo, seme);
                oggetto.transform.position = new Vector3((i - 11.5f) * 0.85f, 0f, (i % 2) * 0.25f);
                oggetti.Add((oggetto, d));
            }
            var confini = IngombroFigura(oggetti[0].oggetto);
            foreach (var (oggetto, _) in oggetti.Skip(1)) confini.Encapsulate(IngombroFigura(oggetto));
            VetrinaScena.Inquadra(contesto.Telecamera, confini, new Vector3(0f, 0.10f, 1f), contesto.Config, Aspetto(contesto.Config));
            OrientaLuce(contesto);
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, "popolani-24.png"), contesto.Config);
            var nome = "popolani-24";
            var tutti = true;
            var righe = new List<string>();
            for (var i = 0; i < oggetti.Count; i++)
            {
                var (oggetto, d) = oggetti[i];
                var b = IngombroFigura(oggetto);
                var dentro = true;
                float maxX = 0f, maxY = 0f, minX = 1f, minY = 1f;
                for (var k = 0; k < 8; k++)
                {
                    var angolo = b.center + Vector3.Scale(b.extents, new Vector3(
                        (k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f));
                    var v = contesto.Telecamera.WorldToViewportPoint(angolo);
                    if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) dentro = false;
                    minX = Mathf.Min(minX, v.x); minY = Mathf.Min(minY, v.y);
                    maxX = Mathf.Max(maxX, v.x); maxY = Mathf.Max(maxY, v.y);
                }
                var piedi = Mathf.Abs(b.min.y) <= 0.02f;
                var altezza = Mathf.Abs(b.size.y - d.Altezza) <= 0.03f;
                if (!(dentro && piedi && altezza))
                {
                    tutti = false;
                    righe.Add($"#{i}: dentro={dentro} piedi={b.min.y:0.000} altezza={b.size.y:0.000}/{d.Altezza:0.000}");
                }
            }
            var riga = $"{nome}: {(tutti ? "ok" : "NO")} 24 figure, {string.Join("; ", righe)}";
            controlli.Add(riga);
            if (!tutti) fallimenti.Add(riga);
            foreach (var (oggetto, _) in oggetti) Object.DestroyImmediate(oggetto);
        }

        static void FotoLodAffiancati(ContestoVetrina contesto, string cartella, List<string> controlli, List<string> fallimenti)
        {
            NuovaScena(contesto);
            VetrinaScena.CreaSuolo(contesto, 16f);
            var descrizione = SceltaFigura.Di(RuoloFigura.Lucio, 0, figura);
            var oggetti = new List<GameObject>();
            for (var k = 0; k < 3; k++)
            {
                var oggetto = CostruttoreFigure.Istanzia(RuoloFigura.Lucio, 0);
                oggetto.transform.position = new Vector3((k - 1) * 1.1f, 0f, 0f);
                var gruppo = oggetto.GetComponent<LODGroup>();
                if (gruppo != null) gruppo.enabled = false;
                foreach (var smr in oggetto.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    smr.enabled = smr.name == "LOD" + k;
                oggetti.Add(oggetto);
            }
            var confini = IngombroFigura(oggetti[0]);
            foreach (var o in oggetti.Skip(1)) confini.Encapsulate(IngombroFigura(o));
            VetrinaScena.Inquadra(contesto.Telecamera, confini, new Vector3(0f, 0.06f, 1f), contesto.Config, Aspetto(contesto.Config));
            OrientaLuce(contesto);
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, "lod-affiancati.png"), contesto.Config);
            var nome = "lod-affiancati";
            var ok = oggetti.All(o => Mathf.Abs(IngombroFigura(o).min.y) <= 0.02f &&
                                      Mathf.Abs(IngombroFigura(o).size.y - descrizione.Altezza) <= 0.03f);
            // La telecamera deve stare davanti (figura rivolta alla telecamera) e tutti e tre dentro l'inquadratura.
            var verso = Vector3.Dot(Vector3.forward, (contesto.Telecamera.transform.position - confini.center).normalized);
            ok &= verso > 0.9f;
            foreach (var o in oggetti)
            {
                var b = IngombroFigura(o);
                for (var i = 0; i < 8; i++)
                {
                    var angolo = b.center + Vector3.Scale(b.extents, new Vector3(
                        (i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var v = contesto.Telecamera.WorldToViewportPoint(angolo);
                    if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) ok = false;
                }
            }
            var riga = $"{nome}: {(ok ? "ok" : "NO")} tre LOD in piedi e dentro, rivolta={verso:0.00}";
            controlli.Add(riga);
            if (!ok) fallimenti.Add(riga);
            foreach (var o in oggetti) Object.DestroyImmediate(o);
        }

        static void FotoLodDistanza(ContestoVetrina contesto, string cartella, List<string> controlli, List<string> fallimenti)
        {
            NuovaScena(contesto);
            VetrinaScena.CreaSuolo(contesto, 80f);
            var descrizione = SceltaFigura.Di(RuoloFigura.Lucio, 0, figura);
            var configEsterni = contesto.Config;
            var distanze = new[] { configEsterni.DistanzaLodVicino, configEsterni.DistanzaLodMedio, configEsterni.DistanzaLodLontano };
            var angoli = new[] { -13f, 0f, 13f };
            var cameraZ = 3f;
            var oggetti = new List<GameObject>();
            for (var k = 0; k < 3; k++)
            {
                var oggetto = CostruttoreFigure.Istanzia(RuoloFigura.Lucio, 0);
                var x = Mathf.Tan(angoli[k] * Mathf.Deg2Rad) * distanze[k];
                oggetto.transform.position = new Vector3(x, 0f, cameraZ - distanze[k]);
                oggetti.Add(oggetto);
            }
            contesto.Telecamera.fieldOfView = configEsterni.CampoVisivo;
            contesto.Telecamera.transform.SetPositionAndRotation(new Vector3(0f, configEsterni.AltezzaOcchiLod, cameraZ),
                Quaternion.LookRotation(new Vector3(0f, -0.02f, -1f), Vector3.up));
            OrientaLuce(contesto);
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, "lod-distanza.png"), configEsterni);
            var nome = "lod-distanza";
            var ok = true;
            var note = new List<string>();
            for (var k = 0; k < 3; k++)
            {
                var b = IngombroFigura(oggetti[k]);
                var dentro = true;
                for (var i = 0; i < 8; i++)
                {
                    var angolo = b.center + Vector3.Scale(b.extents, new Vector3(
                        (i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var v = contesto.Telecamera.WorldToViewportPoint(angolo);
                    if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) dentro = false;
                }
                var relativo = b.size.y / (2f * distanze[k] * Mathf.Tan(configEsterni.CampoVisivo * 0.5f * Mathf.Deg2Rad));
                var lodAtteso = relativo > figura.SogliaLod0 ? 0 : relativo > figura.SogliaLod1 ? 1 : relativo > figura.SogliaLod2 ? 2 : 2;
                var piedi = Mathf.Abs(b.min.y) <= 0.02f;
                var altezza = Mathf.Abs(b.size.y - descrizione.Altezza) <= 0.03f;
                ok &= dentro && piedi && altezza;
                note.Add($"d={distanze[k]:0}m rel={relativo:0.00} lod={lodAtteso} dentro={dentro}");
            }
            var riga = $"{nome}: {(ok ? "ok" : "NO")} {string.Join("; ", note)}";
            controlli.Add(riga);
            if (!ok) fallimenti.Add(riga);
            foreach (var o in oggetti) Object.DestroyImmediate(o);
        }

        static void FotoLucio40m(ContestoVetrina contesto, string cartella, List<string> controlli, List<string> fallimenti)
        {
            NuovaScena(contesto);
            VetrinaScena.CreaSuolo(contesto, 80f);
            var cameraZ = 40f;
            var oggetti = new List<(GameObject oggetto, DescrizioneFigura descrizione, bool lucio)>();
            for (var i = 0; i < 11; i++)
            {
                var ruolo = i == 5 ? RuoloFigura.Lucio : RuoloFigura.Popolano;
                var seme = i == 5 ? 0 : 200 + i;
                var d = SceltaFigura.Di(ruolo, seme, figura);
                var oggetto = CostruttoreFigure.Istanzia(ruolo, seme);
                oggetto.transform.position = new Vector3((i - 5) * 3.4f, 0f, 0f);
                oggetti.Add((oggetto, d, i == 5));
            }
            contesto.Telecamera.fieldOfView = contesto.Config.CampoVisivo;
            contesto.Telecamera.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, cameraZ),
                Quaternion.LookRotation(new Vector3(0f, -0.005f, -1f), Vector3.up));
            OrientaLuce(contesto);
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, "lucio-40m.png"), contesto.Config);
            var nome = "lucio-40m";
            var ok = true;
            var righe = new List<string>();
            foreach (var (oggetto, d, lucio) in oggetti)
            {
                var b = IngombroFigura(oggetto);
                var dentro = true;
                for (var i = 0; i < 8; i++)
                {
                    var angolo = b.center + Vector3.Scale(b.extents, new Vector3(
                        (i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var v = contesto.Telecamera.WorldToViewportPoint(angolo);
                    if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) dentro = false;
                }
                var alto = contesto.Telecamera.WorldToViewportPoint(b.max).y;
                var basso = contesto.Telecamera.WorldToViewportPoint(b.min).y;
                var pixel = Mathf.Abs(alto - basso) * contesto.Config.AltezzaFoto;
                var piedi = Mathf.Abs(b.min.y) <= 0.03f;
                if (!(dentro && piedi && pixel > 10f))
                {
                    ok = false;
                    righe.Add($"{(lucio ? "Lucio" : "popolano")} dentro={dentro} px={pixel:0.0} piedi={b.min.y:0.000}");
                }
                if (lucio)
                    righe.Insert(0, $"Lucio px={pixel:0.0}");
            }
            var riga = $"{nome}: {(ok ? "ok" : "NO")} {string.Join("; ", righe)}";
            controlli.Add(riga);
            if (!ok) fallimenti.Add(riga);
            foreach (var (oggetto, _, _) in oggetti) Object.DestroyImmediate(oggetto);
        }

        // ---------- bilancio TSV ----------

        static string Bilancio(out int fuori)
        {
            fuori = 0;
            var testo = new StringBuilder();
            testo.Append("ruolo\ttriLod0\ttriLod1\ttriLod2\tvertici\tossa\tMBMesh\tfuori\n");
            foreach (var ruolo in Enum.GetValues(typeof(RuoloFigura)).Cast<RuoloFigura>())
            {
                var prefab = CostruttoreFigure.Crea(ruolo, 0);
                var smrs = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var tri = new int[3];
                var vertici = 0;
                long byteTotali = 0;
                var ossa = 0;
                for (var k = 0; k < 3; k++)
                {
                    var smr = smrs.First(r => r.name == "LOD" + k);
                    var mesh = smr.sharedMesh;
                    tri[k] = mesh.triangles.Length / 3;
                    vertici += mesh.vertexCount;
                    ossa = Mathf.Max(ossa, smr.bones.Length);
                    byteTotali += mesh.vertexCount * (12 + 12 + 4 + 8) + mesh.boneWeights.Length * 32 + mesh.triangles.Length * 4;
                }
                var fuoriFigura = tri[0] > figura.TriangoliLod0 || tri[1] > figura.TriangoliLod1 || tri[2] > figura.TriangoliLod2;
                if (fuoriFigura) fuori++;
                testo.Append(ruolo).Append('\t').Append(tri[0]).Append('\t').Append(tri[1]).Append('\t')
                    .Append(tri[2]).Append('\t').Append(vertici).Append('\t').Append(ossa).Append('\t')
                    .Append((byteTotali / 1048576f).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))
                    .Append('\t').Append(fuoriFigura ? "fuori" : "").Append('\n');
            }
            return testo.ToString();
        }
    }
}
