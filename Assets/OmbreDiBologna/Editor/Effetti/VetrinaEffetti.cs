using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La vetrina degli effetti in batchmode: una scena nuova in memoria, il gestore <see cref="EffettiScena"/> e una
    /// telecamera che guarda gli effetti a otto istanti, simulando le particelle con <c>ParticleSystem.Simulate</c>.
    /// Salva una striscia PNG orizzontale per effetto in <c>-foto &lt;cartella&gt;</c>; non salva la scena.
    /// -executeMethod OmbreDiBologna.Editor.VetrinaEffetti.DaRigaDiComando -foto &lt;cartella&gt;
    /// </summary>
    public static class VetrinaEffetti
    {
        const string ArgomentoFoto = "-foto";
        const string NomeFumo = "01-fumo";
        const float DistanzaIntera = 11f;
        const float DistanzaVicina = 4.5f;
        const int Istanti = 8;
        const int LarghezzaFotogramma = 360;
        const int AltezzaFotogramma = 240;
        const int Profondita = 24;
        const float LunghezzaFumata = 8f;
        const float DurataPolvere = 1f;
        const float DurataScintille = 0.35f;
        const float DurataSchizzo = 0.7f;
        const float DurataCerchio = 0.9f;
        const float DurataFiamma = 1.2f;
        const float RaggioNube = 3f;
        const float AltezzaNube = 2f;
        const float AltezzaScintille = 1.2f;
        const float AltezzaFiamma = 0.45f;
        const float MassimoParticelleVetrina = 100000f;
        const float FiammaVelocita = 0.9f;
        const float FiammaDimensione = 0.75f;
        const float FiammaVita = 0.9f;
        const int Fiamme = 26;

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var cartella = Valore(argomenti, ArgomentoFoto) ??
                               throw new ArgumentException($"manca {ArgomentoFoto} <cartella>");
                Debug.Log(Vetrina(cartella));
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

        public static string Vetrina(string cartella)
        {
            Directory.CreateDirectory(cartella);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var materiali = CostruttoreEffetti.Prepara();
            var config = Object.Instantiate(AssetGenerati.Configurazione<ConfigEffetti>("ConfigEffetti"));
            config.MassimoParticelleVive = Mathf.RoundToInt(MassimoParticelleVetrina);
            var telecamera = CreaTelecamera();
            CreaSuolo();
            var gestore = new GameObject("Effetti").AddComponent<EffettiScena>();
            gestore.Imposta(config, materiali.Fumo, materiali.Polvere, materiali.Scintille, materiali.Schizzo, materiali.Cerchio);
            gestore.Prepara();
            var esiti = new[]
            {
                Striscia(cartella, NomeFumo, telecamera, () => gestore.NubeFumo(new Vector3(0f, AltezzaNube, 0f), RaggioNube,
                    LunghezzaFumata), LunghezzaFumata),
                Striscia(cartella, "02-polvere", telecamera, () => gestore.PolvereAtterraggio(Vector3.up * 0.05f, 8f),
                    DurataPolvere),
                Striscia(cartella, "03-scintille", telecamera, () => gestore.Scintille(Vector3.up * AltezzaScintille),
                    DurataScintille),
                Striscia(cartella, "04-schizzo", telecamera, () => gestore.Schizzo(Vector3.up * 0.05f, 12f), DurataSchizzo),
                Striscia(cartella, "05-cerchio", telecamera, () => gestore.CerchioNuoto(Vector3.up * 0.05f), DurataCerchio),
                StrisciaFiamma(cartella, telecamera, materiali.Fiamma),
            };
            Object.DestroyImmediate(config);
            if (gestore != null) Object.DestroyImmediate(gestore.gameObject);
            foreach (var esito in esiti)
                if (!esito.ok) throw new InvalidOperationException("Vetrina effetti: " + esito.errore);
            return $"Vetrina effetti: {esiti.Length} strisce in {cartella} ({LarghezzaFotogramma * Istanti}x{AltezzaFotogramma} px).";
        }

        /// <summary>Il fumo si guarda intero, gli effetti piccoli da vicino.</summary>
        static void Avvicina(Camera telecamera, float distanza)
        {
            telecamera.transform.position = new Vector3(0f, 4.2f, -7.5f).normalized * distanza + Vector3.up * 0.6f;
            telecamera.transform.LookAt(new Vector3(0f, distanza * 0.15f, 0f));
        }

        static Camera CreaTelecamera()
        {
            var go = new GameObject("Telecamera della vetrina");
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.11f, 0.13f, 0.16f, 1f);
            camera.fieldOfView = 52f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 80f;
            go.transform.position = new Vector3(0f, 4.2f, -7.5f);
            go.transform.LookAt(new Vector3(0f, 1.2f, 0f));
            return camera;
        }

        static void CreaSuolo()
        {
            var suolo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suolo.name = "Suolo della vetrina";
            suolo.transform.localScale = new Vector3(4f, 1f, 4f);
            Object.DestroyImmediate(suolo.GetComponent<Collider>());
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return;
            var materiale = new Material(shader);
            if (materiale.HasProperty("_BaseColor")) materiale.SetColor("_BaseColor", new Color(0.24f, 0.26f, 0.28f, 1f));
            suolo.GetComponent<Renderer>().sharedMaterial = materiale;
        }

        static (bool ok, string errore) Striscia(string cartella, string nome, Camera telecamera, Action emetti, float durata)
        {
            Avvicina(telecamera, nome == NomeFumo ? DistanzaIntera : DistanzaVicina);
            FermaOgniParticella();
            emetti();
            return CatturaStriscia(cartella, nome, telecamera, durata);
        }

        static (bool ok, string errore) StrisciaFiamma(string cartella, Camera telecamera, Material materiale)
        {
            FermaOgniParticella();
            var sistema = CreaFiamma(materiale);
            sistema.Emit(Fiamme);
            return CatturaStriscia(cartella, "06-fuoco", telecamera, DurataFiamma);
        }

        static ParticleSystem CreaFiamma(Material materiale)
        {
            var go = new GameObject("Fiamma della vetrina");
            go.transform.position = Vector3.up * AltezzaFiamma;
            var sistema = go.AddComponent<ParticleSystem>();
            var main = sistema.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = FiammaVita;
            main.startSpeed = FiammaVelocita;
            main.startSize = FiammaDimensione;
            main.startColor = Color.white;
            main.maxParticles = Fiamme * 2;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.05f;
            var emission = sistema.emission;
            emission.enabled = false;
            var shape = sistema.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.35f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ConfiguraCrescitaEAlfa(sistema);
            var renderer = go.GetComponent<ParticleSystemRenderer>() ?? go.AddComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = materiale;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            sistema.Play();
            return sistema;
        }

        static void ConfiguraCrescitaEAlfa(ParticleSystem sistema)
        {
            var colore = sistema.colorOverLifetime;
            colore.enabled = true;
            var gradiente = new Gradient();
            gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.32f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.5f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colore.color = gradiente;
            var dimensione = sistema.sizeOverLifetime;
            dimensione.enabled = true;
            dimensione.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.35f, 1.15f), new Keyframe(1f, 0.35f)));
        }

        static (bool ok, string errore) CatturaStriscia(string cartella, string nome, Camera telecamera, float durata)
        {
            var percorso = Path.Combine(cartella, nome + ".png");
            var striscia = new Texture2D(LarghezzaFotogramma * Istanti, AltezzaFotogramma, TextureFormat.RGB24, false);
            var bersaglio = new RenderTexture(LarghezzaFotogramma, AltezzaFotogramma, Profondita);
            var fotogramma = new Texture2D(LarghezzaFotogramma, AltezzaFotogramma, TextureFormat.RGB24, false);
            var passo = durata / Mathf.Max(1, Istanti - 1);
            try
            {
                for (var i = 0; i < Istanti; i++)
                {
                    SimulaTutti(i == 0 ? 0.01f : passo);
                    telecamera.targetTexture = bersaglio;
                    telecamera.Render();
                    RenderTexture.active = bersaglio;
                    fotogramma.ReadPixels(new Rect(0, 0, LarghezzaFotogramma, AltezzaFotogramma), 0, 0);
                    fotogramma.Apply();
                    striscia.SetPixels(i * LarghezzaFotogramma, 0, LarghezzaFotogramma, AltezzaFotogramma, fotogramma.GetPixels());
                }
                telecamera.targetTexture = null;
                RenderTexture.active = null;
                File.WriteAllBytes(percorso, striscia.EncodeToPNG());
                return (File.Exists(percorso) && new FileInfo(percorso).Length > 0, null);
            }
            catch (Exception errore)
            {
                return (false, $"{nome}: {errore.Message}");
            }
            finally
            {
                telecamera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(bersaglio);
                Object.DestroyImmediate(fotogramma);
                Object.DestroyImmediate(striscia);
            }
        }

        static void FermaOgniParticella()
        {
            foreach (var sistema in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                sistema.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        static void SimulaTutti(float dt)
        {
            foreach (var sistema in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                if (sistema.gameObject.activeInHierarchy && !sistema.isStopped)
                    sistema.Simulate(dt, false, false, true);
        }
    }
}
