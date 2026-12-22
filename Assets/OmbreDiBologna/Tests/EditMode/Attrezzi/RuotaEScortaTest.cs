using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>La ruota degli attrezzi (ciclica, sceglie solo indici validi) e la scorta (usi, intervallo, massimo).</summary>
    public class RuotaEScortaTest
    {
        ConfigAttrezzi config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigAttrezzi>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void Ruota_ParteDaiColtelliEGiraInTondo()
        {
            var ruota = new RuotaAttrezzi();
            Assert.AreEqual(TipoAttrezzo.Coltelli, ruota.Scelto);
            ruota.Successivo();
            Assert.AreEqual(TipoAttrezzo.Fumo, ruota.Scelto);
            ruota.Successivo();
            Assert.AreEqual(TipoAttrezzo.Rampino, ruota.Scelto);
            ruota.Successivo();
            Assert.AreEqual(TipoAttrezzo.Coltelli, ruota.Scelto, "dopo l'ultimo torna al primo");
        }

        [Test]
        public void Ruota_PrecedenteGiraDallAltraParte()
        {
            var ruota = new RuotaAttrezzi();
            ruota.Precedente();
            Assert.AreEqual(TipoAttrezzo.Rampino, ruota.Scelto);
            ruota.Precedente();
            Assert.AreEqual(TipoAttrezzo.Fumo, ruota.Scelto);
        }

        [Test]
        public void Ruota_ScegliePerTipoEPerIndice()
        {
            var ruota = new RuotaAttrezzi();
            Assert.IsTrue(ruota.Scegli(1));
            Assert.AreEqual(TipoAttrezzo.Fumo, ruota.Scelto);
            ruota.Scegli(TipoAttrezzo.Rampino);
            Assert.AreEqual(TipoAttrezzo.Rampino, ruota.Scelto);
            ruota.Scegli(0);
            Assert.AreEqual(TipoAttrezzo.Coltelli, ruota.Scelto);
        }

        [Test]
        public void Ruota_IndiciFuoriCampoNonCambianoNiente()
        {
            var ruota = new RuotaAttrezzi();
            ruota.Scegli(TipoAttrezzo.Fumo);
            Assert.IsFalse(ruota.Scegli(-1));
            Assert.IsFalse(ruota.Scegli(3));
            Assert.IsFalse(ruota.Scegli(100));
            Assert.AreEqual(TipoAttrezzo.Fumo, ruota.Scelto);
        }

        [Test]
        public void Scorta_PartePienaECalaDiUnoAllaVolta()
        {
            var scorta = new ScortaAttrezzi(config);
            Assert.AreEqual(4, scorta.Quanti(TipoAttrezzo.Coltelli));
            Assert.AreEqual(2, scorta.Quanti(TipoAttrezzo.Fumo));
            Assert.AreEqual(3, scorta.Quanti(TipoAttrezzo.Rampino));
            Assert.IsTrue(scorta.Usa(TipoAttrezzo.Coltelli, 0f));
            Assert.AreEqual(3, scorta.Quanti(TipoAttrezzo.Coltelli));
            Assert.AreEqual(2, scorta.Quanti(TipoAttrezzo.Fumo), "gli altri tipi non calano");
        }

        [Test]
        public void Scorta_TraDueUsiCiVuoleLIntervallo()
        {
            var scorta = new ScortaAttrezzi(config);
            var intervallo = config.Coltelli.IntervalloUso;
            Assert.IsTrue(scorta.Usa(TipoAttrezzo.Coltelli, 10f));
            Assert.IsFalse(scorta.PuoUsare(TipoAttrezzo.Coltelli, 10f + intervallo * 0.5f));
            Assert.IsFalse(scorta.Usa(TipoAttrezzo.Coltelli, 10f + intervallo * 0.5f));
            Assert.IsTrue(scorta.Usa(TipoAttrezzo.Coltelli, 10f + intervallo), "all'intervallo esatto si può");
            Assert.AreEqual(2, scorta.Quanti(TipoAttrezzo.Coltelli), "il rifiuto non consuma");
        }

        [Test]
        public void Scorta_LIntervalloValedalPrimoUsoInPoi()
        {
            var scorta = new ScortaAttrezzi(config);
            Assert.IsTrue(scorta.PuoUsare(TipoAttrezzo.Fumo, 0f), "a inizio partita si può subito");
        }

        [Test]
        public void Scorta_AZeroNonSiUsa()
        {
            var scorta = new ScortaAttrezzi(config);
            var tipo = TipoAttrezzo.Fumo;
            var ora = 0f;
            for (var i = 0; i < config.Fumo.Iniziali; i++, ora += config.Fumo.IntervalloUso)
                Assert.IsTrue(scorta.Usa(tipo, ora));
            Assert.AreEqual(0, scorta.Quanti(tipo));
            Assert.IsFalse(scorta.PuoUsare(tipo, ora + 100f));
            Assert.IsFalse(scorta.Usa(tipo, ora + 100f));
        }

        [Test]
        public void Scorta_MancantiSonoLaDifferenzaDalMassimo()
        {
            var scorta = new ScortaAttrezzi(config);
            Assert.AreEqual(config.Coltelli.Massimi - config.Coltelli.Iniziali, scorta.Mancanti(TipoAttrezzo.Coltelli));
            scorta.Usa(TipoAttrezzo.Coltelli, 0f);
            Assert.AreEqual(config.Coltelli.Massimi - config.Coltelli.Iniziali + 1, scorta.Mancanti(TipoAttrezzo.Coltelli));
        }

        [Test]
        public void Scorta_RicaricaNonSuperaIlMassimoERestituisceIAggiunti()
        {
            var scorta = new ScortaAttrezzi(config);
            Assert.AreEqual(3, scorta.Ricarica(TipoAttrezzo.Coltelli, 3));
            Assert.AreEqual(7, scorta.Quanti(TipoAttrezzo.Coltelli));
            Assert.AreEqual(1, scorta.Ricarica(TipoAttrezzo.Coltelli, 100), "solo quello che manca al massimo");
            Assert.AreEqual(config.Coltelli.Massimi, scorta.Quanti(TipoAttrezzo.Coltelli));
            Assert.AreEqual(0, scorta.Ricarica(TipoAttrezzo.Coltelli, 1), "piena non prende altro");
            Assert.AreEqual(0, scorta.Mancanti(TipoAttrezzo.Coltelli));
        }

        [Test]
        public void Scorta_RicaricaNegativaNonAggiungeNiente()
        {
            var scorta = new ScortaAttrezzi(config);
            Assert.AreEqual(0, scorta.Ricarica(TipoAttrezzo.Fumo, -5));
            Assert.AreEqual(0, scorta.Ricarica(TipoAttrezzo.Fumo, 0));
            Assert.AreEqual(config.Fumo.Iniziali, scorta.Quanti(TipoAttrezzo.Fumo));
        }

        [Test]
        public void Attrezzi_TempoDaUltimoLancio_InfinitaFincheNonSiUsa()
        {
            var oggetto = new GameObject("Lucio");
            try
            {
                var attrezzi = oggetto.AddComponent<AttrezziLucio>();
                Assert.IsTrue(float.IsPositiveInfinity(attrezzi.TempoDaUltimoLancio));
            }
            finally
            {
                Object.DestroyImmediate(oggetto);
            }
        }
    }
}
