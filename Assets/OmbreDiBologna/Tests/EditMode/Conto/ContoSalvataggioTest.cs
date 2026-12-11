using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il conto nel salvataggio versione 5: si scrive e si rilegge, un salvataggio versione 4 migra tenendo i facoltativi del
    /// Guasto come momenti facoltativo, rigiocare una missione sostituisce i suoi valori e la fusione non li perde.
    /// </summary>
    public class ContoSalvataggioTest
    {
        const string FileV4 = "{ \"Versione\": 4, \"Facoltativi\": { \"il-guasto\": [\"serva\", \"carte\"] } }";

        ConfigAttrezzi attrezzi;
        RegoleConto regole;

        [SetUp]
        public void Prepara()
        {
            attrezzi = ScriptableObject.CreateInstance<ConfigAttrezzi>();
            regole = new RegoleConto();
            var guasto = new RegolaMissione { Missione = MissioniDelGioco.IdIlGuasto, Battute = new BattuteNerina() };
            guasto.Momenti.Add(new MomentoConto
            {
                Id = "facoltativo-serva", Tipo = TipoMomento.Facoltativo, Peso = 2, Facoltativo = "serva",
            });
            guasto.Momenti.Add(new MomentoConto
            {
                Id = "facoltativo-carte", Tipo = TipoMomento.Facoltativo, Peso = -1, Facoltativo = "carte",
            });
            regole.Missioni.Add(guasto);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(attrezzi);

        [Test]
        public void Scrivi_ScriveLaVersioneCinque()
        {
            var json = CodiceSalvataggio.Scrivi(new DatiSalvataggio());

            StringAssert.Contains("\"Versione\": 5", json);
        }

        [Test]
        public void ScriviELeggi_TieneIlConto()
        {
            var dati = new DatiSalvataggio();
            dati.Conto["il-guasto"] = new Dictionary<string, int> { ["facoltativo-serva"] = 2 };

            var esito = CodiceSalvataggio.Leggi(CodiceSalvataggio.Scrivi(dati), attrezzi);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(5, esito.Dati.Versione);
            Assert.AreEqual(2, esito.Dati.Conto["il-guasto"]["facoltativo-serva"]);
        }

        [Test]
        public void Leggi_VersioneQuattro_ConIFacoltativiDelGuasto_ComeMomentiDelConto()
        {
            var esito = CodiceSalvataggio.Leggi(FileV4, attrezzi, regole);

            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.AreEqual(5, esito.Dati.Versione);
            Assert.AreEqual(2, esito.Dati.Conto[MissioniDelGioco.IdIlGuasto]["facoltativo-serva"]);
            Assert.AreEqual(-1, esito.Dati.Conto[MissioniDelGioco.IdIlGuasto]["facoltativo-carte"]);
            CollectionAssert.AreEquivalent(new[] { "serva", "carte" },
                esito.Dati.Facoltativi[MissioniDelGioco.IdIlGuasto], "i facoltativi restano anche loro");
        }

        [Test]
        public void Leggi_VersioneQuattro_SenzaRegole_ContoVuoto()
        {
            var esito = CodiceSalvataggio.Leggi(FileV4, attrezzi);

            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.IsEmpty(esito.Dati.Conto);
        }

        [Test]
        public void Leggi_ContoConNomiSporchi_Ripulito()
        {
            const string json = "{ \"Versione\": 5, \"Conto\": { " +
                                "\" il-guasto \": { \" serva \": 2, \"\": 3 }, " +
                                "\"  \": { \"x\": 1 } } }";

            var esito = CodiceSalvataggio.Leggi(json, attrezzi);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(2, esito.Dati.Conto["il-guasto"]["serva"]);
            Assert.IsFalse(esito.Dati.Conto["il-guasto"].ContainsKey(""));
            Assert.IsFalse(esito.Dati.Conto.ContainsKey(""), "una missione senza id non vale");
            StringAssert.Contains("scartati", esito.Motivo);
        }

        [Test]
        public void Unisci_IlContoNuovo_SostituisceLaMissioneRigiocata()
        {
            var salvato = new DatiSalvataggio();
            salvato.Conto["il-guasto"] = new Dictionary<string, int> { ["serva"] = -2 };
            salvato.Conto["il-bando"] = new Dictionary<string, int> { ["scelta"] = 1 };
            var nuovi = new DatiSalvataggio();
            nuovi.Conto["il-guasto"] = new Dictionary<string, int> { ["serva"] = 2 };

            var unito = CodiceSalvataggio.Unisci(salvato, nuovi);

            Assert.AreEqual(2, unito.Conto["il-guasto"]["serva"], "rigiocare sostituisce, non somma");
            Assert.AreEqual(1, unito.Conto["il-bando"]["scelta"], "le altre missioni restano");
        }

        [Test]
        public void Unisci_SenzaContoNuovo_TieneQuelloSalvato()
        {
            var salvato = new DatiSalvataggio();
            salvato.Conto["il-bando"] = new Dictionary<string, int> { ["scelta"] = 1 };

            var unito = CodiceSalvataggio.Unisci(salvato, new DatiSalvataggio());

            Assert.AreEqual(1, unito.Conto["il-bando"]["scelta"]);
        }

        [Test]
        public void Copia_IlContoEUnCopiaProfonda()
        {
            var dati = new DatiSalvataggio();
            dati.Conto["il-guasto"] = new Dictionary<string, int> { ["serva"] = 2 };

            var copia = dati.Copia();
            copia.Conto["il-guasto"]["serva"] = 9;

            Assert.AreEqual(2, dati.Conto["il-guasto"]["serva"]);
            Assert.AreEqual(9, copia.Conto["il-guasto"]["serva"]);
        }
    }
}
