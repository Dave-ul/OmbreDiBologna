using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Scivolata sulle falde e salti guidati del MotoreMovimento. Le falde scendono verso +Z.</summary>
    public class MotoreFaldeEVoliTest
    {
        const float Tolleranza = 1e-3f;
        const float Passo = 1f / 60f;

        ConfigMovimento config;
        MotoreMovimento motore;

        static readonly Contatti InAria = new() { ATerra = false, SpazioSopra = true };

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigMovimento>();
            motore = new MotoreMovimento(config);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static Contatti SuFalda(float gradi) => new()
        {
            ATerra = true,
            SpazioSopra = true,
            NormaleTerreno = Quaternion.Euler(gradi, 0f, 0f) * Vector3.up,
        };

        void Ripeti(IngressoMovimento ingresso, Contatti contatti, float secondi)
        {
            for (var t = 0f; t < secondi; t += Passo) motore.Aggiorna(ingresso, contatti, Passo);
        }

        [Test]
        public void FaldaRipida_ScivolaVersoValle()
        {
            Ripeti(default, SuFalda(config.PendenzaScivolata + 5f), 1f);
            Assert.AreEqual(StatoMovimento.Scivolata, motore.Stato);
            Assert.Greater(motore.Velocita.z, 0f);
            Assert.Less(motore.Velocita.y, 0f);
        }

        [Test]
        public void FaldaRipida_LaVelocitaSegueLaFalda()
        {
            var falda = SuFalda(config.PendenzaScivolata + 5f);
            Ripeti(default, falda, 1f);
            Assert.AreEqual(0f, Vector3.Dot(motore.Velocita, falda.NormaleTerreno), Tolleranza);
        }

        [Test]
        public void FaldaRipida_LaSpintaRestituitaTieneSullaFalda()
        {
            var falda = SuFalda(config.PendenzaScivolata + 5f);
            Ripeti(default, falda, 0.5f);
            var spinta = motore.Aggiorna(default, falda, Passo);
            Assert.Less(Vector3.Dot(spinta, falda.NormaleTerreno), 0f);
        }

        [Test]
        public void FacciaQuasiVerticale_NonEUnaFalda()
        {
            // Sugli spigoli il raggio sotto i piedi può toccare la faccia di testa di un blocco.
            var corsa = new IngressoMovimento { Direzione = Vector3.forward, Corsa = true };
            Ripeti(corsa, SuFalda(config.PendenzaMassimaScivolata + 10f), 1f);
            Assert.AreNotEqual(StatoMovimento.Scivolata, motore.Stato);
            Assert.AreEqual(config.VelocitaCorsa, motore.Velocita.z, Tolleranza);
        }

        [Test]
        public void FaldaDolce_NonScivola()
        {
            Ripeti(default, SuFalda(config.PendenzaScivolata - 10f), 1f);
            Assert.AreEqual(StatoMovimento.Fermo, motore.Stato);
            Assert.AreEqual(0f, motore.Velocita.z, Tolleranza);
        }

        [Test]
        public void Scivolata_HaUnaVelocitaMassima()
        {
            Ripeti(default, SuFalda(config.PendenzaMassimaScivolata - 1f), 10f);
            Assert.LessOrEqual(motore.Velocita.magnitude, config.VelocitaScivolataMassima + Tolleranza);
        }

        [Test]
        public void Scivolata_SiSterzaDiLato()
        {
            Ripeti(new IngressoMovimento { Direzione = Vector3.right }, SuFalda(config.PendenzaScivolata + 5f), 1f);
            Assert.Greater(motore.Velocita.x, 0f);
        }

        [Test]
        public void Scivolata_SiPuoSaltare()
        {
            var falda = SuFalda(config.PendenzaScivolata + 5f);
            Ripeti(default, falda, 0.5f);
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, falda, Passo);
            Assert.AreEqual(StatoMovimento.InAria, motore.Stato);
            Assert.Greater(motore.Velocita.y, 0f);
        }

        [Test]
        public void Lancia_UsaLaVelocitaData()
        {
            var lancio = new Vector3(1f, 7f, 6.5f);
            motore.Lancia(lancio, 10f);
            Assert.AreEqual(0f, Vector3.Distance(lancio, motore.Velocita), Tolleranza);
            Assert.AreEqual(10f, motore.Imbardata, Tolleranza);
        }

        [Test]
        public void Lancia_InVolo_IComandiNonCambianoLaRotta()
        {
            motore.Lancia(new Vector3(0f, 7f, 6.5f), 0f);
            Ripeti(new IngressoMovimento { Direzione = Vector3.back }, InAria, 0.5f);
            Assert.AreEqual(6.5f, motore.Velocita.z, Tolleranza);
            Assert.AreEqual(0f, motore.Imbardata, Tolleranza);
        }

        [Test]
        public void Lancia_AlDecollo_IlTerrenoNonFrena()
        {
            motore.Lancia(new Vector3(0f, 7f, 6.5f), 0f);
            motore.Aggiorna(default, new Contatti { ATerra = true, SpazioSopra = true }, Passo);
            Assert.AreEqual(6.5f, motore.Velocita.z, Tolleranza);
            Assert.Greater(motore.Velocita.y, 0f);
        }

        [Test]
        public void Lancia_DopoLAtterraggio_IComandiTornano()
        {
            motore.Lancia(new Vector3(0f, 7f, 6.5f), 0f);
            Ripeti(default, InAria, 1f);
            Ripeti(new IngressoMovimento { Direzione = Vector3.back }, new Contatti { ATerra = true, SpazioSopra = true }, 1f);
            Assert.Less(motore.Velocita.z, 0f);
        }
    }
}
