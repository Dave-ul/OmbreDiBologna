using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La barra del caricamento: dall'<c>AsyncOperation.progress</c> (che si ferma a 0,9 prima dell'attivazione) alla
    /// frazione da 0 a 1, alla percentuale e alla riga che dice cosa succede. Casi limite: zero, metà, il tetto di 0,9,
    /// l'attivazione e i valori fuori intervallo.
    /// </summary>
    public class AvanzamentoCaricamentoTest
    {
        const float Precisione = 0.0001f;

        [TestCase(0f, 0f)]
        [TestCase(0.45f, 0.45f)]
        [TestCase(0.9f, 0.9f)]
        public void DuranteLaLettura_LaFrazioneSegueIlProgresso(float progresso, float attesa)
        {
            Assert.AreEqual(attesa, AvanzamentoCaricamento.Frazione(progresso, FaseCaricamento.Lettura), Precisione);
        }

        [Test]
        public void LAttivazione_ChiudeLaBarra()
        {
            Assert.AreEqual(1f, AvanzamentoCaricamento.Frazione(0.9f, FaseCaricamento.Attivazione), Precisione);
            Assert.AreEqual(1f, AvanzamentoCaricamento.Frazione(0f, FaseCaricamento.Attivazione), Precisione);
            Assert.AreEqual(1f, AvanzamentoCaricamento.Frazione(1f, FaseCaricamento.Quartieri), Precisione);
        }

        [TestCase(-1f, 0f)]
        [TestCase(1.5f, 0.9f)]
        public void FuoriIntervallo_LaLetturaSiFermaAiCapi(float progresso, float attesa)
        {
            Assert.AreEqual(attesa, AvanzamentoCaricamento.Frazione(progresso, FaseCaricamento.Lettura), Precisione);
        }

        [TestCase(0f, 0)]
        [TestCase(0.45f, 45)]
        [TestCase(0.9f, 90)]
        public void Percentuale_Arrotondata(float progresso, int attesa)
        {
            Assert.AreEqual(attesa, AvanzamentoCaricamento.Percentuale(progresso, FaseCaricamento.Lettura));
        }

        [Test]
        public void DuranteLaLettura_LaPercentualeNonPassaIl90()
        {
            // progress arriva a 1 solo con la scena attiva: se lo si legge in lettura, la barra non deve scappare a 100.
            Assert.AreEqual(90, AvanzamentoCaricamento.Percentuale(1f, FaseCaricamento.Lettura));
            Assert.AreEqual(100, AvanzamentoCaricamento.Percentuale(1f, FaseCaricamento.Attivazione));
        }

        [Test]
        public void IlTestoDiceCosaSuccede()
        {
            Assert.AreEqual("Carico Bologna… 45 %", AvanzamentoCaricamento.Testo("Bologna1506", 0.45f, FaseCaricamento.Lettura));
            Assert.AreEqual("Preparo la città…", AvanzamentoCaricamento.Testo("Bologna1506", 0.9f, FaseCaricamento.Attivazione));
            Assert.AreEqual("Apro i quartieri…", AvanzamentoCaricamento.Testo("Bologna1506", 1f, FaseCaricamento.Quartieri));
        }

        [Test]
        public void IlTestoConosceLeSceneDelGioco()
        {
            Assert.AreEqual("Bologna", AvanzamentoCaricamento.NomeBreve("Bologna1506"));
            Assert.AreEqual("Menu principale", AvanzamentoCaricamento.NomeBreve("MenuPrincipale"));
            Assert.AreEqual("Una scena", AvanzamentoCaricamento.NomeBreve("Una scena"));
            Assert.AreEqual("Carico Menu principale… 0 %",
                AvanzamentoCaricamento.Testo("MenuPrincipale", 0f, FaseCaricamento.Lettura));
        }
    }
}
