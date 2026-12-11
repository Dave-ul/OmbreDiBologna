using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I segni dei luoghi del taccuino sulla pianta: uno solo per luogo, solo per quelli scoperti, nel posto del suo primo
    /// riferimento. I luoghi non ancora visitati non hanno segno.
    /// </summary>
    public class SegniTaccuinoTest
    {
        static readonly PostoLettura[] Posti =
        {
            new("piazza-maggiore", new Vector2(0f, 0f)),
            new("piazza-maggiore", new Vector2(20f, 0f)),
            new("due-torri", new Vector2(200f, 0f)),
        };

        [Test]
        public void Segni_SoloScoperti_UnoSoloPerLuogo()
        {
            var segni = SegniTaccuino.DaMostrare(Posti, id => id == "piazza-maggiore");

            Assert.AreEqual(1, segni.Count);
            Assert.AreEqual(new Vector2(0f, 0f), segni[0], "il segno sta sul primo riferimento, non sul secondo");
        }

        [Test]
        public void Segni_NessunScoperto_NessunSegno()
        {
            Assert.IsEmpty(SegniTaccuino.DaMostrare(Posti, _ => false));
        }

        [Test]
        public void Segni_TuttiScoperti_UnSegnoPerLuogoNellOrdineDeiPosti()
        {
            var segni = SegniTaccuino.DaMostrare(Posti, _ => true);

            Assert.AreEqual(2, segni.Count);
            Assert.AreEqual(new Vector2(0f, 0f), segni[0]);
            Assert.AreEqual(new Vector2(200f, 0f), segni[1]);
        }

        [Test]
        public void Segni_SenzaPosti_Vuoto()
        {
            Assert.IsEmpty(SegniTaccuino.DaMostrare(null, _ => true));
        }
    }
}
