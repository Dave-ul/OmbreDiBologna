using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Ricostruisce da zero la città di prova: otto isolati di case a schiera con portici e tetti in coppi attorno a
    /// una piazza. La scena comune "Città" tiene cielo, sole, selciato e Lucio; gli isolati, ognuno con la sua mesh
    /// unita, stanno nella scena del loro quartiere, aperta in modo additivo da <see cref="CaricatoreQuartieri"/>.
    /// </summary>
    public static class CostruttoreCitta
    {
        public const string PercorsoScena = AssetGenerati.CartellaScene + "/Citta.unity";
        public const string CartellaQuartieri = AssetGenerati.CartellaScene + "/Citta";
        const string Menu = "Ombre/Ricostruisci Città";
        const float SpessoreSelciato = 1f;
        const float SpessoreLastricato = 0.02f;
        const float ByteInMegabyte = 1024f * 1024f;

        [MenuItem(Menu)]
        public static void DaMenu() => Debug.Log(Costruisci());

        /// <summary>Punto d'ingresso per -executeMethod in batchmode: esce con 0 se le scene sono salvate.</summary>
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

        public static string PercorsoQuartiere(Quartiere quartiere) => $"{CartellaQuartieri}/{Quartieri.NomeScena(quartiere)}.unity";

        public static string Costruisci()
        {
            AssetGenerati.AssicuraCartella(CartellaQuartieri);
            var citta = AssetGenerati.Configurazione<ConfigCitta>("ConfigCitta");
            var confini = AssetGenerati.Configurazione<ConfigQuartieri>("ConfigQuartieri");
            var errori = confini.Errori();
            if (errori.Count > 0) throw new InvalidOperationException("ConfigQuartieri: " + string.Join(" ", errori));
            var pianta = new PianoCitta(citta);
            var case_ = DisposizioneCitta.Case(citta, pianta);

            var comune = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AmbienteScena.CreaCieloESole();
            var materiali = new MaterialiCitta(citta);
            var catalogo = new CatalogoMesh(citta);
            var archivio = new ArchivioMeshUnite();
            CreaSuolo(Gruppo("Città", null), pianta, materiali);
            CreaCaricatore();
            CreaLucio(pianta.Piazza.Centro);

            var radici = Quartieri.Tutti.ToDictionary(q => q, q => Gruppo(Quartieri.Nome(q), null));
            var isolati = CreaIsolati(pianta, confini, radici);
            var costruttore = new CostruttoreCasa(citta, materiali, catalogo);
            foreach (var casa in case_) costruttore.Crea(casa, isolati[casa.Isolato]);
            var appigli = radici.Values.Sum(r => r.GetComponentsInChildren<Appiglio>().Length);
            var unite = isolati.Select((isolato, i) => UnioneIsolato.Unisci(isolato, $"Isolato_{i}", archivio)).ToList();
            var tolte = catalogo.RimuoviNonUsate() + archivio.RimuoviNonUsate();

            // Una scena additiva nuova si crea solo con le altre già salvate su disco.
            Salva(comune, PercorsoScena);
            var pesi = SalvaQuartieri(radici);
            SceneManager.SetActiveScene(comune);
            Salva(comune, PercorsoScena);
            AmbienteScena.AggiungiAllaBuild(PercorsoScena, false);
            foreach (var quartiere in Quartieri.Tutti) AmbienteScena.AggiungiAllaBuild(PercorsoQuartiere(quartiere), false);
            AssetDatabase.SaveAssets();
            return Resoconto(pianta, case_.Count, appigli, unite, tolte, pesi, archivio.Byte());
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

        static void CreaCaricatore()
        {
            var nomi = Quartieri.Tutti.Select(Quartieri.NomeScena).ToArray();
            new GameObject("Quartieri").AddComponent<CaricatoreQuartieri>().Imposta(nomi);
        }

        /// <summary>Ogni isolato sotto la radice del quartiere in cui cade il suo centro, visto dalla piazza.</summary>
        static Transform[] CreaIsolati(PianoCitta pianta, ConfigQuartieri confini, Dictionary<Quartiere, Transform> radici)
        {
            var isolati = new Transform[pianta.Isolati.Count];
            for (var i = 0; i < isolati.Length; i++)
            {
                var quartiere = Quartieri.Di(pianta.Isolati[i].Centro, pianta.Piazza.Centro, confini);
                isolati[i] = Gruppo($"Isolato {i}", radici[quartiere]);
                isolati[i].gameObject.isStatic = true;
            }
            return isolati;
        }

        /// <summary>Sposta ogni radice in una scena nuova del suo quartiere e la salva; torna i byte di ciascuna.</summary>
        static Dictionary<Quartiere, long> SalvaQuartieri(Dictionary<Quartiere, Transform> radici)
        {
            var pesi = new Dictionary<Quartiere, long>();
            foreach (var (quartiere, radice) in radici)
            {
                var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.MoveGameObjectToScene(radice.gameObject, scena);
                var percorso = PercorsoQuartiere(quartiere);
                Salva(scena, percorso);
                pesi[quartiere] = new FileInfo(percorso).Length;
            }
            return pesi;
        }

        static void Salva(Scene scena, string percorso)
        {
            if (!EditorSceneManager.SaveScene(scena, percorso))
                throw new InvalidOperationException($"Salvataggio di {percorso} non riuscito.");
        }

        static string Resoconto(PianoCitta pianta, int case_, int appigli, List<UnioneIsolato.Esito> unite, int tolte,
            Dictionary<Quartiere, long> pesi, long byteMesh)
        {
            var scene = string.Join(", ", pesi.Select(p => $"{Quartieri.Nome(p.Key)} {Mega(p.Value)}"));
            return $"Scene salvate in {PercorsoScena} ({Mega(new FileInfo(PercorsoScena).Length)}) e {CartellaQuartieri}: {scene}. " +
                   $"{pianta.Isolati.Count} isolati, {case_} case, {appigli} appigli, {unite.Sum(u => u.Pezzi)} pezzi uniti in " +
                   $"{unite.Sum(u => u.Vertici)} vertici ({Mega(byteMesh)} di mesh unite), {unite.Sum(u => u.OggettiTolti)} " +
                   $"oggetti vuoti tolti, {tolte} mesh vecchie tolte";
        }

        static string Mega(long byteSuDisco) => $"{byteSuDisco / ByteInMegabyte:0.00} MB";

        static void CreaLucio(Vector3 partenza)
        {
            CostruttoreLucio.Crea(partenza,
                AssetGenerati.Configurazione<ConfigMovimento>("ConfigMovimento"),
                AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata"),
                AssetGenerati.Configurazione<ConfigParkour>("ConfigParkour"),
                AssetGenerati.Configurazione<ConfigTelecamera>("ConfigTelecamera"),
                AssetGenerati.Configurazione<ConfigAcqua>("ConfigAcqua"),
                AssetGenerati.Configurazione<ConfigSalute>("ConfigSalute"));
        }
    }
}
