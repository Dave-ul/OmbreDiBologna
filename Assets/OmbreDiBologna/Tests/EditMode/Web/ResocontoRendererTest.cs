using System.Linq;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il resoconto dei renderer dell'8.1: la famiglia di un percorso, la somma per famiglia dei triangoli visibili e di
    /// quelli che fanno ombra, l'ordine dal più pesante, e il documento TSV con le luci e la pipeline in testa.
    /// </summary>
    public class ResocontoRendererTest
    {
        static DatoRenderer Dato(string percorso, long triangoli, int sottoMesh = 1, bool ombre = true, bool visibile = true,
            int materiali = -1)
        {
            return new DatoRenderer(percorso, triangoli, sottoMesh, materiali < 0 ? sottoMesh : materiali, ombre, visibile,
                0.0, 0.0, 0.0, 1.0, 1.0, 1.0);
        }

        [Test]
        public void Famiglia_PrimoLivello_QuandoLaGerarchiaNeHaAlMassimoDue()
        {
            Assert.AreEqual("Radice", ResocontoRenderer.FamigliaDi("Radice"));
            Assert.AreEqual("Radice", ResocontoRenderer.FamigliaDi("Radice/Aspetto"));
        }

        [Test]
        public void Famiglia_SecondoLivello_QuandoLaGerarchiaScende()
        {
            Assert.AreEqual("Radice/Figlio", ResocontoRenderer.FamigliaDi("Radice/Figlio/Nipote"));
            Assert.AreEqual("Radice/Figlio", ResocontoRenderer.FamigliaDi("Radice/Figlio/Nipote/Altro"));
        }

        [Test]
        public void Famiglia_PercorsoVuoto_HaUnNome()
        {
            Assert.AreEqual(ResocontoRenderer.SenzaNome, ResocontoRenderer.FamigliaDi(""));
            Assert.AreEqual(ResocontoRenderer.SenzaNome, ResocontoRenderer.FamigliaDi(null));
        }

        [Test]
        public void Raggruppa_SommaITriangoliVisibiliEPerFamiglia()
        {
            var famiglie = ResocontoRenderer.Raggruppa(new[]
            {
                Dato("Citta/Aspetto", 1000, 2),
                Dato("Citta/Appigli", 50, 1, false),
                Dato("Folla/Aspetto", 300, 1, false),
            });
            var citta = famiglie.Single(f => f.Famiglia == "Citta");
            Assert.AreEqual(1050, citta.TriangoliVisibili);
            Assert.AreEqual(1000, citta.TriangoliOmbre);
            Assert.AreEqual(2, citta.Renderer);
            Assert.AreEqual(3, citta.Materiali);
            var folla = famiglie.Single(f => f.Famiglia == "Folla");
            Assert.AreEqual(0, folla.TriangoliOmbre);
        }

        [Test]
        public void Raggruppa_NonVisibile_NonContaITriangoliVisibili()
        {
            var famiglie = ResocontoRenderer.Raggruppa(new[] { Dato("Folla/Aspetto", 300, 1, true, false) });
            Assert.AreEqual(0, famiglie[0].TriangoliVisibili);
            Assert.AreEqual(300, famiglie[0].TriangoliOmbre);
            Assert.AreEqual(1, famiglie[0].Renderer);
        }

        [Test]
        public void Raggruppa_OrdinaDalPiuPesante_APariPesoPerNome()
        {
            var famiglie = ResocontoRenderer.Raggruppa(new[]
            {
                Dato("Zeta/A", 10),
                Dato("Alfa/A", 10),
                Dato("Beta/A", 900),
            });
            CollectionAssert.AreEqual(new[] { "Beta", "Alfa", "Zeta" }, famiglie.Select(f => f.Famiglia).ToArray());
        }

        [Test]
        public void Documento_MetteInTestaLuciEPipeline_PoiLeFamiglieEIRenderer()
        {
            var luci = new[] { new DatoLuce("Sole", "Directional", true, 0.0, 1.2), new DatoLuce("Lume 3", "Point", false, 8.0, 0.9) };
            var pipeline = new DatoPipeline("PC_RPAsset", 50.0, 4, 2048, "PC");
            var documento = ResocontoRenderer.Documento(pipeline, luci, new[] { Dato("Citta/Aspetto", 1050, 3) });
            var righe = documento.Split('\n');
            StringAssert.Contains("luci attive: 2", righe[0]);
            StringAssert.Contains("luci con ombre: 1", righe[0]);
            StringAssert.Contains("PC_RPAsset", documento);
            StringAssert.Contains("cascate=4", documento);
            StringAssert.Contains("shadowMap=2048", documento);
            StringAssert.Contains("Sole", documento);
            var indiceFamiglie = documento.IndexOf("famiglia\ttriVisibili", System.StringComparison.Ordinal);
            var indiceRenderer = documento.IndexOf("percorso\ttriangoli", System.StringComparison.Ordinal);
            Assert.Greater(indiceFamiglie, 0);
            Assert.Greater(indiceRenderer, indiceFamiglie);
            StringAssert.Contains("Citta\t1050\t1050\t1\t3", documento);
        }

        [Test]
        public void Documento_SenzaLuci_LOdice()
        {
            var documento = ResocontoRenderer.Documento(new DatoPipeline("x", 50.0, 1, 1024, "Mobile"), null, null);
            StringAssert.Contains("luci attive: 0", documento);
        }

        [Test]
        public void Numero_TriangoliConIlPuntoENessunDecimale()
        {
            Assert.AreEqual("1050", ResocontoRenderer.Intero(1050));
            Assert.AreEqual("0", ResocontoRenderer.Intero(-4));
        }
    }
}
