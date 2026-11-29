using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>Le regole dell'accecamento: niente vista, niente parata, niente attacco.</summary>
    public class RegoleAccecamentoTest
    {
        [Test]
        public void SenzaAccecamentoLaVisibilitaRestaQuellaDelCampoVisivo()
        {
            Assert.AreEqual(0.7f, RegoleAccecamento.Visibilita(0.7f, false, false), 1e-4f);
        }

        [Test]
        public void AccecataOCopertaNonVede()
        {
            Assert.AreEqual(0f, RegoleAccecamento.Visibilita(0.7f, true, false), 1e-4f, "occhi nella nube");
            Assert.AreEqual(0f, RegoleAccecamento.Visibilita(0.7f, false, true), 1e-4f, "nube tra gli occhi e il busto");
            Assert.AreEqual(0f, RegoleAccecamento.Visibilita(0.7f, true, true), 1e-4f);
        }

        [Test]
        public void AccecataNonParaMaIlColpoFrontaleContaSeCiVede()
        {
            Assert.IsTrue(RegoleAccecamento.Frontale(true, false), "frontale e lucida: para");
            Assert.IsFalse(RegoleAccecamento.Frontale(true, true), "accecata: il colpo la prende");
            Assert.IsFalse(RegoleAccecamento.Frontale(false, false), "alle spalle non para comunque");
        }

        [Test]
        public void AccecataNonAttacca()
        {
            Assert.IsTrue(RegoleAccecamento.PuoAttaccare(false));
            Assert.IsFalse(RegoleAccecamento.PuoAttaccare(true));
        }

        [Test]
        public void AccecataNonAccettaIlRichiamoDelleCompagne()
        {
            Assert.IsTrue(RegoleAccecamento.AccettaRichiamo(false), "lucida: va dove la chiamano");
            Assert.IsFalse(RegoleAccecamento.AccettaRichiamo(true), "accecata: non sa dove andare e cerca");
        }
    }
}
