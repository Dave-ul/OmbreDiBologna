using System;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    public class DataStoricaTest
    {
        [Test]
        public void Leggi_DataIntera()
        {
            var data = DataStorica.Leggi("1507-05-21", false);
            Assert.AreEqual(new DataStorica(1507, 5, 21), data);
            Assert.AreEqual("1507-05-21", data.ToString());
        }

        [Test]
        public void Leggi_SoloAnnoOMese_PrimoOUltimoGiorno()
        {
            Assert.AreEqual(new DataStorica(1507, 1, 1), DataStorica.Leggi("1507", false));
            Assert.AreEqual(new DataStorica(1507, 12, 31), DataStorica.Leggi("1507", true));
            Assert.AreEqual(new DataStorica(1508, 2, 1), DataStorica.Leggi("1508-02", false));
            Assert.AreEqual(new DataStorica(1508, 2, 29), DataStorica.Leggi("1508-02", true), "il 1508 è bisestile");
        }

        [Test]
        public void Leggi_DataSbagliata_Errore()
        {
            Assert.Throws<FormatException>(() => DataStorica.Leggi("1507-13-01", false));
            Assert.Throws<FormatException>(() => DataStorica.Leggi("1507-02-30", false));
            Assert.Throws<FormatException>(() => DataStorica.Leggi("maggio 1507", false));
        }

        [Test]
        public void Confronto_InOrdineDiCalendario()
        {
            Assert.Less(new DataStorica(1506, 11, 11).CompareTo(new DataStorica(1507, 1, 1)), 0);
            Assert.Greater(new DataStorica(1507, 5, 22).CompareTo(new DataStorica(1507, 5, 6)), 0);
            Assert.IsTrue(new DataStorica(1511, 12, 30) > new DataStorica(1511, 5, 27));
            Assert.IsTrue(new DataStorica(1506, 10, 1) <= new DataStorica(1506, 10, 1));
        }

        [Test]
        public void Periodo_EstremiCompresi()
        {
            var statua = new Periodo(new DataStorica(1508, 2, 21), new DataStorica(1511, 12, 29));
            Assert.IsFalse(statua.Comprende(new DataStorica(1508, 2, 20)));
            Assert.IsTrue(statua.Comprende(new DataStorica(1508, 2, 21)));
            Assert.IsTrue(statua.Comprende(new DataStorica(1511, 12, 29)));
            Assert.IsFalse(statua.Comprende(new DataStorica(1511, 12, 30)));
        }

        [Test]
        public void Periodo_SenzaEstremo_ValeSempreDaQuelLato()
        {
            var palazzo = new Periodo(DataStorica.Nessuna, new DataStorica(1507, 5, 5));
            Assert.IsTrue(palazzo.Comprende(new DataStorica(1490, 1, 1)));
            Assert.IsFalse(palazzo.Comprende(new DataStorica(1507, 5, 6)));
            var guasto = new Periodo(new DataStorica(1507, 5, 6), DataStorica.Nessuna);
            Assert.IsTrue(guasto.Comprende(new DataStorica(1700, 1, 1)));
            Assert.IsTrue(new Periodo(DataStorica.Nessuna, DataStorica.Nessuna).Comprende(new DataStorica(1506, 1, 1)));
        }

        [Test]
        public void Periodo_AlPrimaDelDal_Errore()
        {
            Assert.Throws<ArgumentException>(() => new Periodo(new DataStorica(1511, 1, 1), new DataStorica(1510, 1, 1)));
        }

        [Test]
        public void Missioni_InOrdineDiData_DalBandoAllEpilogo()
        {
            Assert.AreEqual(8, Missioni.Tutte.Count, "sette missioni e l'epilogo");
            for (var i = 1; i < Missioni.Tutte.Count; i++)
                Assert.Less(Missioni.Tutte[i - 1].Data.CompareTo(Missioni.Tutte[i].Data), 0, Missioni.Tutte[i].Nome);
            Assert.AreEqual(new DataStorica(1506, 11, 11), Missioni.Di(3).Data, "l'ingresso del papa");
            Assert.AreEqual(new DataStorica(1512, 6, 13), Missioni.Epilogo.Data);
        }
    }
}
