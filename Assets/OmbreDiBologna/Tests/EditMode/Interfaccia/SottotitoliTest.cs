using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>I sottotitoli dell'HUD: testo in basso, secondi, e niente se l'opzione è spenta.</summary>
    public class SottotitoliTest
    {
        [Test]
        public void Mostra_ConSottotitoliAccesi_CompareEPoiScompare()
        {
            var sottotitoli = new Sottotitoli();
            sottotitoli.Mostra("Che fine ha fatto messer Bentivoglio?", 2f, true);
            Assert.IsTrue(sottotitoli.Visibile);
            Assert.AreEqual("Che fine ha fatto messer Bentivoglio?", sottotitoli.Testo);
            sottotitoli.Aggiorna(1f);
            Assert.IsTrue(sottotitoli.Visibile);
            sottotitoli.Aggiorna(1.1f);
            Assert.IsFalse(sottotitoli.Visibile);
            Assert.AreEqual("", sottotitoli.Testo);
        }

        [Test]
        public void Mostra_ConSottotitoliSpenti_NonMostraNulla()
        {
            var sottotitoli = new Sottotitoli();
            sottotitoli.Mostra("Niente da vedere", 5f, false);
            Assert.IsFalse(sottotitoli.Visibile);
            Assert.AreEqual("", sottotitoli.Testo);
            sottotitoli.Aggiorna(0.1f);
            Assert.IsFalse(sottotitoli.Visibile);
        }

        [Test]
        public void Mostra_TestoVuoto_NonMostraNulla()
        {
            var sottotitoli = new Sottotitoli();
            sottotitoli.Mostra("   ", 3f, true);
            Assert.IsFalse(sottotitoli.Visibile);
        }

        [Test]
        public void Pulisci_NascondeSubito()
        {
            var sottotitoli = new Sottotitoli();
            sottotitoli.Mostra("Ciao", 10f, true);
            sottotitoli.Pulisci();
            Assert.IsFalse(sottotitoli.Visibile);
            Assert.AreEqual("", sottotitoli.Testo);
        }

        [Test]
        public void Mostra_SecondiNonPositivi_NonMostraNulla()
        {
            var sottotitoli = new Sottotitoli();
            sottotitoli.Mostra("Ciao", 0f, true);
            Assert.IsFalse(sottotitoli.Visibile);
        }
    }
}
