using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Danni da caduta, misura dell'altezza della caduta e salute di Lucio.</summary>
    public class CaduteTest
    {
        const float Tolleranza = 1e-3f;

        ConfigSalute config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigSalute>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void Danno_SottoLaSoglia_ENullo()
        {
            Assert.AreEqual(0f, DanniCaduta.Calcola(config.AltezzaSenzaDanni - 0.1f, config));
            Assert.AreEqual(0f, DanniCaduta.Calcola(config.AltezzaSenzaDanni, config));
        }

        [Test]
        public void Danno_AltezzaNegativa_ENullo() => Assert.AreEqual(0f, DanniCaduta.Calcola(-3f, config));

        [Test]
        public void Danno_AllAltezzaMortale_TogliTuttaLaSalute() =>
            Assert.AreEqual(config.SaluteMassima, DanniCaduta.Calcola(config.AltezzaMortale, config), Tolleranza);

        [Test]
        public void Danno_OltreLAltezzaMortale_NonSuperaLaSalute() =>
            Assert.AreEqual(config.SaluteMassima, DanniCaduta.Calcola(config.AltezzaMortale * 3f, config), Tolleranza);

        [Test]
        public void Danno_TraLeSoglie_CresceInLinea()
        {
            var meta = (config.AltezzaSenzaDanni + config.AltezzaMortale) * 0.5f;
            Assert.AreEqual(config.SaluteMassima * 0.5f, DanniCaduta.Calcola(meta, config), Tolleranza);
        }

        [Test]
        public void Soglie_DiDefault_UnSaltoATerraNonFaMale()
        {
            var movimento = ScriptableObject.CreateInstance<ConfigMovimento>();
            Assert.AreEqual(0f, DanniCaduta.Calcola(movimento.AltezzaSalto, config));
            Object.DestroyImmediate(movimento);
        }

        [Test]
        public void Misura_ATerra_NonCeCaduta()
        {
            var misura = new MisuraCaduta();
            Assert.AreEqual(0f, misura.Aggiorna(true, 5f));
            Assert.AreEqual(0f, misura.Aggiorna(true, 5f));
        }

        [Test]
        public void Misura_ContaDallApice()
        {
            var misura = new MisuraCaduta();
            misura.Aggiorna(true, 10f);
            misura.Aggiorna(false, 10.5f);
            misura.Aggiorna(false, 11f);
            misura.Aggiorna(false, 4f);
            Assert.AreEqual(11f, misura.Aggiorna(true, 0f), Tolleranza);
        }

        [Test]
        public void Misura_ConsegnaLAltezzaUnaSolaVolta()
        {
            var misura = new MisuraCaduta();
            misura.Aggiorna(false, 6f);
            misura.Aggiorna(true, 0f);
            Assert.AreEqual(0f, misura.Aggiorna(true, 0f));
        }

        [Test]
        public void Misura_AtterraggioPiuInAlto_NonECaduta()
        {
            var misura = new MisuraCaduta();
            misura.Aggiorna(false, 1f);
            Assert.AreEqual(0f, misura.Aggiorna(true, 2f));
        }

        [Test]
        public void Misura_Interrotta_RiparteDallaQuotaDopo()
        {
            var misura = new MisuraCaduta();
            misura.Aggiorna(false, 12f);
            misura.Interrompi();
            misura.Aggiorna(false, 3f);
            Assert.AreEqual(3f, misura.Aggiorna(true, 0f), Tolleranza);
        }

        [Test]
        public void Misura_DiceQuandoEInVolo()
        {
            var misura = new MisuraCaduta();
            Assert.IsFalse(misura.InVolo);
            misura.Aggiorna(false, 5f);
            Assert.IsTrue(misura.InVolo);
            misura.Aggiorna(true, 0f);
            Assert.IsFalse(misura.InVolo);
            misura.Aggiorna(false, 4f);
            misura.Interrompi();
            Assert.IsFalse(misura.InVolo);
        }

        [Test]
        public void Salute_IniziaPiena()
        {
            var salute = new Salute(config.SaluteMassima);
            Assert.AreEqual(config.SaluteMassima, salute.Valore);
            Assert.IsFalse(salute.Esaurita);
        }

        [Test]
        public void Salute_SubisciTogliIlDanno()
        {
            var salute = new Salute(100f);
            salute.Subisci(30f);
            Assert.AreEqual(70f, salute.Valore, Tolleranza);
        }

        [Test]
        public void Salute_NonScendeSottoZero()
        {
            var salute = new Salute(100f);
            salute.Subisci(250f);
            Assert.AreEqual(0f, salute.Valore);
            Assert.IsTrue(salute.Esaurita);
        }

        [Test]
        public void Salute_DannoNegativo_NonCura()
        {
            var salute = new Salute(100f);
            salute.Subisci(30f);
            salute.Subisci(-50f);
            Assert.AreEqual(70f, salute.Valore, Tolleranza);
        }

        [Test]
        public void Salute_RipristinaTornaAlMassimo()
        {
            var salute = new Salute(100f);
            salute.Subisci(100f);
            salute.Ripristina();
            Assert.AreEqual(100f, salute.Valore);
            Assert.IsFalse(salute.Esaurita);
        }

        // --- Stato di Lucio per l'animatore ---

        [Test]
        public void Lucio_DaFermo_StatoNeutro()
        {
            var oggetto = new GameObject("Lucio");
            try
            {
                var lucio = oggetto.AddComponent<ControlloreLucio>();
                Assert.AreEqual(Vector3.zero, lucio.Velocita);
                Assert.AreEqual(0f, lucio.VelocitaVerticale, Tolleranza);
                Assert.AreEqual(0f, lucio.ProgressoArrampicata, Tolleranza);
                Assert.IsFalse(lucio.VersoSommita);
                Assert.AreEqual(0, lucio.DirezioneSpostamento);
                Assert.AreEqual(0f, lucio.ProgressoParkour, Tolleranza);
                Assert.AreEqual(0f, lucio.ProgressoTuffo, Tolleranza);
                Assert.IsFalse(lucio.CordaTesa);
                Assert.AreEqual(0f, lucio.ProgressoCorda, Tolleranza);
                Assert.IsTrue(float.IsPositiveInfinity(lucio.TempoDaAtterraggio));
                Assert.AreEqual(0f, lucio.VelocitaAtterraggio, Tolleranza);
                Assert.IsFalse(lucio.Accovacciato);
                Assert.AreEqual(Vector3.zero, lucio.DirezioneSchivata);
            }
            finally
            {
                Object.DestroyImmediate(oggetto);
            }
        }

        [Test]
        public void Lucio_DirezioneSchivata_NormaleMentreSchiva()
        {
            var oggetto = new GameObject("Lucio");
            try
            {
                var lucio = oggetto.AddComponent<ControlloreLucio>();
                lucio.Schiva(new Vector3(3f, 0f, 4f), 0.3f);
                Assert.IsTrue(lucio.InSchivata);
                Assert.AreEqual(new Vector3(0.6f, 0f, 0.8f), lucio.DirezioneSchivata);

                lucio.Schiva(Vector3.zero, 0.2f);
                Assert.AreEqual(Vector3.zero, lucio.DirezioneSchivata);
            }
            finally
            {
                Object.DestroyImmediate(oggetto);
            }
        }
    }
}
