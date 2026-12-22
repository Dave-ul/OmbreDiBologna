using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>I controlli sulla scelta deterministica delle figure del 9.4 (logica pura).</summary>
    public class SceltaFiguraTest
    {
        static ConfigFigure Config => ConfigFigure.Predefinita();

        static IEnumerable<RuoloFigura> Ruoli => Enum.GetValues(typeof(RuoloFigura)).Cast<RuoloFigura>();

        [Test]
        public void StessoSeme_StessaFigura()
        {
            foreach (var ruolo in Ruoli)
            {
                var a = SceltaFigura.Di(ruolo, 42, Config);
                var b = SceltaFigura.Di(ruolo, 42, Config);
                Assert.AreEqual(a.Corpo, b.Corpo, ruolo + " corpo");
                Assert.AreEqual(a.CorpoBase, b.CorpoBase, ruolo + " base");
                Assert.AreEqual(a.Acconciatura, b.Acconciatura, ruolo + " acconciatura");
                Assert.AreEqual(a.Barba, b.Barba, ruolo + " barba");
                Assert.AreEqual(a.Veste, b.Veste, ruolo + " veste");
                Assert.AreEqual(a.VesteSecondaria, b.VesteSecondaria, ruolo + " veste secondaria");
                Assert.AreEqual(a.Calze, b.Calze, ruolo + " calze");
                Assert.AreEqual(a.CalzeSecondaria, b.CalzeSecondaria, ruolo + " calze seconda gamba");
                Assert.AreEqual(a.Pelle, b.Pelle, ruolo + " pelle");
                CollectionAssert.AreEqual(a.Capi, b.Capi, ruolo + " capi");
                Assert.AreEqual(a.Altezza, b.Altezza, 1e-6f, ruolo + " altezza");
            }
        }

        [Test]
        public void Lucio_VesteRobbiaMantelloEBerretta()
        {
            var c = Config;
            var d = SceltaFigura.Di(RuoloFigura.Lucio, 1, c);
            Assert.AreEqual(c.Robbia, d.Veste);
            Assert.IsTrue(d.HaCapo(CapoFigura.MantelloCorto));
            Assert.IsTrue(d.HaCapo(CapoFigura.BerrettaTagliere));
            Assert.IsFalse(d.HaCapo(CapoFigura.GonnaLunga));
        }

        [Test]
        public void Nerina_VesteBluGuadoGrembiuleMacchiatoEManiTinte()
        {
            var c = Config;
            var d = SceltaFigura.Di(RuoloFigura.Nerina, 1, c);
            Assert.IsTrue(d.HaCapo(CapoFigura.Grembiule));
            Assert.IsTrue(d.HaCapo(CapoFigura.GonnaLunga));
            Assert.IsTrue(d.ManiTinte);
            Assert.AreEqual(c.VesteNerina, d.Veste, "veste blu guado spento");
            Assert.AreNotEqual(c.BiancoSporco, d.Veste, "non bianca su bianco");
            Assert.AreEqual(c.Guado, d.Macchie[0]);
            Assert.AreEqual(c.Robbia, d.Macchie[1]);
            Assert.AreEqual(c.Guaderella, d.Macchie[2]);
            Assert.AreNotEqual(d.Colore(ZonaFigura.ManiTinte), d.Pelle);
        }

        [Test]
        public void Guardie_DivisaRossMattoneEOcra_CapitanoConFasciaEPennacchio()
        {
            var c = Config;
            Assert.AreNotEqual(c.DivisaPrima, c.DivisaSeconda, "due colori distinti");
            Assert.AreNotEqual(c.DivisaPrima, c.Guado, "la divisa non è azzurra");
            Assert.That(c.DivisaPrima.r, Is.GreaterThan(c.DivisaPrima.b), "divisa prima calda (mattone)");
            for (var seme = 0; seme < 20; seme++)
            {
                var g = SceltaFigura.Di(RuoloFigura.GuardiaOrdine, seme, c);
                Assert.AreEqual(c.DivisaPrima, g.Veste);
                Assert.AreEqual(c.DivisaSeconda, g.VesteSecondaria);
                Assert.IsTrue(g.HaCapo(CapoFigura.StemmaPetto));
                Assert.IsTrue(g.HaCapo(CapoFigura.TabarroPartito));
                Assert.IsFalse(g.HaCapo(CapoFigura.Fascia));
                Assert.IsFalse(g.HaCapo(CapoFigura.Pennacchio));
            }
            var capitano = SceltaFigura.Di(RuoloFigura.Capitano, 3, c);
            Assert.IsTrue(capitano.HaCapo(CapoFigura.Fascia));
            Assert.IsTrue(capitano.HaCapo(CapoFigura.Pennacchio));
            Assert.AreEqual(c.DivisaPrima, capitano.Veste);
            Assert.IsTrue(capitano.Altezza >= c.AltezzaUomo);
        }

        [Test]
        public void UominiPagati_SenzaDivisaNeStemma()
        {
            var c = Config;
            for (var seme = 0; seme < 40; seme++)
            {
                var u = SceltaFigura.Di(RuoloFigura.UomoPagato, seme, c);
                Assert.IsFalse(u.HaCapo(CapoFigura.StemmaPetto), "seme " + seme);
                Assert.IsFalse(u.HaCapo(CapoFigura.TabarroPartito), "seme " + seme);
            }
        }

        [Test]
        public void Papa_Novembre1506_SenzaBarba()
        {
            var c = Config;
            var d = SceltaFigura.Di(RuoloFigura.Papa, 1, c);
            Assert.IsFalse(d.Barba.Length > 0);
            Assert.AreEqual(c.BiancoPapa, d.Veste);
            Assert.AreEqual(c.RossoPapa, d.Cappello);
            Assert.AreEqual(c.BiancoPapa, d.VesteSecondaria);
            Assert.AreEqual(c.RossoPapa, d.Mantello);
            Assert.IsTrue(d.HaCapo(CapoFigura.Mozzetta));
            Assert.IsTrue(d.HaCapo(CapoFigura.Camauro));
            Assert.IsTrue(d.HaCapo(CapoFigura.VesteLungaMaschile));
            Assert.IsFalse(d.Barba.ToLowerInvariant().Contains("beard"));
        }

        [Test]
        public void Signori_VesteLungaManichePendentiEBerretta()
        {
            foreach (var ruolo in new[] { RuoloFigura.Marescotti, RuoloFigura.Gentiluomo, RuoloFigura.Notaio, RuoloFigura.Mercante })
            {
                var d = SceltaFigura.Di(ruolo, 7, Config);
                Assert.IsTrue(d.HaCapo(CapoFigura.VesteLungaMaschile), ruolo.ToString());
                Assert.IsTrue(d.HaCapo(CapoFigura.ManichePendenti), ruolo.ToString());
                Assert.IsTrue(d.HaCapo(CapoFigura.BerrettaTagliere), ruolo.ToString());
                Assert.AreEqual(SceltaFigura.CapelliLunghi, d.Acconciatura, ruolo.ToString());
            }
        }

        [Test]
        public void Michelangelo_BarbaScuraCortaEVesteDaLavoro()
        {
            var c = Config;
            var d = SceltaFigura.Di(RuoloFigura.Michelangelo, 1, c);
            Assert.AreEqual(SceltaFigura.Barba, d.Barba);
            Assert.AreEqual(c.BarbaScura, d.BarbaColore);
            Assert.IsTrue(d.HaCapo(CapoFigura.Grembiule));
            Assert.IsTrue(d.Altezza < c.AltezzaCapitano);
        }

        [Test]
        public void Anziani_CapelliGrigi()
        {
            var c = Config;
            foreach (var seme in Enumerable.Range(0, 15))
            {
                foreach (var ruolo in new[] { RuoloFigura.Anziano, RuoloFigura.Anziana })
                {
                    var d = SceltaFigura.Di(ruolo, seme, c);
                    Assert.AreEqual(c.CapelliGrigi, d.Capelli, ruolo + " capelli");
                }
            }
        }

        [Test]
        public void Femmine_ConLaGonna()
        {
            var c = Config;
            foreach (var ruolo in new[] { RuoloFigura.Nerina, RuoloFigura.Popolana, RuoloFigura.Anziana, RuoloFigura.Serva })
            {
                var d = SceltaFigura.Di(ruolo, 3, c);
                Assert.AreEqual(CorpoFigura.Femmina, d.Corpo, ruolo.ToString());
                Assert.IsTrue(d.HaCapo(CapoFigura.GonnaLunga), ruolo + " gonna");
            }
        }

        [Test]
        public void Folla_HaVarietaVera()
        {
            var tuttiICapi = new HashSet<string>();
            var calzeDiverse = 0;
            foreach (var ruolo in new[] { RuoloFigura.Popolano, RuoloFigura.Popolana, RuoloFigura.MestiereMercato, RuoloFigura.MestiereCanali })
            {
                var pelli = new HashSet<Color32>();
                var vesti = new HashSet<Color32>();
                var calze = new HashSet<Color32>();
                for (var seme = 0; seme < 80; seme++)
                {
                    var d = SceltaFigura.Di(ruolo, seme, Config);
                    pelli.Add(d.Pelle);
                    vesti.Add(d.Veste);
                    calze.Add(d.Calze);
                    calze.Add(d.CalzeSecondaria);
                    if (!d.Calze.Equals(d.CalzeSecondaria)) calzeDiverse++;
                    tuttiICapi.Add(string.Join(",", d.Capi) + "|" + d.Acconciatura + "|" + d.Barba);
                }
                Assert.IsTrue(pelli.Count >= 2, ruolo + " pelli");
                Assert.IsTrue(vesti.Count >= 2, ruolo + " vesti");
                Assert.IsTrue(calze.Count >= 2, ruolo + " calze");
            }
            Assert.IsTrue(calzeDiverse > 10, "calze diverse fra le due gambe");
            Assert.IsTrue(tuttiICapi.Count >= 8, "capi e acconciature della folla");
        }

        [Test]
        public void Colori_SoloDallaPalette()
        {
            var c = Config;
            var ammessi = new HashSet<Color32>(c.Vesti);
            foreach (var colore in c.Pelli) ammessi.Add(colore);
            foreach (var colore in c.Capelli) ammessi.Add(colore);
            foreach (var colore in new[]
                     {
                         c.Guado, c.Robbia, c.Guaderella, c.BiancoSporco, c.CalzeScure, c.ScarpeMarrone,
                         c.Cuoio, c.Oro, c.DivisaPrima, c.DivisaSeconda, c.StemmaOrdine, c.BiancoPapa,
                         c.RossoPapa, c.CapelliGrigi, c.BarbaScura, c.VesteNerina, c.CorpettoNerina,
                     }) ammessi.Add(colore);
            foreach (var ruolo in Ruoli)
            {
                var d = SceltaFigura.Di(ruolo, 11, c);
                foreach (var colore in new[]
                         {
                             d.Pelle, d.Capelli, d.BarbaColore, d.Veste, d.VesteSecondaria, d.Cappello,
                             d.Mantello, d.Stemma, d.Fascia, d.Pennacchio, d.Calze, d.CalzeSecondaria, d.Scarpe, d.Grembiule,
                         })
                    Assert.IsTrue(ammessi.Contains(colore), $"{ruolo}: colore {colore} fuori palette");
            }
        }

        [Test]
        public void Altezze_Plausibili()
        {
            foreach (var ruolo in Ruoli)
            {
                var d = SceltaFigura.Di(ruolo, 5, Config);
                Assert.That(d.Altezza, Is.InRange(1.45f, 1.95f), ruolo.ToString());
                Assert.That(d.Corporatura, Is.InRange(0.85f, 1.25f), ruolo.ToString());
            }
        }
    }
}
