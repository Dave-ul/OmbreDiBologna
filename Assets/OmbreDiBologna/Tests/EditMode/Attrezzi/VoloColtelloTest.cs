using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Il volo del coltello da lancio: velocità iniziale dalla mira, parabola e segmento che colpisce il bersaglio.</summary>
    public class VoloColtelloTest
    {
        const float Tolleranza = 1e-3f;
        ConfigAttrezzi config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigAttrezzi>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static void Vicino(Vector3 atteso, Vector3 reale, string messaggio = "") =>
            Assert.That(Vector3.Distance(atteso, reale), Is.LessThan(Tolleranza), $"{messaggio}: atteso {atteso}, reale {reale}");

        [Test]
        public void Velocita_ParteVersoLaMiraAllaVelocitaDelColtello()
        {
            var velocita = VoloColtello.VelocitaIniziale(new Vector3(1f, 0f, 1f), config);
            Assert.AreEqual(config.Coltello.Velocita, velocita.magnitude, Tolleranza);
            Assert.AreEqual(0f, velocita.y, Tolleranza);
            Assert.AreEqual(velocita.x, velocita.z, Tolleranza, "a 45° in pianta");
        }

        [Test]
        public void Velocita_SenzaDirezioneNonParte()
        {
            Vicino(Vector3.zero, VoloColtello.VelocitaIniziale(Vector3.zero, config), "niente lancio senza mira");
        }

        [Test]
        public void Avanza_CadeConLaGravita()
        {
            var partenza = new Vector3(1f, 2f, 3f);
            var velocita = new Vector3(5f, 4f, 0f);
            var dt = 0.5f;
            var dopo = VoloColtello.Avanza(partenza, velocita, dt, config);
            var atteso = partenza + velocita * dt + Vector3.down * (0.5f * config.Coltello.Gravita * dt * dt);
            Vicino(atteso, dopo);
            Assert.Less(dopo.y, partenza.y + velocita.y * dt, "la gravità lo tira giù");
        }

        [Test]
        public void Avanza_IlRisultatoNonDipendeDaiPassi()
        {
            var partenza = new Vector3(0f, 3f, 0f);
            var velocita = new Vector3(6f, 2f, 1f);
            var tutto = VoloColtello.Avanza(partenza, velocita, 0.4f, config);
            var meta = VoloColtello.Avanza(partenza, velocita, 0.2f, config);
            var passo = VoloColtello.Avanza(meta, velocita + Vector3.down * (config.Coltello.Gravita * 0.2f), 0.2f, config);
            Vicino(tutto, passo);
        }

        [Test]
        public void Colpo_IlSegmentoCheAttraversaIlBersaglioLoPrende()
        {
            Assert.IsTrue(VoloColtello.ColpisceBersaglio(new Vector3(-5f, 0f, 0f), new Vector3(5f, 0f, 0f), Vector3.zero, 0.5f));
            Assert.IsTrue(VoloColtello.ColpisceBersaglio(new Vector3(-5f, 0f, 0f), Vector3.zero, Vector3.zero, 0.5f),
                "il passo finisce dentro il bersaglio");
        }

        [Test]
        public void Colpo_IlSegmentoTangentePrendeQuelloFuoriNo()
        {
            Assert.IsTrue(VoloColtello.ColpisceBersaglio(new Vector3(-5f, 0.5f, 0f), new Vector3(5f, 0.5f, 0f), Vector3.zero, 0.5f));
            Assert.IsFalse(VoloColtello.ColpisceBersaglio(new Vector3(-5f, 0.51f, 0f), new Vector3(5f, 0.51f, 0f), Vector3.zero, 0.5f));
        }

        [Test]
        public void Colpo_IlPassoCheSiFermaPrimaNonPrende()
        {
            Assert.IsFalse(VoloColtello.ColpisceBersaglio(new Vector3(-5f, 0f, 0f), new Vector3(-1f, 0f, 0f), Vector3.zero, 0.5f));
        }

        [Test]
        public void Colpo_UnPuntoFermoDentroPrendeFuoriNo()
        {
            Assert.IsTrue(VoloColtello.ColpisceBersaglio(Vector3.zero, Vector3.zero, Vector3.zero, 0.5f));
            Assert.IsFalse(VoloColtello.ColpisceBersaglio(new Vector3(9f, 0f, 0f), new Vector3(9f, 0f, 0f), Vector3.zero, 0.5f));
        }

        [Test]
        public void Portata_IlColtelloNonArrivaOltreLaPortataMassima()
        {
            Assert.Greater(config.Coltello.PortataMassima, config.Corda.Portata * 0.5f,
                "il coltello si lancia almeno a mezza portata del rampino");
        }
    }
}
