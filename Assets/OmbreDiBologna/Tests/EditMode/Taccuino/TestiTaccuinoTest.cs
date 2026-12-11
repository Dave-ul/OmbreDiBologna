using System.Collections.Generic;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I testi del pannello del taccuino: l'elenco con i luoghi non ancora visitati senza nome, la scheda composta dalla
    /// data della missione e la durata della riga "Oggi puoi vedere ..." dopo la battuta del conto.
    /// </summary>
    public class TestiTaccuinoTest
    {
        static SchedaLuogo Scheda(string id, string nome, params string[] riferimenti) => new()
        {
            Id = id,
            Nome = nome,
            Riferimenti = new List<string>(riferimenti),
            RaggioScoperta = 10f,
            Epoche = new List<EpocaLuogo>
            {
                new() { Dal = "1506", Al = "1506", Testo = "Com'era nel 1506.", Periodo = new Periodo(new DataStorica(1506, 1, 1), new DataStorica(1506, 12, 31)) },
                new() { Dal = "1508", Al = "1512", Testo = "Com'era dopo.", Periodo = new Periodo(new DataStorica(1508, 1, 1), new DataStorica(1512, 12, 31)) },
            },
            Fatti = new List<FattoLuogo>
            {
                new() { Testo = "Un fatto.", Fonte = "WP-Mura" },
                new() { Testo = "Un altro fatto.", Fonte = "SM-Porte" },
                new() { Testo = "Di nuovo lo stesso fatto.", Fonte = "WP-Mura" },
            },
            Oggi = "Cosa se ne vede oggi.",
            OggiBreve = "Oggi puoi vedere la piazza.",
            Inventato = "Cosa è inventato.",
        };

        [Test]
        public void Voci_ScopertiColNome_NonScopertiSenzaNome()
        {
            var schede = new[] { Scheda("piazza-maggiore", "Piazza Maggiore", "Piazza Maggiore"), Scheda("due-torri", "Due Torri", "Due Torri") };

            var voci = TestiTaccuino.Voci(schede, id => id == "due-torri");

            Assert.AreEqual(2, voci.Count);
            Assert.AreEqual("piazza-maggiore", voci[0].Id);
            Assert.IsFalse(voci[0].Scoperto);
            Assert.AreEqual(TestiTaccuino.NonScoperto, voci[0].Testo, "un luogo non visitato non rivela il nome");
            Assert.IsTrue(voci[1].Scoperto);
            Assert.AreEqual("Due Torri", voci[1].Testo);
        }

        [Test]
        public void Voci_SenzaSchede_ElencoVuoto()
        {
            Assert.IsEmpty(TestiTaccuino.Voci(null, _ => true));
            Assert.IsEmpty(TestiTaccuino.Voci(new SchedaLuogo[0], _ => true));
        }

        [Test]
        public void Componi_SceglieLEpocaDellaData()
        {
            var scheda = Scheda("piazza-maggiore", "Piazza Maggiore", "Piazza Maggiore");

            Assert.AreEqual("Com'era nel 1506.", TestiTaccuino.Componi(scheda, new DataStorica(1506, 10, 20)).Epoca);
            Assert.AreEqual("Com'era dopo.", TestiTaccuino.Componi(scheda, new DataStorica(1511, 5, 27)).Epoca);
        }

        [Test]
        public void Componi_SenzaEpoca_LasciaVuoto()
        {
            var scheda = Scheda("piazza-maggiore", "Piazza Maggiore", "Piazza Maggiore");

            Assert.AreEqual("", TestiTaccuino.Componi(scheda, new DataStorica(1507, 1, 15)).Epoca);
        }

        [Test]
        public void Componi_FattiEFontiSenzaDoppioni()
        {
            var scheda = Scheda("piazza-maggiore", "Piazza Maggiore", "Piazza Maggiore");

            var mostrata = TestiTaccuino.Componi(scheda, new DataStorica(1506, 10, 20));

            CollectionAssert.AreEqual(new[] { "Un fatto.", "Un altro fatto.", "Di nuovo lo stesso fatto." }, mostrata.Fatti);
            CollectionAssert.AreEqual(new[] { "WP-Mura", "SM-Porte" }, mostrata.Fonti, "le fonti in fondo, una per sigla");
            Assert.AreEqual("Piazza Maggiore", mostrata.Nome);
            Assert.AreEqual("Cosa se ne vede oggi.", mostrata.Oggi);
            Assert.AreEqual("Cosa è inventato.", mostrata.Inventato);
        }

        [Test]
        public void Componi_SchedaNulla_Nulla()
        {
            Assert.IsNull(TestiTaccuino.Componi(null, new DataStorica(1506, 10, 20)));
        }

        [Test]
        public void SecondiConRiga_SommaLaRiga()
        {
            Assert.AreEqual(14f, RegoleTaccuino.SecondiConRiga(8f, 6f));
            Assert.AreEqual(8f, RegoleTaccuino.SecondiConRiga(8f, 0f));
            Assert.AreEqual(8f, RegoleTaccuino.SecondiConRiga(8f, -3f), "una riga negativa non accorcia l'attesa");
        }
    }
}
