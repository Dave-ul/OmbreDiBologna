using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>La texture della nebbia ricavata dalla griglia di copertura: colore della carta con l'alfa della nebbia.</summary>
    public class TessituraNebbiaTest
    {
        const float Tolleranza = 1e-3f;

        static ProiezioneMappa Proiezione() => new(new Rect(-50f, -50f, 100f, 100f), 0f);

        [Test]
        public void Crea_TuttaCoperta_AlfaPienoEOpacitaRispettata()
        {
            var nebbia = new NebbiaMappa(Proiezione(), 20, 5f);
            var colore = new Color(0.91f, 0.86f, 0.75f);
            var pixel = TessituraNebbia.Crea(nebbia, 40, 40, colore, 0.8f);
            Assert.AreEqual(40 * 40, pixel.Length);
            var atteso = (Color32)colore;
            foreach (var p in pixel)
            {
                Assert.AreEqual(atteso.r, p.r);
                Assert.AreEqual(atteso.g, p.g);
                Assert.AreEqual(atteso.b, p.b);
                Assert.AreEqual(204, p.a, "0,8 di 255: la nebbia non è mai del tutto opaca");
            }
        }

        [Test]
        public void Crea_ScopertoTrasparenteECopertoOpaco()
        {
            var proiezione = Proiezione();
            var nebbia = new NebbiaMappa(proiezione, 20, 5f);
            nebbia.Rivela(Vector2.zero, 30f);
            var pixel = TessituraNebbia.Crea(nebbia, 40, 40, Color.white, 1f);
            Assert.AreEqual(0, Alfa(pixel, 40, new Vector2(0.5f, 0.5f)), "al centro, scoperto");
            Assert.Greater(Alfa(pixel, 40, new Vector2(0.02f, 0.02f)), 200, "all'angolo, coperto");
        }

        [Test]
        public void Crea_SenzaNebbia_TuttoTrasparente()
        {
            var nebbia = new NebbiaMappa(Proiezione(), 10, 2f);
            nebbia.Rivela(Vector2.zero, 500f);
            var pixel = TessituraNebbia.Crea(nebbia, 16, 16, Color.white, 1f);
            CollectionAssert.AreEqual(Enumerable.Repeat((byte)0, pixel.Length).ToArray(), pixel.Select(p => p.a).ToArray());
        }

        [Test]
        public void Crea_DimensioniSbagliate_Errore()
        {
            var nebbia = new NebbiaMappa(Proiezione(), 10, 2f);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => TessituraNebbia.Crea(nebbia, 0, 10, Color.white, 1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => TessituraNebbia.Crea(nebbia, 10, -1, Color.white, 1f));
        }

        static byte Alfa(Color32[] pixel, int lato, Vector2 uv)
        {
            var x = Mathf.Clamp(Mathf.FloorToInt(uv.x * lato), 0, lato - 1);
            var y = Mathf.Clamp(Mathf.FloorToInt(uv.y * lato), 0, lato - 1);
            return pixel[y * lato + x].a;
        }
    }
}
