using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class FacciateTest
    {
        const float Tolleranza = 1e-3f;

        static List<Vector2> Quadrato(float lato) => new() { new(0, 0), new(lato, 0), new(lato, lato), new(0, lato) };

        static List<string> Nomi(params string[] nomi) => nomi.ToList();

        [Test]
        public void SemplificaTogliePuntiQuasiAllineatiETieneIlNomeDelLatoPiuLungo()
        {
            var contorno = new List<Vector2> { new(0, 0), new(30, 0.1f), new(40, 0), new(40, 40), new(0, 40) };
            var esito = Facciate.Semplifica(contorno, Nomi("Via Lunga", "Via Corta", "Est", "Nord", "Ovest"), 0.5f, 2f);
            Assert.AreEqual(4, esito.Punti.Count);
            Assert.AreEqual("Via Lunga", esito.Nomi[esito.Punti.FindIndex(p => p == new Vector2(0, 0))]);
        }

        [Test]
        public void SemplificaTieneGliAngoliVeri()
        {
            var esito = Facciate.Semplifica(Quadrato(20), Nomi("S", "E", "N", "O"), 0.5f, 2f);
            Assert.AreEqual(4, esito.Punti.Count);
            CollectionAssert.AreEqual(new[] { "S", "E", "N", "O" }, esito.Nomi);
        }

        [Test]
        public void SemplificaTaglioDiUnoSpigoloCortoRitrovaLAngolo()
        {
            // Lo spigolo in alto a destra è smussato da un lato di 1 m: sparisce e l'angolo torna in (20, 20).
            var contorno = new List<Vector2> { new(0, 0), new(20, 0), new(20, 19.3f), new(19.3f, 20), new(0, 20) };
            var esito = Facciate.Semplifica(contorno, Nomi("S", "E", "Smusso", "N", "O"), 0.1f, 2f);
            Assert.AreEqual(4, esito.Punti.Count);
            Assert.IsTrue(esito.Punti.Any(p => Vector2.Distance(p, new Vector2(20, 20)) < Tolleranza));
            CollectionAssert.DoesNotContain(esito.Nomi, "Smusso");
        }

        [Test]
        public void RientraSpostaOgniLatoDellaSuaDistanza()
        {
            var dentro = Facciate.Rientra(Quadrato(20), new[] { 1f, 2f, 3f, 4f });
            Assert.IsNotNull(dentro);
            Assert.AreEqual(new Vector2(4, 1), dentro[0]);
            Assert.AreEqual(new Vector2(18, 1), dentro[1]);
            Assert.AreEqual(new Vector2(18, 17), dentro[2]);
            Assert.AreEqual(new Vector2(4, 17), dentro[3]);
        }

        [Test]
        public void RientraTroppoProfondoDaNull()
        {
            Assert.IsNull(Facciate.Rientra(Quadrato(10), new[] { 6f, 6f, 6f, 6f }));
        }

        [Test]
        public void RientraUnaFormaAElleRestaAElle()
        {
            var elle = new List<Vector2> { new(0, 0), new(30, 0), new(30, 10), new(10, 10), new(10, 30), new(0, 30) };
            var dentro = Facciate.Rientra(elle, Enumerable.Repeat(2f, 6).ToList());
            Assert.IsNotNull(dentro);
            Assert.AreEqual(6, dentro.Count);
            Assert.AreEqual(8f, dentro[3].x, Tolleranza, "l'angolo rientrante si sposta verso l'interno della elle");
            Assert.AreEqual(8f, dentro[3].y, Tolleranza);
        }

        [Test]
        public void UnLatoCheSiCapovolgeRendeIlRientroNonValido()
        {
            // Un dente stretto di 2 m: rientrando di 1,5 m per parte i suoi lati si incrociano.
            var dente = new List<Vector2> { new(0, 0), new(20, 0), new(20, 20), new(11, 20), new(11, 30), new(9, 30), new(9, 20), new(0, 20) };
            Assert.IsNull(Facciate.Rientra(dente, Enumerable.Repeat(1.5f, 8).ToList()));
        }

        [Test]
        public void TriangolaCopreLAreaDiUnPoligonoConcavo()
        {
            var elle = new List<Vector2> { new(0, 0), new(30, 0), new(30, 10), new(10, 10), new(10, 30), new(0, 30) };
            var triangoli = Facciate.Triangola(elle);
            Assert.AreEqual((elle.Count - 2) * 3, triangoli.Count);
            var area = 0f;
            for (var t = 0; t < triangoli.Count; t += 3)
            {
                var tri = new[] { elle[triangoli[t]], elle[triangoli[t + 1]], elle[triangoli[t + 2]] };
                Assert.Greater(Geometria2D.AreaConSegno(tri), 0f, "ogni triangolo gira in senso antiorario");
                area += Geometria2D.Area(tri);
            }
            Assert.AreEqual(Geometria2D.Area(elle), area, 0.01f);
        }

        [Test]
        public void SovrapposizioneDiPoligoni()
        {
            var a = Quadrato(10);
            var dentro = new List<Vector2> { new(2, 2), new(4, 2), new(4, 4) };
            var fuori = new List<Vector2> { new(12, 0), new(14, 0), new(14, 2) };
            var incrocia = new List<Vector2> { new(8, 8), new(14, 8), new(14, 14), new(8, 14) };
            Assert.IsTrue(Facciate.SiSovrappongono(a, dentro));
            Assert.IsTrue(Facciate.SiSovrappongono(dentro, a));
            Assert.IsFalse(Facciate.SiSovrappongono(a, fuori));
            Assert.IsTrue(Facciate.SiSovrappongono(a, incrocia));
        }

        [Test]
        public void DistanzaDiUnSegmentoDaUnPoligono()
        {
            var a = Quadrato(10);
            Assert.AreEqual(3f, Facciate.Distanza(a, new Vector2(13, -5), new Vector2(13, 15)), Tolleranza);
            Assert.AreEqual(0f, Facciate.Distanza(a, new Vector2(-5, 5), new Vector2(15, 5)), Tolleranza);
            Assert.AreEqual(0f, Facciate.Distanza(a, new Vector2(2, 2), new Vector2(3, 3)), Tolleranza);
        }

        [Test]
        public void RegolaChiudeIlLatoCheSiCapovolgeEPoiRientra()
        {
            // Spigolo smussato da un lato di 3 m: rientrando di 6 m si capovolgerebbe, così si chiude e l'angolo torna vivo.
            var contorno = new List<Vector2> { new(0, 0), new(40, 0), new(40, 37), new(37, 40), new(0, 40) };
            var esito = Facciate.Regola(contorno, Nomi("S", "E", "Smusso", "N", "O"), Enumerable.Repeat(6f, 5).ToList(), 135f);
            Assert.IsNotNull(esito);
            Assert.AreEqual(4, esito.Contorno.Punti.Count);
            CollectionAssert.DoesNotContain(esito.Contorno.Nomi, "Smusso");
            Assert.AreEqual(4, esito.Rientrato.Count);
            Assert.AreEqual(new Vector2(34, 34), esito.Rientrato[esito.Contorno.Punti.FindIndex(p => Vector2.Distance(p, new Vector2(40, 40)) < 1e-3f)]);
        }

        [Test]
        public void RegolaSmussaLoSpigoloTroppoAcuto()
        {
            // Triangolo con un angolo di 20 gradi: la svolta di 160 supera i 135 e lo spigolo si taglia.
            var triangolo = new List<Vector2> { new(0, 0), new(100, 0), new(0, 100 * Mathf.Tan(20f * Mathf.Deg2Rad)) };
            var esito = Facciate.Regola(triangolo, Nomi("S", "Ipotenusa", "O"), Enumerable.Repeat(2f, 3).ToList(), 135f);
            Assert.IsNotNull(esito);
            Assert.AreEqual(4, esito.Contorno.Punti.Count, "lo spigolo acuto diventa due svolte");
            Assert.IsNotNull(Facciate.Rientra(esito.Contorno.Punti, Enumerable.Repeat(2f, 4).ToList()));
        }

        [Test]
        public void RegolaDaNullSeNonRestaNiente()
        {
            Assert.IsNull(Facciate.Regola(Quadrato(10), Nomi("S", "E", "N", "O"), Enumerable.Repeat(6f, 4).ToList(), 135f));
        }

        [Test]
        public void SemplificaTaglioIlVicoloCiecoCheEntraEdEsce()
        {
            // Il contorno di una faccia entra nel vicolo cieco lungo x = 10 e ne esce dallo stesso punto.
            var contorno = new List<Vector2> { new(0, 0), new(10, 0), new(10, 8), new(10.01f, 0), new(20, 0), new(20, 20), new(0, 20) };
            var esito = Facciate.Semplifica(contorno, Nomi("S", "Vicolo", "Vicolo", "S", "E", "N", "O"), 0.4f, 2.5f);
            Assert.AreEqual(4, esito.Punti.Count);
            Assert.IsTrue(Facciate.Semplice(esito.Punti));
            CollectionAssert.DoesNotContain(esito.Nomi, "Vicolo");
        }

        [Test]
        public void RegolaRiempieLaTaccaRientranteTroppoAcuta()
        {
            var tacca = new List<Vector2> { new(0, 0), new(60, 0), new(60, 40), new(32, 40), new(30, 25), new(28, 40), new(0, 40) };
            var esito = Facciate.Regola(tacca, Nomi("S", "E", "N", "T", "T", "N", "O"), Enumerable.Repeat(5f, 7).ToList(), 135f);
            Assert.IsNotNull(esito);
            Assert.IsFalse(esito.Contorno.Punti.Contains(new Vector2(30, 25)), "il fondo della tacca sparisce");
        }

        [Test]
        public void RegolaChiudeIlLatoPiuCortoDellAngoloCheLoPrende()
        {
            // Il lato da (40, 0) a (40, 6) è più lungo del suo rientro ma più corto dell'ugnatura dello spigolo (10 m).
            var gradino = new List<Vector2> { new(0, 0), new(40, 0), new(40, 6), new(60, 6), new(60, 40), new(0, 40) };
            var esito = Facciate.Regola(gradino, Nomi("S", "Gradino", "S2", "E", "N", "O"), Enumerable.Repeat(10f, 6).ToList(), 135f);
            Assert.IsNotNull(esito);
            CollectionAssert.DoesNotContain(esito.Contorno.Nomi, "Gradino");
        }
    }
}
