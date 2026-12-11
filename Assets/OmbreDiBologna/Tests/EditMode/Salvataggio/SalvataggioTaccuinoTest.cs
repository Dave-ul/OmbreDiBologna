using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il salvataggio versione 7: i luoghi del taccuino scoperti, la migrazione dalla 6 e dalle precedenti (lista vuota) e
    /// la fusione che unisce le scoperte invece di sovrascriverle.
    /// </summary>
    public class SalvataggioTaccuinoTest
    {
        ConfigAttrezzi attrezzi;
        string cartella;

        [SetUp]
        public void Prepara()
        {
            attrezzi = ScriptableObject.CreateInstance<ConfigAttrezzi>();
            cartella = Path.Combine(Path.GetTempPath(), "ombre-taccuino-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cartella);
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(attrezzi);
            if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
        }

        string Percorso(string nome) => Path.Combine(cartella, nome);

        [Test]
        public void Scrivi_ScriveLaVersioneSetteEILuoghi()
        {
            var dati = new DatiSalvataggio();
            dati.LuoghiScoperti.Add("piazza-maggiore");

            var json = CodiceSalvataggio.Scrivi(dati);

            StringAssert.Contains("\"Versione\": 7", json);
            StringAssert.Contains("LuoghiScoperti", json);
            StringAssert.Contains("piazza-maggiore", json);
        }

        [Test]
        public void ScriviELeggi_TornanoILuoghi()
        {
            var dati = new DatiSalvataggio();
            dati.LuoghiScoperti.Add("due-torri");
            dati.LuoghiScoperti.Add("piazza-maggiore");

            var esito = CodiceSalvataggio.Leggi(CodiceSalvataggio.Scrivi(dati), attrezzi);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            CollectionAssert.AreEqual(new[] { "due-torri", "piazza-maggiore" }, esito.Dati.LuoghiScoperti);
        }

        [Test]
        public void Leggi_VersioneSei_MigrataAlleSette_SenzaLuoghi()
        {
            const string v6 = "{ \"Versione\": 6, \"TorriScoperte\": [\"Asinelli\"] }";

            var esito = CodiceSalvataggio.Leggi(v6, attrezzi);

            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.AreEqual(7, esito.Dati.Versione);
            CollectionAssert.AreEqual(new[] { "Asinelli" }, esito.Dati.TorriScoperte);
            Assert.IsEmpty(esito.Dati.LuoghiScoperti, "la 6 non aveva il taccuino");
        }

        [Test]
        public void Leggi_VersioneUno_MigrataAlleSette_SenzaLuoghi()
        {
            var esito = CodiceSalvataggio.Leggi("{ \"Versione\": 1 }", attrezzi);

            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.AreEqual(7, esito.Dati.Versione);
            Assert.IsEmpty(esito.Dati.LuoghiScoperti);
        }

        [Test]
        public void Leggi_LuoghiVuotiODoppi_Scartati()
        {
            const string json = "{ \"Versione\": 7, \"LuoghiScoperti\": [\"due-torri\", null, \"\", \"  \"," +
                                " \" due-torri \", \"piazza-maggiore\"] }";

            var esito = CodiceSalvataggio.Leggi(json, attrezzi);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            CollectionAssert.AreEqual(new[] { "due-torri", "piazza-maggiore" }, esito.Dati.LuoghiScoperti);
            StringAssert.Contains("scartat", esito.Motivo);
        }

        [Test]
        public void Unisci_UnisceILuoghi()
        {
            var salvato = new DatiSalvataggio();
            salvato.LuoghiScoperti.Add("piazza-maggiore");
            var nuovi = new DatiSalvataggio();
            nuovi.LuoghiScoperti.Add("due-torri");

            var unito = CodiceSalvataggio.Unisci(salvato, nuovi);

            CollectionAssert.AreEqual(new[] { "due-torri", "piazza-maggiore" }, unito.LuoghiScoperti);
        }

        [Test]
        public void Unisci_SenzaLuoghiNuovi_TieneQuelliSalvati()
        {
            var salvato = new DatiSalvataggio();
            salvato.LuoghiScoperti.Add("piazza-maggiore");

            var unito = CodiceSalvataggio.Unisci(salvato, new DatiSalvataggio());

            CollectionAssert.AreEqual(new[] { "piazza-maggiore" }, unito.LuoghiScoperti);
        }

        [Test]
        public void Copia_CopiaILuoghi()
        {
            var dati = new DatiSalvataggio();
            dati.LuoghiScoperti.Add("piazza-maggiore");

            var copia = dati.Copia();
            copia.LuoghiScoperti.Add("due-torri");

            CollectionAssert.AreEqual(new[] { "piazza-maggiore" }, dati.LuoghiScoperti);
            Assert.AreEqual(2, copia.LuoghiScoperti.Count);
        }

        [Test]
        public void FileSalvataggio_VersioneSei_VieneRiscrittaAlleSette()
        {
            var percorso = Percorso("salvataggio.json");
            File.WriteAllText(percorso, "{ \"Versione\": 6, \"MissioneId\": \"il-bando\" }");
            var file = new FileSalvataggio(percorso, attrezzi);

            Assert.IsTrue(file.Carica(out var letti));
            Assert.AreEqual(7, letti.Versione);
            Assert.IsEmpty(letti.LuoghiScoperti);
            StringAssert.Contains("\"Versione\": 7", File.ReadAllText(percorso));
        }
    }
}
