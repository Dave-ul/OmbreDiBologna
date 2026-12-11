using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il salvataggio versione 6: le missioni sbloccate e la maschera dei suggerimenti visti, la migrazione dalla 5 e dalla
    /// 1 (sblocchi fino alla missione in corso, nessun suggerimento visto) e la fusione che non li perde.
    /// </summary>
    public class SalvataggioCapitoliTest
    {
        ConfigAttrezzi attrezzi;
        string cartella;

        [SetUp]
        public void Prepara()
        {
            attrezzi = ScriptableObject.CreateInstance<ConfigAttrezzi>();
            cartella = Path.Combine(Path.GetTempPath(), "ombre-capitoli-" + System.Guid.NewGuid().ToString("N"));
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
        public void Scrivi_ScriveLaVersioneSette()
        {
            var json = CodiceSalvataggio.Scrivi(new DatiSalvataggio());

            StringAssert.Contains("\"Versione\": 7", json);
        }

        [Test]
        public void ScriviELeggi_TornanoISblocchiEIVisti()
        {
            var dati = new DatiSalvataggio();
            Capitoli.Sblocca(dati, MissioniDelGioco.IdIlGuasto);
            dati.SuggerimentiVisti = 0b101010;

            var esito = CodiceSalvataggio.Leggi(CodiceSalvataggio.Scrivi(dati), attrezzi);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            CollectionAssert.AreEqual(dati.MissioniSbloccate, esito.Dati.MissioniSbloccate);
            Assert.AreEqual(0b101010, esito.Dati.SuggerimentiVisti);
        }

        [Test]
        public void Leggi_VersioneCinque_MigrataAlleSette_ConISblocchiFinoAllaMissione()
        {
            const string v5 = "{ \"Versione\": 5, \"MissioneId\": \"il-guasto\", \"IndiceObiettivo\": 2 }";

            var esito = CodiceSalvataggio.Leggi(v5, attrezzi);

            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.AreEqual(7, esito.Dati.Versione);
            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.IdIlBando, MissioniDelGioco.IdLaNotteDellaFuga, MissioniDelGioco.IdLIngressoDelPapa,
                    MissioniDelGioco.IdIlLumeDellAsinelli, MissioniDelGioco.IdIlGuasto,
                }, esito.Dati.MissioniSbloccate);
            Assert.AreEqual(0, esito.Dati.SuggerimentiVisti, "chi arriva dalla 5 non ha ancora visto nessun suggerimento");
        }

        [Test]
        public void Leggi_VersioneUno_MigrataAlleSette_SenzaSblocchi()
        {
            var esito = CodiceSalvataggio.Leggi("{ \"Versione\": 1, \"TorriScoperte\": [\"Asinelli\"] }", attrezzi);

            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.AreEqual(7, esito.Dati.Versione);
            Assert.IsEmpty(esito.Dati.MissioniSbloccate, "senza missione in corso la prima la dà Capitoli.Sbloccate");
        }

        [Test]
        public void Leggi_SblocchiSporchi_SiTengonoSoloISuoiUnaVolta()
        {
            const string json = "{ \"Versione\": 7, \"MissioniSbloccate\": [\"il-bando\", \" il-bando \"," +
                                " \"missione-inventata\", \"\", \"il-guasto\"] }";

            var esito = CodiceSalvataggio.Leggi(json, attrezzi);

            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            CollectionAssert.AreEquivalent(
                new[] { MissioniDelGioco.IdIlBando, MissioniDelGioco.IdIlGuasto }, esito.Dati.MissioniSbloccate);
        }

        [Test]
        public void Unisci_UnisceISblocchiESommaIVisti()
        {
            var salvato = new DatiSalvataggio { SuggerimentiVisti = 0b0101 };
            salvato.MissioniSbloccate.Add(MissioniDelGioco.IdIlBando);
            var nuovi = new DatiSalvataggio { SuggerimentiVisti = 0b1010 };
            nuovi.MissioniSbloccate.Add(MissioniDelGioco.IdIlGuasto);

            var unito = CodiceSalvataggio.Unisci(salvato, nuovi);

            CollectionAssert.AreEquivalent(
                new[] { MissioniDelGioco.IdIlBando, MissioniDelGioco.IdIlGuasto }, unito.MissioniSbloccate);
            Assert.AreEqual(0b1111, unito.SuggerimentiVisti, "i suggerimenti visti si sommano: nessuno torna a farsi vedere");
        }

        [Test]
        public void Unisci_SenzaSblocchiNuovi_TieneQuelliSalvati()
        {
            var salvato = new DatiSalvataggio { SuggerimentiVisti = 0b100 };
            salvato.MissioniSbloccate.Add(MissioniDelGioco.IdIlLumeDellAsinelli);

            var unito = CodiceSalvataggio.Unisci(salvato, new DatiSalvataggio());

            CollectionAssert.Contains(unito.MissioniSbloccate, MissioniDelGioco.IdIlLumeDellAsinelli);
            Assert.AreEqual(0b100, unito.SuggerimentiVisti);
        }

        [Test]
        public void Copia_CopiaISblocchiEIVisti()
        {
            var dati = new DatiSalvataggio { SuggerimentiVisti = 0b11 };
            dati.MissioniSbloccate.Add(MissioniDelGioco.IdIlBando);

            var copia = dati.Copia();
            copia.MissioniSbloccate.Add(MissioniDelGioco.IdIlGuasto);
            copia.SuggerimentiVisti = 0b1000;

            CollectionAssert.AreEqual(new[] { MissioniDelGioco.IdIlBando }, dati.MissioniSbloccate);
            Assert.AreEqual(0b11, dati.SuggerimentiVisti);
            Assert.AreEqual(2, copia.MissioniSbloccate.Count);
        }

        [Test]
        public void FileSalvataggio_VersioneCinque_VieneRiscrittaAllaSette()
        {
            var percorso = Percorso("salvataggio.json");
            File.WriteAllText(percorso, "{ \"Versione\": 5, \"MissioneId\": \"il-bando\" }");
            var file = new FileSalvataggio(percorso, attrezzi);

            Assert.IsTrue(file.Carica(out var letti));
            Assert.AreEqual(7, letti.Versione);
            StringAssert.Contains("\"Versione\": 7", File.ReadAllText(percorso));
            CollectionAssert.Contains(letti.MissioniSbloccate, MissioniDelGioco.IdIlBando);
        }
    }
}
