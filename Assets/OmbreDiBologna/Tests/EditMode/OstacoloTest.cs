using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class OstacoloTest
    {
        const float Tolleranza = 1e-4f;
        const float Passo = 0.2f;
        const float Soglia = 0.4f;
        const float Niente = float.NegativeInfinity;

        ConfigParkour config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigParkour>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void Profondita_ContaICampioniSopraLaSogliaFinoAlPrimoVuoto() =>
            Assert.AreEqual(0.6f, Ostacolo.Profondita(new[] { 1f, 1f, 1f, Niente, 1f }, Passo, Soglia), Tolleranza);

        [Test]
        public void Profondita_UnCampioneBasso_ChiudeLOstacolo() =>
            Assert.AreEqual(0.4f, Ostacolo.Profondita(new[] { 1f, 1f, 0.1f, 1f }, Passo, Soglia), Tolleranza);

        [Test]
        public void Profondita_TuttiSopra_ETuttaLaFila() =>
            Assert.AreEqual(0.8f, Ostacolo.Profondita(new[] { 1f, 1f, 1f, 1f }, Passo, Soglia), Tolleranza);

        [Test]
        public void Profondita_PrimoCampioneVuoto_EZero() =>
            Assert.AreEqual(0f, Ostacolo.Profondita(new[] { Niente, 1f }, Passo, Soglia), Tolleranza);

        [Test]
        public void Classifica_PiuBassoDellaSoglia_NonEUnOstacolo() =>
            Assert.AreEqual(TipoOstacolo.Nessuno, Ostacolo.Classifica(config.AltezzaMinimaOstacolo, 0.4f, config));

        [Test]
        public void Classifica_BassoESottile_SiVolteggia() =>
            Assert.AreEqual(TipoOstacolo.Volteggio, Ostacolo.Classifica(0.8f, 0.4f, config));

        [Test]
        public void Classifica_AllAltezzaMassima_SiVolteggiaAncora() =>
            Assert.AreEqual(TipoOstacolo.Volteggio, Ostacolo.Classifica(config.AltezzaMassimaOstacolo, 0.4f, config));

        [Test]
        public void Classifica_BassoEProfondo_SiSaleSopra() =>
            Assert.AreEqual(TipoOstacolo.Salita, Ostacolo.Classifica(0.8f, config.ProfonditaMassimaVolteggio + 0.5f, config));

        [Test]
        public void Classifica_ProfondoMaSottoLAltezzaDiSalita_NonSiSale() =>
            Assert.AreEqual(TipoOstacolo.Nessuno,
                Ostacolo.Classifica(config.AltezzaMinimaSalita - 0.1f, config.ProfonditaMassimaVolteggio + 0.5f, config));

        [Test]
        public void Classifica_TroppoAlto_NonSiScavalca() =>
            Assert.AreEqual(TipoOstacolo.Nessuno, Ostacolo.Classifica(config.AltezzaMassimaOstacolo + 0.1f, 0.4f, config));

        [Test]
        public void Classifica_SenzaSpessore_NonEUnOstacolo() =>
            Assert.AreEqual(TipoOstacolo.Nessuno, Ostacolo.Classifica(0.8f, 0f, config));
    }
}
