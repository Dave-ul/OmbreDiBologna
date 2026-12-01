using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le build del gioco: Web (la consegna del contest, con lo ZIP pronto per itch.io) e Linux. Le scene sono quelle
    /// abilitate in EditorBuildSettings; la Web comprime in Gzip con il Decompression Fallback, perché itch.io non manda
    /// gli header di compressione. In batchmode, se la build fallisce, esce con codice diverso da zero.
    /// </summary>
    public static class BuildGioco
    {
        [MenuItem("Ombre/Build/Web")]
        public static void Web()
        {
            var riuscita = false;
            try
            {
                riuscita = CostruisciWeb();
            }
            catch (Exception errore)
            {
                Debug.LogError($"Build Web fallita: {errore}");
            }
            Concludi(riuscita);
        }

        [MenuItem("Ombre/Build/Linux")]
        public static void Linux()
        {
            var riuscita = false;
            try
            {
                riuscita = CostruisciLinux();
            }
            catch (Exception errore)
            {
                Debug.LogError($"Build Linux fallita: {errore}");
            }
            Concludi(riuscita);
        }

        /// <summary>La build Web e il suo ZIP: vero se sono venuti entrambi.</summary>
        public static bool CostruisciWeb()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            if (!Costruisci(BuildTarget.WebGL, ImpostazioniBuild.CartellaWeb)) return false;
            var zip = Zippa();
            if (zip == null) return false;
            Riporta(zip);
            return true;
        }

        /// <summary>La build Linux a 64 bit.</summary>
        public static bool CostruisciLinux()
        {
            if (!Costruisci(BuildTarget.StandaloneLinux64, ImpostazioniBuild.EseguibileLinux)) return false;
            Debug.Log($"Build Linux: {Megabyte(DimensioneCartella(ImpostazioniBuild.CartellaLinux)):F1} MB");
            return true;
        }

        static bool Costruisci(BuildTarget bersaglio, string uscita)
        {
            Directory.CreateDirectory(ImpostazioniBuild.CartellaBuild);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = SceneAbilitate(),
                locationPathName = uscita,
                target = bersaglio,
                options = BuildOptions.None,
            });
            if (report != null && report.summary.result == BuildResult.Succeeded) return true;
            var esito = report != null ? report.summary.result.ToString() : "nessun resoconto";
            Debug.LogError($"Build {bersaglio} non riuscita: {esito}");
            return false;
        }

        /// <summary>Le scene della build, nell'ordine di EditorBuildSettings: quella del menu per prima.</summary>
        static string[] SceneAbilitate()
        {
            var scene = EditorBuildSettings.scenes.Where(scena => scena.enabled).Select(scena => scena.path).ToArray();
            if (scene.Length == 0) throw new InvalidOperationException("nessuna scena abilitata in EditorBuildSettings");
            return scene;
        }

        /// <summary>Lo ZIP per itch.io, con l'indice alla radice; null se la build non ha l'indice.</summary>
        static string Zippa()
        {
            var cartella = ImpostazioniBuild.CartellaWeb;
            var indice = Path.Combine(cartella, ImpostazioniBuild.Indice);
            if (!File.Exists(indice))
            {
                Debug.LogError($"Build Web: manca {indice}");
                return null;
            }
            var zip = ImpostazioniBuild.PercorsoZip;
            if (File.Exists(zip)) File.Delete(zip);
            ZipFile.CreateFromDirectory(cartella, zip, System.IO.Compression.CompressionLevel.Optimal, false);
            return zip;
        }

        static void Riporta(string zip)
        {
            var cartella = ImpostazioniBuild.CartellaWeb;
            Debug.Log($"Build Web: cartella {Megabyte(DimensioneCartella(cartella)):F1} MB, "
                      + $"ZIP {Megabyte(new FileInfo(zip).Length):F1} MB in {zip}");
            Debug.Log($"Build Web: l'indice nello ZIP è {ImpostazioniBuild.PercorsoNelloZip(cartella, ImpostazioniBuild.IndiceWeb)}");
        }

        static long DimensioneCartella(string cartella)
        {
            if (!Directory.Exists(cartella)) return 0;
            return Directory.GetFiles(cartella, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length);
        }

        static double Megabyte(long byteInteri) => byteInteri / (1024.0 * 1024.0);

        static void Concludi(bool riuscita)
        {
            if (Application.isBatchMode) EditorApplication.Exit(riuscita ? 0 : 1);
        }
    }
}
