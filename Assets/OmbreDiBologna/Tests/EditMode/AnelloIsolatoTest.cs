using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class AnelloIsolatoTest
    {
        const float Modulo = 0.5f;
        const float SvoltaMassima = 135f;
        static readonly Vector2Int LottiDa5a9 = new(10, 18);

        static List<Vector2> Quadrato(float lato) => new() { new(0, 0), new(lato, 0), new(lato, lato), new(0, lato) };

        static readonly List<Vector2> Elle = new() { new(0, 0), new(40, 0), new(40, 20), new(20, 20), new(20, 40), new(0, 40) };

        static readonly List<Vector2> Trapezio = new() { new(0, 0), new(60, 0), new(45, 35), new(5, 40) };

        static List<string> Nomi(int lati) => Enumerable.Range(0, lati).Select(i => $"Via {i}").ToList();

        static Anello Costruisci(List<Vector2> facciata, float profondita) =>
            AnelloIsolato.Costruisci(facciata, Nomi(facciata.Count), profondita, Modulo, _ => LottiDa5a9, SvoltaMassima);

        static List<Vector2> RettangoloDelFronte(FronteAnello fronte, float profondita)
        {
            var dentro = new Vector2(-fronte.Direzione.y, fronte.Direzione.x) * profondita;
            var fine = fronte.Inizio + fronte.Direzione * fronte.Lunghezza;
            return new List<Vector2> { fronte.Inizio, fine, fine + dentro, fronte.Inizio + dentro };
        }

        static List<List<Vector2>> Pezzi(Anello anello) =>
            anello.Fronti.Where(f => f.Moduli > 0).Select(f => RettangoloDelFronte(f, anello.Profondita))
                .Concat(anello.Angoli.Select(a => a.Contorno)).ToList();

        static List<Vector2> Ristretto(List<Vector2> poligono)
        {
            var centro = Geometria2D.Baricentro(poligono);
            return poligono.Select(p => Vector2.Lerp(centro, p, 0.98f)).ToList();
        }

        static void NessunaSovrapposizione(Anello anello)
        {
            var pezzi = Pezzi(anello).Select(Ristretto).ToList();
            for (var i = 0; i < pezzi.Count; i++)
            for (var j = i + 1; j < pezzi.Count; j++)
                Assert.IsFalse(Facciate.SiSovrappongono(pezzi[i], pezzi[j]), $"pezzi {i} e {j} si sovrappongono");
        }

        static void CopreLAnello(List<Vector2> facciata, Anello anello)
        {
            var anelloArea = Geometria2D.Area(facciata) - Geometria2D.Area(anello.Interno);
            var pezzi = Pezzi(anello).Sum(Geometria2D.Area);
            Assert.AreEqual(anelloArea, pezzi, anelloArea * 0.002f, "case e angoli coprono la fascia senza buchi");
        }

        [Test]
        public void QuadratoQuattroFrontiEQuattroAngoliQuadrati()
        {
            var anello = Costruisci(Quadrato(40), 10f);
            Assert.AreEqual(4, anello.Fronti.Count);
            foreach (var fronte in anello.Fronti)
            {
                Assert.AreEqual(40, fronte.Moduli);
                Assert.AreEqual(20f, fronte.Lunghezza, 1e-4f);
            }
            Assert.AreEqual(4, anello.Angoli.Count);
            foreach (var angolo in anello.Angoli) Assert.AreEqual(100f, Geometria2D.Area(angolo.Contorno), 0.01f);
            CopreLAnello(Quadrato(40), anello);
            NessunaSovrapposizione(anello);
        }

        [Test]
        public void IlRestoCheNonFaUnModuloVaAgliAngoli()
        {
            var facciata = Quadrato(40.3f);
            var anello = Costruisci(facciata, 10f);
            foreach (var fronte in anello.Fronti) Assert.AreEqual(40, fronte.Moduli);
            CopreLAnello(facciata, anello);
            NessunaSovrapposizione(anello);
        }

        [Test]
        public void GliAngoliStannoSullaStrada()
        {
            var anello = Costruisci(Quadrato(40), 10f);
            foreach (var angolo in anello.Angoli)
            {
                Assert.AreEqual(2, angolo.SullaStrada.Count, "un angolo sporgente ha due tratti di facciata");
                Assert.AreEqual(10f, angolo.SullaStrada.Sum(t => Vector2.Distance(t.A, t.B)) / 2f, 1e-3f);
            }
        }

        [Test]
        public void ElleConAngoloRientranteNonLasciaBuchi()
        {
            var anello = Costruisci(Elle, 5f);
            Assert.IsNotNull(anello);
            Assert.AreEqual(6, anello.Fronti.Count);
            Assert.IsTrue(anello.Angoli.Any(a => a.SullaStrada.Count == 0), "dietro l'angolo rientrante c'è un pezzo a rombo");
            CopreLAnello(Elle, anello);
            NessunaSovrapposizione(anello);
        }

        [Test]
        public void TrapezioConAngoliNonRettiNonLasciaBuchi()
        {
            var anello = Costruisci(Trapezio, 8f);
            Assert.IsNotNull(anello);
            CopreLAnello(Trapezio, anello);
            NessunaSovrapposizione(anello);
        }

        [Test]
        public void IFrontiVannoNelVersoDelContornoConLaStradaADestra()
        {
            var anello = Costruisci(Quadrato(40), 10f);
            var sud = anello.Fronti.Single(f => f.Lato == 0);
            Assert.AreEqual(Vector2.right, sud.Direzione);
            Assert.AreEqual(new Vector2(10, 0), sud.Inizio);
            Assert.AreEqual("Via 0", sud.Strada);
        }

        [Test]
        public void LatoPiuCortoDegliAngoliNonFaUnAnello()
        {
            var stretto = new List<Vector2> { new(0, 0), new(40, 0), new(40, 3), new(0, 3) };
            Assert.IsNull(Costruisci(stretto, 10f));
        }

        [Test]
        public void LatoSenzaPostoPerUnLottoLasciaIlPostoAgliAngoli()
        {
            // Lato est di 23 m: 20 m vanno agli angoli e 3 m non bastano per un lotto da 5.
            var facciata = new List<Vector2> { new(0, 0), new(40, 0), new(40, 23), new(0, 23) };
            var anello = Costruisci(facciata, 10f);
            Assert.IsNotNull(anello);
            Assert.AreEqual(0, anello.Fronti.Single(f => f.Lato == 1).Moduli);
            CopreLAnello(facciata, anello);
            NessunaSovrapposizione(anello);
        }

        [Test]
        public void ChiostroInSensoOrarioHaLeCaseFuori()
        {
            // Un cortile percorso in senso orario: le case stanno a sinistra, cioè fuori, con i pezzi a rombo agli angoli.
            var cortile = Quadrato(20);
            cortile.Reverse();
            var anello = Costruisci(cortile, 6f);
            Assert.IsNotNull(anello);
            Assert.AreEqual(4, anello.Fronti.Count);
            Assert.AreEqual(4, anello.Angoli.Count(a => a.SullaStrada.Count == 0));
            foreach (var fronte in anello.Fronti) Assert.AreEqual(40, fronte.Moduli);
            NessunaSovrapposizione(anello);
        }
    }
}
