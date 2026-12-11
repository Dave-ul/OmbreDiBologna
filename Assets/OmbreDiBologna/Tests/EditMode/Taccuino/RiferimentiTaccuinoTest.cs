using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I riferimenti di una scheda diventano i posti in pianta del taccuino: un posto per ogni nome trovato, e i nomi che
    /// nessuno conosce si riportano al builder invece di sparire in silenzio.
    /// </summary>
    public class RiferimentiTaccuinoTest
    {
        static SchedaLuogo Scheda(string id, params string[] riferimenti) => new()
        {
            Id = id,
            Nome = id,
            Riferimenti = new List<string>(riferimenti),
            RaggioScoperta = 10f,
        };

        static Dictionary<string, Vector2> Posti() => new()
        {
            ["Piazza Maggiore"] = new Vector2(0f, 0f),
            ["Palazzo comunale"] = new Vector2(10f, 2f),
            ["Porta Maggiore"] = new Vector2(300f, 0f),
        };

        [Test]
        public void Risolvi_UnPostoPerRiferimento()
        {
            var schede = new[] { Scheda("piazza-maggiore", "Piazza Maggiore", "Palazzo comunale") };

            var posti = RiferimentiTaccuino.Risolvi(schede, Posti(), out var mancanti);

            Assert.AreEqual(2, posti.Count);
            Assert.AreEqual("piazza-maggiore", posti[0].Id);
            Assert.AreEqual(new Vector2(0f, 0f), posti[0].Centro);
            Assert.AreEqual(new Vector2(10f, 2f), posti[1].Centro);
            Assert.IsEmpty(mancanti, "tutti i riferimenti si trovano");
        }

        [Test]
        public void Risolvi_RiferimentoIgnoto_LoRiporta()
        {
            var schede = new[] { Scheda("mura", "Porta Maggiore", "Torre che non c'è") };

            var posti = RiferimentiTaccuino.Risolvi(schede, Posti(), out var mancanti);

            Assert.AreEqual(1, posti.Count);
            CollectionAssert.AreEqual(new[] { "mura: Torre che non c'è" }, mancanti);
        }

        [Test]
        public void Risolvi_PiuSchede_OgniPostoRestaConLaSuaScheda()
        {
            var schede = new[]
            {
                Scheda("piazza-maggiore", "Piazza Maggiore"),
                Scheda("mura", "Porta Maggiore"),
            };

            var posti = RiferimentiTaccuino.Risolvi(schede, Posti(), out var mancanti);

            Assert.AreEqual(2, posti.Count);
            Assert.AreEqual("piazza-maggiore", posti[0].Id);
            Assert.AreEqual("mura", posti[1].Id);
            Assert.IsEmpty(mancanti);
        }

        [Test]
        public void Risolvi_SenzaPosti_TuttiMancanti()
        {
            var schede = new[] { Scheda("piazza-maggiore", "Piazza Maggiore") };

            var posti = RiferimentiTaccuino.Risolvi(schede, null, out var mancanti);

            Assert.IsEmpty(posti);
            CollectionAssert.AreEqual(new[] { "piazza-maggiore: Piazza Maggiore" }, mancanti);
        }
    }
}
