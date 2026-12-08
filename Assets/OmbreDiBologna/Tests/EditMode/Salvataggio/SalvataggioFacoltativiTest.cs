using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il salvataggio versione 4: i facoltativi compiuti stanno per missione, un salvataggio versione 3 migra senza
    /// perdere niente, i nomi sporchi si ripuliscono e la fusione non cancella quelli già salvati.
    /// </summary>
    public class SalvataggioFacoltativiTest
    {
        ConfigAttrezzi attrezzi;

        [SetUp]
        public void Prepara() => attrezzi = ScriptableObject.CreateInstance<ConfigAttrezzi>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(attrezzi);

        static DatiSalvataggio ConFacoltativi(params (string Missione, string[] Id)[] elenco)
        {
            var dati = new DatiSalvataggio();
            foreach (var (missione, id) in elenco)
                dati.Facoltativi[missione] = id.ToList();
            return dati;
        }

        [Test]
        public void ScriviELeggi_TieneIFacoltativiPerMissione()
        {
            var dati = ConFacoltativi(
                ("il-guasto", new[] { "cappella", "serva" }),
                ("il-bando", new[] { "carte" }));

            var esito = CodiceSalvataggio.Leggi(CodiceSalvataggio.Scrivi(dati), attrezzi);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(4, esito.Dati.Versione);
            CollectionAssert.AreEquivalent(new[] { "cappella", "serva" }, esito.Dati.Facoltativi["il-guasto"]);
            CollectionAssert.AreEquivalent(new[] { "carte" }, esito.Dati.Facoltativi["il-bando"]);
        }

        [Test]
        public void Leggi_VersioneTre_MigrataAllaQuattroSenzaPerdereNiente()
        {
            var json = "{ \"Versione\": 3, \"TorriScoperte\": [\"Asinelli\"], " +
                       "\"MissioneId\": \"il-bando\", \"IndiceObiettivo\": 2, " +
                       "\"Progressi\": { \"Soldi\": 12, \"PuntiNotorieta\": 30 } }";

            var esito = CodiceSalvataggio.Leggi(json, attrezzi);

            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.AreEqual(4, esito.Dati.Versione);
            Assert.AreEqual("il-bando", esito.Dati.MissioneId);
            Assert.AreEqual(2, esito.Dati.IndiceObiettivo);
            Assert.AreEqual(12, esito.Dati.Progressi.Soldi);
            Assert.AreEqual(30f, esito.Dati.Progressi.PuntiNotorieta);
            CollectionAssert.Contains(esito.Dati.TorriScoperte, "Asinelli");
            Assert.IsNotNull(esito.Dati.Facoltativi);
            Assert.IsEmpty(esito.Dati.Facoltativi, "la 3 non ne sapeva niente");
            StringAssert.Contains("3", esito.Motivo);
        }

        [Test]
        public void Leggi_NomiSporchi_Ripuliti()
        {
            var json = "{ \"Versione\": 4, \"Facoltativi\": { " +
                       "\" il-guasto \": [\"cappella\", \"cappella\", \" \", \"serva\"], " +
                       "\"  \": [\"carte\"], " +
                       "\"il-bando\": [] } }";

            var esito = CodiceSalvataggio.Leggi(json, attrezzi);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            CollectionAssert.AreEqual(new[] { "cappella", "serva" }, esito.Dati.Facoltativi["il-guasto"]);
            Assert.IsFalse(esito.Dati.Facoltativi.ContainsKey(""), "una missione senza id non vale");
            Assert.IsTrue(esito.Dati.Facoltativi.ContainsKey("il-bando"));
            StringAssert.Contains("scartati", esito.Motivo);
        }

        [Test]
        public void Unisci_SommaIFacoltativiDellaStessaMissione()
        {
            var salvato = ConFacoltativi(("il-guasto", new[] { "cappella" }));
            var nuovi = ConFacoltativi(("il-guasto", new[] { "serva" }), ("il-bando", new[] { "carte" }));

            var unito = CodiceSalvataggio.Unisci(salvato, nuovi);

            CollectionAssert.AreEquivalent(new[] { "cappella", "serva" }, unito.Facoltativi["il-guasto"],
                "la fusione non cancella quello che c'era");
            CollectionAssert.AreEquivalent(new[] { "carte" }, unito.Facoltativi["il-bando"]);
        }

        [Test]
        public void Unisci_SenzaNuoviFacoltativi_TieneQuelliSalvati()
        {
            var unito = CodiceSalvataggio.Unisci(
                ConFacoltativi(("il-guasto", new[] { "cappella" })), new DatiSalvataggio());

            CollectionAssert.AreEquivalent(new[] { "cappella" }, unito.Facoltativi["il-guasto"]);
        }

        [Test]
        public void Copia_EUnaCopiaProfonda()
        {
            var dati = ConFacoltativi(("il-guasto", new[] { "cappella" }));

            var copia = dati.Copia();
            copia.Facoltativi["il-guasto"].Add("serva");

            Assert.AreEqual(1, dati.Facoltativi["il-guasto"].Count, "la copia non tocca l'originale");
            Assert.AreEqual(2, copia.Facoltativi["il-guasto"].Count);
        }
    }
}
