using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class SartoriaFiguraTest
    {
        ConfigFigure config;

        [SetUp] public void Prepara() => config = ConfigFigure.Predefinita();
        [TearDown] public void Pulisci() => Object.DestroyImmediate(config);

        /// <summary>Un manichino di cilindri con le misure di prova: testa, collo, busto, braccia e gambe.</summary>
        static SagomaCorpo Manichino(MisureFigura m)
        {
            var punti = new List<(Vector3, ParteCorpo)>();
            void Cilindro(ParteCorpo parte, Vector2 centro, float basso, float alto, float raggio)
            {
                for (var y = basso; y <= alto + 0.001f; y += 0.01f)
                for (var i = 0; i < 16; i++)
                {
                    var a = i * Mathf.PI / 8f;
                    punti.Add((new Vector3(centro.x + Mathf.Sin(a) * raggio, y, centro.y + Mathf.Cos(a) * raggio), parte));
                }
            }
            Cilindro(ParteCorpo.Testa, Vector2.zero, m.YCollo + 0.06f, m.AltezzaTesta, 0.09f);
            Cilindro(ParteCorpo.Collo, Vector2.zero, m.YCollo - 0.02f, m.YCollo + 0.1f, 0.05f);
            Cilindro(ParteCorpo.Tronco, Vector2.zero, m.YBacino - 0.1f, m.YSpalle + 0.05f, 0.15f);
            foreach (var lato in new[] { -1f, 1f })
            {
                Cilindro(ParteCorpo.BraccioAlto, new Vector2(lato * 0.2f, 0f), m.YGomito, m.YSpalle + 0.03f, 0.045f);
                Cilindro(ParteCorpo.Avambraccio, new Vector2(lato * 0.21f, 0f), m.YPolso - 0.18f, m.YGomito, 0.035f);
                Cilindro(ParteCorpo.Gambe, new Vector2(lato * 0.09f, 0f), 0f, m.YBacino - 0.05f, 0.06f);
            }
            return new SagomaCorpo(punti);
        }

        static IEnumerable<RuoloFigura> Ruoli() => System.Enum.GetValues(typeof(RuoloFigura)).Cast<RuoloFigura>();

        [Test]
        public void SagomaDaIlRaggioDelCilindro()
        {
            var m = MisureFigura.DiProva();
            var sagoma = Manichino(m);
            for (var gradi = 0; gradi < 360; gradi += 30)
                Assert.AreEqual(0.15f, sagoma.Raggio(ParteCorpo.Tronco, Vector2.zero, m.YPetto, 0.02f, gradi * Mathf.Deg2Rad), 0.004f);
        }

        [Test]
        public void SagomaVuotaDaZero() =>
            Assert.AreEqual(0f, new SagomaCorpo(new List<(Vector3, ParteCorpo)>()).Raggio(ParteCorpo.Testa, Vector2.zero, 1f, 0.1f, 0f));

        [Test]
        public void GrigliaChiusaGuardaFuori()
        {
            var p = new Vector3[2, 8];
            for (var r = 0; r < 2; r++)
            for (var c = 0; c < 8; c++) p[r, c] = SuperficieFigura.Punto(Vector2.zero, 1f, 1f - r, c * Mathf.PI / 4f);
            var d = new DatiCapo();
            StoffaFigura.Griglia(d, p, (_, _) => 1f, (_, _) => ZonaFigura.Veste, _ => new[] { new PesoOsso("pelvis", 1f) }, true);
            Assert.AreEqual(16 * 3, d.Triangoli.Count);
            for (var t = 0; t < d.Triangoli.Count; t += 3)
            {
                var (a, b, c) = (d.Vertici[d.Triangoli[t]].Posizione, d.Vertici[d.Triangoli[t + 1]].Posizione, d.Vertici[d.Triangoli[t + 2]].Posizione);
                var fuori = (a + b + c) / 3f;
                fuori.y = 0f;
                Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), fuori), 0f);
            }
        }

        [TestCaseSource(nameof(Ruoli))]
        public void OgniRuoloSiCuceNeiTetti(RuoloFigura ruolo)
        {
            var m = MisureFigura.DiProva();
            var descrizione = SceltaFigura.Di(ruolo, 1, config);
            var sagoma = Manichino(m);
            var fini = SartoriaFigura.Cuci(descrizione, m, sagoma, true, out var veste);
            var radi = SartoriaFigura.Cuci(descrizione, m, sagoma, false, out _);
            Assert.Less(fini.Triangoli.Count / 3, config.TriangoliLod0 - 800, "resta spazio per viso e mani");
            Assert.LessOrEqual(radi.Triangoli.Count / 3, config.TriangoliLod1);
            Assert.LessOrEqual(SagomaLontana.Genera(descrizione, m, sagoma, veste).Triangoli.Count / 3, config.TriangoliLod2);
            foreach (var v in fini.Vertici.Concat(radi.Vertici))
            {
                Assert.IsTrue(float.IsFinite(v.Posizione.x + v.Posizione.y + v.Posizione.z), "posizione");
                Assert.AreEqual(1f, v.Normale.magnitude, 0.01f, "normale");
                Assert.AreEqual(1f, v.Pesi.Sum(p => p.Peso), 0.01f, "pesi");
            }
        }

        [Test]
        public void StessaDescrizioneStessaVeste()
        {
            var m = MisureFigura.DiProva();
            var descrizione = SceltaFigura.Di(RuoloFigura.Nerina, 0, config);
            var prima = SartoriaFigura.Cuci(descrizione, m, Manichino(m), true, out _);
            var dopo = SartoriaFigura.Cuci(descrizione, m, Manichino(m), true, out _);
            CollectionAssert.AreEqual(prima.Vertici.Select(v => v.Posizione), dopo.Vertici.Select(v => v.Posizione));
            CollectionAssert.AreEqual(prima.Triangoli, dopo.Triangoli);
        }

        [Test]
        public void LaVesteCopreIlBusto()
        {
            var m = MisureFigura.DiProva();
            SartoriaFigura.Cuci(SceltaFigura.Di(RuoloFigura.Papa, 0, config), m, Manichino(m), true, out var veste);
            Assert.IsTrue(veste.Copre(new Vector3(0.15f, m.YPetto, 0f), 0f));
            Assert.IsFalse(veste.Copre(new Vector3(0.6f, m.YPetto, 0f), 0f));
        }

        [Test]
        public void SellaStaSulDorsoEGuardaFuori()
        {
            var tronco = new List<Vector3>();
            for (var z = -0.9f; z <= 0.9f; z += 0.05f)
            for (var i = 0; i < 24; i++) tronco.Add(new Vector3(Mathf.Sin(i * Mathf.PI / 12f) * 0.3f, 1.2f + Mathf.Cos(i * Mathf.PI / 12f) * 0.35f, z));
            var sella = new SellaCavallo(tronco);
            Assert.AreEqual(1.55f, sella.Seduta(0f).y, 0.1f);
            var d = sella.Cuci(0f, new Vector3(0.07f, 1.9f, 1.4f), true);
            Assert.Less(d.Triangoli.Count / 3, 400);
            var gualdrappa = d.Vertici.Where(v => v.Zona == ZonaFigura.Mantello).ToArray();
            Assert.IsNotEmpty(gualdrappa);
            Assert.IsTrue(gualdrappa.All(v => new Vector2(v.Posizione.x / 0.3f, (v.Posizione.y - 1.2f) / 0.35f).magnitude > 0.99f), "la gualdrappa sta fuori dal corpo");
            var primo = (d.Vertici[d.Triangoli[0]].Posizione, d.Vertici[d.Triangoli[1]].Posizione, d.Vertici[d.Triangoli[2]].Posizione);
            var fuori = (primo.Item1 + primo.Item2 + primo.Item3) / 3f - new Vector3(0f, 1.2f, 0f);
            fuori.z = 0f;
            Assert.Greater(Vector3.Dot(Vector3.Cross(primo.Item2 - primo.Item1, primo.Item3 - primo.Item1), fuori), 0f);
        }
    }
}
