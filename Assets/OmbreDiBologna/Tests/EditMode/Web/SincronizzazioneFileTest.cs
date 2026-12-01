using System;
using System.IO;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Fuori dal browser la sincronizzazione dei file non fa niente: la scrittura resta identica (stesso testo, un file
    /// solo, nessun .tmp lasciato in giro). Nel browser la stessa chiamata porta IndexedDB al passo.
    /// </summary>
    public class SincronizzazioneFileTest
    {
        string cartella;

        [SetUp]
        public void Prepara()
        {
            cartella = Path.Combine(Path.GetTempPath(), "ombre-sync-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cartella);
        }

        [TearDown]
        public void Pulisci()
        {
            if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
        }

        [Test]
        public void Scrivi_SulDesktop_LasciaIlTestoIdentico()
        {
            var percorso = Path.Combine(cartella, "salvataggio.json");
            var testo = "{ \"Versione\": 3, \"MissioneId\": \"il-bando\" }";
            FileJson.Scrivi(percorso, testo);
            SincronizzazioneFile.DopoModifica();
            Assert.AreEqual(testo, File.ReadAllText(percorso));
            Assert.AreEqual(testo, FileJson.Leggi(percorso));
        }

        [Test]
        public void Scrivi_SulDesktop_NonLasciaAltriFile()
        {
            var percorso = Path.Combine(cartella, "opzioni.json");
            FileJson.Scrivi(percorso, "{}");
            SincronizzazioneFile.DopoModifica();
            Assert.AreEqual(1, Directory.GetFiles(cartella).Length, "né .tmp né altro");
            Assert.IsFalse(File.Exists(percorso + FileJson.SuffissoTemporaneo));
        }

        [Test]
        public void Rinomina_MetteDaParte_ConLaSincronizzazione()
        {
            var percorso = Path.Combine(cartella, "salvataggio.json");
            FileJson.Scrivi(percorso, "{ rotto");
            var rotto = FileJson.MettiDaParte(percorso);
            SincronizzazioneFile.DopoModifica();
            Assert.AreEqual(percorso + FileJson.SuffissoRotto, rotto);
            Assert.IsFalse(File.Exists(percorso));
            Assert.AreEqual("{ rotto", File.ReadAllText(rotto));
        }
    }
}
