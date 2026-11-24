using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Costruisce la pianta del 1506 dai file in Dati/, ne scrive il riepilogo e la disegna in Docs/pianta-1506.svg.</summary>
    public static class StrumentiPianta
    {
        const string CartellaDati = "Assets/OmbreDiBologna/Dati";
        const string PercorsoConfig = "Assets/OmbreDiBologna/Generati/Config/ConfigPianta.asset";
        const string FileOsm = "pianta-osm.geojson";
        const string FileCorrezioni = "correzioni-1506.tsv";
        const string FileDisegno = "Docs/pianta-1506.svg";

        [MenuItem("Ombre/Pianta storica/Controlla e disegna")]
        public static void ControllaEDisegna()
        {
            var config = Config();
            var pianta = Costruisci(config);
            var radice = Path.GetDirectoryName(Application.dataPath)!;
            File.WriteAllText(Path.Combine(radice, FileDisegno), DisegnoPianta.Svg(pianta));
            Debug.Log(Riepilogo(pianta, config));
            foreach (var inutile in pianta.CorrezioniInutili)
                Debug.LogWarning($"Correzione senza effetto: {inutile}");
        }

        /// <summary>Per la riga di comando: -executeMethod OmbreDiBologna.Editor.StrumentiPianta.DaRigaDiComando</summary>
        public static void DaRigaDiComando()
        {
            try
            {
                ControllaEDisegna();
                EditorApplication.Exit(0);
            }
            catch (Exception errore)
            {
                Debug.LogException(errore);
                EditorApplication.Exit(1);
            }
        }

        public static PiantaStorica Costruisci(ConfigPianta config)
        {
            var osm = LettoreGeoJson.Leggi(File.ReadAllText(Path.Combine(CartellaDati, FileOsm)));
            var correzioni = LettoreCorrezioni.Leggi(File.ReadAllText(Path.Combine(CartellaDati, FileCorrezioni)));
            return PiantaStorica.Costruisci(osm, correzioni, config);
        }

        /// <summary>La configurazione si crea solo se manca, così le regolazioni fatte a mano restano.</summary>
        public static ConfigPianta Config()
        {
            var config = AssetDatabase.LoadAssetAtPath<ConfigPianta>(PercorsoConfig);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<ConfigPianta>();
            AssetDatabase.CreateAsset(config, PercorsoConfig);
            AssetDatabase.SaveAssets();
            return config;
        }

        static string Riepilogo(PiantaStorica pianta, ConfigPianta config)
        {
            var aree = pianta.Isolati.Select(i => Geometria2D.Area(i.Contorno) / (config.Scala * config.Scala)).OrderBy(a => a).ToList();
            var mediana = aree.Count > 0 ? aree[aree.Count / 2] : 0f;
            return $"Pianta 1506 (scala {config.Scala}): {pianta.Isolati.Count} isolati (mediana {mediana:0} m² reali), " +
                   $"{pianta.FaccePiazza.Count} facce di piazza, {pianta.Isolati.Sum(i => i.Buchi.Count)} piazze chiuse negli isolati, {pianta.Strade.Count} tratti di strada, " +
                   $"{pianta.Canali.Count(c => !c.Coperto)} tratti di canale scoperti su {pianta.Canali.Count}, " +
                   $"{pianta.Piazze.Count} piazze, {pianta.Porte.Count} porte. Disegno in {FileDisegno}.";
        }
    }
}
