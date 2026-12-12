using System.IO;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La scelta del livello di qualità della prova profilo: i nomi dei livelli nell'ordine dell'asset, il livello della
    /// piattaforma (il Web usa WebGL), il nome chiesto con <c>-qualita</c> e il ripiego quando non si trova.
    /// </summary>
    public class QualitaProfiloTest
    {
        const string Asset = @"%YAML 1.1
QualitySettings:
  m_CurrentQuality: 1
  m_QualitySettings:
  - serializedVersion: 4
    name: Mobile
    shadowDistance: 40
  - serializedVersion: 4
    name: PC
    shadowDistance: 40
  m_TextureMipmapLimitGroupNames: []
  m_PerPlatformDefaultQuality:
    Android: 0
    Standalone: 1
    WebGL: 0
";

        const string AssetConPipeline = @"QualitySettings:
  m_QualitySettings:
  - serializedVersion: 4
    name: Mobile
    customRenderPipeline: {fileID: 11400000, guid: aaaabbbbccccddddeeeeffff00001111,
      type: 2}
    excludedTargetPlatforms:
    - Standalone
  - serializedVersion: 4
    name: PC
    customRenderPipeline: {fileID: 0}
  m_PerPlatformDefaultQuality:
    WebGL: 0
";

        [Test]
        public void GuidPipelineDi_LeggeLaPipelineDelLivelloGiusto()
        {
            Assert.AreEqual("aaaabbbbccccddddeeeeffff00001111", QualitaProfilo.GuidPipelineDi(AssetConPipeline, 0));
            Assert.AreEqual("", QualitaProfilo.GuidPipelineDi(AssetConPipeline, 1));
            Assert.AreEqual("", QualitaProfilo.GuidPipelineDi(AssetConPipeline, 5));
            Assert.AreEqual("", QualitaProfilo.GuidPipelineDi(null, 0));
        }

        [Test]
        public void Nomi_NonConfondeLeListeDiPiattaformeConILivelli()
        {
            CollectionAssert.AreEqual(new[] { "Mobile", "PC" }, QualitaProfilo.Nomi(AssetConPipeline));
            Assert.AreEqual(0, QualitaProfilo.Scegli(AssetConPipeline, "WebGL", null));
        }

        [Test]
        public void Nomi_LeggeLOrdineDeiLivelli()
        {
            CollectionAssert.AreEqual(new[] { "Mobile", "PC" }, QualitaProfilo.Nomi(Asset));
        }

        [Test]
        public void NomeDi_LivelloInesistente_DiceSenzaNome()
        {
            Assert.AreEqual("PC", QualitaProfilo.NomeDi(Asset, 1));
            Assert.AreEqual(QualitaProfilo.SenzaNome, QualitaProfilo.NomeDi(Asset, 7));
            Assert.AreEqual(QualitaProfilo.SenzaNome, QualitaProfilo.NomeDi(Asset, -1));
        }

        [Test]
        public void LivelloDi_LeggeLePiattaformeDelBlocco()
        {
            Assert.AreEqual(0, QualitaProfilo.LivelloDi(Asset, "WebGL"));
            Assert.AreEqual(1, QualitaProfilo.LivelloDi(Asset, "Standalone"));
            Assert.AreEqual(-1, QualitaProfilo.LivelloDi(Asset, "PS5"));
        }

        [Test]
        public void LivelloDi_NonLeggeAltroveNelFile()
        {
            const string senzaBlocco = "  m_CurrentQuality: 1\n  - name: Mobile\n    WebGL: 0\n";
            Assert.AreEqual(-1, QualitaProfilo.LivelloDi(senzaBlocco, "WebGL"));
        }

        [Test]
        public void Scegli_SenzaNome_UsaLaPiattaforma()
        {
            Assert.AreEqual(0, QualitaProfilo.Scegli(Asset, "WebGL", null));
            Assert.AreEqual(1, QualitaProfilo.Scegli(Asset, "Standalone", ""));
        }

        [Test]
        public void Scegli_ConNome_UsaQuelLivello()
        {
            Assert.AreEqual(1, QualitaProfilo.Scegli(Asset, "WebGL", "PC"));
            Assert.AreEqual(0, QualitaProfilo.Scegli(Asset, "Standalone", "mobile"));
        }

        [Test]
        public void Scegli_NomeSconosciuto_DiceMenoUno()
        {
            Assert.AreEqual(-1, QualitaProfilo.Scegli(Asset, "WebGL", "Ultra"));
        }

        [Test]
        public void Scegli_TestoVuoto_DiceMenoUno()
        {
            Assert.AreEqual(-1, QualitaProfilo.Scegli(null, "WebGL", null));
            Assert.AreEqual(-1, QualitaProfilo.Scegli("", "WebGL", null));
        }

        [Test]
        public void ImpostazioniDelProgetto_PiattaformaWeb_HaUnLivelloValido()
        {
            var percorso = Path.Combine("ProjectSettings", "QualitySettings.asset");
            Assert.IsTrue(File.Exists(percorso), "manca ProjectSettings/QualitySettings.asset");
            var asset = File.ReadAllText(percorso);
            var livello = QualitaProfilo.Scegli(asset, QualitaProfilo.PiattaformaWeb, null);
            Assert.GreaterOrEqual(livello, 0, "WebGL non ha un livello di qualità");
            Assert.Less(livello, QualitaProfilo.Nomi(asset).Count);
        }
    }
}
