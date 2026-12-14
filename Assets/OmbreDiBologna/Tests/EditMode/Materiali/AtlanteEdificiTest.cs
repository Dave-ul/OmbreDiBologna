using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class AtlanteEdificiTest
    {
        const float Tolleranza = 1e-5f;
        const float Margine = 0.004f;

        static readonly List<RiquadroAtlante> Riquadri = new()
        {
            new(AtlanteEdifici.FinestraArcoAcuto, new Rect(0f, 0.5f, 0.5f, 0.5f)),
            new(AtlanteEdifici.Portone, new Rect(0.5f, 0.5f, 0.5f, 0.5f)),
            new(AtlanteEdifici.Bifora, new Rect(0f, 0f, 0.5f, 0.5f)),
        };

        [Test]
        public void Riquadri_Dentro0e1_NonSovrapposti()
        {
            var atlante = new AtlanteEdifici(Riquadri, Margine);
            foreach (var r in atlante.Riquadri)
            {
                Assert.GreaterOrEqual(r.Area.xMin, 0f, r.Nome);
                Assert.GreaterOrEqual(r.Area.yMin, 0f, r.Nome);
                Assert.LessOrEqual(r.Area.xMax, 1f, r.Nome);
                Assert.LessOrEqual(r.Area.yMax, 1f, r.Nome);
            }
            for (var i = 0; i < atlante.Riquadri.Count; i++)
            for (var j = i + 1; j < atlante.Riquadri.Count; j++)
                Assert.IsFalse(atlante.Riquadri[i].Area.Overlaps(atlante.Riquadri[j].Area),
                    $"{atlante.Riquadri[i].Nome} e {atlante.Riquadri[j].Nome} si sovrappongono");
        }

        [Test]
        public void Mappa_EstremiDentroIlMargine()
        {
            var atlante = new AtlanteEdifici(Riquadri, Margine);
            var uv = new[] { Vector2.zero, Vector2.one, Vector2.right, Vector2.up };
            var mappati = atlante.Mappa(uv, AtlanteEdifici.Portone);
            Assert.AreEqual(0.5f + Margine, mappati[0].x, Tolleranza);
            Assert.AreEqual(0.5f + Margine, mappati[0].y, Tolleranza);
            Assert.AreEqual(1f - Margine, mappati[1].x, Tolleranza);
            Assert.AreEqual(1f - Margine, mappati[1].y, Tolleranza);
            Assert.AreEqual(1f - Margine, mappati[2].x, Tolleranza);
            Assert.AreEqual(0.5f + Margine, mappati[3].x, Tolleranza);
            Assert.AreEqual(1f - Margine, mappati[3].y, Tolleranza);
        }

        [Test]
        public void RiquadroSconosciuto_Eccezione()
        {
            var atlante = new AtlanteEdifici(Riquadri, Margine);
            Assert.Throws<ArgumentException>(() => atlante.Mappa(new[] { Vector2.zero }, "campanile"));
            Assert.AreEqual(3, atlante.Riquadri.Count);
        }
    }
}
