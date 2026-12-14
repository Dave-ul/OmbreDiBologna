using System.Linq;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il confronto puro fra il misurato e il tetto: una voce è fuori solo quando supera il tetto, e il resoconto
    /// elenca solo quelle fuori.
    /// </summary>
    public class BilancioGraficoTest
    {
        [Test]
        public void Dentro_AlLimiteESotto()
        {
            Assert.IsTrue(BilancioGrafico.Dentro(900f, 900f), "uguale al tetto è dentro");
            Assert.IsTrue(BilancioGrafico.Dentro(899.9f, 900f));
            Assert.IsFalse(BilancioGrafico.Dentro(900.1f, 900f), "poco sopra il tetto è fuori");
        }

        [Test]
        public void Voce_FuoriSoloSopraIlTetto()
        {
            Assert.IsFalse(new VoceBilancio("casa", 800f, 1600f).Fuori);
            Assert.IsTrue(new VoceBilancio("casa", 1601f, 1600f).Fuori);
        }

        [Test]
        public void Fuori_TieneSoloLeVociOltre()
        {
            var voci = new[]
            {
                new VoceBilancio("casa", 800f, 1600f),
                new VoceBilancio("figura", 5346f, 3000f),
                new VoceBilancio("texture", 4f, 8f),
            };
            var fuori = BilancioGrafico.Fuori(voci);
            Assert.AreEqual(1, fuori.Count);
            Assert.AreEqual("figura", fuori.Single().Nome);
        }

        [Test]
        public void Riga_QuattroColonne()
        {
            var riga = BilancioGrafico.Riga(new VoceBilancio("figura", 5346f, 3000f));
            Assert.AreEqual("figura\t5346\t3000\tfuori", riga);
        }
    }
}
