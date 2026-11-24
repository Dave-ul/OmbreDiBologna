using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class GrafoStradeTest
    {
        const float Aggancio = 0.5f;
        const float AreaMinima = 1f;
        const float Tolleranza = 0.01f;

        static List<Vector2> L(params float[] xy)
        {
            var punti = new List<Vector2>();
            for (var i = 0; i < xy.Length; i += 2) punti.Add(new Vector2(xy[i], xy[i + 1]));
            return punti;
        }

        static GrafoStrade Griglia(int celle, float lato)
        {
            var grafo = new GrafoStrade(Aggancio);
            var fine = celle * lato;
            for (var i = 0; i <= celle; i++)
            {
                grafo.AggiungiLinea(L(i * lato, 0, i * lato, fine), "Via verticale " + i);
                grafo.AggiungiLinea(L(0, i * lato, fine, i * lato), "Via orizzontale " + i);
            }
            return grafo;
        }

        [Test]
        public void GrigliaDiStradeCheSiIncrociano_UnaFacciaPerCella()
        {
            var facce = Griglia(3, 10f).Facce(AreaMinima);
            Assert.AreEqual(9, facce.Count);
            Assert.That(facce.Select(f => Geometria2D.Area(f.Contorno)), Is.All.EqualTo(100f).Within(Tolleranza));
        }

        [Test]
        public void Facce_InSensoAntiorario()
        {
            foreach (var faccia in Griglia(2, 10f).Facce(AreaMinima))
                Assert.Greater(Geometria2D.AreaConSegno(faccia.Contorno), 0f);
        }

        [Test]
        public void IncrocioSenzaNodoComune_VieneSpezzato()
        {
            var grafo = new GrafoStrade(Aggancio);
            grafo.AggiungiLinea(L(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), "Contorno");
            grafo.AggiungiLinea(L(5, -2, 5, 12), "Taglio");
            var facce = grafo.Facce(AreaMinima);
            Assert.AreEqual(2, facce.Count);
            Assert.That(facce.Select(f => Geometria2D.Area(f.Contorno)), Is.All.EqualTo(50f).Within(Tolleranza));
        }

        [Test]
        public void StradaCheFinisceSulFiancoDiUnAltra_LaSpezza()
        {
            var grafo = new GrafoStrade(Aggancio);
            grafo.AggiungiLinea(L(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), "Contorno");
            grafo.AggiungiLinea(L(5, 0, 5, 10.2f), "A T");
            Assert.AreEqual(2, grafo.Facce(AreaMinima).Count);
        }

        [Test]
        public void VicoloCieco_NonDivideLIsolato()
        {
            var grafo = new GrafoStrade(Aggancio);
            grafo.AggiungiLinea(L(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), "Contorno");
            grafo.AggiungiLinea(L(0, 5, 6, 5), "Vicolo cieco");
            var faccia = grafo.Facce(AreaMinima).Single();
            Assert.AreEqual(100f, Geometria2D.Area(faccia.Contorno), Tolleranza);
            Assert.AreEqual(4, faccia.Contorno.Count);
        }

        [Test]
        public void PuntiQuasiUguali_SiAgganciano()
        {
            var grafo = new GrafoStrade(Aggancio);
            grafo.AggiungiLinea(L(0, 0, 10, 0, 10, 10), "A");
            grafo.AggiungiLinea(L(10.2f, 10.1f, 0, 10, 0.1f, -0.2f), "B");
            Assert.AreEqual(1, grafo.Facce(AreaMinima).Count);
        }

        [Test]
        public void FacceTroppoPiccole_Scartate()
        {
            var grafo = new GrafoStrade(Aggancio);
            grafo.AggiungiLinea(L(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), "Grande");
            grafo.AggiungiLinea(L(20, 0, 21, 0, 21, 1, 20, 1, 20, 0), "Isola di traffico");
            Assert.AreEqual(1, grafo.Facce(5f).Count);
        }

        [Test]
        public void StradeDoppie_NonCreanoFacceVuote()
        {
            var grafo = new GrafoStrade(Aggancio);
            grafo.AggiungiLinea(L(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), "Contorno");
            grafo.AggiungiLinea(L(0, 0, 10, 0), "Stesso tratto");
            Assert.AreEqual(1, grafo.Facce(AreaMinima).Count);
        }

        [Test]
        public void Ritaglio_TieneSoloLaParteDentroIlConfine()
        {
            var grafo = Griglia(4, 10f);
            grafo.Ritaglia(L(5, 5, 35, 5, 35, 35, 5, 35), "Mura");
            var facce = grafo.Facce(AreaMinima);
            Assert.AreEqual(900f, facce.Sum(f => Geometria2D.Area(f.Contorno)), 0.1f);
            Assert.AreEqual(16, facce.Count);
        }

        [Test]
        public void Ritaglio_GliIsolatiControLeMuraSonoChiusiDalleMura()
        {
            var grafo = new GrafoStrade(Aggancio);
            grafo.AggiungiLinea(L(10, -5, 10, 25), "Via che esce dalle porte");
            grafo.Ritaglia(L(0, 0, 20, 0, 20, 20, 0, 20), "Mura");
            var facce = grafo.Facce(AreaMinima);
            Assert.AreEqual(2, facce.Count);
            Assert.That(facce.Select(f => f.QuotaBordo("Mura")), Is.All.EqualTo(2f / 3f).Within(Tolleranza));
        }

        [Test]
        public void QuotaBordo_FrazioneDelPerimetroConQuelNome()
        {
            var grafo = new GrafoStrade(Aggancio);
            grafo.AggiungiLinea(L(0, 0, 10, 0, 10, 10), "Piazza Cavour");
            grafo.AggiungiLinea(L(10, 10, 0, 10, 0, 0), "Via Farini");
            var faccia = grafo.Facce(AreaMinima).Single();
            Assert.AreEqual(0.5f, faccia.QuotaBordo(n => n.StartsWith("Piazza")), Tolleranza);
        }

        [Test]
        public void StessiDati_StesseFacceNelloStessoOrdine()
        {
            var a = Griglia(3, 10f).Facce(AreaMinima).Select(f => Geometria2D.Baricentro(f.Contorno)).ToList();
            var b = Griglia(3, 10f).Facce(AreaMinima).Select(f => Geometria2D.Baricentro(f.Contorno)).ToList();
            CollectionAssert.AreEqual(a, b);
        }
    }

    public class Geometria2DTest
    {
        static readonly List<Vector2> Quadrato = new() { new(0, 0), new(4, 0), new(4, 4), new(0, 4) };

        [Test]
        public void AreaEBaricentroDelQuadrato()
        {
            Assert.AreEqual(16f, Geometria2D.AreaConSegno(Quadrato), 1e-4f);
            Assert.AreEqual(new Vector2(2, 2), Geometria2D.Baricentro(Quadrato));
        }

        [Test]
        public void OrarioHaAreaNegativa()
        {
            var orario = Enumerable.Reverse(Quadrato).ToList();
            Assert.AreEqual(-16f, Geometria2D.AreaConSegno(orario), 1e-4f);
            Assert.AreEqual(16f, Geometria2D.Area(orario), 1e-4f);
        }

        [Test]
        public void Contiene_DentroEFuori()
        {
            Assert.IsTrue(Geometria2D.Contiene(Quadrato, new Vector2(1, 3)));
            Assert.IsFalse(Geometria2D.Contiene(Quadrato, new Vector2(5, 3)));
        }

        [Test]
        public void ContieneUnaFormaConcava()
        {
            var elle = new List<Vector2> { new(0, 0), new(4, 0), new(4, 1), new(1, 1), new(1, 4), new(0, 4) };
            Assert.IsTrue(Geometria2D.Contiene(elle, new Vector2(0.5f, 3)));
            Assert.IsFalse(Geometria2D.Contiene(elle, new Vector2(3, 3)));
        }

        [Test]
        public void IncrocioDiSegmenti()
        {
            Assert.IsTrue(Geometria2D.Incrocio(new(0, 0), new(2, 2), new(0, 2), new(2, 0), out var t, out var u));
            Assert.AreEqual(0.5f, t, 1e-5f);
            Assert.AreEqual(0.5f, u, 1e-5f);
            Assert.IsFalse(Geometria2D.Incrocio(new(0, 0), new(1, 0), new(0, 1), new(1, 1), out _, out _));
        }
    }
}
