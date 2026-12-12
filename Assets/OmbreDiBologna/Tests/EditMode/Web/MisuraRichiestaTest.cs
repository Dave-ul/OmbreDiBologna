using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>La misura si chiede con <c>?misura=1</c> nell'indirizzo (browser) o con <c>-misura</c> negli argomenti (desktop).</summary>
    public class MisuraRichiestaTest
    {
        [Test]
        public void UrlConMisura_Attiva()
        {
            Assert.IsTrue(MisuraRichiesta.Attiva("http://localhost:8000/?misura=1", null));
        }

        [Test]
        public void UrlSenzaMisura_NonAttiva()
        {
            Assert.IsFalse(MisuraRichiesta.Attiva("http://localhost:8000/", System.Array.Empty<string>()));
        }

        [Test]
        public void ArgomentoMisura_Attiva()
        {
            Assert.IsTrue(MisuraRichiesta.Attiva(null, new[] { "-cartella-dati", "/tmp/x", "-misura" }));
        }

        [Test]
        public void ArgomentoDiverso_NonAttiva()
        {
            Assert.IsFalse(MisuraRichiesta.Attiva(null, new[] { "-missione", "il-bando" }));
        }

        [Test]
        public void SenzaUrlNeArgomenti_NonAttiva()
        {
            Assert.IsFalse(MisuraRichiesta.Attiva(null, null));
            Assert.IsFalse(MisuraRichiesta.Attiva("", System.Array.Empty<string>()));
        }

        [Test]
        public void MissioneMenu_DallIndirizzo()
        {
            Assert.IsTrue(MisuraRichiesta.ChiedeMenu("http://localhost:8000/?misura=1&missione=menu", null));
        }

        [Test]
        public void MissioneMenu_DallaRigaDiComando()
        {
            Assert.IsTrue(MisuraRichiesta.ChiedeMenu(null, new[] { "-misura", "-missione", "menu" }));
            Assert.IsTrue(MisuraRichiesta.ChiedeMenu(null, new[] { "-missione:menu", "-misura" }));
        }

        [Test]
        public void MissioneMenu_ConUnaMissioneVera_NonLoE()
        {
            Assert.IsFalse(MisuraRichiesta.ChiedeMenu(null, new[] { "-missione", "il-bando" }));
            Assert.IsFalse(MisuraRichiesta.ChiedeMenu("http://localhost:8000/?misura=1", null));
        }
    }
}
