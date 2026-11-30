using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La raccolta dei dialoghi finiti in un fotogramma: il gestore della missione la legge una volta e la svuota, così un
    /// dialogo concluso non completa due obiettivi né resta in giro per i fotogrammi dopo.
    /// </summary>
    public class RaccoltaDialoghiTest
    {
        [Test]
        public void Prendi_TornaIConclusiESvuotaSubito()
        {
            var raccolta = new RaccoltaDialoghi();
            raccolta.Aggiungi("bando");
            raccolta.Aggiungi("nerina");

            CollectionAssert.AreEquivalent(new[] { "bando", "nerina" }, raccolta.Prendi());
            CollectionAssert.IsEmpty(raccolta.Prendi(), "un dialogo si conta una volta sola");
        }

        [Test]
        public void Aggiungi_IgnoraGliIdVuoti()
        {
            var raccolta = new RaccoltaDialoghi();
            raccolta.Aggiungi("");
            raccolta.Aggiungi("  ");
            raccolta.Aggiungi(null);

            CollectionAssert.IsEmpty(raccolta.Prendi());
        }

        [Test]
        public void Prendi_DopoLaLettura_TieneSoloINuovi()
        {
            var raccolta = new RaccoltaDialoghi();
            raccolta.Aggiungi("bando");
            CollectionAssert.AreEqual(new[] { "bando" }, raccolta.Prendi());

            raccolta.Aggiungi("nerina");
            CollectionAssert.AreEqual(new[] { "nerina" }, raccolta.Prendi());
        }
    }
}
