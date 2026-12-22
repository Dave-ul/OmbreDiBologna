using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Vetrina delle animazioni (prompt 9.5): per ognuna una striscia PNG e i fotogrammi della GIF
    /// (<c>Strumenti/gif-animazioni.sh</c>), più un TSV con durata, memoria, punto più basso del corpo, scivolamento del piede in
    /// appoggio ed esito. Le andature passano dal controller vero con <see cref="AnimatoreFigura"/>, alle velocità del gioco.
    /// Argomenti: -foto cartella, [-uscita file], [-solo "Tuffo,Appeso"].
    /// </summary>
    public static class VetrinaAnimazioni
    {
        const float Campo = 34f;
        const float PassoTempo = 1f / 60f;
        const float SecondiAndatura = 4f;
        const float SecondiAssestamento = 1f;

        static readonly float[] VelocitaInPiedi = { 0.9f, 2.2f, 4.5f, 6.5f };
        static readonly float[] VelocitaAccovacciata = { 0.8f, 1.4f };

        /// <summary>Le ossa che toccano terra: la più bassa dice se il corpo affonda o galleggia.</summary>
        static readonly string[] Estremi = { "ball_l", "ball_r", "foot_l", "foot_r", "hand_l", "hand_r", "pelvis", "Head", "calf_l", "calf_r" };

        static readonly HashSet<AnimazioneFigura> SenzaTerra = new HashSet<AnimazioneFigura>
        {
            AnimazioneFigura.Salto, AnimazioneFigura.Volo, AnimazioneFigura.Appeso, AnimazioneFigura.SpostamentoAppeso,
            AnimazioneFigura.SalitaBordo, AnimazioneFigura.Pioli, AnimazioneFigura.Scavalco, AnimazioneFigura.Tuffo, AnimazioneFigura.Corda,
            AnimazioneFigura.Galleggia, AnimazioneFigura.Nuoto, AnimazioneFigura.FurtivoPiombata, AnimazioneFigura.Schivata,
        };

        static readonly HashSet<AnimazioneFigura> SulMuro = new HashSet<AnimazioneFigura>
        {
            AnimazioneFigura.Appeso, AnimazioneFigura.SpostamentoAppeso, AnimazioneFigura.SalitaBordo, AnimazioneFigura.Pioli,
        };

        static readonly HashSet<AnimazioneFigura> DiLato = new HashSet<AnimazioneFigura>
        {
            AnimazioneFigura.Scavalco, AnimazioneFigura.Tuffo, AnimazioneFigura.Corda, AnimazioneFigura.Scivolata, AnimazioneFigura.Nuoto,
            AnimazioneFigura.CadutaIndietro, AnimazioneFigura.FurtivoVittima, AnimazioneFigura.FurtivoPiombata, AnimazioneFigura.Schivata,
        };

        sealed class Set
        {
            public Transform Radice;
            public Camera Telecamera;
            public Material Muro;
            public Material Ferro;
        }

        public static void DaRigaDiComando()
        {
            var argomenti = Environment.GetCommandLineArgs();
            string Valore(string nome)
            {
                var i = Array.IndexOf(argomenti, nome);
                return i >= 0 && i + 1 < argomenti.Length ? argomenti[i + 1] : null;
            }
            var foto = Valore("-foto") ?? "/tmp/claude-1000/vetrina-anim";
            var solo = Valore("-solo")?.Split(',').Select(n => Enum.Parse<AnimazioneFigura>(n.Trim(), true)).ToArray();
            Directory.CreateDirectory(foto);
            var config = CostruttoreAnimazioni.Config();
            var set = Prepara();
            var righe = new List<string> { "animazione\tfigura\tclip\tdurata_s\tkb\tpunto_basso_m\tscivolamento_cm\tesito" };
            foreach (AnimazioneFigura quale in Enum.GetValues(typeof(AnimazioneFigura)))
            {
                if (solo != null && !solo.Contains(quale)) continue;
                if (quale == AnimazioneFigura.Locomozione) righe.AddRange(VelocitaInPiedi.Select(v => Andatura(set, config, quale, v, foto)));
                else if (quale == AnimazioneFigura.Accovacciata) righe.AddRange(VelocitaAccovacciata.Select(v => Andatura(set, config, quale, v, foto)));
                else righe.Add(Singola(set, config, quale, foto));
            }
            righe.Add($"memoria di tutte le clip\t\t\t\t{CostruttoreAnimazioni.MemoriaClip() / 1024}");
            righe.Add("ESITO " + (righe.Any(r => r.EndsWith("\tno", StringComparison.Ordinal)) ? "no" : "ok"));
            File.WriteAllLines(Valore("-uscita") ?? Path.Combine(foto, "animazioni.tsv"), righe);
            Debug.Log("[VetrinaAnimazioni] " + righe[^1]);
        }

        static RuoloFigura Ruolo(AnimazioneFigura quale) => quale switch
        {
            AnimazioneFigura.Tosse or AnimazioneFigura.Sbilanciata or AnimazioneFigura.FurtivoVittima or AnimazioneFigura.InGuardia
                or AnimazioneFigura.AttaccoSpada => RuoloFigura.GuardiaOrdine,
            AnimazioneFigura.Chinarsi or AnimazioneFigura.BracciaConserte => RuoloFigura.Popolana,
            AnimazioneFigura.Racconta => RuoloFigura.Popolano,
            AnimazioneFigura.Seduto or AnimazioneFigura.Parla => RuoloFigura.Nerina,
            _ => RuoloFigura.Lucio,
        };

        // ---- Una clip ----------------------------------------------------------------------------------------------

        static string Singola(Set set, ConfigAnimazioni config, AnimazioneFigura quale, string foto)
        {
            var voce = config.Voce(quale);
            var ruolo = Ruolo(quale);
            if (voce.Clip == null) return $"{quale}\t{ruolo}\t-\t0\t0\t0\t0\tno";
            using var figura = new FiguraDiProva(ruolo);
            using var campione = new CampioneAnimazione(figura.Oggetto);
            Prepara(figura.Oggetto);
            var accessori = Accessori(set, quale);
            Arma(set, quale, ruolo, figura.Oggetto.transform);
            var strada = Strada(quale);
            var durata = voce.Clip.length;
            var fotogrammi = Mathf.Clamp(Mathf.RoundToInt(durata * config.FpsGif), config.FotogrammiVetrina, 60);
            var basso = float.MaxValue;
            var alto = float.MinValue;
            Inquadra(set, quale);
            var immagini = new List<Texture2D>();
            for (var i = 0; i < fotogrammi; i++)
            {
                var progresso = voce.InCiclo ? i / (float)fotogrammi : i / (fotogrammi - 1f);
                campione.Metti(voce.Clip, voce.TempoDaProgresso(progresso, durata));
                var minimo = Estremi.Min(o => campione.Osso(o).position.y);
                basso = Mathf.Min(basso, minimo);
                alto = Mathf.Max(alto, minimo);
                figura.Oggetto.transform.position = strada(progresso);
                immagini.Add(Scatta(set, config.LatoVetrina));
                figura.Oggetto.transform.position = Vector3.zero;
            }
            Salva(immagini, quale.ToString(), foto, config.FotogrammiVetrina);
            foreach (var a in accessori) Object.DestroyImmediate(a);
            var ok = SenzaTerra.Contains(quale) || (-basso <= config.PenetrazioneMassima && alto <= config.AltezzaPiediMinima);
            var kb = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(voce.Clip) / 1024;
            return Riga(quale.ToString(), ruolo, voce.Clip.name, durata, kb, SenzaTerra.Contains(quale) ? basso : Mathf.Abs(basso) > alto ? basso : alto, 0f, ok);
        }

        static string Riga(string nome, RuoloFigura ruolo, string clip, float durata, long kb, float punto, float scivolamento, bool ok) =>
            string.Format(CultureInfo.InvariantCulture, "{0}\t{1}\t{2}\t{3:0.00}\t{4}\t{5:0.000}\t{6:0.0}\t{7}",
                nome, ruolo, clip, durata, kb, punto, scivolamento, ok ? "ok" : "no");

        /// <summary>Nella salita il gioco sposta il corpo lungo il suo tragitto mentre la clip va: qui lo stesso.</summary>
        static Func<float, Vector3> Strada(AnimazioneFigura quale)
        {
            if (quale != AnimazioneFigura.SalitaBordo) return _ => Vector3.zero;
            var arrampicata = AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata");
            return PoseFigura.Tutte(arrampicata).First(d => d.Nome == quale.ToString()).Strada;
        }

        // ---- Le andature -------------------------------------------------------------------------------------------

        /// <summary>
        /// Cammina davvero alla velocità data: la figura avanza, il controller mescola le clip e il piede in appoggio deve restare
        /// dov'è. Lo scivolamento è la strada che la punta fa a terra in un passo, in media.
        /// </summary>
        static string Andatura(Set set, ConfigAnimazioni config, AnimazioneFigura quale, float velocita, string foto)
        {
            var nome = string.Format(CultureInfo.InvariantCulture, "{0}-{1:0.0}", quale, velocita);
            using var figura = new FiguraDiProva(RuoloFigura.Lucio);
            Prepara(figura.Oggetto);
            var animatore = figura.Oggetto.GetComponentInChildren<Animator>();
            animatore.applyRootMotion = false;
            animatore.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (!animatore.TryGetComponent<AnimatoreFigura>(out var passo)) passo = animatore.gameObject.AddComponent<AnimatoreFigura>();
            passo.Imposta(config, 1f);
            var ossa = figura.Oggetto.GetComponentsInChildren<Transform>(true);
            var punte = new[] { ossa.First(t => t.name == "ball_l"), ossa.First(t => t.name == "ball_r") };
            Inquadra(set, quale);
            var passi = Mathf.RoundToInt(SecondiAndatura / PassoTempo);
            var tracce = new[] { new List<Vector3>(), new List<Vector3>() };
            var immagini = new List<Texture2D>();
            var ogni = Mathf.RoundToInt(1f / PassoTempo / config.FpsGif);
            for (var i = 0; i < passi; i++)
            {
                passo.Mostra(ComandoAnimazione.Di(quale, velocita));
                animatore.Update(PassoTempo);
                if (i * PassoTempo < SecondiAssestamento) continue;
                for (var p = 0; p < 2; p++) tracce[p].Add(punte[p].position + Vector3.forward * (velocita * i * PassoTempo));
                if (i % ogni == 0 && immagini.Count < 2 * config.FpsGif) immagini.Add(Scatta(set, config.LatoVetrina));
            }
            Salva(immagini, nome, foto, config.FotogrammiVetrina);
            var scivolamento = Scivolamento(tracce, out var basso) * 100f;
            var tetto = quale == AnimazioneFigura.Accovacciata ? config.ScivolamentoMassimoAccovacciata : config.ScivolamentoMassimo;
            return Riga(nome, RuoloFigura.Lucio, "miscela", 0f, 0, basso, scivolamento, scivolamento <= tetto && -basso <= config.PenetrazioneMassima);
        }

        static float Scivolamento(List<Vector3>[] tracce, out float basso)
        {
            basso = tracce.Min(t => t.Min(p => p.y));
            var strada = 0f;
            var appoggi = 0;
            foreach (var traccia in tracce)
            {
                var terra = traccia.Min(p => p.y) + CostruttoreAnimazioni.QuotaAppoggio;
                for (var i = 1; i < traccia.Count; i++)
                {
                    if (traccia[i].y > terra) continue;
                    if (traccia[i - 1].y > terra) appoggi++;
                    else strada += Vector3.ProjectOnPlane(traccia[i] - traccia[i - 1], Vector3.up).magnitude;
                }
            }
            return strada / Mathf.Max(1, appoggi);
        }

        // ---- Scena -------------------------------------------------------------------------------------------------

        static Set Prepara()
        {
            var set = new Set { Radice = new GameObject("VetrinaAnimazioni").transform };
            set.Telecamera = new GameObject("Telecamera").AddComponent<Camera>();
            set.Telecamera.transform.SetParent(set.Radice, false);
            set.Telecamera.fieldOfView = Campo;
            set.Telecamera.nearClipPlane = 0.05f;
            set.Telecamera.clearFlags = CameraClearFlags.SolidColor;
            set.Telecamera.backgroundColor = new Color(0.72f, 0.74f, 0.75f);
            set.Telecamera.enabled = false;
            var sole = new GameObject("Sole").AddComponent<Light>();
            sole.transform.SetParent(set.Telecamera.transform, false);
            sole.transform.localRotation = Quaternion.Euler(28f, 32f, 0f);
            sole.type = LightType.Directional;
            sole.intensity = 1.6f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.64f);
            DynamicGI.UpdateEnvironment();
            set.Muro = Materiale(new Color(0.60f, 0.52f, 0.44f));
            set.Ferro = Materiale(new Color(0.85f, 0.87f, 0.9f));
            var terra = Cubo(set, new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 6f), Materiale(new Color(0.50f, 0.48f, 0.44f)));
            terra.name = "Terra";
            return set;
        }

        static void Prepara(GameObject figura)
        {
            foreach (var pelle in figura.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                pelle.updateWhenOffscreen = true;
                pelle.forceMatrixRecalculationPerRender = true;
            }
        }

        static Material Materiale(Color colore)
        {
            var materiale = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            materiale.SetColor("_BaseColor", colore);
            materiale.SetFloat("_Smoothness", 0.1f);
            return materiale;
        }

        static GameObject Cubo(Set set, Vector3 centro, Vector3 misure, Material materiale)
        {
            var cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubo.transform.SetParent(set.Radice, false);
            cubo.transform.position = centro;
            cubo.transform.localScale = misure;
            cubo.GetComponent<Renderer>().sharedMaterial = materiale;
            return cubo;
        }

        static List<GameObject> Accessori(Set set, AnimazioneFigura quale)
        {
            var lista = new List<GameObject>();
            var terra = set.Radice.Find("Terra").gameObject;
            terra.SetActive(!SenzaTerra.Contains(quale) || quale is AnimazioneFigura.Schivata or AnimazioneFigura.FurtivoPiombata);
            var a = AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata");
            if (quale == AnimazioneFigura.Pioli)
                foreach (var y in new[] { a.AltezzaMani - 1.2f, a.AltezzaMani })
                    lista.Add(Cubo(set, new Vector3(0f, y - 0.06f, a.DistanzaDalMuro + 0.075f), new Vector3(1f, 0.12f, 0.15f), set.Ferro));
            if (SulMuro.Contains(quale))
            {
                var alto = quale == AnimazioneFigura.Pioli ? 2.4f : a.AltezzaMani;
                var faccia = a.DistanzaDalMuro + (quale == AnimazioneFigura.Pioli ? 0.15f : 0f);
                lista.Add(Cubo(set, new Vector3(0f, (alto - 0.8f) * 0.5f, faccia + 0.5f), new Vector3(1.6f, alto + 0.8f, 1f), set.Muro));
            }
            if (quale == AnimazioneFigura.Corda) lista.Add(Cubo(set, new Vector3(0f, 1.3f, 0.2f), new Vector3(0.03f, 3.4f, 0.03f), set.Muro));
            if (quale is AnimazioneFigura.Galleggia or AnimazioneFigura.Nuoto)
                lista.Add(Cubo(set, Vector3.zero, new Vector3(2f, 0.005f, 0.02f), set.Muro));
            return lista;
        }

        static void Arma(Set set, AnimazioneFigura quale, RuoloFigura ruolo, Transform figura)
        {
            var pugnale = quale is AnimazioneFigura.AttaccoPugnale or AnimazioneFigura.Parata or AnimazioneFigura.FurtivoColpo;
            var spada = ruolo == RuoloFigura.GuardiaOrdine || quale == AnimazioneFigura.Schivata;
            if (!pugnale && !spada) return;
            var lunga = spada ? 0.85f : 0.32f;
            var arma = new GameObject("Arma").transform;
            foreach (var (centro, misure) in new[]
                     {
                         (new Vector3(0f, 0f, lunga * 0.5f), new Vector3(0.012f, 0.035f, lunga)),
                         (new Vector3(0f, 0f, 0.05f), new Vector3(0.03f, spada ? 0.2f : 0.1f, 0.03f)),
                     })
            {
                var pezzo = Cubo(set, centro, misure, set.Ferro);
                pezzo.transform.SetParent(arma, false);
            }
            ManoFigura.Attacca(arma, figura);
        }

        static void Inquadra(Set set, AnimazioneFigura quale)
        {
            var (occhio, centro) = quale switch
            {
                AnimazioneFigura.SalitaBordo => (new Vector3(5.6f, 2.4f, -2.2f), new Vector3(0f, 1.55f, 0.3f)),
                AnimazioneFigura.CadutaIndietro => (new Vector3(4.2f, 1.7f, 1.6f), new Vector3(0f, 0.7f, -0.5f)),
                _ when SulMuro.Contains(quale) => (new Vector3(3.4f, 1.8f, -2.4f), new Vector3(0f, 1f, 0.1f)),
                _ when DiLato.Contains(quale) => (new Vector3(4.3f, 1.4f, 1.3f), new Vector3(0f, 0.95f, 0f)),
                AnimazioneFigura.Galleggia => (new Vector3(2.4f, 0.4f, 3.6f), new Vector3(0f, -0.3f, 0f)),
                AnimazioneFigura.Locomozione or AnimazioneFigura.Accovacciata => (new Vector3(3.8f, 1.3f, 1.8f), new Vector3(0f, 0.9f, 0f)),
                _ => (new Vector3(1.9f, 1.5f, 3.6f), new Vector3(0f, 0.95f, 0f)),
            };
            if (quale == AnimazioneFigura.Nuoto) (occhio, centro) = (new Vector3(3.6f, 0.8f, 1.2f), new Vector3(0f, -0.1f, 0f));
            set.Telecamera.transform.position = occhio;
            set.Telecamera.transform.LookAt(centro);
        }

        static Texture2D Scatta(Set set, int lato)
        {
            var tela = RenderTexture.GetTemporary(lato, lato, 24);
            set.Telecamera.targetTexture = tela;
            set.Telecamera.Render();
            RenderTexture.active = tela;
            var immagine = new Texture2D(lato, lato, TextureFormat.RGB24, false);
            immagine.ReadPixels(new Rect(0, 0, lato, lato), 0, 0);
            immagine.Apply();
            set.Telecamera.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(tela);
            return immagine;
        }

        static void Salva(List<Texture2D> immagini, string nome, string foto, int quante)
        {
            var cartella = Path.Combine(foto, "gif", nome);
            if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
            Directory.CreateDirectory(cartella);
            var lato = immagini[0].width;
            var striscia = new Texture2D(lato * quante, lato, TextureFormat.RGB24, false);
            for (var i = 0; i < quante; i++)
                striscia.SetPixels32(i * lato, 0, lato, lato, immagini[Mathf.RoundToInt(i * (immagini.Count - 1f) / (quante - 1f))].GetPixels32());
            File.WriteAllBytes(Path.Combine(foto, nome + ".png"), striscia.EncodeToPNG());
            Object.DestroyImmediate(striscia);
            for (var i = 0; i < immagini.Count; i++)
            {
                File.WriteAllBytes(Path.Combine(cartella, $"{i:00}.png"), immagini[i].EncodeToPNG());
                Object.DestroyImmediate(immagini[i]);
            }
        }
    }
}
