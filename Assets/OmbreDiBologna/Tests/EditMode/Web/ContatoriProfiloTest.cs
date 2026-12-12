using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I contatori del profilo: le chiavi della riga, il "nd" per un contatore che Unity non dà, la media e il massimo
    /// della finestra di cinque secondi e la riga TSV della prova in Play mode.
    /// </summary>
    public class ContatoriProfiloTest
    {
        CultureInfo lingua;

        [SetUp]
        public void Prepara()
        {
            lingua = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("it-IT");
        }

        [TearDown]
        public void Pulisci() => Thread.CurrentThread.CurrentCulture = lingua;

        static double[] Campione(double drawCalls = 120, double triangoli = 250000, double ombre = 40,
            double gcKB = 2.5, double memoriaMB = 900)
        {
            var valori = new double[ContatoriProfilo.Nomi.Length];
            Array.Fill(valori, double.NaN);
            valori[(int)ContatoreProfilo.DrawCalls] = drawCalls;
            valori[(int)ContatoreProfilo.Triangoli] = triangoli;
            valori[(int)ContatoreProfilo.Ombre] = ombre;
            valori[(int)ContatoreProfilo.GcAllocato] = gcKB * 1024.0;
            valori[(int)ContatoreProfilo.Memoria] = memoriaMB * 1024.0 * 1024.0;
            return valori;
        }

        [Test]
        public void Chiavi_ComprendonoTutteQuelleChieste()
        {
            var chiavi = ContatoriProfilo.Chiavi().ToArray();
            foreach (var chiave in new[] { "dc", "setpass", "batch", "triK", "ombre", "gcKB", "texMB", "meshMB", "audioMB", "animMB" })
                CollectionAssert.Contains(chiavi, chiave);
        }

        [Test]
        public void Valore_ContatoreNonDisponibile_DiceNd()
        {
            Assert.AreEqual(ContatoriProfilo.NonDisponibile, ContatoriProfilo.Valore(ContatoreProfilo.Texture, double.NaN));
            Assert.AreEqual(ContatoriProfilo.NonDisponibile, ContatoriProfilo.Valore(ContatoreProfilo.Texture, double.PositiveInfinity));
        }

        [Test]
        public void Formatta_TriangoliInMigliaia_ConUnDecimaleEIlPunto()
        {
            Assert.AreEqual("250.0", ContatoriProfilo.Valore(ContatoreProfilo.Triangoli, 250000));
            Assert.AreEqual("123.5", ContatoriProfilo.Valore(ContatoreProfilo.Triangoli, 123456));
        }

        [Test]
        public void Formatta_ConteggiInteri_SenzaDecimali()
        {
            Assert.AreEqual("120", ContatoriProfilo.Valore(ContatoreProfilo.DrawCalls, 120.4));
            Assert.AreEqual("3", ContatoriProfilo.Valore(ContatoreProfilo.SetPass, 3.2));
        }

        [Test]
        public void Finestra_MediaEMassimo_IgnoranoINonDisponibili()
        {
            var finestra = new FinestraContatori();
            finestra.Aggiungi(Campione(drawCalls: 100, triangoli: 100000, gcKB: 1));
            finestra.Aggiungi(Campione(drawCalls: 200, triangoli: 300000, gcKB: 4));
            Assert.AreEqual(2, finestra.Campioni);
            Assert.AreEqual(150.0, finestra.Media(ContatoreProfilo.DrawCalls), 0.001);
            Assert.AreEqual(200.0, finestra.Massimo(ContatoreProfilo.DrawCalls), 0.001);
            Assert.That(finestra.Media(ContatoreProfilo.Texture), Is.NaN);
        }

        [Test]
        public void Finestra_SenzaCampioni_MediaNonDisponibile()
        {
            var finestra = new FinestraContatori();
            Assert.That(finestra.Media(ContatoreProfilo.DrawCalls), Is.NaN);
            Assert.That(finestra.Massimo(ContatoreProfilo.DrawCalls), Is.NaN);
        }

        [Test]
        public void Finestra_Svuota_Ricomincia()
        {
            var finestra = new FinestraContatori();
            finestra.Aggiungi(Campione());
            finestra.Svuota();
            Assert.AreEqual(0, finestra.Campioni);
            Assert.That(finestra.Media(ContatoreProfilo.DrawCalls), Is.NaN);
        }

        [Test]
        public void Riga_HaLaChiavePerOgniContatore()
        {
            var finestra = new FinestraContatori();
            finestra.Aggiungi(Campione());
            var riga = RigaContatori.Riga(finestra);
            StringAssert.Contains("dc=120", riga);
            StringAssert.Contains("triK=250.0", riga);
            StringAssert.Contains("ombre=40", riga);
            StringAssert.Contains("gcKB=2.5", riga);
            StringAssert.Contains("memMB=900.0", riga);
            StringAssert.Contains("texMB=nd", riga);
        }

        [Test]
        public void Riga_ConIMassimi_AggiungeLeChiaviMax()
        {
            var finestra = new FinestraContatori();
            finestra.Aggiungi(Campione(drawCalls: 100));
            finestra.Aggiungi(Campione(drawCalls: 200));
            var riga = RigaContatori.Riga(finestra, massimi: true);
            StringAssert.Contains("dc=150", riga);
            StringAssert.Contains("dcMax=200", riga);
        }

        [Test]
        public void Riga_Istantanea_UsaUnSoloCampione()
        {
            var riga = RigaContatori.Istantanea(Campione(drawCalls: 77));
            StringAssert.Contains("dc=77", riga);
            StringAssert.DoesNotContain("dcMax=", riga);
        }

        [Test]
        public void IntestazioneTsv_UnaColonnaPerValore()
        {
            var intestazione = RigaContatori.IntestazioneTsv();
            var riga = RigaContatori.Tsv(Campione());
            Assert.AreEqual(intestazione.Split('\t').Length, riga.Split('\t').Length);
            CollectionAssert.AreEqual(ContatoriProfilo.Chiavi(), intestazione.Split('\t'));
        }
    }
}
