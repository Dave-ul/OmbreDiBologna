using System;
using System.IO;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La cartella dei dati si può sostituire (le prove in Play usano una cartella temporanea): i percorsi predefiniti di
    /// salvataggio e opzioni la seguono, senza mai cambiare i nomi dei file.
    /// </summary>
    public class PercorsiDatiTest
    {
        string vecchia;

        [SetUp]
        public void Prepara() => vecchia = PercorsiDati.Cartella;

        [TearDown]
        public void Pulisci() => PercorsiDati.Cartella = vecchia;

        [Test]
        public void SostituendoLaCartella_IPercorsiPredefinitiLaSeguono()
        {
            var cartella = Path.Combine(Path.GetTempPath(), "ombre-prova-dati");
            PercorsiDati.Cartella = cartella;
            Assert.AreEqual(cartella, PercorsiDati.Cartella);
            Assert.AreEqual(Path.Combine(cartella, FileSalvataggio.NomeFile), FileSalvataggio.PercorsoPredefinito);
            Assert.AreEqual(Path.Combine(cartella, FileOpzioni.NomeFile), FileOpzioni.PercorsoPredefinito);
            Assert.AreEqual("salvataggio.json", Path.GetFileName(FileSalvataggio.PercorsoPredefinito));
        }

        [Test]
        public void CartellaVuota_NonSiAccetta()
        {
            Assert.Throws<ArgumentException>(() => PercorsiDati.Cartella = "   ");
            Assert.AreEqual(vecchia, PercorsiDati.Cartella);
        }

        [Test]
        public void Ripristina_TornaAllaCartellaDeiDatiPersistenti()
        {
            PercorsiDati.Cartella = Path.Combine(Path.GetTempPath(), "ombre-prova-dati");
            PercorsiDati.Ripristina();
            Assert.AreEqual(UnityEngine.Application.persistentDataPath, PercorsiDati.Cartella);
        }
    }
}
