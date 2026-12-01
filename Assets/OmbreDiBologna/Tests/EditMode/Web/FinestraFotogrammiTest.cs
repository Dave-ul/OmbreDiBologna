using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I numeri di una finestra di fotogrammi: fps medio, fps minimo (il fotogramma peggiore) e i suoi millisecondi.
    /// </summary>
    public class FinestraFotogrammiTest
    {
        static void AggiungiTutti(FinestraFotogrammi finestra, int quanti, float delta)
        {
            for (var i = 0; i < quanti; i++) finestra.Aggiungi(delta);
        }

        [Test]
        public void AppenaCreata_NonHaNumeri()
        {
            var finestra = new FinestraFotogrammi();
            Assert.AreEqual(0f, finestra.FpsMedio);
            Assert.AreEqual(0f, finestra.FpsMinimo);
            Assert.AreEqual(0f, finestra.MillisecondiPeggiore);
            Assert.AreEqual(0, finestra.Fotogrammi);
        }

        [Test]
        public void SessantaFotogrammiDaUnSessantesimo_SonoSessantaFps()
        {
            var finestra = new FinestraFotogrammi();
            AggiungiTutti(finestra, 60, 1f / 60f);
            Assert.AreEqual(1f, finestra.Secondi, 1e-3f);
            Assert.AreEqual(60f, finestra.FpsMedio, 0.5f);
            Assert.AreEqual(60f, finestra.FpsMinimo, 0.5f);
            Assert.AreEqual(1000f / 60f, finestra.MillisecondiPeggiore, 0.5f);
        }

        [Test]
        public void UnFotogrammaLungo_AbbassaIlMinimoNonLaMedia()
        {
            var finestra = new FinestraFotogrammi();
            AggiungiTutti(finestra, 59, 1f / 60f);
            finestra.Aggiungi(0.1f);
            Assert.AreEqual(10f, finestra.FpsMinimo, 0.01f);
            Assert.AreEqual(100f, finestra.MillisecondiPeggiore, 0.01f);
            Assert.Greater(finestra.FpsMedio, 30f);
        }

        [Test]
        public void DeltaNulliONegativi_NonContano()
        {
            var finestra = new FinestraFotogrammi();
            finestra.Aggiungi(0f);
            finestra.Aggiungi(-1f);
            Assert.AreEqual(0, finestra.Fotogrammi);
            Assert.AreEqual(0f, finestra.FpsMedio);
        }

        [Test]
        public void Svuota_AzzeraTutto()
        {
            var finestra = new FinestraFotogrammi();
            AggiungiTutti(finestra, 10, 0.02f);
            finestra.Svuota();
            Assert.AreEqual(0, finestra.Fotogrammi);
            Assert.AreEqual(0f, finestra.Secondi);
            Assert.AreEqual(0f, finestra.MillisecondiPeggiore);
        }
    }
}
