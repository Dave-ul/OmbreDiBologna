using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Canali in una città quadrata di 200 m in scala 1: il Reno entra da ovest e diventa le Moline, il Navile esce a est e
    /// continua oltre le mura; una strada passa sopra le Moline e una corre lungo il Reno.
    /// </summary>
    public class CostruzioneCanaliTest
    {
        const float Lato = 200f;
        ConfigCanali config;
        PiantaStorica pianta;
        static readonly List<Vector2> Limite = new() { new(-20, -20), new(220, -20), new(220, 220), new(-20, 220) };

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigCanali>();
            pianta = new PiantaStorica { Confine = new List<Vector2> { new(0, 0), new(Lato, 0), new(Lato, Lato), new(0, Lato) } };
            Canale(pianta.Canali, "Canale di Reno", false, new(0, 100), new(100, 100));
            Canale(pianta.Canali, "Canale delle Moline", false, new(100, 100), new(100, 180));
            Canale(pianta.Canali, "Canale Cavaticcio", true, new(100, 100), new(160, 100));
            Canale(pianta.Canali, "Navile", false, new(150, 50), new(200, 50));
            Canale(pianta.CanaliFuori, "Navile", false, new(200, 50), new(260, 50));
            Canale(pianta.CanaliFuori, "Canale di Savena", false, new(-30, 20), new(0, 20));
            pianta.Strade.Add(new TracciatoPianta { Nome = "Via Ponte", Larghezza = 6f, Punti = { new(60, 150), new(140, 150) } });
            pianta.Strade.Add(new TracciatoPianta { Nome = "Riva di Reno", Larghezza = 6f, Punti = { new(10, 104), new(90, 96) } });
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static void Canale(List<TracciatoPianta> lista, string nome, bool coperto, params Vector2[] punti) =>
            lista.Add(new TracciatoPianta { Nome = nome, Coperto = coperto, Punti = punti.ToList() });

        ReteCanali Rete(float scala = 1f) => CostruzioneCanali.Costruisci(pianta, Limite, config, scala);

        static bool Vicino(Vector2 a, Vector2 b) => Vector2.Distance(a, b) < 1e-2f;

        [Test]
        public void Pezzi_SoloScopertiEFuoriSoloQuelliOltreLeMura()
        {
            var rete = Rete();
            CollectionAssert.AreEquivalent(new[] { "Canale di Reno", "Canale delle Moline", "Navile", "Navile" }, rete.Pezzi.Select(p => p.Nome));
            var fuori = rete.Pezzi.Single(p => p.Fuori);
            Assert.IsTrue(Vicino(new Vector2(220, 50), fuori.Punti[^1]), "ritagliato sul limite");
            Assert.AreEqual(4, rete.Tratti.Count);
        }

        [Test]
        public void Tratti_LarghiComeInConfigurazionePerLaScala()
        {
            var rete = Rete(0.5f);
            Assert.AreEqual(config.LarghezzaDi("Canale di Reno") * 0.5f, rete.Tratti.First(t => t.Nome == "Canale di Reno").Larghezza, 1e-4f);
            Assert.AreEqual(config.LarghezzaDi("Navile") * 0.5f, rete.Pezzi.First(p => p.Nome == "Navile").Larghezza, 1e-4f);
        }

        [Test]
        public void Volta_DoveUnaStradaAttraversaIlCanale()
        {
            var rete = Rete();
            var volta = rete.Volte.Single();
            Assert.AreEqual("Via Ponte", volta.Strada);
            Assert.AreEqual("Canale delle Moline", volta.Canale);
            Assert.IsTrue(Vicino(new Vector2(100, 150), volta.Centro));
            Assert.AreEqual(1f, Mathf.Abs(volta.Lungo.y), 1e-4f);
            Assert.AreEqual(6f + 2f * config.MargineVolta, volta.Lunghezza, 1e-3f);
            Assert.AreEqual(config.LarghezzaDi("Canale delle Moline") + 2f * config.SpessoreSponda, volta.Larghezza, 1e-3f);
            Assert.AreEqual(volta.Lunghezza * volta.Larghezza, Geometria2D.Area(volta.Impronta), 1e-2f);
        }

        [Test]
        public void Volta_NonPerUnaStradaCheCorreLungoIlCanale() =>
            Assert.IsFalse(Rete().Volte.Any(v => v.Strada == "Riva di Reno"));

        [Test]
        public void Volta_ObliquaPiuLunga()
        {
            pianta.Strade[0].Punti = new List<Vector2> { new(60, 110), new(140, 190) };
            var volta = Rete().Volte.Single();
            Assert.AreEqual(6f * Mathf.Sqrt(2f) + 2f * config.MargineVolta, volta.Lunghezza, 1e-2f);
        }

        [Test]
        public void Capi_ChiusiDoveIlCanaleNonContinua()
        {
            var rete = Rete();
            Assert.AreEqual(4, rete.Capi.Count);
            var reno = rete.Capi.Single(c => Vicino(c.Punto, new Vector2(0, 100)));
            Assert.IsTrue(reno.SulleMura, "il Reno entra sotto le mura e fuori non c'è");
            Assert.IsTrue(Vicino(Vector2.left, reno.Verso));
            var moline = rete.Capi.Single(c => Vicino(c.Punto, new Vector2(100, 180)));
            Assert.IsFalse(moline.SulleMura);
            Assert.IsTrue(Vicino(Vector2.up, moline.Verso));
            Assert.IsFalse(rete.Capi.Any(c => Vicino(c.Punto, new Vector2(100, 100))), "il Reno continua nelle Moline");
            Assert.IsFalse(rete.Capi.Any(c => Vicino(c.Punto, new Vector2(200, 50))), "il Navile continua fuori");
        }

        [Test]
        public void Varchi_DoveICanaliPassanoSottoLeMura()
        {
            var varchi = Rete().Varchi;
            Assert.AreEqual(2, varchi.Count);
            Assert.IsTrue(varchi.Any(v => v.Nome == "Canale di Reno" && Vicino(v.Punto, new Vector2(0, 100))));
            Assert.IsTrue(varchi.Any(v => v.Nome == "Navile" && Vicino(v.Punto, new Vector2(200, 50))));
        }

        [Test]
        public void Sponde_NonAttraversanoLAcquaDiUnAltroCanale()
        {
            var tratti = new List<TrattoCanale>
            {
                new() { Nome = "Principale", A = new(0, 0), B = new(100, 0), Larghezza = 4f },
                new() { Nome = "Ramo", A = new(50, 0), B = new(50, 60), Larghezza = 4f },
            };
            const float passo = 0.25f;
            var sponde = CostruzioneCanali.Sponde(tratti, 1f, passo);
            Assert.AreEqual(5, sponde.Count, "il ramo apre un varco nella sponda nord del principale");
            foreach (var (a, b) in sponde)
            foreach (var tratto in tratti)
            for (var t = 0f; t <= 1f; t += 0.05f)
            {
                Geometria2D.Proiezione(tratto.A, tratto.B, Vector2.Lerp(a, b, t), out var distanza);
                Assert.GreaterOrEqual(distanza, tratto.Larghezza / 2f - passo, $"sponda {a}-{b} nell'acqua di {tratto.Nome}");
            }
            var sud = sponde.Single(s => s.A.y < 0f && s.B.y < 0f);
            Assert.AreEqual(-2.5f, sud.A.y, 1e-3f);
            Assert.AreEqual(101f, Vector2.Distance(sud.A, sud.B), 1e-2f, "allungata di mezza sponda per lato");
        }
    }
}
