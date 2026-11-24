using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class ConfineCittaTest
    {
        const int Settori = 72;
        const float Passo = 5f;

        static List<Vector2> Cerchio(float raggio, int punti, float da = 0f, float a = 360f) =>
            Enumerable.Range(0, punti + 1)
                .Select(i => Mathf.Lerp(da, a, i / (float)punti) * Mathf.Deg2Rad)
                .Select(ang => new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * raggio).ToList();

        [Test]
        public void ViaAnulare_ConfineSulBordoInterno()
        {
            var interno = Cerchio(100f, 40);
            var esterno = Cerchio(110f, 40);
            var confine = ConfineCitta.Stellato(Vector2.zero, new[] { interno, esterno }, Settori, Passo);
            Assert.That(confine.Select(p => p.magnitude), Is.All.InRange(99f, 100.5f));
        }

        [Test]
        public void Confine_InSensoAntiorario_ContieneIlCentro()
        {
            var confine = ConfineCitta.Stellato(Vector2.zero, new[] { Cerchio(100f, 40) }, Settori, Passo);
            Assert.Greater(Geometria2D.AreaConSegno(confine), 0f);
            Assert.IsTrue(Geometria2D.Contiene(confine, Vector2.zero));
            Assert.AreEqual(Mathf.PI * 100f * 100f, Geometria2D.Area(confine), 400f);
        }

        [Test]
        public void TrattoMancante_RaggioInterpolatoTraIVicini()
        {
            var aperto = Cerchio(100f, 40, 30f, 360f);
            var confine = ConfineCitta.Stellato(Vector2.zero, new[] { aperto }, Settori, Passo);
            var nelBuco = confine.Where(p => Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg is > 5f and < 25f).ToList();
            Assert.IsNotEmpty(nelBuco);
            Assert.That(nelBuco.Select(p => p.magnitude), Is.All.InRange(98f, 101f));
        }

        [Test]
        public void SegmentiLunghi_CampionatiLungoIlTratto()
        {
            var quadrato = new List<Vector2> { new(-100, -100), new(100, -100), new(100, 100), new(-100, 100), new(-100, -100) };
            var confine = ConfineCitta.Stellato(Vector2.zero, new[] { quadrato }, Settori, Passo);
            Assert.AreEqual(40000f, Geometria2D.Area(confine), 800f);
        }

        [Test]
        public void SenzaPunti_Errore()
        {
            Assert.Throws<System.ArgumentException>(() =>
                ConfineCitta.Stellato(Vector2.zero, new List<List<Vector2>>(), Settori, Passo));
        }
    }
}
