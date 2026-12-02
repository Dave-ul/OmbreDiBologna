using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I suggerimenti dei tasti: alla prima volta che serve un attrezzo l'HUD lo dice, poi non lo ripete più; la
    /// maschera si salva e si rilegge.
    /// </summary>
    public class SuggerimentiAttrezziTest
    {
        [Test]
        public void LaPrimaVolta_OgniSuggerimentoSiVede()
        {
            var suggerimenti = new SuggerimentiAttrezzi();

            foreach (var bisogno in new[]
                     {
                         SuggerimentoAttrezzo.Coltelli, SuggerimentoAttrezzo.Fumo, SuggerimentoAttrezzo.Rampino,
                         SuggerimentoAttrezzo.CambioAttrezzo,
                     })
                Assert.AreEqual(bisogno, suggerimenti.Suggerisci(bisogno));
        }

        [Test]
        public void LaSecondaVolta_NonSiRipete()
        {
            var suggerimenti = new SuggerimentiAttrezzi();
            Assert.AreEqual(SuggerimentoAttrezzo.Fumo, suggerimenti.Suggerisci(SuggerimentoAttrezzo.Fumo));
            Assert.AreEqual(SuggerimentoAttrezzo.Nessuno, suggerimenti.Suggerisci(SuggerimentoAttrezzo.Fumo),
                "il fumo si suggerisce una volta sola");
            Assert.IsTrue(suggerimenti.Visto(SuggerimentoAttrezzo.Fumo));
            Assert.IsFalse(suggerimenti.Visto(SuggerimentoAttrezzo.Rampino));
        }

        [Test]
        public void LeDueVie_NonSiDisturbano()
        {
            var suggerimenti = new SuggerimentiAttrezzi();

            Assert.AreEqual(SuggerimentoAttrezzo.Rampino, suggerimenti.Suggerisci(SuggerimentoAttrezzo.Rampino));
            Assert.AreEqual(SuggerimentoAttrezzo.Coltelli, suggerimenti.Suggerisci(SuggerimentoAttrezzo.Coltelli));
            Assert.AreEqual(SuggerimentoAttrezzo.Nessuno, suggerimenti.Suggerisci(SuggerimentoAttrezzo.Rampino));
            Assert.AreEqual(SuggerimentoAttrezzo.Nessuno, suggerimenti.Suggerisci(SuggerimentoAttrezzo.Coltelli));
        }

        [Test]
        public void NessunBisogno_NonDaNessunSuggerimento()
        {
            var suggerimenti = new SuggerimentiAttrezzi();

            Assert.AreEqual(SuggerimentoAttrezzo.Nessuno, suggerimenti.Suggerisci(SuggerimentoAttrezzo.Nessuno));
            Assert.IsFalse(suggerimenti.Visto(SuggerimentoAttrezzo.Coltelli));
        }

        [Test]
        public void LaMaschera_SiSalvaESiRilegge()
        {
            var suggerimenti = new SuggerimentiAttrezzi();
            suggerimenti.Suggerisci(SuggerimentoAttrezzo.Coltelli);
            suggerimenti.Suggerisci(SuggerimentoAttrezzo.Rampino);
            var maschera = suggerimenti.Maschera;
            Assert.That(maschera, Is.Not.EqualTo(0));

            var letti = new SuggerimentiAttrezzi();
            letti.Imposta(maschera);
            Assert.IsTrue(letti.Visto(SuggerimentoAttrezzo.Coltelli));
            Assert.IsTrue(letti.Visto(SuggerimentoAttrezzo.Rampino));
            Assert.IsFalse(letti.Visto(SuggerimentoAttrezzo.Fumo));
            Assert.AreEqual(SuggerimentoAttrezzo.Nessuno, letti.Suggerisci(SuggerimentoAttrezzo.Coltelli));
            Assert.AreEqual(SuggerimentoAttrezzo.Fumo, letti.Suggerisci(SuggerimentoAttrezzo.Fumo));
        }

        [Test]
        public void UnaMascheraSconosciuta_NonCambiaNiente()
        {
            var suggerimenti = new SuggerimentiAttrezzi();
            suggerimenti.Imposta(-1);

            Assert.IsFalse(suggerimenti.Visto(SuggerimentoAttrezzo.Coltelli));
            Assert.AreEqual(SuggerimentoAttrezzo.Coltelli, suggerimenti.Suggerisci(SuggerimentoAttrezzo.Coltelli));
        }
    }
}
