using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le opzioni in un file loro: sensibilità, volume, sottotitoli e dimensione dei testi, con la stessa validazione del
    /// salvataggio (versione, limiti della config, NaN ai predefiniti).
    /// </summary>
    public class OpzioniTest
    {
        ConfigOpzioni config;
        string cartella;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigOpzioni>();
            cartella = Path.Combine(Path.GetTempPath(), "ombre-opzioni-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cartella);
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(config);
            if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
        }

        string Percorso(string nome) => Path.Combine(cartella, nome);

        static DatiOpzioni Cambiate(ConfigOpzioni config)
        {
            var dati = DatiOpzioni.Predefinite(config);
            dati.Sensibilita = 1.5f;
            dati.Volume = 0.4f;
            dati.Sottotitoli = false;
            dati.DimensioneTesti = 1.2f;
            return dati;
        }

        [Test]
        public void Predefinite_UsanoLaConfig()
        {
            var dati = DatiOpzioni.Predefinite(config);
            Assert.AreEqual(config.SensibilitaPredefinita, dati.Sensibilita, 1e-4f);
            Assert.AreEqual(config.VolumePredefinito, dati.Volume, 1e-4f);
            Assert.AreEqual(config.SottotitoliPredefiniti, dati.Sottotitoli);
            Assert.AreEqual(config.DimensioneTestiPredefinita, dati.DimensioneTesti, 1e-4f);
            Assert.AreEqual(DatiOpzioni.VersioneAttuale, dati.Versione);
            Assert.IsFalse(dati.SbloccaTutto, "la giuria parte da una partita normale");
        }

        [Test]
        public void SbloccaTutto_SiSalvaESiRilegge()
        {
            var dati = Cambiate(config);
            dati.SbloccaTutto = true;

            var esito = CodiceOpzioni.Leggi(CodiceOpzioni.Scrivi(dati), config);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.IsTrue(esito.Dati.SbloccaTutto);
            StringAssert.Contains("SbloccaTutto", CodiceOpzioni.Scrivi(dati));
        }

        [Test]
        public void UnFileSenzaSbloccaTutto_ValeaFalse()
        {
            var esito = CodiceOpzioni.Leggi("{ \"Versione\": 1, \"Volume\": 0.5 }", config);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.IsFalse(esito.Dati.SbloccaTutto);
        }

        [Test]
        public void ScriviELeggi_TornanoLeStesseScelte()
        {
            var esito = CodiceOpzioni.Leggi(CodiceOpzioni.Scrivi(Cambiate(config)), config);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(1.5f, esito.Dati.Sensibilita, 1e-4f);
            Assert.AreEqual(0.4f, esito.Dati.Volume, 1e-4f);
            Assert.IsFalse(esito.Dati.Sottotitoli);
            Assert.AreEqual(1.2f, esito.Dati.DimensioneTesti, 1e-4f);
            Assert.AreEqual(DatiOpzioni.VersioneAttuale, esito.Dati.Versione);
        }

        [Test]
        public void Leggi_JsonSenzaCampi_UsaIPredefiniti()
        {
            var esito = CodiceOpzioni.Leggi("{ \"Versione\": 1 }", config);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(config.SensibilitaPredefinita, esito.Dati.Sensibilita, 1e-4f);
            Assert.AreEqual(config.VolumePredefinito, esito.Dati.Volume, 1e-4f);
            Assert.AreEqual(config.SottotitoliPredefiniti, esito.Dati.Sottotitoli);
            Assert.AreEqual(config.DimensioneTestiPredefinita, esito.Dati.DimensioneTesti, 1e-4f);
        }

        [TestCase("{ \"Versione\": 1,")]
        [TestCase("niente json")]
        [TestCase("")]
        [TestCase("   ")]
        public void Leggi_JsonRottoOVuoto_Rifiutato(string json)
        {
            var esito = CodiceOpzioni.Leggi(json, config);
            Assert.AreEqual(StatoCaricamento.Rifiutato, esito.Stato);
            Assert.IsNull(esito.Dati);
            Assert.IsNotEmpty(esito.Motivo);
        }

        [TestCase("[1, 2]")]
        [TestCase("{ \"Volume\": 0.5 }")]
        [TestCase("{ \"Versione\": 0 }")]
        [TestCase("{ \"Versione\": -1 }")]
        [TestCase("{ \"Versione\": 2 }")]
        public void Leggi_SenzaVersioneOVersioneFuori_Rifiutato(string json)
        {
            var esito = CodiceOpzioni.Leggi(json, config);
            Assert.AreEqual(StatoCaricamento.Rifiutato, esito.Stato);
        }

        [Test]
        public void Leggi_ValoriFuoriDaiLimiti_RiportatiDentro()
        {
            var json = "{ \"Versione\": 1, \"Sensibilita\": 99, \"Volume\": -3, \"DimensioneTesti\": 0.01 }";
            var esito = CodiceOpzioni.Leggi(json, config);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(config.SensibilitaMassima, esito.Dati.Sensibilita, 1e-4f);
            Assert.AreEqual(config.VolumeMinimo, esito.Dati.Volume, 1e-4f);
            Assert.AreEqual(config.DimensioneTestiMinima, esito.Dati.DimensioneTesti, 1e-4f);
        }

        [Test]
        public void Leggi_NaN_AiPredefiniti()
        {
            var json = "{ \"Versione\": 1, \"Sensibilita\": \"NaN\", \"Volume\": \"NaN\", \"DimensioneTesti\": \"NaN\" }";
            var esito = CodiceOpzioni.Leggi(json, config);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(config.SensibilitaPredefinita, esito.Dati.Sensibilita, 1e-4f);
            Assert.AreEqual(config.VolumePredefinito, esito.Dati.Volume, 1e-4f);
            Assert.AreEqual(config.DimensioneTestiPredefinita, esito.Dati.DimensioneTesti, 1e-4f);
        }

        [Test]
        public void FileOpzioni_SalvaECarica()
        {
            var file = new FileOpzioni(Percorso("opzioni.json"), config);
            Assert.IsFalse(file.Carica(out var niente));
            Assert.IsNull(niente);
            file.Salva(Cambiate(config));
            Assert.IsTrue(file.Carica(out var letti));
            Assert.AreEqual(0.4f, letti.Volume, 1e-4f);
            Assert.IsFalse(File.Exists(file.Percorso + FileJson.SuffissoTemporaneo));
        }

        [Test]
        public void FileOpzioni_FileRotto_MessoDaParteESiRiparteDaiPredefiniti()
        {
            var percorso = Percorso("opzioni.json");
            File.WriteAllText(percorso, "{ rotto");
            var file = new FileOpzioni(percorso, config);
            LogAssert.Expect(LogType.Warning, new Regex("illeggibile" + ".*"));
            Assert.IsFalse(file.Carica(out var dati));
            Assert.IsNull(dati);
            Assert.IsTrue(File.Exists(percorso + FileJson.SuffissoRotto));
            Assert.IsFalse(File.Exists(percorso));
            file.Salva(DatiOpzioni.Predefinite(config));
            Assert.IsTrue(file.Carica(out var riletti));
            Assert.AreEqual(config.VolumePredefinito, riletti.Volume, 1e-4f);
        }

        [Test]
        public void FileOpzioni_EIlSalvataggio_NonSiToccano()
        {
            var opzioni = new FileOpzioni(Percorso("opzioni.json"), config);
            var salvataggio = new FileSalvataggio(Percorso("salvataggio.json"), ScriptableObject.CreateInstance<ConfigAttrezzi>());
            opzioni.Salva(Cambiate(config));
            salvataggio.Salva(new DatiSalvataggio());
            File.WriteAllText(opzioni.Percorso, "rotto");
            LogAssert.Expect(LogType.Warning, new Regex("illeggibile" + ".*"));
            Assert.IsFalse(opzioni.Carica(out _));
            Assert.IsTrue(salvataggio.Carica(out _), "un file rotto non porta via l'altro");
        }
    }
}
