using System;
using System.IO;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La prova della persistenza della misura: il contatore degli avvii sta in <c>misura-persistenza.json</c> nella
    /// cartella dei dati. Un file mancante o illeggibile vale il primo avvio; ogni avvio riscrive il numero aumentato di
    /// uno. La riga di console dice il numero precedente o <c>nessuna</c>.
    /// </summary>
    public class PersistenzaMisuraTest
    {
        string cartella;
        string cartellaPrima;

        [SetUp]
        public void Prepara()
        {
            cartella = Path.Combine(Path.GetTempPath(), "ombre-persistenza-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cartella);
            cartellaPrima = PercorsiDati.Cartella;
            PercorsiDati.Cartella = cartella;
        }

        [TearDown]
        public void Pulisci()
        {
            PercorsiDati.Cartella = cartellaPrima;
            if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
        }

        [Test]
        public void Precedente_SenzaTesto_NonCee()
        {
            Assert.IsNull(PersistenzaMisura.Precedente(null));
            Assert.IsNull(PersistenzaMisura.Precedente(""));
            Assert.IsNull(PersistenzaMisura.Precedente("  "));
        }

        [Test]
        public void Precedente_TestoIllegibile_NonCee()
        {
            Assert.IsNull(PersistenzaMisura.Precedente("{ rotto"));
            Assert.IsNull(PersistenzaMisura.Precedente("{}"));
            Assert.IsNull(PersistenzaMisura.Precedente("{\"avvii\": \"tre\"}"));
            Assert.IsNull(PersistenzaMisura.Precedente("{\"avvii\": -2}"));
        }

        [Test]
        public void Precedente_LeggeIlNumeroScritto()
        {
            Assert.AreEqual(0, PersistenzaMisura.Precedente(PersistenzaMisura.Testo(0)));
            Assert.AreEqual(3, PersistenzaMisura.Precedente(PersistenzaMisura.Testo(3)));
            Assert.AreEqual(12, PersistenzaMisura.Precedente(PersistenzaMisura.Testo(12)));
        }

        [Test]
        public void Prossimo_DalPrimoAvvio_EUno()
        {
            Assert.AreEqual(1, PersistenzaMisura.Prossimo(null));
            Assert.AreEqual(5, PersistenzaMisura.Prossimo(4));
        }

        [Test]
        public void Riga_DiceIlPrecedenteONessuna()
        {
            Assert.AreEqual("[Misura] persistenza precedente=nessuna", PersistenzaMisura.Riga(null));
            Assert.AreEqual("[Misura] persistenza precedente=3", PersistenzaMisura.Riga(3));
        }

        [Test]
        public void Leggi_Scrivi_SullaCartellaDeiDati()
        {
            Assert.IsNull(PersistenzaMisura.Leggi(), "prima scrittura: nessun file");
            PersistenzaMisura.Scrivi(1);
            Assert.IsTrue(File.Exists(Path.Combine(cartella, PersistenzaMisura.NomeFile)));
            Assert.AreEqual(1, PersistenzaMisura.Leggi());
            PersistenzaMisura.Scrivi(2);
            Assert.AreEqual(2, PersistenzaMisura.Leggi());
        }

        [Test]
        public void Leggi_FileIllegibile_NonCee()
        {
            File.WriteAllText(Path.Combine(cartella, PersistenzaMisura.NomeFile), "{ rotto");
            Assert.IsNull(PersistenzaMisura.Leggi());
        }
    }
}
