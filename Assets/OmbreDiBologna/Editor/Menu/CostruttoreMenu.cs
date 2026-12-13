using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Ricostruisce da zero il menu principale: la pianta antica velata come sfondo, il titolo con il capolettera, le voci
    /// Continua, Nuova partita, Opzioni ed Esci e il pannello delle opzioni riusato dalla pausa. La scena va in testa alla
    /// build. Ha bisogno del <see cref="DatiMappa"/> e della pianta: ricostruisci Bologna 1506 prima.
    /// </summary>
    public static class CostruttoreMenu
    {
        public const string PercorsoScena = AssetGenerati.CartellaScene + "/MenuPrincipale.unity";
        const string Menu = "Ombre/Ricostruisci Menu";
        const string PercorsoMenu = "Assets/OmbreDiBologna/Dati/Interfaccia/Menu.uxml";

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
            CostruttoreAudio.Prepara();
            var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreaTelecamera();
            var dati = AssetDatabase.LoadAssetAtPath<DatiMappa>(CostruttoreMappa.PercorsoDati)
                       ?? throw new InvalidOperationException($"Manca {CostruttoreMappa.PercorsoDati}: ricostruisci Bologna 1506 prima.");
            var gestore = new GameObject("Opzioni di gioco").AddComponent<GestoreOpzioni>();
            gestore.Imposta(AssetGenerati.Configurazione<ConfigOpzioni>("ConfigOpzioni"), null, null);
            var documentoOpzioni = CostruttoreSchermate.CreaDocumento("Opzioni", CostruttoreSchermate.PercorsoOpzioni,
                CostruttoreSchermate.OrdinamentoOpzioni);
            var opzioni = documentoOpzioni.gameObject.AddComponent<PannelloOpzioni>();
            opzioni.Imposta(gestore);
            var documento = CostruttoreSchermate.CreaDocumento("Menu", PercorsoMenu);
            var menu = documento.gameObject.AddComponent<MenuPrincipale>();
            menu.Imposta(dati, AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"), opzioni);
            menu.ImpostaComandi(CostruttoreSchermate.CreaPannelloComandi());
            CostruttoreSchermate.CreaCaricamento();
            CostruttoreAudio.PerMenu(new GameObject("Audio").transform);

            if (!EditorSceneManager.SaveScene(scena, PercorsoScena))
                throw new InvalidOperationException($"Salvataggio di {PercorsoScena} non riuscito.");
            AmbienteScena.AggiungiAllaBuild(PercorsoScena, true);
            AssetDatabase.SaveAssets();
            return $"Scena salvata in {PercorsoScena}";
        }

        /// <summary>Una telecamera sola, scura: l'interfaccia è un overlay e non ne ha bisogno, ma la scena sì.</summary>
        static void CreaTelecamera()
        {
            var go = new GameObject("Telecamera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x2b, 0x21, 0x18, 0xff);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, -10f), Quaternion.identity);
        }
    }
}
