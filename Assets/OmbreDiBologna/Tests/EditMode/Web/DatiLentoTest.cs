using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La riga dei fotogrammi lenti: prefisso [Misura] lento, chiavi=valori separati da spazi, i numeri sempre col
    /// punto (il browser può avere la lingua italiana) e un trattino dove non c'è dialogo o suggerimento.
    /// </summary>
    public class DatiLentoTest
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

        static DatiLento Dati(float secondi = 10f, float millisecondi = 68f, int obiettivo = 1,
            string dialogo = "michelangelo", string suggerimento = "Coltelli", float imbardata = 140f,
            double monoMb = 17.4) =>
            new(secondi, millisecondi, obiettivo, dialogo, suggerimento, imbardata, monoMb);

        [Test]
        public void Riga_CominciaColPrefisso() => StringAssert.StartsWith(DatiLento.Prefisso + " ", Dati().Riga());

        [Test]
        public void Riga_HaTutteLeChiavi()
        {
            var riga = Dati().Riga();
            StringAssert.Contains("t=10.0", riga);
            StringAssert.Contains("ms=68.0", riga);
            StringAssert.Contains("obiettivo=1", riga);
            StringAssert.Contains("dialogo=michelangelo", riga);
            StringAssert.Contains("suggerimento=Coltelli", riga);
            StringAssert.Contains("imbardata=140.0", riga);
            StringAssert.Contains("monoMB=17.4", riga);
        }

        [Test]
        public void RigaMemoria_HaLeDueMisure()
        {
            var riga = DatiLento.RigaMemoria(12.5f, 18.6, 17.2);
            StringAssert.StartsWith(DatiLento.PrefissoMemoria + " ", riga);
            StringAssert.Contains("t=12.5", riga);
            StringAssert.Contains("primaMB=18.6", riga);
            StringAssert.Contains("dopoMB=17.2", riga);
        }

        [Test]
        public void Riga_SenzaDialogoESuggerimento_MetteIlTrattino()
        {
            var riga = Dati(dialogo: null, suggerimento: null).Riga();
            StringAssert.Contains("dialogo=" + DatiLento.Nessuno, riga);
            StringAssert.Contains("suggerimento=" + DatiLento.Nessuno, riga);
        }

        [Test]
        public void Riga_NumeriSempreColPunto()
        {
            StringAssert.Contains("t=9.5", Dati(secondi: 9.5f, millisecondi: 50f).Riga());
            StringAssert.Contains("ms=74.0", Dati(millisecondi: 74f).Riga());
        }

        [Test]
        public void Lento_SottoLaSoglia_NonLoScrive() => Assert.That(Dati(millisecondi: 49.9f).Lento, Is.False);

        [Test]
        public void Lento_AllaSoglia_LoScrive() => Assert.That(Dati(millisecondi: DatiLento.SogliaMillisecondi).Lento, Is.True);
    }
}
