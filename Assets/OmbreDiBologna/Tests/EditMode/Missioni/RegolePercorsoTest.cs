using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Ser Anselmo aspetta ai bandi finché la missione non arriva al Segui: prima non deve camminare, e nemmeno dopo un
    /// Riprova o una ripresa a un obiettivo precedente.
    /// </summary>
    public class RegolePercorsoTest
    {
        const int Segui = 2;

        [Test]
        public void PrimaDelSegui_NonCammina()
        {
            Assert.IsFalse(RegolePercorso.PuoCamminare(0, Segui, StatoMissione.InCorso));
            Assert.IsFalse(RegolePercorso.PuoCamminare(1, Segui, StatoMissione.InCorso));
        }

        [Test]
        public void DalSeguiInPoi_Cammina()
        {
            Assert.IsTrue(RegolePercorso.PuoCamminare(Segui, Segui, StatoMissione.InCorso));
            Assert.IsTrue(RegolePercorso.PuoCamminare(Segui + 1, Segui, StatoMissione.InCorso));
        }

        [Test]
        public void DopoUnRiprovaIndietro_NonCamminaPiu()
        {
            // Riprova riprende dall'obiettivo attivo: se si torna prima del Segui, ser Anselmo deve tornare ad aspettare.
            Assert.IsTrue(RegolePercorso.PuoCamminare(3, Segui, StatoMissione.InCorso));
            Assert.IsFalse(RegolePercorso.PuoCamminare(1, Segui, StatoMissione.InCorso));
        }

        [Test]
        public void A_MissioneFallita_NonCammina()
        {
            Assert.IsFalse(RegolePercorso.PuoCamminare(3, Segui, StatoMissione.Fallita));
        }
    }
}
