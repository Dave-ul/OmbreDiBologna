using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La riga della misura: prefisso [Misura], chiavi=valori separati da spazi, numeri sempre col punto (il browser
    /// può avere la lingua italiana), e <c>avvio</c> solo nella prima riga dopo il caricamento della scena di gioco.
    /// </summary>
    public class DatiMisuraTest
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

        static DatiMisura Dati(float avvio = -1f) => new(
            "Bologna1506", "il-bando", 12.5f, 59.4f, 31f, 32.2f, 140.5, 900.2, 512.0, avvio);

        [Test]
        public void Riga_CominciaColPrefisso()
        {
            StringAssert.StartsWith(DatiMisura.Prefisso + " ", Dati().Riga());
        }

        [Test]
        public void Riga_HaTutteLeChiavi()
        {
            var riga = Dati().Riga();
            StringAssert.Contains("scena=Bologna1506", riga);
            StringAssert.Contains("missione=il-bando", riga);
            StringAssert.Contains("t=12.5", riga);
            StringAssert.Contains("fpsMedio=59.4", riga);
            StringAssert.Contains("fpsMinimo=31.0", riga);
            StringAssert.Contains("msPeggiore=32.2", riga);
            StringAssert.Contains("monoMB=140.5", riga);
            StringAssert.Contains("totMB=900.2", riga);
            StringAssert.Contains("heapMB=512.0", riga);
        }

        [Test]
        public void Riga_SenzaAvvio_NonLoScrive()
        {
            StringAssert.DoesNotContain("avvio=", Dati().Riga());
        }

        [Test]
        public void Riga_ConAvvio_LoScrive()
        {
            StringAssert.Contains("avvio=21.4", Dati(21.4f).Riga());
        }

        [Test]
        public void Numeri_ConIlPuntoAncheInItaliano()
        {
            var riga = Dati().Riga();
            StringAssert.Contains("t=12.5", riga);
            StringAssert.DoesNotContain("t=12,5", riga);
        }

        [Test]
        public void Riga_ConIContatori_LiAggiungeInFondo()
        {
            var dati = new DatiMisura("Bologna1506", "il-bando", 12.5f, 59.4f, 31f, 32.2f, 140.5, 900.2, 512.0,
                contatori: "dc=120 triK=250.0");
            StringAssert.EndsWith("dc=120 triK=250.0", dati.Riga());
        }

        [Test]
        public void Riga_SenzaContatori_NonAggiungeNiente()
        {
            StringAssert.DoesNotContain("dc=", Dati().Riga());
        }

        [Test]
        public void MissioneMancante_DiceNessuna()
        {
            var riga = new DatiMisura("MenuPrincipale", null, 2f, 60f, 60f, 16.7f, 100.0, 200.0, 0.0).Riga();
            StringAssert.Contains("missione=nessuna", riga);
        }
    }
}
