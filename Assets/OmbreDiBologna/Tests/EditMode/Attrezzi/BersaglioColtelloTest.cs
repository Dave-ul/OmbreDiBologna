using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Quale guardia prende il coltello lungo il segmento del passo, rispettando muro e portata.</summary>
    public class BersaglioColtelloTest
    {
        static readonly Vector3 Prima = Vector3.zero;
        static readonly Vector3 Dopo = new(10f, 0f, 0f);
        static readonly Vector3[] Nessuno = System.Array.Empty<Vector3>();

        [Test]
        public void SceglieLaGuardiaPiuVicinaLungoIlSegmento()
        {
            var centri = new[] { new Vector3(8f, 0f, 0f), new Vector3(3f, 0f, 0f), new Vector3(5f, 0f, 0f) };
            Assert.AreEqual(1, BersaglioColtello.Scegli(Prima, Dopo, centri, 0.35f, float.PositiveInfinity));
        }

        [Test]
        public void SceglieSoloChiStaDentroLaPortata()
        {
            var centri = new[] { new Vector3(8f, 0f, 0f) };
            Assert.AreEqual(0, BersaglioColtello.Scegli(Prima, Dopo, centri, 0.35f, 10f));
            Assert.AreEqual(-1, BersaglioColtello.Scegli(Prima, Dopo, centri, 0.35f, 7f), "oltre la portata");
        }

        [Test]
        public void LaGuardiaDietroIlMuroNonSiPrende()
        {
            var centri = new[] { new Vector3(8f, 0f, 0f) };
            Assert.AreEqual(-1, BersaglioColtello.Scegli(Prima, Dopo, centri, 0.35f, 5f), "il muro è a 5 m");
            Assert.AreEqual(0, BersaglioColtello.Scegli(Prima, Dopo, centri, 0.35f, 8f), "il muro è oltre la guardia");
        }

        [Test]
        public void ChiStaFuoriDalRaggioDelCorpoNonSiPrende()
        {
            var centri = new[] { new Vector3(5f, 0.4f, 0f) };
            Assert.AreEqual(-1, BersaglioColtello.Scegli(Prima, Dopo, centri, 0.35f, float.PositiveInfinity));
            Assert.AreEqual(0, BersaglioColtello.Scegli(Prima, Dopo, new[] { new Vector3(5f, 0.3f, 0f) }, 0.35f,
                float.PositiveInfinity), "il bordo del raggio conta");
        }

        [Test]
        public void IlCorpoLargoPrendeAncheSeIlCentroStaFuoriDalRaggioDelColtello()
        {
            // Il coltello passa a mezzo metro sopra il centro del busto: il raggio del solo coltello non basta, quello del corpo sì.
            var centri = new[] { new Vector3(5f, 0f, 0f) };
            var prima = new Vector3(0f, 0.5f, 0f);
            var dopo = new Vector3(10f, 0.5f, 0f);
            Assert.AreEqual(-1, BersaglioColtello.Scegli(prima, dopo, centri, 0.35f, float.PositiveInfinity));
            Assert.AreEqual(0, BersaglioColtello.Scegli(prima, dopo, centri, 0.35f, float.PositiveInfinity, 0.35f),
                "il raggio del corpo si somma a quello del coltello");
        }

        [Test]
        public void SenzaGuardieNonCèBersaglio()
        {
            Assert.AreEqual(-1, BersaglioColtello.Scegli(Prima, Dopo, Nessuno, 0.35f, float.PositiveInfinity));
        }

        [Test]
        public void UnColtelloFermoDentroIlCorpoPrende()
        {
            var centri = new[] { new Vector3(5f, 0f, 0f) };
            Assert.AreEqual(0, BersaglioColtello.Scegli(new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 0f), centri, 0.35f,
                float.PositiveInfinity));
        }

        [Test]
        public void IlBersaglioDietroLaPartenzaNonSiPrende()
        {
            var centri = new[] { new Vector3(-1f, 0f, 0f) };
            Assert.AreEqual(-1, BersaglioColtello.Scegli(Prima, Dopo, centri, 0.35f, float.PositiveInfinity));
        }
    }
}
