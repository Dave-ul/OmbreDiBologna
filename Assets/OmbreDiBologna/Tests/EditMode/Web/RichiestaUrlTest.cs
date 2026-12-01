using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La missione chiesta nell'indirizzo della pagina vale una volta sola, al caricamento: dopo il passaggio alla
    /// missione successiva (che ricarica la scena) l'indirizzo è sempre lo stesso e non deve riportarla a quella di prima.
    /// </summary>
    public class RichiestaUrlTest
    {
        const string Url = "https://ombre.itch.io/ombre-di-bologna/?misura=1&missione=la-notte-della-fuga";

        [SetUp]
        [TearDown]
        public void Dimentica() => RichiestaUrl.Dimentica();

        [Test]
        public void PrimaLettura_IlParametroVale()
        {
            Assert.AreEqual("la-notte-della-fuga", RichiestaUrl.MissioneIniziale(Url));
        }

        [Test]
        public void SecondaLettura_NonValePiu()
        {
            RichiestaUrl.MissioneIniziale(Url);
            Assert.IsNull(RichiestaUrl.MissioneIniziale(Url));
        }

        [Test]
        public void Dimentica_RiparteDaCapo()
        {
            RichiestaUrl.MissioneIniziale(Url);
            RichiestaUrl.Dimentica();
            Assert.AreEqual("la-notte-della-fuga", RichiestaUrl.MissioneIniziale(Url));
        }

        [Test]
        public void SenzaParametro_ConsumaLoStessoIlCaricamento()
        {
            Assert.IsNull(RichiestaUrl.MissioneIniziale("https://ombre.itch.io/"));
            Assert.IsNull(RichiestaUrl.MissioneIniziale(Url), "il primo caricamento è già passato");
        }

        [Test]
        public void PassaggioAllaSuccessiva_SaltaLaRichiestaDellUrl()
        {
            RichiestaUrl.MissioneIniziale(Url);
            Assert.IsNull(RichiestaUrl.MissioneIniziale(Url), "ricaricata la scena, vince il salvataggio");
        }
    }
}
