using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>Il menu principale: Continua solo con un salvataggio che si legge, e la conferma prima di ricominciare.</summary>
    public class StatoMenuTest
    {
        [Test]
        public void SenzaSalvataggio_ContinuaSpenta()
        {
            var menu = new StatoMenu();
            menu.Aggiorna(false);
            Assert.IsFalse(menu.ContinuaAttiva);
            Assert.IsFalse(menu.ChiedeConferma);
        }

        [Test]
        public void ConSalvataggio_ContinuaAccesa()
        {
            var menu = new StatoMenu();
            menu.Aggiorna(true);
            Assert.IsTrue(menu.ContinuaAttiva);
        }

        [Test]
        public void NuovaPartita_SenzaSalvataggio_ParteSubito()
        {
            var menu = new StatoMenu();
            Assert.IsTrue(menu.NuovaPartita(false), "non c'è niente da perdere");
            Assert.IsFalse(menu.ChiedeConferma);
        }

        [Test]
        public void NuovaPartita_ConSalvataggio_ChiedeConfermaEPoiParte()
        {
            var menu = new StatoMenu();
            Assert.IsFalse(menu.NuovaPartita(true), "prima si chiede");
            Assert.IsTrue(menu.ChiedeConferma);
            Assert.IsTrue(menu.Conferma());
            Assert.IsFalse(menu.ChiedeConferma);
        }

        [Test]
        public void Annulla_ToglieLaDomanda()
        {
            var menu = new StatoMenu();
            menu.NuovaPartita(true);
            menu.Annulla();
            Assert.IsFalse(menu.ChiedeConferma);
            Assert.IsFalse(menu.Conferma(), "senza domanda non c'è niente da confermare");
        }

        [Test]
        public void ConfermaSenzaDomanda_NonParte()
        {
            var menu = new StatoMenu();
            Assert.IsFalse(menu.Conferma());
        }

        [Test]
        public void Aggiorna_SpegneContinuaSeIlSalvataggioNonSiLegge()
        {
            var menu = new StatoMenu();
            menu.Aggiorna(true);
            menu.Aggiorna(false);
            Assert.IsFalse(menu.ContinuaAttiva);
        }
    }
}
