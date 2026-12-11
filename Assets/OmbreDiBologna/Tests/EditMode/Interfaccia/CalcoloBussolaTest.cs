using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>La striscia della bussola: angoli relativi alla telecamera, punti cardinali e scelta dei punti vicini.</summary>
    public class CalcoloBussolaTest
    {
        ConfigHud config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigHud>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        /// <summary>Un punto a tanti metri in una direzione assoluta (0 = nord, 90 = est).</summary>
        static Vector2 Punto(float angolo, float distanza)
        {
            var radianti = angolo * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radianti) * distanza, Mathf.Cos(radianti) * distanza);
        }

        [Test]
        public void GuardandoNord_UnPuntoANordStaAlCentro()
        {
            var voce = CalcoloBussola.Calcola(Vector2.zero, new Vector2(0f, 10f), 0f, config);
            Assert.IsTrue(voce.Visibile);
            Assert.AreEqual(0f, voce.Angolo, 0.001f);
            Assert.AreEqual(0.5f, voce.X, 0.001f);
            Assert.AreEqual(10f, voce.Distanza, 0.001f);
        }

        [Test]
        public void UnPuntoAEst_StaA90GradiEFuoriDallaStriscia()
        {
            var voce = CalcoloBussola.Calcola(Vector2.zero, new Vector2(10f, 0f), 0f, config);
            Assert.AreEqual(90f, voce.Angolo, 0.001f, "est è +x, quindi +90 dall'imbardata zero");
            Assert.IsFalse(voce.Visibile, "mezza ampiezza è 60 gradi");
            Assert.AreEqual(1.25f, voce.X, 0.001f);
        }

        [Test]
        public void ConImbardata90_UnPuntoAEstStaAlCentro()
        {
            var voce = CalcoloBussola.Calcola(Vector2.zero, new Vector2(10f, 0f), 90f, config);
            Assert.IsTrue(voce.Visibile);
            Assert.AreEqual(0f, voce.Angolo, 0.001f);
            Assert.AreEqual(0.5f, voce.X, 0.001f);
        }

        [Test]
        public void AiBordiDellaStriscia_IPuntiSonoAncoraVisibili()
        {
            var destra = CalcoloBussola.Calcola(Vector2.zero, Punto(60f, 10f), 0f, config);
            Assert.IsTrue(destra.Visibile);
            Assert.AreEqual(60f, destra.Angolo, 0.001f);
            Assert.AreEqual(1f, destra.X, 0.001f);
            var sinistra = CalcoloBussola.Calcola(Vector2.zero, Punto(-60f, 10f), 0f, config);
            Assert.IsTrue(sinistra.Visibile);
            Assert.AreEqual(0f, sinistra.X, 0.001f);
        }

        [Test]
        public void WrapAround_179ENonDiventa181()
        {
            Assert.AreEqual(179f, CalcoloBussola.AngoloRelativo(0f, Vector2.zero, Punto(179f, 10f)), 0.001f);
            Assert.AreEqual(-179f, CalcoloBussola.AngoloRelativo(0f, Vector2.zero, Punto(-179f, 10f)), 0.001f);
            Assert.AreEqual(-179f, CalcoloBussola.AngoloRelativo(180f, Vector2.zero, Punto(1f, 10f)), 0.001f);
        }

        [Test]
        public void OltreLaDistanzaMassima_NonSiVede()
        {
            var oltre = CalcoloBussola.Calcola(Vector2.zero, new Vector2(0f, config.DistanzaMassimaPunti + 100f), 0f, config);
            Assert.IsFalse(oltre.Visibile, "oltre la distanza massima non si mostra");
            var alLimite = CalcoloBussola.Calcola(Vector2.zero, new Vector2(0f, config.DistanzaMassimaPunti), 0f, config);
            Assert.IsTrue(alLimite.Visibile, "alla distanza massima si mostra ancora");
        }

        [Test]
        public void Obiettivo_NellaStrisciaAncheOltreLaDistanzaDeiPunti()
        {
            var lontano = new Vector2(0f, config.DistanzaMassimaPunti + 500f);
            var voce = CalcoloBussola.CalcolaObiettivo(Vector2.zero, lontano, 0f, config);

            Assert.IsTrue(voce.Visibile, "l'obiettivo conta anche se è lontano");
            Assert.AreEqual(0.5f, voce.X, 0.001f);
            Assert.AreEqual(lontano.y, voce.Distanza, 0.001f, "la distanza serve per il testo in metri");
            Assert.IsFalse(CalcoloBussola.Calcola(Vector2.zero, lontano, 0f, config).Visibile,
                "un punto d'interesse normale, oltre il tetto, si nasconde");
        }

        [Test]
        public void Obiettivo_FuoriAmpiezza_NonSiVede()
        {
            Assert.IsFalse(CalcoloBussola.CalcolaObiettivo(Vector2.zero, new Vector2(10f, 0f), 0f, config).Visibile);
            Assert.IsTrue(CalcoloBussola.CalcolaObiettivo(Vector2.zero, Punto(45f, 10f), 0f, config).Visibile);
            Assert.AreEqual(0.5f + 45f / config.AmpiezzaBussola,
                CalcoloBussola.CalcolaObiettivo(Vector2.zero, Punto(45f, 10f), 0f, config).X, 0.001f);
        }

        [Test]
        public void PiuVicini_PrendeIFinoAlMassimo()
        {
            var punti = new List<Vector2>();
            for (var i = 1; i <= 10; i++) punti.Add(new Vector2(0f, i * 10f));
            punti.Add(new Vector2(0f, 700f));
            var scelti = CalcoloBussola.PiuVicini(punti, Vector2.zero, config);
            Assert.AreEqual(config.NumeroMassimoPunti, scelti.Count);
            CollectionAssert.AreEqual(Enumerable.Range(0, config.NumeroMassimoPunti).ToArray(), scelti,
                "prima i più vicini, senza il punto oltre la distanza");
        }

        [Test]
        public void SullaStriscia_SaltaISegniTroppoVicini()
        {
            var punti = new List<Vector2> { Punto(0f, 20f), Punto(2f, 30f), Punto(3f, 40f) };
            var voci = CalcoloBussola.SullaStriscia(punti, Vector2.zero, 0f, config);
            Assert.AreEqual(2, voci.Count, "il punto a 3 gradi resta nella stessa fila di quello a nord");
            Assert.AreEqual(0.5f, voci[0].X, 0.001f);
            Assert.AreEqual(0.5f + 2f / config.AmpiezzaBussola, voci[1].X, 0.001f, "a 2 gradi va nella fila sotto");
        }

        [Test]
        public void SullaStriscia_SaltaChiNonSiVede()
        {
            var punti = new List<Vector2> { new(10f, 0f), Punto(0f, config.DistanzaMassimaPunti + 10f), Punto(0f, 20f) };
            var voci = CalcoloBussola.SullaStriscia(punti, Vector2.zero, 0f, config);
            Assert.AreEqual(1, voci.Count, "est fuori ampiezza e il punto oltre la distanza non si mostrano");
            Assert.AreEqual(0.5f, voci[0].X, 0.001f);
        }

        [Test]
        public void PiuVicini_OrdinaPerDistanza()
        {
            var punti = new List<Vector2> { new(0f, 50f), new(0f, 10f), new(0f, 30f) };
            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, CalcoloBussola.PiuVicini(punti, Vector2.zero, config));
        }
    }
}
