using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Mura su un confine quadrato di 100 m in scala 1: anelli verso fuori, cortine tra le porte, merli e fossato.</summary>
    public class CerchiaMuraTest
    {
        const float Lato = 100f;
        ConfigMura config;

        static List<Vector2> Quadrato(float lato) => new() { new(0, 0), new(lato, 0), new(lato, lato), new(0, lato) };

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigMura>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void Traccia_GliAnelliSiAllarganoVersoFuoriNellOrdine()
        {
            var anello = CerchiaMura.Traccia(Quadrato(Lato), config, 1f);
            var centro = new Vector2(Lato / 2, Lato / 2);
            float Distanza(List<Vector2> anelloDi) => Facciate.DistanzaDalBordo(anelloDi, centro);
            Assert.AreEqual(Lato / 2, Distanza(anello.Interno), 1e-3f);
            Assert.AreEqual(Lato / 2 + config.SpessoreCinta, Distanza(anello.Esterno), 1e-3f);
            Assert.AreEqual(Lato / 2 + config.SpessoreCinta + config.DistanzaFossato, Distanza(anello.FossatoDentro), 1e-3f);
            var fuori = Lato / 2 + config.SpessoreCinta + config.DistanzaFossato + config.LarghezzaFossato;
            Assert.AreEqual(fuori, Distanza(anello.FossatoFuori), 1e-3f);
            Assert.AreEqual(fuori + config.StrisciaFuori, Distanza(anello.Barriera), 1e-3f);
            Assert.AreEqual(config.LarghezzaFossato, anello.LarghezzaFossato, 1e-4f);
        }

        [Test]
        public void Traccia_LeDistanzeSullaPiantaSeguonoLaScala()
        {
            var anello = CerchiaMura.Traccia(Quadrato(Lato), config, 0.5f);
            var centro = new Vector2(Lato / 2, Lato / 2);
            Assert.AreEqual(config.LarghezzaFossato * 0.5f, anello.LarghezzaFossato, 1e-4f);
            Assert.AreEqual(Lato / 2 + config.SpessoreCinta, Facciate.DistanzaDalBordo(anello.Esterno, centro), 1e-3f,
                "lo spessore delle mura è a grandezza vera");
            Assert.AreEqual(Lato / 2 + config.SpessoreCinta + config.DistanzaFossato * 0.5f,
                Facciate.DistanzaDalBordo(anello.FossatoDentro, centro), 1e-3f);
        }

        [Test]
        public void Traccia_SemplificaIPuntiQuasiAllineatiEGiraInSensoAntiorario()
        {
            var fitto = new List<Vector2>();
            for (var i = 0; i < 10; i++) fitto.Add(new Vector2(i * 10f, (i % 2) * 0.5f));
            fitto.AddRange(new Vector2[] { new(Lato, 0), new(Lato, Lato), new(0, Lato) });
            fitto.Reverse();
            var anello = CerchiaMura.Traccia(fitto, config, 1f);
            Assert.AreEqual(4, anello.Interno.Count);
            Assert.Greater(Geometria2D.AreaConSegno(anello.Interno), 0f);
            Assert.Greater(Geometria2D.AreaConSegno(anello.Barriera), 0f);
        }

        [Test]
        public void Traccia_UnaTaccaStrettaVersoLaCittaSiTogliePerAllargare()
        {
            var tacca = new List<Vector2> { new(0, 0), new(49, 0), new(50, 5), new(51, 0), new(Lato, 0), new(Lato, Lato), new(0, Lato) };
            var anello = CerchiaMura.Traccia(tacca, config, 1f);
            Assert.IsFalse(anello.Interno.Contains(new Vector2(50, 5)));
            Assert.IsTrue(Facciate.Semplice(anello.Barriera));
            Assert.AreEqual(anello.Interno.Count, anello.Barriera.Count, "tutti gli anelli hanno gli stessi vertici");
        }

        [Test]
        public void Traccia_RiempieLeRientranzePocoProfonde()
        {
            var grande = new List<Vector2> { new(0, 0), new(80, 0), new(100, 8), new(120, 0), new(200, 0), new(200, 200), new(0, 200) };
            var anello = CerchiaMura.Traccia(grande, config, 1f);
            Assert.IsFalse(anello.Interno.Contains(new Vector2(100, 8)), "le mura passano fuori dalla rientranza");
        }

        [Test]
        public void Traccia_TieneLeRientranzeProfonde()
        {
            var grande = new List<Vector2> { new(0, 0), new(150, 0), new(200, 150), new(250, 0), new(400, 0), new(400, 400), new(0, 400) };
            var anello = CerchiaMura.Traccia(grande, config, 1f);
            Assert.IsTrue(anello.Interno.Contains(new Vector2(200, 150)));
        }

        [Test]
        public void Ascissa_ProiettaSulLatoPiuVicinoConLaNormaleFuori()
        {
            var quadrato = Quadrato(Lato);
            var s = CerchiaMura.Ascissa(quadrato, new Vector2(30, -4), out var piede, out var fuori);
            Assert.AreEqual(30f, s, 1e-3f);
            Assert.That(Vector2.Distance(new Vector2(30, 0), piede), Is.LessThan(1e-3f));
            Assert.That(Vector2.Distance(Vector2.down, fuori), Is.LessThan(1e-4f));
            s = CerchiaMura.Ascissa(quadrato, new Vector2(103, 60), out _, out fuori);
            Assert.AreEqual(160f, s, 1e-3f);
            Assert.That(Vector2.Distance(Vector2.right, fuori), Is.LessThan(1e-4f));
        }

        [Test]
        public void PuntoA_GiraAttornoAllAnello()
        {
            var quadrato = Quadrato(Lato);
            Assert.That(Vector2.Distance(new Vector2(Lato, 20), CerchiaMura.PuntoA(quadrato, 120f, out var d)), Is.LessThan(1e-3f));
            Assert.That(Vector2.Distance(Vector2.up, d), Is.LessThan(1e-4f));
            Assert.That(Vector2.Distance(new Vector2(0, 10), CerchiaMura.PuntoA(quadrato, -10f, out _)), Is.LessThan(1e-3f));
            Assert.That(Vector2.Distance(new Vector2(10, 0), CerchiaMura.PuntoA(quadrato, 410f, out _)), Is.LessThan(1e-3f));
            Assert.AreEqual(400f, CerchiaMura.Perimetro(quadrato), 1e-3f);
        }

        [Test]
        public void Cortine_SiInterromponoAiVarchi()
        {
            var cortine = CerchiaMura.Cortine(Quadrato(Lato), new List<(float, float)> { (50f, 5f), (250f, 5f) });
            Assert.AreEqual(2, cortine.Count);
            var lunghezza = cortine.SelectMany(c => c.Tratti).Sum(t => Vector2.Distance(t.A, t.B));
            Assert.AreEqual(400f - 20f, lunghezza, 1e-2f);
            var porte = new[] { new Vector2(50, 0), new Vector2(Lato, Lato) - new Vector2(50, 0) };
            foreach (var tratto in cortine.SelectMany(c => c.Tratti))
            foreach (var porta in porte)
            {
                Geometria2D.Proiezione(tratto.A, tratto.B, porta, out var distanza);
                Assert.GreaterOrEqual(distanza, 5f - 1e-3f, "nessun tratto passa nel varco");
            }
            Assert.AreEqual(55f, cortine[0].Da, 1e-3f);
            Assert.AreEqual(245f, cortine[0].A, 1e-3f);
        }

        [Test]
        public void Cortine_UnVarcoACavalloDellInizio()
        {
            var cortine = CerchiaMura.Cortine(Quadrato(Lato), new List<(float, float)> { (2f, 5f) });
            Assert.AreEqual(1, cortine.Count);
            var tratti = cortine[0].Tratti;
            Assert.That(Vector2.Distance(new Vector2(7, 0), tratti[0].A), Is.LessThan(1e-3f));
            Assert.That(Vector2.Distance(new Vector2(0, 3), tratti[^1].B), Is.LessThan(1e-3f));
            Assert.AreEqual(4, tratti.Count, "i quattro lati, il primo e l'ultimo accorciati dal varco");
        }

        [Test]
        public void Cortine_SenzaVarchiFannoUnAnelloIntero()
        {
            var cortine = CerchiaMura.Cortine(Quadrato(Lato), new List<(float, float)>());
            Assert.AreEqual(1, cortine.Count);
            Assert.AreEqual(4, cortine[0].Tratti.Count);
        }

        [Test]
        public void Merli_APassoFissoESimmetrici()
        {
            var merli = CerchiaMura.Merli(10f, 1.7f, 0.9f);
            Assert.AreEqual(6, merli.Count);
            Assert.AreEqual(10f, merli[0] + merli[^1], 1e-4f);
            Assert.AreEqual(1.7f, merli[1] - merli[0], 1e-4f);
            CollectionAssert.IsEmpty(CerchiaMura.Merli(0.5f, 1.7f, 0.9f));
        }

        [Test]
        public void Ascisse_CentrateELontaneDaiCapi()
        {
            var ascisse = CerchiaMura.Ascisse(100f, 400f, 100f, 20f);
            Assert.AreEqual(3, ascisse.Count);
            Assert.AreEqual(250f, ascisse[1], 1e-3f);
            Assert.That(ascisse, Is.All.InRange(120f, 380f));
            CollectionAssert.IsEmpty(CerchiaMura.Ascisse(0f, 30f, 100f, 20f));
            Assert.AreEqual(1, CerchiaMura.Ascisse(0f, 60f, 100f, 20f).Count, "un tratto corto ne ha uno solo, nel mezzo");
        }

        [Test]
        public void Fossato_TrattiLungoLaMezzeria()
        {
            var anello = CerchiaMura.Traccia(Quadrato(Lato), config, 1f);
            var fossato = CerchiaMura.Fossato(anello);
            Assert.AreEqual(4, fossato.Count);
            var mezzo = Lato / 2 + config.SpessoreCinta + config.DistanzaFossato + config.LarghezzaFossato / 2;
            var centro = new Vector2(Lato / 2, Lato / 2);
            foreach (var tratto in fossato)
            {
                Geometria2D.Proiezione(tratto.A, tratto.B, centro, out var distanza);
                Assert.AreEqual(mezzo, distanza, 1e-2f);
                Assert.AreEqual(config.LarghezzaFossato, tratto.Larghezza, 1e-4f);
            }
        }
    }
}
