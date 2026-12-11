using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>I testi e le categorie dell'HUD, senza MonoBehaviour né UI Toolkit.</summary>
    public class TestoHudTest
    {
        [Test]
        public void FrazioneSalute_StaTraZeroEUno()
        {
            Assert.AreEqual(0.5f, TestoHud.FrazioneSalute(50f, 100f), 0.001f);
            Assert.AreEqual(0f, TestoHud.FrazioneSalute(-10f, 100f), 0.001f);
            Assert.AreEqual(1f, TestoHud.FrazioneSalute(150f, 100f), 0.001f);
            Assert.AreEqual(0f, TestoHud.FrazioneSalute(50f, 0f), 0.001f, "senza massimo non c'è frazione");
        }

        [Test]
        public void Notorieta_DisegnaLeStelleDelLivello()
        {
            Assert.AreEqual("\u2605\u2605\u2606\u2606", TestoHud.Notorieta(2, 4));
            Assert.AreEqual("\u2606\u2606\u2606\u2606", TestoHud.Notorieta(0, 4));
            Assert.AreEqual("\u2605\u2605\u2605\u2605", TestoHud.Notorieta(9, 4), "il livello non supera il massimo");
            Assert.AreEqual("\u2606\u2606\u2606\u2606", TestoHud.Notorieta(-1, 4));
        }

        [Test]
        public void NomeAttrezzo_EInItaliano()
        {
            Assert.AreEqual("Coltelli", TestoHud.NomeAttrezzo(TipoAttrezzo.Coltelli));
            Assert.AreEqual("Fumo", TestoHud.NomeAttrezzo(TipoAttrezzo.Fumo));
            Assert.AreEqual("Rampino", TestoHud.NomeAttrezzo(TipoAttrezzo.Rampino));
        }

        [Test]
        public void NomeCorto_AccorciaINomiLunghi()
        {
            Assert.AreEqual("Asinelli", TestoHud.NomeCorto("Asinelli", 12));
            Assert.AreEqual("Porta M\u2026", TestoHud.NomeCorto("Porta Maggiore", 8));
            Assert.AreEqual("", TestoHud.NomeCorto("", 12));
            Assert.AreEqual("", TestoHud.NomeCorto(null, 12));
        }

        [Test]
        public void Scorta_MostraQuantiSuMassimi()
        {
            Assert.AreEqual("3/8", TestoHud.Scorta(3, 8));
            Assert.AreEqual("0/4", TestoHud.Scorta(0, 4));
            Assert.AreEqual("0/0", TestoHud.Scorta(-2, -1), "non si scende sotto zero");
        }

        [Test]
        public void Obiettivo_MostraLaDistanzaInMetri()
        {
            Assert.AreEqual("Obiettivo \u00b7 42 m", TestoHud.Obiettivo(42.4f));
            Assert.AreEqual("Obiettivo \u00b7 0 m", TestoHud.Obiettivo(-3f), "mai sotto zero");
        }

        [Test]
        public void Categoria_SegueLoStatoDellaGuardia()
        {
            Assert.AreEqual(CategoriaIndicatore.Nessuno, TestoHud.Categoria(0f, StatoGuardia.Tranquilla, 0.05f));
            Assert.AreEqual(CategoriaIndicatore.Sospetto, TestoHud.Categoria(0.3f, StatoGuardia.Tranquilla, 0.05f));
            Assert.AreEqual(CategoriaIndicatore.Nessuno, TestoHud.Categoria(0.02f, StatoGuardia.Sospettosa, 0.05f),
                "sotto il sospetto minimo non si mostra");
            Assert.AreEqual(CategoriaIndicatore.Sospetto, TestoHud.Categoria(0.4f, StatoGuardia.InAllerta, 0.05f));
            Assert.AreEqual(CategoriaIndicatore.Ricerca, TestoHud.Categoria(0f, StatoGuardia.Ricerca, 0.05f));
            Assert.AreEqual(CategoriaIndicatore.Allarme, TestoHud.Categoria(0f, StatoGuardia.InCaccia, 0.05f),
                "in caccia conta lo stato, non il sospetto");
            Assert.AreEqual(CategoriaIndicatore.Allarme, TestoHud.Categoria(0.01f, StatoGuardia.InCaccia, 0.05f));
        }
    }
}
