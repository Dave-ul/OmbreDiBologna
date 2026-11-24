using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OmbreDiBologna.Editor
{
    /// <summary>Nerina (CharacterController e figura segnaposto) con telecamera Cinemachine orbitale.</summary>
    public static class CostruttoreNerina
    {
        const string TagGiocatore = "Player";
        const string TagTelecamera = "MainCamera";
        const float DiametroCapsulaUnity = 1f;
        const float AltezzaCapsulaUnity = 2f;
        static readonly Vector3 DimensioniFascia = new(0.34f, 0.12f, 0.12f);
        const float QuotaFasciaSullAltezza = 0.85f;
        const int TentativiControOstacoli = 4;

        public static ControlloreNerina Crea(Vector3 partenza, ConfigMovimento movimento, ConfigArrampicata arrampicata,
            ConfigParkour parkour, ConfigTelecamera telecamera, ConfigAcqua acqua, ConfigSalute salute)
        {
            var livello = LivelliFisici.Assicura(LivelliFisici.Giocatore);
            var nerina = new GameObject("Nerina") { tag = TagGiocatore };
            nerina.transform.position = partenza;
            var figura = CreaFigura(nerina.transform, movimento);
            var mira = new GameObject("Mira").transform;
            mira.SetParent(nerina.transform, false);
            mira.localPosition = Vector3.up * (movimento.AltezzaInPiedi - telecamera.AbbassamentoMira);

            var comandi = nerina.AddComponent<ComandiGiocatore>();
            var controllore = nerina.AddComponent<ControlloreNerina>();
            var orbita = CreaTelecamera(mira, telecamera, livello, partenza);
            var guida = orbita.gameObject.AddComponent<TelecameraNerina>();
            guida.Imposta(telecamera, comandi, orbita, controllore, mira);
            controllore.Imposta(movimento, arrampicata, parkour, comandi, guida, figura);
            controllore.ImpostaAcquaESalute(acqua, salute);
            ControlloreNerina.AdattaCorpo(nerina.GetComponent<CharacterController>(), movimento);
            LivelliFisici.ImpostaRicorsivo(nerina, livello);
            return controllore;
        }

        static Transform CreaFigura(Transform nerina, ConfigMovimento config)
        {
            var figura = new GameObject("Figura").transform;
            figura.SetParent(nerina, false);
            var diametro = config.Raggio * 2f / DiametroCapsulaUnity;
            var corpo = Primitiva(PrimitiveType.Capsule, "Corpo", figura, MaterialiPalestra.TintaUnita("Nerina_Veste", MaterialiPalestra.Robbia));
            corpo.localScale = new Vector3(diametro, config.AltezzaInPiedi / AltezzaCapsulaUnity, diametro);
            corpo.localPosition = Vector3.up * (config.AltezzaInPiedi * 0.5f);
            var fascia = Primitiva(PrimitiveType.Cube, "Fascia", figura, MaterialiPalestra.TintaUnita("Nerina_Fascia", MaterialiPalestra.Ocra));
            fascia.localScale = DimensioniFascia;
            fascia.localPosition = new Vector3(0f, config.AltezzaInPiedi * QuotaFasciaSullAltezza, config.Raggio);
            return figura;
        }

        static Transform Primitiva(PrimitiveType tipo, string nome, Transform genitore, Material materiale)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            return go.transform;
        }

        static CinemachineOrbitalFollow CreaTelecamera(Transform mira, ConfigTelecamera config, int livelloGiocatore, Vector3 partenza)
        {
            CreaTelecameraPrincipale(config, partenza);
            var go = new GameObject("TelecameraNerina");
            var cm = go.AddComponent<CinemachineCamera>();
            cm.Target.TrackingTarget = mira;
            var lente = LensSettings.Default;
            lente.FieldOfView = config.CampoVisivo;
            lente.NearClipPlane = config.PianoVicino;
            lente.FarClipPlane = config.PianoLontano;
            cm.Lens = lente;

            var orbita = go.AddComponent<CinemachineOrbitalFollow>();
            ImpostaOrbita(orbita, config);
            var composizione = go.AddComponent<CinemachineRotationComposer>();
            composizione.Damping = Vector2.one * config.SmorzamentoInseguimento;
            composizione.Composition.ScreenPosition = config.PosizioneSulloSchermo;
            ImpostaOstacoli(go.AddComponent<CinemachineDeoccluder>(), config, livelloGiocatore);
            return orbita;
        }

        static void CreaTelecameraPrincipale(ConfigTelecamera config, Vector3 partenza)
        {
            var go = new GameObject("TelecameraPrincipale") { tag = TagTelecamera };
            go.transform.position = partenza + new Vector3(0f, config.Distanza * 0.5f, -config.Distanza);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = config.CampoVisivo;
            cam.nearClipPlane = config.PianoVicino;
            cam.farClipPlane = config.PianoLontano;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            go.AddComponent<AudioListener>();
            go.AddComponent<CinemachineBrain>();
        }

        static void ImpostaOrbita(CinemachineOrbitalFollow orbita, ConfigTelecamera config)
        {
            orbita.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbita.Radius = config.Distanza;
            orbita.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            orbita.TrackerSettings.PositionDamping = Vector3.one * config.SmorzamentoInseguimento;
            orbita.HorizontalAxis.Range = new Vector2(-180f, 180f);
            orbita.HorizontalAxis.Wrap = true;
            orbita.HorizontalAxis.Value = 0f;
            orbita.HorizontalAxis.Recentering.Enabled = false;
            orbita.VerticalAxis.Range = new Vector2(config.BeccheggioMinimo, config.BeccheggioMassimo);
            orbita.VerticalAxis.Wrap = false;
            orbita.VerticalAxis.Value = config.BeccheggioIniziale;
            orbita.VerticalAxis.Center = config.BeccheggioIniziale;
            orbita.VerticalAxis.Recentering.Enabled = false;
        }

        static void ImpostaOstacoli(CinemachineDeoccluder deoccluder, ConfigTelecamera config, int livelloGiocatore)
        {
            deoccluder.CollideAgainst = Physics.DefaultRaycastLayers & ~(1 << livelloGiocatore);
            deoccluder.IgnoreTag = TagGiocatore;
            deoccluder.MinimumDistanceFromTarget = config.DistanzaMinima;
            var ostacoli = deoccluder.AvoidObstacles;
            ostacoli.Enabled = true;
            ostacoli.DistanceLimit = 0f;
            ostacoli.MinimumOcclusionTime = 0f;
            ostacoli.CameraRadius = config.RaggioCollisione;
            ostacoli.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            ostacoli.MaximumEffort = TentativiControOstacoli;
            ostacoli.Damping = config.SmorzamentoRitorno;
            ostacoli.DampingWhenOccluded = config.SmorzamentoVersoOstacolo;
            deoccluder.AvoidObstacles = ostacoli;
        }
    }
}
