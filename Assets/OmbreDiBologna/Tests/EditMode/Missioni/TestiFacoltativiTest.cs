using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>Le righe dei facoltativi nell'HUD del Guasto: il conto "Salvati: 1/3" e quando mostrarlo.</summary>
    public class TestiFacoltativiTest
    {
        static Missione ConFacoltativi()
        {
            var missione = MissioniDelGioco.IlGuasto();
            return missione;
        }

        [Test]
        public void Riga_ContaISalvatiSuiTotali()
        {
            Assert.AreEqual("Salvati: 0/3", TestiFacoltativi.Riga(0, 3));
            Assert.AreEqual("Salvati: 1/3", TestiFacoltativi.Riga(1, 3));
            Assert.AreEqual("Salvati: 3/3", TestiFacoltativi.Riga(3, 3));
        }

        [Test]
        public void Riga_NonVaSottoZeroNeOltreITotali()
        {
            Assert.AreEqual("Salvati: 0/3", TestiFacoltativi.Riga(-2, 3));
            Assert.AreEqual("Salvati: 3/3", TestiFacoltativi.Riga(7, 3));
        }

        [Test]
        public void Preso_NominaLaCosaSalvata()
        {
            Assert.AreEqual("Salvato: il reliquiario", TestiFacoltativi.Preso("il reliquiario"));
            Assert.AreEqual("Salvato", TestiFacoltativi.Preso("  "));
        }

        [Test]
        public void Mostra_SoloNellIntervalloDeiFacoltativi()
        {
            var missione = ConFacoltativi();
            Assert.IsFalse(TestiFacoltativi.Mostra(0, missione), "prima del crollo non c'è niente da salvare");
            Assert.IsTrue(TestiFacoltativi.Mostra(3, missione));
            Assert.IsFalse(TestiFacoltativi.Mostra(4, missione), "passato il crollo il conto sparisce");
        }

        [Test]
        public void Mostra_ConUnaMissioneSenzaFacoltativi_NonMostraNiente()
        {
            Assert.IsFalse(TestiFacoltativi.Mostra(3, MissioniDelGioco.IlBando()));
            Assert.IsFalse(TestiFacoltativi.Mostra(3, null));
        }
    }
}
