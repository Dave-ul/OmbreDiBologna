using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Ogni missione porta anche la sua data numerica: la usa l'AvvioMissione per mettere il cielo nel giorno giusto
    /// (il 5 maggio alle 18 il sole è ancora alto, a ottobre sarebbe già notte).
    /// </summary>
    public class DateMissioniTest
    {
        [TestCase("il-bando", 1506, 10, 20)]
        [TestCase("la-notte-della-fuga", 1506, 11, 1)]
        [TestCase("l-ingresso-del-papa", 1506, 11, 11)]
        [TestCase("il-lume-dell-asinelli", 1507, 1, 7)]
        [TestCase("il-guasto", 1507, 5, 5)]
        public void OgniMissioneHaIlSuoGiorno(string id, int anno, int mese, int giorno)
        {
            var missione = MissioniDelGioco.PerId(id);

            Assert.That(missione, Is.Not.Null);
            Assert.That(missione.Giorno.Vuota, Is.False);
            Assert.That(missione.Giorno, Is.EqualTo(new DataStorica(anno, mese, giorno)));
        }
    }
}
