using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Quando un <see cref="ParlaCon"/> si può usare: solo sull'obiettivo attivo Parla, con il suo dialogo e il suo bersaglio.
    /// Così la stessa figura non parla durante il Raggiungi né dopo la fine della missione.
    /// </summary>
    public class RegoleParlaConTest
    {
        static ObiettivoMissione Parla(string bersaglio = "nerina", string dialogo = "nerina") => new()
        {
            Tipo = TipoObiettivo.Parla,
            Descrizione = "Parla con Nerina",
            IdBersaglio = bersaglio,
            IdDialogo = dialogo,
        };

        [Test]
        public void Attiva_SullObiettivoParlaGiusto()
        {
            Assert.IsTrue(RegoleParlaCon.Attiva(Parla(), "nerina", "nerina"));
        }

        [Test]
        public void Attiva_NonSuAltriTipiDiObiettivo()
        {
            var raggiungi = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi, Descrizione = "Raggiungi Nerina", IdBersaglio = "nerina", Raggio = 2.5f,
            };
            Assert.IsFalse(RegoleParlaCon.Attiva(raggiungi, "nerina", "nerina"));
        }

        [Test]
        public void Attiva_NonConUnAltroDialogo()
        {
            Assert.IsFalse(RegoleParlaCon.Attiva(Parla(), "nerina", "bando"));
        }

        [Test]
        public void Attiva_NonSuUnAltroBersaglio()
        {
            Assert.IsFalse(RegoleParlaCon.Attiva(Parla(), "ser-anselmo", "nerina"));
        }

        [Test]
        public void Attiva_SenzaObiettivoNonSiParla()
        {
            Assert.IsFalse(RegoleParlaCon.Attiva(null, "nerina", "nerina"));
            Assert.IsFalse(RegoleParlaCon.Attiva(Parla(dialogo: ""), "nerina", ""));
        }
    }
}
