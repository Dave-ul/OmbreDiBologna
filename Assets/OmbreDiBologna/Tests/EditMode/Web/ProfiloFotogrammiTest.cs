using System;
using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La prova profilo: una riga TSV per secondo con fps, millisecondi del fotogramma, tempi CPU e GPU (o "nd" quando
    /// FrameTimingManager non li dà) e i contatori del secondo, e in fondo il riepilogo con medie e massimi.
    /// </summary>
    public class ProfiloFotogrammiTest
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

        static double[] Campione(double drawCalls)
        {
            var valori = new double[ContatoriProfilo.Nomi.Length];
            Array.Fill(valori, double.NaN);
            valori[(int)ContatoreProfilo.DrawCalls] = drawCalls;
            return valori;
        }

        static void UnSecondo(ProfiloFotogrammi profilo, float delta, double cpuMs, double gpuMs, double drawCalls)
        {
            while (profilo.Secondi < 1.0)
                profilo.Aggiungi(delta, cpuMs, gpuMs, Campione(drawCalls));
        }

        [Test]
        public void Secondo_NonCompleto_PrimaDelSecondo()
        {
            var profilo = new ProfiloFotogrammi();
            profilo.Aggiungi(0.5f, 2.0, 4.0, Campione(10));
            Assert.That(profilo.SecondoCompleto, Is.False);
        }

        [Test]
        public void RigaSecondo_HaFpsETempi()
        {
            var profilo = new ProfiloFotogrammi();
            UnSecondo(profilo, 0.25f, 2.0, 4.0, 100);
            var riga = profilo.RigaSecondo(1f);
            var campi = riga.Split('\t');
            Assert.AreEqual("1.0", campi[0]);
            StringAssert.StartsWith("4.0", campi[1]);
            StringAssert.StartsWith("250", campi[2]);
            Assert.AreEqual("2.0", campi[3]);
            Assert.AreEqual("4.0", campi[4]);
            StringAssert.Contains("dc=100", riga);
        }

        [Test]
        public void RigaSecondo_TempiNonDisponibili_DiceNd()
        {
            var profilo = new ProfiloFotogrammi();
            UnSecondo(profilo, 0.25f, double.NaN, double.NaN, 10);
            var campi = profilo.RigaSecondo(1f).Split('\t');
            Assert.AreEqual(ContatoriProfilo.NonDisponibile, campi[3]);
            Assert.AreEqual(ContatoriProfilo.NonDisponibile, campi[4]);
        }

        [Test]
        public void RigaSecondo_StimaSincrona_HaLaSuaColonna()
        {
            var profilo = new ProfiloFotogrammi();
            while (profilo.Secondi < 1.0)
                profilo.Aggiungi(0.25f, double.NaN, double.NaN, Campione(10), gpuSyncMs: 4.5);
            var campi = profilo.RigaSecondo(1f).Split('\t');
            Assert.AreEqual("4.5", campi[5]);
            StringAssert.Contains("gpuSyncMs", ProfiloFotogrammi.IntestazioneTsv);
            StringAssert.Contains("gpuSyncMs=4.5", profilo.Riepilogo());
        }

        [Test]
        public void MassimoContatore_ServeAllEsitoDelProfilo()
        {
            var profilo = new ProfiloFotogrammi();
            UnSecondo(profilo, 0.25f, 2.0, 4.0, 100);
            Assert.AreEqual(100.0, profilo.MassimoContatore(ContatoreProfilo.DrawCalls), 0.001);
            Assert.That(profilo.MassimoContatore(ContatoreProfilo.Texture), Is.NaN);
        }

        [Test]
        public void SvuotaSecondo_RicominciaIlConteggio()
        {
            var profilo = new ProfiloFotogrammi();
            UnSecondo(profilo, 0.25f, 2.0, 4.0, 10);
            profilo.SvuotaSecondo();
            Assert.That(profilo.SecondoCompleto, Is.False);
        }

        [Test]
        public void Riepilogo_HaMedieEMassimi()
        {
            var profilo = new ProfiloFotogrammi();
            UnSecondo(profilo, 0.25f, 2.0, 4.0, 100);
            profilo.SvuotaSecondo();
            UnSecondo(profilo, 0.25f, 4.0, 8.0, 200);
            profilo.SvuotaSecondo();
            var riepilogo = profilo.Riepilogo();
            StringAssert.Contains("fps=", riepilogo);
            StringAssert.Contains("cpuMs=", riepilogo);
            StringAssert.Contains("dc=150", riepilogo);
            StringAssert.Contains("dcMax=200", riepilogo);
        }

        [Test]
        public void Riepilogo_SenzaFotogrammi_DiceNd()
        {
            var riepilogo = new ProfiloFotogrammi().Riepilogo();
            StringAssert.Contains("fps=" + ContatoriProfilo.NonDisponibile, riepilogo);
        }
    }
}
