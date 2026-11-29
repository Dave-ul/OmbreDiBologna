using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>La borsa di Lucio spende per il mercante senza toccare il pagamento del cantastorie.</summary>
    public class SpesaTest
    {
        ConfigNotorieta config;
        GameObject lucio;
        NotorietaLucio notorieta;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigNotorieta>();
            lucio = new GameObject("Lucio di prova");
            // Spento finché la configurazione non è data: Awake parte all'accensione.
            lucio.SetActive(false);
            notorieta = lucio.AddComponent<NotorietaLucio>();
            notorieta.Imposta(config);
            lucio.SetActive(true);
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(lucio);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Spendi_ToglieISoldiSeCiSono()
        {
            Assert.AreEqual(config.SoldiIniziali, notorieta.Soldi);
            Assert.IsTrue(notorieta.Spendi(12));
            Assert.AreEqual(config.SoldiIniziali - 12, notorieta.Soldi);
            Assert.IsTrue(notorieta.Spendi(config.SoldiIniziali - 12));
            Assert.AreEqual(0, notorieta.Soldi);
        }

        [Test]
        public void Spendi_NonVaInRossoENonAccettaSpeseNegative()
        {
            Assert.IsFalse(notorieta.Spendi(notorieta.Soldi + 1));
            Assert.AreEqual(config.SoldiIniziali, notorieta.Soldi, "il rifiuto non tocca la borsa");
            Assert.IsFalse(notorieta.Spendi(-5));
            Assert.AreEqual(config.SoldiIniziali, notorieta.Soldi);
        }

        [Test]
        public void PagaCantastorie_UsaLaStessaBorsa()
        {
            notorieta.ImpostaPunti(30f);
            Assert.IsTrue(notorieta.PagaCantastorie());
            Assert.AreEqual(config.SoldiIniziali - config.CostoCantastorie, notorieta.Soldi);
        }
    }
}
