using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le build del gioco: Web (la consegna del contest, con lo ZIP pronto per itch.io) e Linux. Le scene sono quelle
    /// abilitate in EditorBuildSettings; le impostazioni del peso della Web stanno in <see cref="ApplicaImpostazioniWeb"/>
    /// e in <see cref="ImpostazioniBuild"/>. In batchmode, se la build fallisce, esce con codice diverso da zero.
    /// </summary>
    public static class BuildGioco
    {
        /// <summary>Il peso dello ZIP per cartella, scritto dopo la build Web.</summary>
        public const string PercorsoPeso = ImpostazioniBuild.CartellaBuild + "/peso-per-cartella.tsv";

        /// <summary>Il resoconto dell'ultima build, che Unity lascia in Library (fuori da git).</summary>
        public const string PercorsoUltimaBuild = "Library/LastBuild.buildreport";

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

        /// <summary>
        /// Il peso dell'ultima build rileggendo il suo resoconto da Library/LastBuild.buildreport: il file sta fuori da Assets,
        /// quindi non lo carica l'AssetDatabase ma la serializzazione dell'Editor. Se il file non c'è o non si legge, lo dice.
        /// </summary>
        [MenuItem("Ombre/Build/Peso per cartella dall'ultima build")]
        public static void PesoDallUltimaBuild()
        {
            var report = UltimaBuild();
            if (report == null)
            {
                Debug.LogError($"Peso per cartella: {PercorsoUltimaBuild} non si rilegge (manca, o la build è stata fatta con un'altra versione di Unity): rifai la build Web.");
                return;
            }
            if (!ScriviPeso(report)) Debug.LogError("Peso per cartella: la build non ha asset impacchettati da contare.");
        }

        /// <summary>Il resoconto dell'ultima build, se Library/LastBuild.buildreport si rilegge.</summary>
        static BuildReport UltimaBuild()
        {
            try
            {
                var oggetti = UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(PercorsoUltimaBuild);
                if (oggetti == null) return null;
                foreach (var oggetto in oggetti)
                    if (oggetto is BuildReport report) return report;
            }
            catch (Exception errore)
            {
                Debug.LogWarning($"Peso per cartella: {PercorsoUltimaBuild} non si legge ({errore.Message})");
            }
            return null;
        }

        /// <summary>
        /// Le impostazioni del Web che contano per il peso, dalle costanti di <see cref="ImpostazioniBuild"/>: Brotli col
        /// fallback di decompressione, cache dei dati, stripping gestito alto (con link.xml a proteggere i DTO),
        /// IL2CPP per la dimensione, sole eccezioni lanciate a mano, stripping del motore e la pagina Web del progetto
        /// (carta e barra del caricamento). Le stesse scelte sono scritte in
        /// ProjectSettings.asset per chi guarda le impostazioni del progetto: le due cose devono dire lo stesso.
        /// </summary>
        public static void ApplicaImpostazioniWeb()
        {
            PlayerSettings.WebGL.compressionFormat = ImpostazioniBuild.CompressioneWeb;
            PlayerSettings.WebGL.decompressionFallback = ImpostazioniBuild.FallbackDecompressione;
            PlayerSettings.WebGL.dataCaching = ImpostazioniBuild.CacheDatiWeb;
            PlayerSettings.WebGL.exceptionSupport = ImpostazioniBuild.EccezioniWeb;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ImpostazioniBuild.StrippingWeb);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, ImpostazioniBuild.GenerazioneCodiceWeb);
            PlayerSettings.stripEngineCode = ImpostazioniBuild.StrippingMotore;
            PlayerSettings.WebGL.template = ImpostazioniBuild.ModelloWeb;
            Debug.Log($"Build Web: compressione {ImpostazioniBuild.CompressioneWeb} col fallback, stripping "
                      + $"{ImpostazioniBuild.StrippingWeb}, IL2CPP {ImpostazioniBuild.GenerazioneCodiceWeb}, eccezioni "
                      + $"{ImpostazioniBuild.EccezioniWeb}, stripping del motore {ImpostazioniBuild.StrippingMotore}, "
                      + $"pagina {ImpostazioniBuild.ModelloWeb}.");
        }

        /// <summary>La build Web e il suo ZIP: vero se sono venuti entrambi.</summary>
        public static bool CostruisciWeb()
        {
            ApplicaImpostazioniWeb();
            var report = Costruisci(BuildTarget.WebGL, ImpostazioniBuild.CartellaWeb);
            if (report == null) return false;
            var zip = Zippa();
            if (zip == null) return false;
            Riporta(zip);
            ScriviPeso(report);
            return true;
        }

        /// <summary>La build Linux a 64 bit.</summary>
        public static bool CostruisciLinux()
        {
            if (Costruisci(BuildTarget.StandaloneLinux64, ImpostazioniBuild.EseguibileLinux) == null) return false;
            Debug.Log($"Build Linux: {Megabyte(DimensioneCartella(ImpostazioniBuild.CartellaLinux)):F1} MB");
            return true;
        }

        static BuildReport Costruisci(BuildTarget bersaglio, string uscita)
        {
            Directory.CreateDirectory(ImpostazioniBuild.CartellaBuild);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = SceneAbilitate(),
                locationPathName = uscita,
                target = bersaglio,
                options = BuildOptions.None,
            });
            if (report != null && report.summary.result == BuildResult.Succeeded) return report;
            var esito = report != null ? report.summary.result.ToString() : "nessun resoconto";
            Debug.LogError($"Build {bersaglio} non riuscita: {esito}");
            return null;
        }

        /// <summary>
        /// Il peso degli asset impacchettati, per cartella, in <see cref="PercorsoPeso"/>: ogni asset del BuildReport conta i
        /// suoi byte impacchettati (il sorgente, non la copia compressa nello ZIP), che è il numero giusto per decidere cosa
        /// alleggerire.
        /// </summary>
        static bool ScriviPeso(BuildReport report)
        {
            var asset = new List<KeyValuePair<string, long>>();
            if (report != null && report.packedAssets != null)
            {
                foreach (var pacchetto in report.packedAssets)
                {
                    if (pacchetto.contents == null) continue;
                    foreach (var contenuto in pacchetto.contents)
                    {
                        asset.Add(new KeyValuePair<string, long>(contenuto.sourceAssetPath, (long)contenuto.packedSize));
                    }
                }
            }
            if (asset.Count == 0) return false;
            Directory.CreateDirectory(ImpostazioniBuild.CartellaBuild);
            File.WriteAllText(PercorsoPeso, PesoPerCartella.Tsv(asset));
            var totale = asset.Sum(voce => voce.Value);
            Debug.Log($"Build: peso per cartella in {PercorsoPeso} ({asset.Count} asset, {Megabyte(totale):F1} MB)");
            return true;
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
