using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class PresaAppiglioTest
    {
        const float Tolleranza = 1e-4f;

        [Test]
        public void Destra_PerUnMuroCheGuardaVersoMenoZ_EPiuX()
        {
            var presa = new PresaAppiglio(1, Vector3.zero, Vector3.back, 0f, false);
            Assert.AreEqual(1f, Vector3.Dot(presa.Destra, Vector3.right), Tolleranza);
        }

        [Test]
        public void Destra_PerUnMuroCheGuardaVersoMenoX_EMenoZ()
        {
            var presa = new PresaAppiglio(1, Vector3.zero, Vector3.left, 0f, false);
            Assert.AreEqual(1f, Vector3.Dot(presa.Destra, Vector3.back), Tolleranza);
        }

        [Test]
        public void Normale_VieneResaOrizzontaleEUnitaria()
        {
            var presa = new PresaAppiglio(1, Vector3.zero, new Vector3(0f, 1f, -2f), 0f, false);
            Assert.AreEqual(0f, presa.Normale.y, Tolleranza);
            Assert.AreEqual(1f, presa.Normale.magnitude, Tolleranza);
        }

        [Test]
        public void Punto_RestaDentroLaLarghezza()
        {
            var presa = new PresaAppiglio(1, new Vector3(0f, 2f, 0f), Vector3.back, 2f, false);
            Assert.AreEqual(1f, presa.Punto(5f).x, Tolleranza);
            Assert.AreEqual(-1f, presa.Punto(-5f).x, Tolleranza);
            Assert.AreEqual(0.5f, presa.Punto(0.5f).x, Tolleranza);
        }

        [Test]
        public void Scostamento_DelPuntoPiuVicino_ELaProiezioneSulBordo()
        {
            var presa = new PresaAppiglio(1, new Vector3(0f, 2f, 0f), Vector3.back, 2f, false);
            Assert.AreEqual(0.7f, presa.ScostamentoPiuVicino(new Vector3(0.7f, 5f, -3f)), Tolleranza);
            Assert.AreEqual(1f, presa.ScostamentoPiuVicino(new Vector3(9f, 2f, 0f)), Tolleranza);
        }

        [Test]
        public void AppiglioPuntiforme_HaScostamentoSempreZero()
        {
            var presa = new PresaAppiglio(1, Vector3.zero, Vector3.back, 0f, false);
            Assert.AreEqual(0f, presa.ScostamentoPiuVicino(new Vector3(3f, 0f, 0f)), Tolleranza);
        }
    }
}
