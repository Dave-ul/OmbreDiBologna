using System;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    public class PorticoTest
    {
        const float Tolleranza = 1e-4f;
        const float Lato = 0.6f;

        [TestCase(7f, 3.6f, 2)]
        [TestCase(10f, 3.6f, 3)]
        [TestCase(5f, 3.6f, 1)]
        [TestCase(1f, 3.6f, 1)]
        public void Numero_PartiPiuViciniAlPasso(float lunghezza, float passo, int atteso)
        {
            Assert.AreEqual(atteso, Ripartizione.Numero(lunghezza, passo));
        }

        [Test]
        public void Centri_EquidistantiESimmetrici()
        {
            var centri = Ripartizione.Centri(9f, 3);
            Assert.AreEqual(3, centri.Length);
            Assert.AreEqual(-3f, centri[0], Tolleranza);
            Assert.AreEqual(0f, centri[1], Tolleranza);
            Assert.AreEqual(3f, centri[2], Tolleranza);
        }

        [Test]
        public void Pilastri_UnoPiuDegliArchi_SulConfineConLeVicine()
        {
            var pilastri = Portico.Pilastri(10f, 3.6f, Lato, false, false);
            Assert.AreEqual(4, pilastri.Length);
            Assert.AreEqual(-5f, pilastri[0], Tolleranza);
            Assert.AreEqual(5f, pilastri[3], Tolleranza);
        }

        [Test]
        public void Pilastri_InTestaEInCodaAlFronte_RientranoDiMezzoPilastro()
        {
            var pilastri = Portico.Pilastri(9f, 3.6f, Lato, true, true);
            Assert.AreEqual(-4.5f + Lato * 0.5f, pilastri[0], Tolleranza);
            Assert.AreEqual(4.5f - Lato * 0.5f, pilastri[^1], Tolleranza);
        }

        [Test]
        public void Pilastri_ArchiDellaStessaCasa_HannoLaStessaLuce()
        {
            var pilastri = Portico.Pilastri(8f, 3.6f, Lato, true, false);
            var primo = pilastri[1] - pilastri[0];
            for (var i = 2; i < pilastri.Length; i++)
                Assert.AreEqual(primo, pilastri[i] - pilastri[i - 1], 0.5f * Lato + Tolleranza);
            for (var i = 1; i < pilastri.Length; i++)
                Assert.Greater(pilastri[i] - pilastri[i - 1], Lato, "tra due pilastri resta una luce");
        }

        [Test]
        public void Imposta_LaChiaveStaSottoLaFascia()
        {
            const float luce = 3f;
            var imposta = Portico.Imposta(luce, 4.2f, 0.4f);
            Assert.AreEqual(4.2f - 0.4f, imposta + luce * 0.5f, Tolleranza);
        }

        [Test]
        public void Imposta_ArcoTroppoLargoPerIlPortico_Errore()
        {
            Assert.Throws<ArgumentException>(() => Portico.Imposta(9f, 4.2f, 0.4f));
        }
    }
}
