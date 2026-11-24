using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class TraiettoriaTest
    {
        const float Tolleranza = 1e-3f;
        const float Gravita = 20f;

        [Test]
        public void VelocitaPerAltezza_RaggiungeProprioQuellAltezza()
        {
            var vy = Traiettoria.VelocitaPerAltezza(1.2f, Gravita);
            Assert.AreEqual(1.2f, vy * vy / (2f * Gravita), Tolleranza);
        }

        [Test]
        public void TempoDiDiscesa_StessaQuota_EIlDoppioDellaSalita()
        {
            Assert.IsTrue(Traiettoria.TempoDiDiscesa(10f, Gravita, 0f, out var tempo));
            Assert.AreEqual(1f, tempo, Tolleranza);
        }

        [Test]
        public void TempoDiDiscesa_PiuInBasso_DuraDiPiu()
        {
            Traiettoria.TempoDiDiscesa(10f, Gravita, 0f, out var stessaQuota);
            Assert.IsTrue(Traiettoria.TempoDiDiscesa(10f, Gravita, -2f, out var piuInBasso));
            Assert.Greater(piuInBasso, stessaQuota);
        }

        [Test]
        public void TempoDiDiscesa_PiuInAltoDellaCima_NonArriva()
        {
            // Con 5 m/s e g = 20 la cima è a 0,625 m.
            Assert.IsFalse(Traiettoria.TempoDiDiscesa(5f, Gravita, 1f, out _));
        }

        [Test]
        public void Punto_SegueLaParabola()
        {
            var punto = Traiettoria.Punto(Vector3.zero, new Vector3(3f, 10f, 0f), Gravita, 0.5f);
            Assert.AreEqual(1.5f, punto.x, Tolleranza);
            Assert.AreEqual(2.5f, punto.y, Tolleranza);
            Assert.AreEqual(0f, punto.z, Tolleranza);
        }

        [Test]
        public void Punto_AlTempoDiDiscesa_EAllaQuotaVoluta()
        {
            Traiettoria.TempoDiDiscesa(8f, Gravita, 1.1f, out var tempo);
            var punto = Traiettoria.Punto(Vector3.zero, new Vector3(0f, 8f, 4f), Gravita, tempo);
            Assert.AreEqual(1.1f, punto.y, Tolleranza);
        }
    }
}
