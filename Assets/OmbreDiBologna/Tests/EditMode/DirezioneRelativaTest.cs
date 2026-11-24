using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class DirezioneRelativaTest
    {
        const float Tolleranza = 1e-4f;

        static void Uguali(Vector3 attesa, Vector3 reale) =>
            Assert.AreEqual(0f, Vector3.Distance(attesa, reale), Tolleranza, $"atteso {attesa}, ottenuto {reale}");

        [Test]
        public void Avanti_ConTelecameraANord_VaANord() =>
            Uguali(Vector3.forward, DirezioneRelativa.DaTelecamera(Vector2.up, 0f));

        [Test]
        public void Avanti_ConTelecameraAEst_VaAEst() =>
            Uguali(Vector3.right, DirezioneRelativa.DaTelecamera(Vector2.up, 90f));

        [Test]
        public void Destra_ConTelecameraANord_VaAEst() =>
            Uguali(Vector3.right, DirezioneRelativa.DaTelecamera(Vector2.right, 0f));

        [Test]
        public void Diagonale_NonSuperaUno() =>
            Assert.AreEqual(1f, DirezioneRelativa.DaTelecamera(Vector2.one, 30f).magnitude, Tolleranza);

        [Test]
        public void StickParziale_ConservaLIntensita() =>
            Assert.AreEqual(0.4f, DirezioneRelativa.DaTelecamera(new Vector2(0f, 0.4f), 45f).magnitude, Tolleranza);

        [Test]
        public void RestaSulPianoOrizzontale() =>
            Assert.AreEqual(0f, DirezioneRelativa.DaTelecamera(Vector2.one, 123f).y, Tolleranza);
    }
}
