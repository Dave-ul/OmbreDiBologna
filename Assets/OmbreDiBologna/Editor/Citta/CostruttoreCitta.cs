using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Ricostruisce da zero la scena "Città": otto isolati di case a schiera con portici e tetti in coppi
    /// attorno a una piazza, su un selciato che copre strade e cortili. Nerina parte al centro della piazza.
    /// </summary>
    public static class CostruttoreCitta
    {
        public const string PercorsoScena = AssetGenerati.CartellaScene + "/Citta.unity";
        const string Menu = "Ombre/Ricostruisci Città";
        const float SpessoreSelciato = 1f;
        const float SpessoreLastricato = 0.02f;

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
            var citta = AssetGenerati.Configurazione<ConfigCitta>("ConfigCitta");
            var pianta = new PianoCitta(citta);
            var case_ = DisposizioneCitta.Case(citta, pianta);

            var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AmbienteScena.CreaCieloESole();
            var materiali = new MaterialiCitta(citta);
            var catalogo = new CatalogoMesh(citta);
            var radice = new GameObject("Città").transform;
            CreaSuolo(radice, pianta, materiali);
            CreaIsolati(radice, pianta, case_, new CostruttoreCasa(citta, materiali, catalogo));
            CreaNerina(pianta.Piazza.Centro);
            var tolte = catalogo.RimuoviNonUsate();

            if (!EditorSceneManager.SaveScene(scena, PercorsoScena))
                throw new InvalidOperationException($"Salvataggio di {PercorsoScena} non riuscito.");
            AmbienteScena.AggiungiAllaBuild(PercorsoScena, false);
            AssetDatabase.SaveAssets();
            return $"Scena salvata in {PercorsoScena}: {pianta.Isolati.Count} isolati, {case_.Count} case, " +
                   $"{radice.GetComponentsInChildren<Appiglio>().Length} appigli, {tolte} mesh vecchie tolte";
        }

        static void CreaSuolo(Transform radice, PianoCitta pianta, MaterialiCitta materiali)
        {
            var citta = pianta.Estensione;
            Blocco("Selciato", radice, citta.Centro + Vector3.down * (SpessoreSelciato * 0.5f),
                new Vector3(citta.LatoX, SpessoreSelciato, citta.LatoZ), materiali.Selciato);
            var piazza = pianta.Piazza;
            Decoro("Piazza", radice, piazza.Centro + Vector3.up * (SpessoreLastricato * 0.5f),
                new Vector3(piazza.LatoX, SpessoreLastricato, piazza.LatoZ), materiali.Lastricato);
        }

        static void CreaIsolati(Transform radice, PianoCitta pianta, List<Casa> case_, CostruttoreCasa costruttore)
        {
            var isolati = new Transform[pianta.Isolati.Count];
            for (var i = 0; i < isolati.Length; i++)
            {
                isolati[i] = Gruppo($"Isolato {i}", radice);
                isolati[i].gameObject.isStatic = true;
            }
            foreach (var casa in case_) costruttore.Crea(casa, isolati[casa.Isolato]);
        }

        static void CreaNerina(Vector3 partenza)
        {
            CostruttoreNerina.Crea(partenza,
                AssetGenerati.Configurazione<ConfigMovimento>("ConfigMovimento"),
                AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata"),
                AssetGenerati.Configurazione<ConfigParkour>("ConfigParkour"),
                AssetGenerati.Configurazione<ConfigTelecamera>("ConfigTelecamera"),
                AssetGenerati.Configurazione<ConfigAcqua>("ConfigAcqua"),
                AssetGenerati.Configurazione<ConfigSalute>("ConfigSalute"));
        }
    }
}
