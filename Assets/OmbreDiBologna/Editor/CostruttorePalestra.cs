using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Ricostruisce da zero la scena di prova del movimento: blocchi grigi, scale, rampe, un passaggio basso, muri,
    /// muri d'arrampicata, tetti, ostacoli bassi e, oltre il bordo nord, il canale dei tintori con vasche e tuffi.
    /// </summary>
    public static class CostruttorePalestra
    {
        public const string PercorsoScena = AssetGenerati.CartellaScene + "/Palestra.unity";
        const string Menu = "Ombre/Ricostruisci Palestra";

        const float LatoPavimento = 80f;
        const float SpessorePavimento = 1f;
        const float LatoCasella = 2f;
        static readonly Vector3 Partenza = Vector3.zero;

        static readonly float[] AltezzeBlocchi = { 0.25f, 0.5f, 1f, 1.5f, 2f, 3f, 5f, 8f };
        const float LatoBlocco = 2f;
        const float PassoBlocchi = 3f;
        const float FilaBlocchiZ = 8f;

        const int Gradini = 10;
        const float AlzataGradino = 0.25f;
        const float PedataGradino = 0.4f;
        const float LarghezzaScala = 3f;
        static readonly Vector3 InizioScala = new(-16f, 0f, -4f);

        static readonly float[] PendenzeRampe = { 20f, 40f, 55f };
        const float LunghezzaRampa = 8f;
        const float LarghezzaRampa = 3f;
        const float SpessoreRampa = 0.4f;
        const float PassoRampe = 4.5f;
        static readonly Vector3 InizioRampe = new(12f, 0f, -6f);

        const float AltezzaPassaggioBasso = 1.35f;
        const float LunghezzaPassaggioBasso = 6f;
        const float LarghezzaPassaggioBasso = 2f;
        const float SpessoreMuretto = 0.5f;
        static readonly Vector3 CentroPassaggioBasso = new(0f, 0f, -10f);

        const float AltezzaMuro = 6f;
        const float LunghezzaMuro = 24f;
        const float SpessoreMuro = 1f;
        const float FondoZ = 24f;
        const float LarghezzaCorridoio = 2.5f;
        const float LunghezzaCorridoio = 12f;
        static readonly Vector3 InizioCorridoio = new(-6f, 0f, -18f);

        const int ColonnePerLato = 3;
        const float LatoColonna = 0.6f;
        const float AltezzaColonna = 4f;
        const float PassoColonne = 3f;
        static readonly Vector3 InizioColonne = new(-20f, 0f, 10f);

        static readonly Vector3 DirezioneSole = new(50f, -35f, 0f);
        const float IntensitaSole = 1.3f;
        static readonly Color ColoreSole = new(1f, 0.96f, 0.88f);

        [MenuItem(Menu)]
        public static void DaMenu() => Debug.Log(Costruisci());

        /// <summary>Punto d'ingresso per -executeMethod in batchmode: esce con 0 se la scena è salvata.</summary>
        public static void DaRigaDiComando()
        {
            try
            {
                Debug.Log(Costruisci());
                EditorApplication.Exit(0);
            }
            catch (Exception errore)
            {
                Debug.LogException(errore);
                EditorApplication.Exit(1);
            }
        }

        public static string Costruisci()
        {
            AssetGenerati.AssicuraCartella(AssetGenerati.CartellaScene);
            var movimento = AssetGenerati.Configurazione<ConfigMovimento>("ConfigMovimento");
            var telecamera = AssetGenerati.Configurazione<ConfigTelecamera>("ConfigTelecamera");
            var arrampicata = AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata");
            var parkour = AssetGenerati.Configurazione<ConfigParkour>("ConfigParkour");
            var acqua = AssetGenerati.Configurazione<ConfigAcqua>("ConfigAcqua");
            var salute = AssetGenerati.Configurazione<ConfigSalute>("ConfigSalute");

            var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreaAmbiente();
            var materiali = new Tavolozza();
            var radice = new GameObject("Palestra").transform;
            CreaPavimento(radice);
            CreaFilaDiBlocchi(radice, materiali);
            CreaScala(radice, materiali.Medio);
            CreaRampe(radice, materiali.Chiaro);
            CreaPassaggioBasso(radice, materiali.Scuro);
            CreaMuriECorridoio(radice, materiali);
            CreaColonne(radice, materiali.Scuro);
            MuriDArrampicata.Crea(radice, materiali.Medio, materiali.Legno);
            PercorsoTetti.Crea(radice, materiali.Chiaro, materiali.Medio, materiali.Legno);
            PercorsoOstacoli.Crea(radice, materiali.Scuro, materiali.Legno);
            CanaleDeiTintori.Crea(radice, new CanaleDeiTintori.Materiali(materiali.Chiaro, materiali.Medio, materiali.Scuro, materiali.Legno));
            CostruttoreNerina.Crea(Partenza, movimento, arrampicata, parkour, telecamera, acqua, salute);

            if (!EditorSceneManager.SaveScene(scena, PercorsoScena))
                throw new InvalidOperationException($"Salvataggio di {PercorsoScena} non riuscito.");
            AggiungiAllaBuild(PercorsoScena);
            AssetDatabase.SaveAssets();
            return $"Scena salvata in {PercorsoScena}";
        }

        sealed class Tavolozza
        {
            public readonly Material Chiaro = MaterialiPalestra.TintaUnita("Palestra_Chiaro", MaterialiPalestra.BloccoChiaro);
            public readonly Material Medio = MaterialiPalestra.TintaUnita("Palestra_Medio", MaterialiPalestra.BloccoMedio);
            public readonly Material Scuro = MaterialiPalestra.TintaUnita("Palestra_Scuro", MaterialiPalestra.BloccoScuro);
            public readonly Material Legno = MaterialiPalestra.TintaUnita("Palestra_Legno", MaterialiPalestra.Legno);
        }

        static void CreaAmbiente()
        {
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            var sole = new GameObject("Sole").AddComponent<Light>();
            sole.type = LightType.Directional;
            sole.intensity = IntensitaSole;
            sole.color = ColoreSole;
            sole.shadows = LightShadows.Soft;
            sole.transform.rotation = Quaternion.Euler(DirezioneSole);
            RenderSettings.sun = sole;
        }

        static void CreaPavimento(Transform radice)
        {
            var materiale = MaterialiPalestra.Scacchiera("Palestra_Pavimento", LatoPavimento, LatoCasella);
            Blocco("Pavimento", radice, new Vector3(0f, -SpessorePavimento * 0.5f, 0f),
                new Vector3(LatoPavimento, SpessorePavimento, LatoPavimento), materiale);
        }

        static void CreaFilaDiBlocchi(Transform radice, Tavolozza materiali)
        {
            var fila = Gruppo("Blocchi di altezze diverse", radice);
            var inizioX = -PassoBlocchi * (AltezzeBlocchi.Length - 1) * 0.5f;
            for (var i = 0; i < AltezzeBlocchi.Length; i++)
            {
                var h = AltezzeBlocchi[i];
                var materiale = i % 2 == 0 ? materiali.Chiaro : materiali.Medio;
                Appoggiato($"Blocco {h} m", fila, new Vector3(inizioX + i * PassoBlocchi, 0f, FilaBlocchiZ),
                    new Vector3(LatoBlocco, h, LatoBlocco), materiale);
            }
        }

        static void CreaScala(Transform radice, Material materiale)
        {
            var scala = Gruppo("Scala", radice);
            for (var i = 0; i < Gradini; i++)
            {
                var alzata = AlzataGradino * (i + 1);
                var centro = InizioScala + new Vector3(0f, 0f, PedataGradino * (i + 0.5f));
                Appoggiato($"Gradino {i + 1}", scala, centro, new Vector3(LarghezzaScala, alzata, PedataGradino), materiale);
            }
        }

        static void CreaRampe(Transform radice, Material materiale)
        {
            var rampe = Gruppo("Rampe", radice);
            for (var i = 0; i < PendenzeRampe.Length; i++)
            {
                var angolo = PendenzeRampe[i];
                var radianti = angolo * Mathf.Deg2Rad;
                var semi = LunghezzaRampa * 0.5f;
                var centro = InizioRampe + new Vector3(i * PassoRampe, semi * Mathf.Sin(radianti), semi * Mathf.Cos(radianti));
                var rampa = Blocco($"Rampa {angolo}°", rampe, centro,
                    new Vector3(LarghezzaRampa, SpessoreRampa, LunghezzaRampa), materiale);
                rampa.rotation = Quaternion.Euler(-angolo, 0f, 0f);
            }
        }

        static void CreaPassaggioBasso(Transform radice, Material materiale)
        {
            var passaggio = Gruppo($"Passaggio basso {AltezzaPassaggioBasso} m", radice);
            var lato = (LarghezzaPassaggioBasso + SpessoreMuretto) * 0.5f;
            var dimensioniLato = new Vector3(SpessoreMuretto, AltezzaPassaggioBasso, LunghezzaPassaggioBasso);
            Appoggiato("Lato sinistro", passaggio, CentroPassaggioBasso + Vector3.left * lato, dimensioniLato, materiale);
            Appoggiato("Lato destro", passaggio, CentroPassaggioBasso + Vector3.right * lato, dimensioniLato, materiale);
            var larghezzaTetto = LarghezzaPassaggioBasso + SpessoreMuretto * 2f;
            Blocco("Tetto", passaggio, CentroPassaggioBasso + Vector3.up * (AltezzaPassaggioBasso + SpessoreMuretto * 0.5f),
                new Vector3(larghezzaTetto, SpessoreMuretto, LunghezzaPassaggioBasso), materiale);
        }

        static void CreaMuriECorridoio(Transform radice, Tavolozza materiali)
        {
            var muri = Gruppo("Muri", radice);
            Appoggiato("Muro di fondo", muri, new Vector3(0f, 0f, FondoZ),
                new Vector3(LunghezzaMuro, AltezzaMuro, SpessoreMuro), materiali.Medio);
            var lato = (LarghezzaCorridoio + SpessoreMuro) * 0.5f;
            var centro = InizioCorridoio + Vector3.forward * (LunghezzaCorridoio * 0.5f);
            var dimensioni = new Vector3(SpessoreMuro, AltezzaMuro, LunghezzaCorridoio);
            Appoggiato("Corridoio, muro sinistro", muri, centro + Vector3.left * lato, dimensioni, materiali.Chiaro);
            Appoggiato("Corridoio, muro destro", muri, centro + Vector3.right * lato, dimensioni, materiali.Chiaro);
            var fondo = InizioCorridoio + Vector3.back * (SpessoreMuro * 0.5f);
            Appoggiato("Corridoio, fondo cieco", muri, fondo,
                new Vector3(LarghezzaCorridoio + SpessoreMuro * 2f, AltezzaMuro, SpessoreMuro), materiali.Chiaro);
        }

        static void CreaColonne(Transform radice, Material materiale)
        {
            var colonne = Gruppo("Colonne", radice);
            for (var x = 0; x < ColonnePerLato; x++)
            for (var z = 0; z < ColonnePerLato; z++)
            {
                var centro = InizioColonne + new Vector3(x * PassoColonne, 0f, z * PassoColonne);
                Appoggiato($"Colonna {x}-{z}", colonne, centro, new Vector3(LatoColonna, AltezzaColonna, LatoColonna), materiale);
            }
        }

        static void AggiungiAllaBuild(string percorso)
        {
            var altre = EditorBuildSettings.scenes.Where(s => s.path != percorso);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(percorso, true) }.Concat(altre).ToArray();
        }
    }
}
