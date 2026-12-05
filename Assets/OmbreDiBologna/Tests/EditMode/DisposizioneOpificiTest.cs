using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Mulini e tintorie lungo 300 m dritti di Moline con una volta a metà, e un altro canale senza opifici.</summary>
    public class DisposizioneOpificiTest
    {
        const float Larghezza = 2.5f;
        ConfigCanali config;
        ReteCanali rete;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigCanali>();
            config.PassoOpifici = 45f;
            rete = new ReteCanali();
            Pezzo(config.CanaleOpifici, new Vector2(0, 0), new Vector2(300, 0));
            Pezzo("Canale di Reno", new Vector2(0, 100), new Vector2(300, 100));
            rete.Volte.Add(new VoltaCanale
            {
                Canale = config.CanaleOpifici, Strada = "Via di Mezzo", Centro = new Vector2(150, 0), Lungo = Vector2.right,
                Lunghezza = 7f, Larghezza = Larghezza + 2f * config.SpessoreSponda,
            });
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        void Pezzo(string nome, Vector2 a, Vector2 b)
        {
            rete.Pezzi.Add(new PezzoCanale { Nome = nome, Punti = { a, b }, Larghezza = Larghezza });
            rete.Tratti.Add(new TrattoCanale { Nome = nome, A = a, B = b, Larghezza = Larghezza });
        }

        [Test]
        public void Disponi_APassoFissoAlternatiLontanoDaVoltaECapi()
        {
            var opifici = DisposizioneOpifici.Disponi(rete, config);
            Assert.AreEqual(3, opifici.Mulini.Count);
            Assert.AreEqual(2, opifici.Tintorie.Count);
            var centri = opifici.Mulini.Select(m => m.Centro.x).Concat(opifici.Tintorie.Select(t => t.Centro.x)).OrderBy(x => x).ToList();
            CollectionAssert.AreEqual(new[] { 22.5f, 67.5f, 112.5f, 202.5f, 247.5f }, centri);
            Assert.IsTrue(opifici.Mulini.All(m => Mathf.Abs(m.Centro.y) < 1e-3f), "solo lungo le Moline");
        }

        [Test]
        public void Mulino_ACavalloDelCanale()
        {
            var mulino = DisposizioneOpifici.Disponi(rete, config).Mulini[0];
            Assert.AreEqual(Larghezza + 2f * (config.SpessoreSponda + config.SbalzoMulino), mulino.Larghezza, 1e-4f);
            Assert.AreEqual(config.LunghezzaMulino, mulino.Lunghezza, 1e-4f);
            Assert.AreEqual(Larghezza, mulino.LarghezzaCanale, 1e-4f);
            Assert.AreEqual(mulino.Lunghezza * mulino.Larghezza, Geometria2D.Area(mulino.Impronta), 1e-2f);
            Assert.AreEqual(1f, Mathf.Abs(mulino.Lungo.x), 1e-4f);
        }

        [Test]
        public void Tintoria_SullaSpondaConLeVascheFuoriDalCanale()
        {
            var tintorie = DisposizioneOpifici.Disponi(rete, config).Tintorie;
            Assert.AreEqual(-Mathf.Sign(tintorie[0].Lato.y), Mathf.Sign(tintorie[1].Lato.y), "una per lato");
            var asse = (A: new Vector2(0, 0), B: new Vector2(300, 0));
            foreach (var tintoria in tintorie)
            {
                Assert.AreEqual(2, tintoria.Vasche.Count);
                Assert.AreEqual(config.LunghezzaTintoria * config.ProfonditaTintoria, Geometria2D.Area(tintoria.Impronta), 1e-2f);
                foreach (var punto in tintoria.Impronta.Concat(tintoria.Vasche.SelectMany(v => v)).Concat(tintoria.Casotto))
                {
                    Geometria2D.Proiezione(asse.A, asse.B, punto, out var distanza);
                    Assert.GreaterOrEqual(distanza, Larghezza / 2f + config.SpessoreSponda - 1e-3f);
                }
                foreach (var vasca in tintoria.Vasche)
                {
                    Assert.AreEqual(config.Vasca.x * config.Vasca.y, Geometria2D.Area(vasca), 1e-2f);
                    Assert.IsTrue(vasca.All(p => Geometria2D.Contiene(tintoria.Impronta, Vector2.Lerp(Geometria2D.Baricentro(vasca), p, 0.99f))));
                    Assert.IsFalse(Facciate.SiSovrappongono(vasca, tintoria.Casotto));
                }
                Assert.IsFalse(Facciate.SiSovrappongono(tintoria.Vasche[0], tintoria.Vasche[1]));
            }
        }

        [Test]
        public void Tintoria_NonFinisceNellAcquaDiUnAltroCanale()
        {
            rete.Pezzi[1].Punti = new List<Vector2> { new(0, 5), new(300, 5) };
            rete.Tratti[1].A = new Vector2(0, 5);
            rete.Tratti[1].B = new Vector2(300, 5);
            var tintorie = DisposizioneOpifici.Disponi(rete, config).Tintorie;
            Assert.IsTrue(tintorie.All(t => t.Lato.y < 0f), "verso il Reno, a 5 m, non c'è posto");
        }
    }
}
