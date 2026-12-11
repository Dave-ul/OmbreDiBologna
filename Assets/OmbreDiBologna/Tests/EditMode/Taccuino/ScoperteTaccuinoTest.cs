using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le scoperte del taccuino: ogni luogo si scopre una volta sola, arrivandoci o vedendolo da una torre, e l'ordine
    /// delle scoperte resta quello in cui sono arrivate.
    /// </summary>
    public class ScoperteTaccuinoTest
    {
        static LuogoDaScoprire Luogo(string id, float x, float y, float raggio) =>
            new(id, new Vector2(x, y), raggio);

        static readonly LuogoDaScoprire[] Luoghi =
        {
            Luogo("piazza-maggiore", 0f, 0f, 20f),
            Luogo("san-petronio", 10f, 0f, 15f),
            Luogo("due-torri", 200f, 0f, 20f),
            Luogo("mura-e-porte", 0f, 400f, 40f),
        };

        [Test]
        public void Scopri_LaPrimaVoltaVero_LeAltreNo()
        {
            var scoperte = new ScoperteTaccuino();

            Assert.IsTrue(scoperte.Scopri("piazza-maggiore"));
            Assert.IsFalse(scoperte.Scopri("piazza-maggiore"), "un luogo già noto non si sblocca di nuovo");
            Assert.IsFalse(scoperte.Scopri(""));
            CollectionAssert.AreEqual(new[] { "piazza-maggiore" }, scoperte.Ordine);
        }

        [Test]
        public void Scopri_LuogoIgnoto_RestoFalso()
        {
            var scoperte = new ScoperteTaccuino();

            Assert.IsFalse(scoperte.Scoperto("due-torri"));
            Assert.IsTrue(scoperte.Scopri("due-torri"));
            Assert.IsTrue(scoperte.Scoperto("due-torri"));
        }

        [Test]
        public void ScopriVicini_ScopreSoloQuelliDentroIlRaggio()
        {
            var scoperte = new ScoperteTaccuino();

            var nuovi = scoperte.ScopriVicini(new Vector2(0f, 0f), Luoghi);

            CollectionAssert.AreEqual(new[] { "piazza-maggiore", "san-petronio" }, nuovi,
                "chi è dentro il raggio del luogo lo scopre, l'ordine è quello dei luoghi");
            Assert.IsFalse(nuovi.Contains("due-torri"));
        }

        [Test]
        public void ScopriVicini_ChiEraGiaNotoNonTorna()
        {
            var scoperte = new ScoperteTaccuino();
            scoperte.ScopriVicini(new Vector2(0f, 0f), Luoghi);

            var nuovi = scoperte.ScopriVicini(new Vector2(0f, 0f), Luoghi);

            Assert.IsEmpty(nuovi);
            CollectionAssert.AreEqual(new[] { "piazza-maggiore", "san-petronio" }, scoperte.Ordine);
        }

        [Test]
        public void ScopriDaTorre_ScopreEntroIlRaggioDiVista()
        {
            var scoperte = new ScoperteTaccuino();

            var nuovi = scoperte.ScopriDaTorre(new Vector2(0f, 0f), 50f, Luoghi);

            CollectionAssert.AreEqual(new[] { "piazza-maggiore", "san-petronio" }, nuovi,
                "dalla torre vede il centro e la chiesa, non le torri a duecento metri");
        }

        [Test]
        public void ScopriDaTorre_RaggioGrande_VedeTutti()
        {
            var scoperte = new ScoperteTaccuino();

            var nuovi = scoperte.ScopriDaTorre(new Vector2(0f, 0f), 1000f, Luoghi);

            Assert.AreEqual(4, nuovi.Count);
            CollectionAssert.AreEqual(
                new[] { "piazza-maggiore", "san-petronio", "due-torri", "mura-e-porte" }, nuovi);
        }

        [Test]
        public void Esporta_OrdinaSenzaDoppi()
        {
            var scoperte = new ScoperteTaccuino();
            scoperte.Scopri("due-torri");
            scoperte.Scopri("piazza-maggiore");
            scoperte.Scopri("due-torri");

            CollectionAssert.AreEqual(new[] { "due-torri", "piazza-maggiore" }, scoperte.Esporta(),
                "lo stesso stato dà sempre lo stesso salvataggio");
        }

        [Test]
        public void Carica_RiprendeLeScoperteSalvate()
        {
            var scoperte = new ScoperteTaccuino();

            scoperte.Carica(new[] { "due-torri", " due-torri ", null, "", "piazza-maggiore" });

            CollectionAssert.AreEqual(new[] { "due-torri", "piazza-maggiore" }, scoperte.Esporta());
            Assert.IsTrue(scoperte.Scoperto("piazza-maggiore"));
        }
    }
}
