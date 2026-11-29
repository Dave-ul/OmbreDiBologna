using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>La bottega del mercante: quanto costa riempire la scorta e cosa si porta a casa con i soldi che si hanno.</summary>
    public class BottegaTest
    {
        ConfigAttrezzi config;
        ScortaAttrezzi scorta;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigAttrezzi>();
            scorta = new ScortaAttrezzi(config);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        int Costo(TipoAttrezzo tipo) => config.Parametri(tipo).PrezzoUnita * scorta.Mancanti(tipo);

        int CostoTotale() => Costo(TipoAttrezzo.Coltelli) + Costo(TipoAttrezzo.Fumo) + Costo(TipoAttrezzo.Rampino);

        [Test]
        public void Costo_SommaDeiMancantiPerPrezzo()
        {
            Assert.AreEqual(CostoTotale(), Bottega.CostoRicarica(scorta, config));
            var atteso = scorta.Mancanti(TipoAttrezzo.Coltelli) * config.Coltelli.PrezzoUnita +
                         scorta.Mancanti(TipoAttrezzo.Fumo) * config.Fumo.PrezzoUnita +
                         scorta.Mancanti(TipoAttrezzo.Rampino) * config.Rampino.PrezzoUnita;
            Assert.AreEqual(atteso, Bottega.CostoRicarica(scorta, config));
        }

        [Test]
        public void Ricarica_ConISoldiGiustiRiempieTuttoESpendeIlCosto()
        {
            var attesi = scorta.Mancanti(TipoAttrezzo.Coltelli) + scorta.Mancanti(TipoAttrezzo.Fumo) + scorta.Mancanti(TipoAttrezzo.Rampino);
            var costo = Bottega.CostoRicarica(scorta, config);
            var aggiunti = Bottega.Ricarica(scorta, costo, config, out var spesi);
            Assert.AreEqual(attesi, aggiunti);
            Assert.AreEqual(costo, spesi);
            Assert.AreEqual(config.Coltelli.Massimi, scorta.Quanti(TipoAttrezzo.Coltelli));
            Assert.AreEqual(config.Fumo.Massimi, scorta.Quanti(TipoAttrezzo.Fumo));
            Assert.AreEqual(config.Rampino.Massimi, scorta.Quanti(TipoAttrezzo.Rampino));
        }

        [Test]
        public void Ricarica_ParteDaiColtelli()
        {
            var soldi = config.Coltelli.PrezzoUnita * 2;
            var aggiunti = Bottega.Ricarica(scorta, soldi, config, out var spesi);
            Assert.AreEqual(2, aggiunti);
            Assert.AreEqual(config.Coltelli.Iniziali + 2, scorta.Quanti(TipoAttrezzo.Coltelli));
            Assert.AreEqual(config.Fumo.Iniziali, scorta.Quanti(TipoAttrezzo.Fumo), "i fumi vengono dopo");
            Assert.AreEqual(soldi, spesi);
        }

        [Test]
        public void Ricarica_PassaAlTipoDopoQuandoIColtelliSonoPieni()
        {
            var soldi = config.Coltelli.PrezzoUnita * 4 + config.Fumo.PrezzoUnita;
            var aggiunti = Bottega.Ricarica(scorta, soldi, config, out var spesi);
            Assert.AreEqual(5, aggiunti);
            Assert.AreEqual(config.Coltelli.Massimi, scorta.Quanti(TipoAttrezzo.Coltelli));
            Assert.AreEqual(config.Fumo.Iniziali + 1, scorta.Quanti(TipoAttrezzo.Fumo));
            Assert.AreEqual(config.Rampino.Iniziali, scorta.Quanti(TipoAttrezzo.Rampino));
            Assert.AreEqual(soldi, spesi);
        }

        [Test]
        public void Ricarica_ZeroSoldiNonAggiungeNiente()
        {
            var prima = scorta.Quanti(TipoAttrezzo.Coltelli);
            Assert.AreEqual(0, Bottega.Ricarica(scorta, 0, config, out var spesi));
            Assert.AreEqual(0, spesi);
            Assert.AreEqual(prima, scorta.Quanti(TipoAttrezzo.Coltelli));
        }

        [Test]
        public void Ricarica_NonSpendePiuDiQuelloCheHa()
        {
            var soldi = 37;
            Bottega.Ricarica(scorta, soldi, config, out var spesi);
            Assert.LessOrEqual(spesi, soldi);
        }

        [Test]
        public void Ricarica_ScortaPienaNonCostaENonAggiunge()
        {
            Bottega.Ricarica(scorta, Bottega.CostoRicarica(scorta, config), config, out _);
            Assert.AreEqual(0, Bottega.CostoRicarica(scorta, config));
            Assert.AreEqual(0, Bottega.Ricarica(scorta, 1000, config, out var spesi));
            Assert.AreEqual(0, spesi);
        }
    }
}
