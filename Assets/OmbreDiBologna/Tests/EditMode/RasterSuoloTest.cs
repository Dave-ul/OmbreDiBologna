using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Il suolo a celle: riempimenti, scavi a capsula e rettangoli che coprono esattamente le celle uguali.</summary>
    public class RasterSuoloTest
    {
        [Test]
        public void Costruttore_ArrotondaInSuLeCelle()
        {
            var raster = new RasterSuolo(Vector2.zero, new Vector2(10.2f, 5f), 1f);
            Assert.AreEqual(11, raster.Colonne);
            Assert.AreEqual(5, raster.Righe);
            Assert.That(Vector2.Distance(new Vector2(0.5f, 0.5f), raster.Centro(0, 0)), Is.LessThan(1e-5f));
            Assert.AreEqual(RasterSuolo.Campagna, raster[3, 3]);
        }

        [Test]
        public void Riempi_LeCelleColCentroNelPoligono()
        {
            var raster = new RasterSuolo(Vector2.zero, new Vector2(20f, 20f), 1f);
            raster.Riempi(new List<Vector2> { new(2, 2), new(12, 2), new(12, 7), new(2, 7) }, RasterSuolo.Citta);
            Assert.AreEqual(50, raster.Conta(RasterSuolo.Citta));
            Assert.AreEqual(RasterSuolo.Citta, raster[2, 2]);
            Assert.AreEqual(RasterSuolo.Campagna, raster[12, 2]);
        }

        [Test]
        public void Riempi_UnTriangoloComeLAreaArrotondata()
        {
            var raster = new RasterSuolo(Vector2.zero, new Vector2(100f, 100f), 0.5f);
            raster.Riempi(new List<Vector2> { new(10, 10), new(90, 10), new(10, 90) }, RasterSuolo.Citta);
            Assert.AreEqual(3200f, raster.Conta(RasterSuolo.Citta) * 0.25f, 3200f * 0.02f);
        }

        [Test]
        public void Capsula_ScavaAttornoAlSegmento()
        {
            var raster = new RasterSuolo(Vector2.zero, new Vector2(30f, 30f), 0.5f);
            raster.Capsula(new Vector2(5, 15), new Vector2(25, 15), 2f, RasterSuolo.Scavo);
            var area = 20f * 4f + Mathf.PI * 4f;
            Assert.AreEqual(area, raster.Conta(RasterSuolo.Scavo) * 0.25f, area * 0.05f);
            Assert.AreEqual(RasterSuolo.Scavo, raster[30, 30], "il punto (15,25; 15,25) è sull'asse");
            Assert.AreEqual(RasterSuolo.Campagna, raster[30, 36], "a 3 m dall'asse");
        }

        [Test]
        public void Rettangoli_TuttoUgualeEUnRettangoloSolo()
        {
            var raster = new RasterSuolo(Vector2.zero, new Vector2(8f, 6f), 1f);
            var rettangoli = raster.Rettangoli(RasterSuolo.Campagna);
            Assert.AreEqual(1, rettangoli.Count);
            Assert.That(Vector2.Distance(new Vector2(8, 6), rettangoli[0].Massimo), Is.LessThan(1e-5f));
        }

        [Test]
        public void Rettangoli_CopronoEsattamenteLeCelleSenzaSovrapporsi()
        {
            var raster = new RasterSuolo(Vector2.zero, new Vector2(40f, 40f), 0.5f);
            raster.Riempi(new List<Vector2> { new(3, 3), new(37, 5), new(30, 36), new(6, 30) }, RasterSuolo.Citta);
            raster.Capsula(new Vector2(0, 20), new Vector2(40, 12), 2.5f, RasterSuolo.Scavo);
            raster.Capsula(new Vector2(20, 0), new Vector2(18, 40), 1.5f, RasterSuolo.Scavo);
            foreach (var codice in new[] { RasterSuolo.Campagna, RasterSuolo.Citta, RasterSuolo.Scavo })
            {
                var rettangoli = raster.Rettangoli(codice);
                var area = rettangoli.Sum(r => (r.Massimo.x - r.Minimo.x) * (r.Massimo.y - r.Minimo.y));
                Assert.AreEqual(raster.Conta(codice) * 0.25f, area, 1e-2f, $"codice {codice}");
                var coperte = new HashSet<(int, int)>();
                foreach (var r in rettangoli)
                for (var x = r.Minimo.x + 0.25f; x < r.Massimo.x; x += 0.5f)
                for (var y = r.Minimo.y + 0.25f; y < r.Massimo.y; y += 0.5f)
                {
                    var cella = ((int)(x / 0.5f), (int)(y / 0.5f));
                    Assert.IsTrue(coperte.Add(cella), $"cella {cella} coperta due volte");
                    Assert.AreEqual(codice, raster[cella.Item1, cella.Item2]);
                }
            }
            Assert.Less(raster.Rettangoli(RasterSuolo.Campagna).Count, raster.Conta(RasterSuolo.Campagna) / 20, "le celle si uniscono");
        }
    }
}
