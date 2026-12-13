using System.IO;
using NUnit.Framework;
using OmbreDiBologna.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le scelte di peso della build Web: compressione e fallback, stripping, IL2CPP per la dimensione. I test cambiano
    /// i PlayerSettings, quindi li salvano prima e li rimettono nel TearDown: il progetto non deve restare toccato.
    /// </summary>
    public class BuildWebTest
    {
        static NamedBuildTarget Web => NamedBuildTarget.WebGL;

        WebGLCompressionFormat compressione;
        bool fallback;
        bool caching;
        ManagedStrippingLevel stripping;
        Il2CppCodeGeneration generazione;
        bool strippingMotore;
        WebGLExceptionSupport eccezioni;
        string modello;

        [SetUp]
        public void Prepara()
        {
            compressione = PlayerSettings.WebGL.compressionFormat;
            fallback = PlayerSettings.WebGL.decompressionFallback;
            caching = PlayerSettings.WebGL.dataCaching;
            stripping = PlayerSettings.GetManagedStrippingLevel(Web);
            generazione = PlayerSettings.GetIl2CppCodeGeneration(Web);
            strippingMotore = PlayerSettings.stripEngineCode;
            eccezioni = PlayerSettings.WebGL.exceptionSupport;
            modello = PlayerSettings.WebGL.template;
        }

        [TearDown]
        public void Ripristina()
        {
            PlayerSettings.WebGL.compressionFormat = compressione;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.WebGL.dataCaching = caching;
            PlayerSettings.SetManagedStrippingLevel(Web, stripping);
            PlayerSettings.SetIl2CppCodeGeneration(Web, generazione);
            PlayerSettings.stripEngineCode = strippingMotore;
            PlayerSettings.WebGL.exceptionSupport = eccezioni;
            PlayerSettings.WebGL.template = modello;
        }

        [Test]
        public void ApplicaLeImpostazioniDelWeb()
        {
            BuildGioco.ApplicaImpostazioniWeb();

            Assert.AreEqual(WebGLCompressionFormat.Brotli, PlayerSettings.WebGL.compressionFormat, "compressione");
            Assert.IsTrue(PlayerSettings.WebGL.decompressionFallback, "fallback di decompressione (itch.io non manda gli header)");
            Assert.IsTrue(PlayerSettings.WebGL.dataCaching, "cache dei dati");
            Assert.AreEqual(ManagedStrippingLevel.High, PlayerSettings.GetManagedStrippingLevel(Web), "stripping gestito");
            Assert.AreEqual(Il2CppCodeGeneration.OptimizeSize, PlayerSettings.GetIl2CppCodeGeneration(Web), "generazione del codice IL2CPP");
            Assert.AreEqual(WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly, PlayerSettings.WebGL.exceptionSupport, "eccezioni");
            Assert.IsTrue(PlayerSettings.stripEngineCode, "stripping del motore");
            Assert.AreEqual("PROJECT:OmbreDiBologna", PlayerSettings.WebGL.template, "il modello della pagina Web");
        }

        [Test]
        public void IlModelloWebHaISegnapostiDelCaricamento()
        {
            Assert.IsTrue(File.Exists(ImpostazioniBuild.PercorsoModelloWeb), $"{ImpostazioniBuild.PercorsoModelloWeb} manca");
            var pagina = File.ReadAllText(ImpostazioniBuild.PercorsoModelloWeb);
            StringAssert.Contains("{{{ LOADER_FILENAME }}}", pagina, "il loader di Unity con il fallback di decompressione");
            StringAssert.Contains("{{{ DATA_FILENAME }}}", pagina, "il data della build");
            StringAssert.Contains("createUnityInstance", pagina, "l'avvio del giocatore");
            StringAssert.Contains("Ombre di Bologna", pagina, "il titolo della pagina");
            StringAssert.Contains("unity-progress-bar-full", pagina, "la barra che si riempie");
        }

        [Test]
        public void IlLinkXmlPreservaIlGiocoENewtonsoft()
        {
            Assert.IsTrue(File.Exists(ImpostazioniBuild.PercorsoLinkXml), $"{ImpostazioniBuild.PercorsoLinkXml} manca");
            var testo = File.ReadAllText(ImpostazioniBuild.PercorsoLinkXml);
            StringAssert.Contains("fullname=\"OmbreDiBologna\"", testo, "l'assembly del gioco");
            StringAssert.Contains("fullname=\"Newtonsoft.Json\"", testo, "Newtonsoft.Json: i salvataggi si deserializzano per tipo");
            StringAssert.Contains("preserve=\"all\"", testo, "preserva tutto, non solo i tipi usati dal codice");
        }
    }
}
