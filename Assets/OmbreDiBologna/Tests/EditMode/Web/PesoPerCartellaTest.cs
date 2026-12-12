using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il peso dello ZIP per cartella: gli asset del gioco per cartella e sottocartella, i pacchetti uno per pacchetto, le
    /// risorse interne di Unity insieme, dal più pesante, con il totale e i numeri sempre col punto.
    /// </summary>
    public class PesoPerCartellaTest
    {
        CultureInfo lingua;

        [SetUp]
        public void Prepara()
        {
            lingua = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("it-IT");
        }

        [TearDown]
        public void Pulisci() => Thread.CurrentThread.CurrentCulture = lingua;

        [Test]
        public void Gruppo_CartellaESottocartellaDelGioco()
        {
            Assert.AreEqual("Assets/OmbreDiBologna/Generati/MeshUnite",
                PesoPerCartella.GruppoDi("Assets/OmbreDiBologna/Generati/MeshUnite/Isolato_01.asset"));
            Assert.AreEqual("Assets/OmbreDiBologna/Audio/Effetti",
                PesoPerCartella.GruppoDi("Assets/OmbreDiBologna/Audio/Effetti/Passo_1.ogg"));
        }

        [Test]
        public void Gruppo_PacchettoUnoPerPacchetto()
        {
            Assert.AreEqual("Packages/com.unity.render-pipelines.universal",
                PesoPerCartella.GruppoDi("Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader"));
        }

        [Test]
        public void Gruppo_AltriAssetSottoAssets()
        {
            Assert.AreEqual("Assets/Settings", PesoPerCartella.GruppoDi("Assets/Settings/PC_RPAsset.asset"));
        }

        [Test]
        public void Gruppo_RisorseInterneDiUnity()
        {
            Assert.AreEqual(PesoPerCartella.RisorseInterne, PesoPerCartella.GruppoDi(""));
            Assert.AreEqual(PesoPerCartella.RisorseInterne, PesoPerCartella.GruppoDi(null));
            Assert.AreEqual(PesoPerCartella.RisorseInterne, PesoPerCartella.GruppoDi("Library/unity default resources"));
        }

        [Test]
        public void Raggruppa_SommaEOrdinaDalPiuPesante()
        {
            var asset = new List<KeyValuePair<string, long>>
            {
                new("Assets/OmbreDiBologna/Audio/Effetti/a.ogg", 300),
                new("Assets/OmbreDiBologna/Audio/Effetti/b.ogg", 200),
                new("Assets/OmbreDiBologna/Generati/MeshUnite/c.asset", 1000),
                new("", 50),
            };
            var pesi = PesoPerCartella.Raggruppa(asset);
            Assert.AreEqual(3, pesi.Count);
            Assert.AreEqual("Assets/OmbreDiBologna/Generati/MeshUnite", pesi[0].Cartella);
            Assert.AreEqual(1000, pesi[0].Byte);
            Assert.AreEqual(500, pesi.Single(p => p.Cartella == "Assets/OmbreDiBologna/Audio/Effetti").Byte);
            Assert.AreEqual(50, pesi.Single(p => p.Cartella == PesoPerCartella.RisorseInterne).Byte);
        }

        [Test]
        public void Tsv_HaIntestazioneRigheETotale()
        {
            var asset = new List<KeyValuePair<string, long>>
            {
                new("Assets/OmbreDiBologna/Audio/Effetti/a.ogg", 1024 * 1024),
                new("Packages/com.unity.inputsystem/x.dll", 512 * 1024),
            };
            var tsv = PesoPerCartella.Tsv(asset);
            var righe = tsv.Split('\n').Where(r => r.Length > 0).ToArray();
            Assert.AreEqual("cartella\tbyte\tMB", righe[0]);
            StringAssert.StartsWith("Assets/OmbreDiBologna/Audio/Effetti\t1048576\t1.0", righe[1]);
            StringAssert.StartsWith("TOTALE\t1572864\t1.5", righe[righe.Length - 1]);
        }

        [Test]
        public void Tsv_Vuoto_HaSoloIntestazioneETotaleZero()
        {
            var righe = PesoPerCartella.Tsv(new List<KeyValuePair<string, long>>()).Split('\n')
                .Where(r => r.Length > 0).ToArray();
            Assert.AreEqual(2, righe.Length);
            StringAssert.StartsWith("TOTALE\t0\t0.0", righe[1]);
        }
    }
}
