using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il salvataggio in JSON: scrittura, lettura validata (versione, nomi, soldi, scorte), migrazione dalla versione 1,
    /// fusione al salvataggio e file illeggibile messo da parte invece che perso.
    /// </summary>
    public class SalvataggioJsonTest
    {
        ConfigAttrezzi attrezzi;
        string cartella;

        [SetUp]
        public void Prepara()
        {
            attrezzi = ScriptableObject.CreateInstance<ConfigAttrezzi>();
            cartella = Path.Combine(Path.GetTempPath(), "ombre-salvataggio-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cartella);
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(attrezzi);
            if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
        }

        string Percorso(string nome) => Path.Combine(cartella, nome);

        static DatiSalvataggio ConProgressi()
        {
            var dati = new DatiSalvataggio();
            dati.TorriScoperte.Add("Asinelli");
            dati.PuntiScoperti.Add("Palazzo comunale");
            dati.Progressi = new ProgressiPartita { Soldi = 40, PuntiNotorieta = 20f };
            dati.Progressi.Scorte[TipoAttrezzo.Coltelli] = 7;
            return dati;
        }

        static PuntoInteresse Punto(string nome, TipoPunto tipo = TipoPunto.Luogo) =>
            new() { Nome = nome, Tipo = tipo, Posizione = Vector2.zero };

        static DatiSalvataggio SoloLeScoperte(string torre, string punto)
        {
            var scoperte = new ScoperteCitta();
            scoperte.Osserva(new CimaTorre { Nome = torre, Raggio = 100f }, new[] { Punto(punto) });
            return scoperte.Esporta();
        }

        [Test]
        public void Scrivi_ScriveLaVersioneCinqueESaltaIProgressiMancanti()
        {
            var json = CodiceSalvataggio.Scrivi(ConProgressi());
            StringAssert.Contains("\"Versione\": 5", json);
            StringAssert.Contains("Asinelli", json);
            StringAssert.Contains("Coltelli", json, "le scorte hanno il nome del tipo, non il numero");
            StringAssert.DoesNotContain("Progressi", CodiceSalvataggio.Scrivi(new DatiSalvataggio()),
                "chi non dichiara i progressi non deve azzerarli nel file");
        }

        [Test]
        public void ScriviELeggi_TornanoGliStessiDati()
        {
            var esito = CodiceSalvataggio.Leggi(CodiceSalvataggio.Scrivi(ConProgressi()), attrezzi);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.IsTrue(esito.Riuscito);
            Assert.AreEqual(DatiSalvataggio.VersioneAttuale, esito.Dati.Versione);
            CollectionAssert.AreEqual(new[] { "Asinelli" }, esito.Dati.TorriScoperte);
            CollectionAssert.AreEqual(new[] { "Palazzo comunale" }, esito.Dati.PuntiScoperti);
            Assert.AreEqual(40, esito.Dati.Progressi.Soldi);
            Assert.AreEqual(7, esito.Dati.Progressi.Scorte[TipoAttrezzo.Coltelli]);
            Assert.AreEqual(20f, esito.Dati.Progressi.PuntiNotorieta, 1e-3f);
            Assert.AreEqual(attrezzi.Fumo.Iniziali, esito.Dati.Progressi.Scorte[TipoAttrezzo.Fumo],
                "le scorte che il file non nomina partono da quelle iniziali");
        }

        [TestCase("{ \"Versione\": 3, ")]
        [TestCase("{ non è json }")]
        [TestCase("[1, 2, 3]")]
        public void Leggi_JsonRotto_Rifiutato(string json)
        {
            var esito = CodiceSalvataggio.Leggi(json, attrezzi);
            Assert.AreEqual(StatoCaricamento.Rifiutato, esito.Stato);
            Assert.IsFalse(esito.Riuscito);
            Assert.IsNull(esito.Dati);
            Assert.IsNotEmpty(esito.Motivo);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\n\n")]
        public void Leggi_FileVuoto_Rifiutato(string json)
        {
            var esito = CodiceSalvataggio.Leggi(json, attrezzi);
            Assert.AreEqual(StatoCaricamento.Rifiutato, esito.Stato);
            StringAssert.Contains("vuoto", esito.Motivo);
        }

        [Test]
        public void Leggi_VersioneMancante_Rifiutato()
        {
            var esito = CodiceSalvataggio.Leggi("{ \"Soldi\": 30 }", attrezzi);
            Assert.AreEqual(StatoCaricamento.Rifiutato, esito.Stato);
            StringAssert.Contains("versione", esito.Motivo);
        }

        [TestCase(0)]
        [TestCase(-2)]
        [TestCase(6)]
        [TestCase(99)]
        public void Leggi_VersioneFuoriDaiLimiti_Rifiutato(int versione)
        {
            var esito = CodiceSalvataggio.Leggi($"{{ \"Versione\": {versione} }}", attrezzi);
            Assert.AreEqual(StatoCaricamento.Rifiutato, esito.Stato);
            StringAssert.Contains("versione", esito.Motivo);
        }

        [Test]
        public void Leggi_VersioneUno_MigrataAllaCinque()
        {
            var json = "{ \"Versione\": 1, \"TorriScoperte\": [\"Asinelli\"], \"PuntiScoperti\": [\"Porta Maggiore\"] }";
            var esito = CodiceSalvataggio.Leggi(json, attrezzi);
            Assert.AreEqual(StatoCaricamento.Migrato, esito.Stato);
            Assert.IsTrue(esito.Riuscito);
            Assert.AreEqual(5, esito.Dati.Versione);
            CollectionAssert.AreEqual(new[] { "Asinelli" }, esito.Dati.TorriScoperte);
            Assert.IsNull(esito.Dati.Progressi, "la versione 1 non aveva soldi né scorte");
            StringAssert.Contains("1", esito.Motivo);
        }

        [Test]
        public void Leggi_NomiNulliVuotiODoppi_Scartati()
        {
            var json = "{ \"Versione\": 5, \"TorriScoperte\": [\"Asinelli\", null, \"\", \"  \", \"Asinelli\"]," +
                       " \"PuntiScoperti\": [\"Porta Maggiore\", \"Porta Maggiore\", \" Porta Galliera \"] }";
            var esito = CodiceSalvataggio.Leggi(json, attrezzi);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            CollectionAssert.AreEqual(new[] { "Asinelli" }, esito.Dati.TorriScoperte);
            CollectionAssert.AreEqual(new[] { "Porta Maggiore", "Porta Galliera" }, esito.Dati.PuntiScoperti,
                "i doppi si scartano, i nomi si ripuliscono dagli spazi");
            StringAssert.Contains("scartat", esito.Motivo);
        }

        [Test]
        public void Leggi_SoldiEScorteFuoriDaiLimiti_RiportatiDentro()
        {
            var json = "{ \"Versione\": 5, \"Progressi\": { \"Soldi\": -5, \"PuntiNotorieta\": -3," +
                       " \"Scorte\": { \"Coltelli\": 99, \"Fumo\": -2, \"Rampino\": 3 } } }";
            var esito = CodiceSalvataggio.Leggi(json, attrezzi);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(0, esito.Dati.Progressi.Soldi);
            Assert.AreEqual(attrezzi.Coltelli.Massimi, esito.Dati.Progressi.Scorte[TipoAttrezzo.Coltelli]);
            Assert.AreEqual(0, esito.Dati.Progressi.Scorte[TipoAttrezzo.Fumo]);
            Assert.AreEqual(3, esito.Dati.Progressi.Scorte[TipoAttrezzo.Rampino]);
            Assert.AreEqual(0f, esito.Dati.Progressi.PuntiNotorieta, 1e-4f);
        }

        [Test]
        public void Leggi_NotorietaNonNumerica_AZero()
        {
            var json = "{ \"Versione\": 5, \"Progressi\": { \"Soldi\": 3, \"PuntiNotorieta\": \"NaN\" } }";
            var esito = CodiceSalvataggio.Leggi(json, attrezzi);
            Assert.AreEqual(StatoCaricamento.Ok, esito.Stato, esito.Motivo);
            Assert.AreEqual(0f, esito.Dati.Progressi.PuntiNotorieta);
        }

        [Test]
        public void Unisci_NonAzzeraISoldiELeScorte()
        {
            var unito = CodiceSalvataggio.Unisci(ConProgressi(), SoloLeScoperte("Arengo", "Porta Maggiore"));
            Assert.AreEqual(40, unito.Progressi.Soldi, "chi salva solo le scoperte non tocca la borsa");
            Assert.AreEqual(7, unito.Progressi.Scorte[TipoAttrezzo.Coltelli]);
            Assert.AreEqual(20f, unito.Progressi.PuntiNotorieta, 1e-3f);
            CollectionAssert.AreEqual(new[] { "Arengo", "Asinelli" }, unito.TorriScoperte);
            CollectionAssert.AreEqual(new[] { "Palazzo comunale", "Porta Maggiore" }, unito.PuntiScoperti);
            Assert.AreEqual(DatiSalvataggio.VersioneAttuale, unito.Versione);
        }

        [Test]
        public void Unisci_IProgressiNuoviVinconoSuQuelliSalvati()
        {
            var nuovi = SoloLeScoperte("Arengo", "Porta Maggiore");
            nuovi.Progressi = new ProgressiPartita { Soldi = 5, PuntiNotorieta = 1f };
            var unito = CodiceSalvataggio.Unisci(ConProgressi(), nuovi);
            Assert.AreEqual(5, unito.Progressi.Soldi);
            Assert.AreEqual(1f, unito.Progressi.PuntiNotorieta, 1e-4f);
        }

        [Test]
        public void Unisci_SenzaSalvataggioPrecedente_TieneISoliNuoviDati()
        {
            var unito = CodiceSalvataggio.Unisci(null, ConProgressi());
            Assert.AreEqual(40, unito.Progressi.Soldi);
            CollectionAssert.AreEqual(new[] { "Asinelli" }, unito.TorriScoperte);
            Assert.Throws<ArgumentNullException>(() => CodiceSalvataggio.Unisci(ConProgressi(), null));
        }

        [Test]
        public void FileSalvataggio_SenzaFileNonCaricaEPoiScrive()
        {
            var file = new FileSalvataggio(Percorso("salvataggio.json"), attrezzi);
            Assert.IsFalse(file.Carica(out var niente));
            Assert.IsNull(niente);
            file.Salva(ConProgressi());
            Assert.IsTrue(file.Carica(out var letti));
            Assert.AreEqual(40, letti.Progressi.Soldi);
            Assert.IsFalse(File.Exists(file.Percorso + FileJson.SuffissoTemporaneo), "il .tmp non resta in giro");
        }

        [Test]
        public void FileSalvataggio_UnisceInveceDiSovrascrivere()
        {
            var file = new FileSalvataggio(Percorso("salvataggio.json"), attrezzi);
            file.Salva(ConProgressi());
            file.Salva(SoloLeScoperte("Arengo", "Porta Maggiore"));
            Assert.IsTrue(file.Carica(out var letti));
            Assert.AreEqual(40, letti.Progressi.Soldi);
            Assert.AreEqual(7, letti.Progressi.Scorte[TipoAttrezzo.Coltelli]);
            CollectionAssert.AreEqual(new[] { "Arengo", "Asinelli" }, letti.TorriScoperte);
        }

        [Test]
        public void FileSalvataggio_VersioneUno_VieneRiscrittaAllaCinque()
        {
            var percorso = Percorso("salvataggio.json");
            File.WriteAllText(percorso, "{ \"Versione\": 1, \"TorriScoperte\": [\"Asinelli\"] }");
            var file = new FileSalvataggio(percorso, attrezzi);
            Assert.IsTrue(file.Carica(out var letti));
            Assert.AreEqual(5, letti.Versione);
            StringAssert.Contains("\"Versione\": 5", File.ReadAllText(percorso));
        }

        [Test]
        public void FileSalvataggio_VersioneQuattroSenzaRegole_NonRiscriveIlFile()
        {
            var percorso = Percorso("salvataggio.json");
            const string v4 = "{ \"Versione\": 4, \"Facoltativi\": { \"il-guasto\": [\"serva\"] } }";
            File.WriteAllText(percorso, v4);
            var file = new FileSalvataggio(percorso, attrezzi);

            Assert.IsTrue(file.Carica(out var letti));
            Assert.AreEqual(5, letti.Versione);
            StringAssert.Contains("\"Versione\": 4", File.ReadAllText(percorso),
                "senza le regole del conto il file resta v4: il conto si migra quando si gioca");
        }

        [Test]
        public void FileSalvataggio_FileRotto_MessoDaParteESiRiparteVuoti()
        {
            var percorso = Percorso("salvataggio.json");
            File.WriteAllText(percorso, "{ rotto");
            var file = new FileSalvataggio(percorso, attrezzi);
            LogAssert.Expect(LogType.Warning, new Regex("illeggibile" + ".*"));
            Assert.IsFalse(file.Carica(out var dati));
            Assert.IsNull(dati);
            Assert.IsFalse(File.Exists(percorso));
            Assert.IsTrue(File.Exists(percorso + FileJson.SuffissoRotto));
            StringAssert.Contains("{ rotto", File.ReadAllText(percorso + FileJson.SuffissoRotto),
                "il file rifiutato non si perde");
            file.Salva(new DatiSalvataggio());
            Assert.IsTrue(File.Exists(percorso), "da lì si riparte con un salvataggio nuovo");
        }

        [Test]
        public void FileSalvataggio_SalvareSopraUnFileRotto_LoMetteDaParte()
        {
            var percorso = Percorso("salvataggio.json");
            File.WriteAllText(percorso, "non è json");
            var file = new FileSalvataggio(percorso, attrezzi);
            LogAssert.Expect(LogType.Warning, new Regex("illeggibile" + ".*"));
            file.Salva(ConProgressi());
            Assert.IsTrue(File.Exists(percorso + FileJson.SuffissoRotto));
            Assert.IsTrue(file.Carica(out var letti));
            Assert.AreEqual(40, letti.Progressi.Soldi);
        }

        [Test]
        public void FileSalvataggio_NuovaPartita_MetteIlVecchioDaParte()
        {
            var file = new FileSalvataggio(Percorso("salvataggio.json"), attrezzi);
            file.Salva(ConProgressi());
            Assert.IsTrue(file.MettiDaParteVecchio());
            Assert.IsFalse(File.Exists(file.Percorso));
            Assert.IsTrue(File.Exists(file.Percorso + FileJson.SuffissoVecchio));
            Assert.IsFalse(file.Carica(out _), "da lì si ricomincia da capo");
        }

        [Test]
        public void FileSalvataggio_MettiDaParteVecchio_SenzaFile_Falso()
        {
            var file = new FileSalvataggio(Percorso("salvataggio.json"), attrezzi);
            Assert.IsFalse(file.MettiDaParteVecchio());
        }

        [Test]
        public void PercorsoPredefinito_StaNellaCartellaDeiDatiPersistenti()
        {
            Assert.AreEqual(Path.Combine(Application.persistentDataPath, "salvataggio.json"), FileSalvataggio.PercorsoPredefinito);
            Assert.AreNotEqual(FileSalvataggio.PercorsoPredefinito, FileOpzioni.PercorsoPredefinito);
            StringAssert.EndsWith("opzioni.json", FileOpzioni.PercorsoPredefinito);
        }
    }
}
