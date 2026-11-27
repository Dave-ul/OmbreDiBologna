using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Una città finta di 200 x 200 m: viali attorno, griglia di strade ogni 50 m, una piazza e un canale.</summary>
    public class PiantaStoricaTest
    {
        const float Lato = 200f;
        const float Passo = 50f;
        const string Intestazione = "azione\tnome\tvalore\tfonte\tnota\n";

        ConfigPianta config;
        ProiezioneLocale reale;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigPianta>();
            config.Scala = 1f;
            config.AreaMinimaIsolato = 10f;
            reale = new ProiezioneLocale(config.Origine, 1f);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        ElementoPianta Elemento(TipoElemento tipo, string nome, string classe, params Vector2[] metri)
        {
            var e = new ElementoPianta { Tipo = tipo, Nome = nome, Classe = classe, Osm = "way/" + nome };
            e.Tratti.Add(metri.Select(reale.InGeo).ToList());
            e.Poligono = tipo == TipoElemento.Piazza;
            return e;
        }

        List<ElementoPianta> Citta()
        {
            var meta = Lato / 2f;
            var elementi = new List<ElementoPianta>
            {
                Elemento(TipoElemento.Strada, "Viale Nord", "primary", new(-meta - 10, meta), new(meta + 10, meta)),
                Elemento(TipoElemento.Strada, "Viale Sud", "primary", new(-meta - 10, -meta), new(meta + 10, -meta)),
                Elemento(TipoElemento.Strada, "Viale Est", "primary", new(meta, -meta - 10), new(meta, meta + 10)),
                Elemento(TipoElemento.Strada, "Viale Ovest", "primary", new(-meta, -meta - 10), new(-meta, meta + 10)),
                Elemento(TipoElemento.Piazza, "Piazza Grande", "pedestrian", new(0, 0), new(50, 0), new(50, 50), new(0, 50), new(0, 0)),
                Elemento(TipoElemento.Canale, "Canale di Reno", "canal", new(-150, -25), new(150, -25)),
                Elemento(TipoElemento.Strada, "Via Nuova", "residential", new(-meta, 25), new(meta, 25)),
                Elemento(TipoElemento.Strada, "Via Stretta", "residential", new(-25, -meta - 30), new(-25, meta + 30)),
            };
            elementi.Single(e => e.Nome == "Canale di Reno").Coperto = true;
            for (var x = -meta + Passo; x < meta; x += Passo)
            {
                elementi.Add(Elemento(TipoElemento.Strada, $"Via X{x}", "residential", new(x, -meta - 30), new(x, meta + 30)));
                elementi.Add(Elemento(TipoElemento.Strada, $"Via Y{x}", "residential", new(-meta - 30, x), new(meta + 30, x)));
            }
            return elementi;
        }

        PiantaStorica Costruisci(string righe) =>
            PiantaStorica.Costruisci(Citta(), LettoreCorrezioni.Leggi(Intestazione + righe), config);

        const string Correzioni =
            "mura\tViale Nord|Viale Sud|Viale Est|Viale Ovest\t\tF\t\n" +
            "togli\tVia Nuova|Via Stretta\t\tF\t\n" +
            "stringi\tVia X0\t3\tF\t\n" +
            "scopri\tCanale di Reno\t\tF\t\n";

        [Test]
        public void CanaliFuori_IPezziScopertiOltreLeMura()
        {
            var pianta = Costruisci(Correzioni);
            Assert.AreEqual(2, pianta.CanaliFuori.Count);
            Assert.IsTrue(pianta.CanaliFuori.All(c => !c.Coperto && c.Nome == "Canale di Reno"));
            Assert.That(pianta.CanaliFuori.Select(c => Vector2.Distance(c.Punti[0], c.Punti[^1])), Is.All.EqualTo(50f).Within(0.5f));
            Assert.That(pianta.Canali.Select(c => Vector2.Distance(c.Punti[0], c.Punti[^1])).Sum(), Is.EqualTo(Lato).Within(0.5f));
        }

        [Test]
        public void Porte_TengonoLaSagomaEIlBaricentro()
        {
            var elementi = Citta();
            elementi.Add(Elemento(TipoElemento.Porta, "Torresotto", "city_gate", new(10, 10), new(16, 10), new(16, 18), new(10, 18), new(10, 10)));
            elementi[^1].Poligono = true;
            var pianta = PiantaStorica.Costruisci(elementi, LettoreCorrezioni.Leggi(Intestazione + Correzioni), config);
            var porta = pianta.Porte.Single();
            Assert.AreEqual(4, porta.Sagoma.Count);
            Assert.That(Vector2.Distance(new Vector2(13, 14), porta.Punti[0]), Is.LessThan(0.05f));
            Assert.AreEqual(48f, Geometria2D.Area(porta.Sagoma), 0.5f);
        }

        [Test]
        public void Confine_SulTracciatoDeiViali()
        {
            var pianta = Costruisci(Correzioni);
            Assert.AreEqual(Lato * Lato, Geometria2D.Area(pianta.Confine), Lato * Lato * 0.02f);
        }

        [Test]
        public void Isolati_TraLeStradeDentroLeMura_SenzaLaPiazza()
        {
            var pianta = Costruisci(Correzioni);
            Assert.AreEqual(15, pianta.Isolati.Count);
            Assert.That(pianta.Isolati.Select(i => Geometria2D.Area(i.Contorno)), Is.All.EqualTo(Passo * Passo).Within(60f));
            Assert.AreEqual(1, pianta.FaccePiazza.Count);
        }

        [Test]
        public void PiazzaCheToccaLeStrade_DivideLIsolato()
        {
            var elementi = Citta();
            elementi.Add(Elemento(TipoElemento.Piazza, "Piazza Bassa", "pedestrian",
                new(0, -50), new(50, -50), new(50, -20), new(0, -20), new(0, -50)));
            var pianta = PiantaStorica.Costruisci(elementi, LettoreCorrezioni.Leggi(Intestazione + Correzioni), config);
            Assert.AreEqual(15, pianta.Isolati.Count);
            Assert.AreEqual(2, pianta.FaccePiazza.Count);
            Assert.That(pianta.Isolati.Select(i => Geometria2D.Area(i.Contorno)), Has.Some.EqualTo(50f * 20f).Within(1f));
        }

        [Test]
        public void PiazzaStaccataDalleStrade_EUnBucoNellIsolato()
        {
            var elementi = Citta();
            elementi.Add(Elemento(TipoElemento.Piazza, "Sagrato", "pedestrian",
                new(-40, -40), new(-30, -40), new(-30, -30), new(-40, -30), new(-40, -40)));
            var pianta = PiantaStorica.Costruisci(elementi, LettoreCorrezioni.Leggi(Intestazione + Correzioni), config);
            Assert.AreEqual(15, pianta.Isolati.Count);
            var conBuco = pianta.Isolati.Single(i => i.Buchi.Count > 0);
            Assert.AreEqual(100f, Geometria2D.Area(conBuco.Buchi.Single()), 1f);
        }

        [Test]
        public void StradeTolte_NonDividonoGliIsolati()
        {
            var conStrade = Costruisci(Correzioni.Replace("togli\tVia Nuova|Via Stretta\t\tF\t\n", ""));
            Assert.Greater(conStrade.Isolati.Count, 15);
        }

        [Test]
        public void Strade_RitagliateConLaLarghezzaGiusta()
        {
            var pianta = Costruisci(Correzioni);
            Assert.IsFalse(pianta.Strade.Any(s => s.Nome.StartsWith("Viale")));
            Assert.That(pianta.Strade.SelectMany(s => s.Punti).Select(p => Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))),
                Is.All.LessThanOrEqualTo(Lato / 2f + 1f));
            Assert.AreEqual(3f, pianta.Strade.First(s => s.Nome == "Via X0").Larghezza);
            Assert.AreEqual(config.LarghezzaDi("residential"), pianta.Strade.First(s => s.Nome == "Via X50").Larghezza);
        }

        [Test]
        public void Canali_ScopertiDallaCorrezione()
        {
            var canale = Costruisci(Correzioni).Canali.Single();
            Assert.IsFalse(canale.Coperto);
        }

        [Test]
        public void Scala_RiduceTutto()
        {
            var intera = Costruisci(Correzioni);
            config.Scala = 0.5f;
            var mezza = Costruisci(Correzioni);
            Assert.AreEqual(intera.Isolati.Count, mezza.Isolati.Count);
            Assert.AreEqual(Geometria2D.Area(intera.Confine) / 4f, Geometria2D.Area(mezza.Confine), Lato * Lato * 0.01f);
            Assert.AreEqual(1.5f, mezza.Strade.First(s => s.Nome == "Via X0").Larghezza, 1e-4f);
        }

        [Test]
        public void SenzaMura_Errore()
        {
            Assert.Throws<System.InvalidOperationException>(() => Costruisci("togli\tVia Nuova\t\tF\t\n"));
        }

        [Test]
        public void CorrezioniInutili_Riportate()
        {
            var pianta = Costruisci(Correzioni + "togli\tVia Inesistente\t\tF\t\n");
            Assert.AreEqual("Via Inesistente", pianta.CorrezioniInutili.Single().Nome);
        }
    }
}
