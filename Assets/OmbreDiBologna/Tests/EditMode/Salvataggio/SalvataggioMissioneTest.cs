using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La missione nel salvataggio (versione 3): id e indice dell'obiettivo si scrivono e si rileggono, un salvataggio vecchio
    /// non ne ha e migra senza missione, i dati sbagliati si riportano nei limiti e la fusione non cancella la missione.
    /// </summary>
    public class SalvataggioMissioneTest
    {
        ConfigAttrezzi attrezzi;

        [SetUp]
        public void Prepara() => attrezzi = ScriptableObject.CreateInstance<ConfigAttrezzi>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(attrezzi);

        static DatiSalvataggio ConMissione(string id = "il-bando", int indice = 2) => new()
        {
            MissioneId = id,
            IndiceObiettivo = indice,
        };

        [Test]
        public void ScriviELeggi_TieneMissioneEIndice()
        {
            var esito = CodiceSalvataggio.Leggi(CodiceSalvataggio.Scrivi(ConMissione()), attrezzi);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual("il-bando", esito.Dati.MissioneId);
            Assert.AreEqual(2, esito.Dati.IndiceObiettivo);
        }

        [Test]
        public void Leggi_VersioneDue_MigrataAllaQuattroSenzaMissione()
        {
            var json = "{ \"Versione\": 2, \"TorriScoperte\": [\"Asinelli\"], \"Progressi\": { \"Soldi\": 12 } }";
            var esito = CodiceSalvataggio.Leggi(json, attrezzi);
            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.AreEqual(DatiSalvataggio.VersioneAttuale, esito.Dati.Versione);
            Assert.AreEqual(12, esito.Dati.Progressi.Soldi, "i progressi della 2 non si perdono");
            Assert.IsEmpty(esito.Dati.MissioneId);
            Assert.AreEqual(0, esito.Dati.IndiceObiettivo);
            StringAssert.Contains("2", esito.Motivo);
        }

        [Test]
        public void Leggi_MissioneVuota_AzzeraLIndice()
        {
            var esito = CodiceSalvataggio.Leggi("{ \"Versione\": 4, \"MissioneId\": \"  \", \"IndiceObiettivo\": 4 }", attrezzi);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.IsEmpty(esito.Dati.MissioneId);
            Assert.AreEqual(0, esito.Dati.IndiceObiettivo, "senza missione l'indice non vuol dire niente");
        }

        [Test]
        public void Leggi_IndiceNegativo_AZero()
        {
            var esito = CodiceSalvataggio.Leggi("{ \"Versione\": 4, \"MissioneId\": \"il-bando\", \"IndiceObiettivo\": -3 }", attrezzi);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual("il-bando", esito.Dati.MissioneId);
            Assert.AreEqual(0, esito.Dati.IndiceObiettivo);
        }

        [Test]
        public void Leggi_IdConSpazi_Ripulito()
        {
            var esito = CodiceSalvataggio.Leggi("{ \"Versione\": 4, \"MissioneId\": \" il-bando \" }", attrezzi);
            Assert.AreEqual("il-bando", esito.Dati.MissioneId);
        }

        [Test]
        public void Unisci_SenzaMissioneNuova_TieneQuellaSalvata()
        {
            var unito = CodiceSalvataggio.Unisci(ConMissione(), new DatiSalvataggio());
            Assert.AreEqual("il-bando", unito.MissioneId);
            Assert.AreEqual(2, unito.IndiceObiettivo);
        }

        [Test]
        public void Unisci_LaMissioneNuovaVince()
        {
            var unito = CodiceSalvataggio.Unisci(ConMissione(), ConMissione("l-ingresso-del-papa", 0));
            Assert.AreEqual("l-ingresso-del-papa", unito.MissioneId);
            Assert.AreEqual(0, unito.IndiceObiettivo);
        }

        [Test]
        public void Unisci_SenzaSalvataggioPrecedente_TieneLaMissioneNuova()
        {
            var unito = CodiceSalvataggio.Unisci(null, ConMissione());
            Assert.AreEqual("il-bando", unito.MissioneId);
            Assert.AreEqual(2, unito.IndiceObiettivo);
        }
    }
}
