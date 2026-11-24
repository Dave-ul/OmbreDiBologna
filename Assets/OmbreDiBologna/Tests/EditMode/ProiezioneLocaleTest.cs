using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class ProiezioneLocaleTest
    {
        static readonly PuntoGeo Origine = new(44.49375, 11.34270);
        const double MetriPerGradoLatitudine = 111195.08;
        const float Tolleranza = 0.01f;

        [Test]
        public void Origine_VaInZero()
        {
            var p = new ProiezioneLocale(Origine, 1f).InMetri(Origine);
            Assert.AreEqual(0f, p.x, 1e-4f);
            Assert.AreEqual(0f, p.y, 1e-4f);
        }

        [Test]
        public void Nord_EAsseYPositivo_EstAsseXPositivo()
        {
            var proiezione = new ProiezioneLocale(Origine, 1f);
            var nord = proiezione.InMetri(new PuntoGeo(Origine.Lat + 0.001, Origine.Lon));
            var est = proiezione.InMetri(new PuntoGeo(Origine.Lat, Origine.Lon + 0.001));
            Assert.Greater(nord.y, 0f);
            Assert.AreEqual(0f, nord.x, 1e-3f);
            Assert.Greater(est.x, 0f);
            Assert.AreEqual(0f, est.y, 1e-3f);
        }

        [Test]
        public void MillesimoDiGradoDiLatitudine_CircaCentoUndiciMetri()
        {
            var nord = new ProiezioneLocale(Origine, 1f).InMetri(new PuntoGeo(Origine.Lat + 0.001, Origine.Lon));
            Assert.AreEqual(MetriPerGradoLatitudine * 0.001, nord.y, 0.05);
        }

        [Test]
        public void LongitudineSiAccorciaColCosenoDellaLatitudine()
        {
            var est = new ProiezioneLocale(Origine, 1f).InMetri(new PuntoGeo(Origine.Lat, Origine.Lon + 0.001));
            var atteso = MetriPerGradoLatitudine * 0.001 * System.Math.Cos(Origine.Lat * System.Math.PI / 180.0);
            Assert.AreEqual(atteso, est.x, 0.05);
        }

        [Test]
        public void Scala_RiduceLeDistanze([Values(0.5f, 0.25f)] float scala)
        {
            var punto = new PuntoGeo(Origine.Lat + 0.01, Origine.Lon - 0.01);
            var intera = new ProiezioneLocale(Origine, 1f).InMetri(punto);
            var ridotta = new ProiezioneLocale(Origine, scala).InMetri(punto);
            Assert.AreEqual(intera.x * scala, ridotta.x, Tolleranza);
            Assert.AreEqual(intera.y * scala, ridotta.y, Tolleranza);
        }

        [Test]
        public void AndataERitorno_RestaLoStessoPunto()
        {
            var proiezione = new ProiezioneLocale(Origine, 0.5f);
            var punto = new PuntoGeo(44.5021, 11.3333);
            var ritorno = proiezione.InGeo(proiezione.InMetri(punto));
            Assert.AreEqual(punto.Lat, ritorno.Lat, 1e-7);
            Assert.AreEqual(punto.Lon, ritorno.Lon, 1e-7);
        }

        [Test]
        public void ScalaNonPositiva_Errore()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new ProiezioneLocale(Origine, 0f));
        }

        [Test]
        public void DistanzaSuDueChilometri_ComeLaFormulaDellAversenoAlMillesimo()
        {
            var a = new PuntoGeo(44.4838, 11.3290);
            var b = new PuntoGeo(44.5060, 11.3560);
            var proiezione = new ProiezioneLocale(Origine, 1f);
            var piana = Vector2.Distance(proiezione.InMetri(a), proiezione.InMetri(b));
            var sferica = Aversen(a, b);
            Assert.AreEqual(sferica, piana, sferica * 0.001);
        }

        static double Aversen(PuntoGeo a, PuntoGeo b)
        {
            const double r = ProiezioneLocale.RaggioTerraM;
            double Rad(double g) => g * System.Math.PI / 180.0;
            var dLat = Rad(b.Lat - a.Lat);
            var dLon = Rad(b.Lon - a.Lon);
            var h = System.Math.Pow(System.Math.Sin(dLat / 2), 2) +
                    System.Math.Cos(Rad(a.Lat)) * System.Math.Cos(Rad(b.Lat)) * System.Math.Pow(System.Math.Sin(dLon / 2), 2);
            return 2 * r * System.Math.Asin(System.Math.Sqrt(h));
        }
    }
}
