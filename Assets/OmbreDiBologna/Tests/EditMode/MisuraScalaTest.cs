using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class MisuraScalaTest
    {
        const float Tolleranza = 1e-4f;

        static void Uguali(float atteso, float reale) =>
            Assert.AreEqual(atteso, reale, Tolleranza, $"atteso {atteso}, ottenuto {reale}");

        [Test]
        public void Mediana_Dispari_PrendeIlCentro()
        {
            Uguali(3f, Statistica.Mediana(new[] { 5f, 1f, 3f }));
        }

        [Test]
        public void Mediana_Pari_FaLaMediaDeiDueCentrali()
        {
            Uguali(2.5f, Statistica.Mediana(new[] { 4f, 1f, 3f, 2f }));
        }

        [Test]
        public void Mediana_Vuota_Zero()
        {
            Uguali(0f, Statistica.Mediana(new float[0]));
        }

        [Test]
        public void Quartili_InterpolanoTraLePosizioni()
        {
            var valori = new[] { 1f, 2f, 3f, 4f };
            Uguali(1.75f, Statistica.Quartile(valori, 0.25f));
            Uguali(3.25f, Statistica.Quartile(valori, 0.75f));
        }

        [Test]
        public void Quartili_UnSoloValore_RipetonoQuello()
        {
            var valori = new[] { 7f };
            Uguali(7f, Statistica.Quartile(valori, 0.25f));
            Uguali(7f, Statistica.Quartile(valori, 0.75f));
        }

        [Test]
        public void Perpendicolari_AEst_SonoNordESud()
        {
            var est = new Vector2(1f, 0f);
            Assert.AreEqual(new Vector2(0f, 1f), Campionamento.Sinistra(est));
            Assert.AreEqual(new Vector2(0f, -1f), Campionamento.Destra(est));
            Uguali(1f, Campionamento.Sinistra(est).magnitude);
        }

        [Test]
        public void Campionamento_LineaDritta_PrendeGliEstremiEOgniPasso()
        {
            var campioni = Campionamento.Lungo(new List<Vector2> { Vector2.zero, new(11f, 0f) }, 5f);
            Assert.AreEqual(4, campioni.Count);
            Uguali(0f, campioni[0].Ascissa);
            Uguali(5f, campioni[1].Ascissa);
            Uguali(10f, campioni[2].Ascissa);
            Uguali(11f, campioni[3].Ascissa);
            Assert.AreEqual(new Vector2(11f, 0f), campioni[3].Punto);
            Assert.AreEqual(new Vector2(1f, 0f), campioni[1].Direzione);
        }

        [Test]
        public void Campionamento_SegueLePieghe_SenzaSaltareIlVertice()
        {
            var campioni = Campionamento.Lungo(new List<Vector2> { Vector2.zero, new(3f, 0f), new(3f, 4f) }, 5f);
            Assert.AreEqual(4, campioni.Count);
            Assert.AreEqual(new Vector2(3f, 0f), campioni[1].Punto);
            Assert.AreEqual(new Vector2(0f, 1f), campioni[1].Direzione);
            Assert.AreEqual(new Vector2(3f, 4f), campioni[3].Punto);
        }

        [Test]
        public void Campionamento_TrattoTroppoCorto_TieneSoloLaFine()
        {
            var campioni = Campionamento.Lungo(new List<Vector2> { Vector2.zero, new(2f, 0f) }, 5f);
            Assert.AreEqual(2, campioni.Count);
            Uguali(2f, campioni[1].Ascissa);
        }

        [Test]
        public void Estensioni_RettangoloDaPunti()
        {
            var estensioni = Estensioni.Di(new List<Vector2> { new(-2f, 1f), new(3f, 1f), new(3f, 7f), new(-2f, 7f) });
            Uguali(5f, estensioni.Larghezza);
            Uguali(6f, estensioni.Lunghezza);
            Assert.AreEqual(new Vector2(0.5f, 4f), estensioni.Centro);
        }
    }
}
