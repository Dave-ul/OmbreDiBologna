using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Le costanti degli attrezzi: scorte, misure del fumo, del rampino e del coltello.</summary>
    public class ConfigAttrezziTest
    {
        ConfigAttrezzi config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigAttrezzi>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void Scorte_InizialiEMassime()
        {
            Assert.AreEqual(4, config.Coltelli.Iniziali);
            Assert.AreEqual(8, config.Coltelli.Massimi);
            Assert.AreEqual(2, config.Fumo.Iniziali);
            Assert.AreEqual(4, config.Fumo.Massimi);
            Assert.AreEqual(3, config.Rampino.Iniziali);
            Assert.AreEqual(6, config.Rampino.Massimi);
        }

        [Test]
        public void OgniTipoHaMassimoNonSottoLInizialePrezzoEIntervallo()
        {
            foreach (var tipo in new[] { TipoAttrezzo.Coltelli, TipoAttrezzo.Fumo, TipoAttrezzo.Rampino })
            {
                var parametri = config.Parametri(tipo);
                Assert.GreaterOrEqual(parametri.Massimi, parametri.Iniziali, tipo.ToString());
                Assert.Greater(parametri.PrezzoUnita, 0, tipo.ToString());
                Assert.GreaterOrEqual(parametri.IntervalloUso, 0f, tipo.ToString());
            }
        }

        [Test]
        public void Fumo_RaggioEDurata()
        {
            Assert.AreEqual(4f, config.Nube.Raggio);
            Assert.AreEqual(8f, config.Nube.Durata);
            Assert.Greater(config.Nube.AccecamentoResiduo, 0f, "dopo l'uscita resta accecato un po'");
        }

        [Test]
        public void Rampino_PortataAngoloEVelocitaOltreLArrampicata()
        {
            Assert.AreEqual(15f, config.Corda.Portata);
            Assert.That(config.Corda.AngoloMiraMassimo, Is.InRange(0f, 90f));
            var arrampicata = ScriptableObject.CreateInstance<ConfigArrampicata>();
            Assert.Greater(config.Corda.VelocitaSalita, arrampicata.VelocitaArrampicata, "il rampino sale più in fretta dei passi");
            Object.DestroyImmediate(arrampicata);
        }

        [Test]
        public void Coltello_VolaEColpisce()
        {
            Assert.Greater(config.Coltello.Velocita, 0f);
            Assert.Greater(config.Coltello.Gravita, 0f);
            Assert.Greater(config.Coltello.PortataMassima, 0f);
            Assert.Greater(config.Coltello.Danno, 0f);
            Assert.Greater(config.Coltello.RaggioColpo, 0f);
        }
    }
}
