using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove dell'arredo letto dai file e scelto fra i LOD: posti scritti dal builder, livello di mesh, panca.</summary>
    public class DettagliTestArredoFile
    {
        [Test]
        public void PostiArredo_ScriveELeggeGliStessiPosti()
        {
            var posti = new List<PostoArredo>
            {
                new() { Tipo = TipoArredo.Botte, Posizione = new Vector2(1.5f, -2.25f), Imbardata = 90f, Misura = new Vector2(0.65f, 0.65f), Altezza = 1f, Centro = 0.5f },
                new() { Tipo = TipoArredo.Carro, Posizione = new Vector2(-10f, 4f), Imbardata = 180f, Misura = new Vector2(2.4f, 1.3f), Altezza = 1.05f, Centro = 0.525f },
                new() { Tipo = TipoArredo.Carro, Posizione = new Vector2(30f, 4f), Imbardata = 0f, Misura = new Vector2(2.4f, 1.3f), Altezza = 1.05f, Centro = 0.525f },
            };
            var letti = PostiArredo.Leggi(PostiArredo.Scrivi(posti));
            Assert.AreEqual(posti.Count, letti.Count);
            for (var i = 0; i < posti.Count; i++)
            {
                Assert.AreEqual(posti[i].Tipo, letti[i].Tipo);
                Assert.AreEqual(posti[i].Posizione.x, letti[i].Posizione.x, 1e-3f);
                Assert.AreEqual(posti[i].Posizione.y, letti[i].Posizione.y, 1e-3f);
                Assert.AreEqual(posti[i].Imbardata, letti[i].Imbardata, 1e-3f);
                Assert.AreEqual(posti[i].Misura.x, letti[i].Misura.x, 1e-3f);
                Assert.AreEqual(posti[i].Misura.y, letti[i].Misura.y, 1e-3f);
                Assert.AreEqual(posti[i].Centro, letti[i].Centro, 1e-3f);
            }
            Assert.AreEqual(0, letti[0].Indice);
            Assert.AreEqual(0, letti[1].Indice);
            Assert.AreEqual(1, letti[2].Indice);
        }

        [Test]
        public void PostiArredo_TrovaLEnnesimoDiUnTipo()
        {
            var posti = new List<PostoArredo>
            {
                new() { Tipo = TipoArredo.Botte, Posizione = new Vector2(1f, 1f), Misura = new Vector2(0.65f, 0.65f), Altezza = 1f },
                new() { Tipo = TipoArredo.Secchio, Posizione = new Vector2(2f, 2f), Misura = new Vector2(0.35f, 0.35f), Altezza = 0.4f },
                new() { Tipo = TipoArredo.Botte, Posizione = new Vector2(3f, 3f), Misura = new Vector2(0.65f, 0.65f), Altezza = 1f },
            };
            var letti = PostiArredo.Leggi(PostiArredo.Scrivi(posti));
            var seconda = PostiArredo.Trova(letti, TipoArredo.Botte, 1);
            Assert.IsNotNull(seconda);
            Assert.AreEqual(new Vector2(3f, 3f), seconda.Posizione);
            Assert.IsNull(PostiArredo.Trova(letti, TipoArredo.Botte, 2));
            Assert.IsNull(PostiArredo.Trova(letti, TipoArredo.Carro, 0));
        }

        [Test]
        public void PostiArredo_RifiutaTestoNonValido()
        {
            Assert.IsEmpty(PostiArredo.Leggi(""));
            Assert.Throws<System.FormatException>(() => PostiArredo.Leggi("tipo\tindice\nBotte\t0"));
        }

        [Test]
        public void SceltaLodArredo_SceglieIlLivelloPiuRiccoEntroIlTetto()
        {
            Assert.AreEqual(1, SceltaLodArredo.Livello(new[] { 520, 280, 120 }, 300));
            Assert.AreEqual(0, SceltaLodArredo.Livello(new[] { 250, 120 }, 300));
            Assert.AreEqual(0, SceltaLodArredo.Livello(new[] { 300 }, 300));
            Assert.AreEqual(-1, SceltaLodArredo.Livello(new[] { 520, 340 }, 300));
            Assert.AreEqual(-1, SceltaLodArredo.Livello(new int[0], 300));
        }

        [Test]
        public void SceltaLodArredo_LivelloPiuLeggeroPerIlResoconto()
        {
            Assert.AreEqual(340, SceltaLodArredo.TriangoliMinimi(new[] { 520, 340 }));
            Assert.AreEqual(0, SceltaLodArredo.TriangoliMinimi(new int[0]));
        }

        [Test]
        public void SceltaLodArredo_PancaGiraDiNovantaSeIlLatoLungoEZ()
        {
            Assert.IsTrue(SceltaLodArredo.GiraDiNovanta(new Vector3(0.5f, 0.5f, 1.6f), TipoArredo.Panca));
            Assert.IsFalse(SceltaLodArredo.GiraDiNovanta(new Vector3(1.6f, 0.5f, 0.5f), TipoArredo.Panca));
            Assert.IsFalse(SceltaLodArredo.GiraDiNovanta(new Vector3(0.5f, 1f, 0.5f), TipoArredo.Botte));
        }
    }
}
