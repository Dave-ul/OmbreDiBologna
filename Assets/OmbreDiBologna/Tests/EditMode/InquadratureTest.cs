using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class InquadratureTest
    {
        const float Tolleranza = 1e-4f;
        const float TolleranzaGradi = 1e-3f;
        static readonly PuntoGeo Origine = new(44.49375, 11.34270);

        static string File(params string[] righe) => LettoreInquadrature.Intestazione + "\n" + string.Join("\n", righe);

        static void Uguali(float atteso, float reale, float tolleranza = Tolleranza) =>
            Assert.AreEqual(atteso, reale, tolleranza, $"atteso {atteso}, ottenuto {reale}");

        [Test]
        public void Lettura_RigaValida_LeggeTuttiICampi()
        {
            var inquadrature = LettoreInquadrature.Leggi(File("piazza\t44.494000\t11.343000\t1.7\t180\t0\t70"));
            Assert.AreEqual(1, inquadrature.Count);
            var i = inquadrature[0];
            Assert.AreEqual("piazza", i.Nome);
            Uguali(44.494f, (float)i.Punto.Lat);
            Uguali(11.343f, (float)i.Punto.Lon);
            Uguali(1.7f, i.QuotaOcchio);
            Uguali(180f, i.Azimut);
            Uguali(0f, i.Beccheggio);
            Uguali(70f, i.Campo);
            Assert.IsFalse(i.Assoluta);
        }

        [Test]
        public void Lettura_Assoluta_SaltaIlTerreno()
        {
            var inquadrature = LettoreInquadrature.Leggi(File("cima\t44.494186\t11.346760\t98.9\t255\t-25\t75\tassoluta"));
            Assert.IsTrue(inquadrature[0].Assoluta);
            Uguali(98.9f, inquadrature[0].QuotaOcchio);
        }

        [Test]
        public void Lettura_SaltaCommentiERigheVuote()
        {
            var inquadrature = LettoreInquadrature.Leggi(File(
                "# le inquadrature delle altezze",
                "",
                "piazza\t44.494\t11.343\t1.7\t180\t0\t70",
                "   ",
                "torri\t44.49444\t11.3453\t1.7\t104\t28\t70"));
            Assert.AreEqual(2, inquadrature.Count);
            Assert.AreEqual("torri", inquadrature[1].Nome);
        }

        [Test]
        public void Lettura_IntestazioneSbagliata_Lancia()
        {
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi("nome\tlat\tlon\npiazza\t44.494\t11.343"));
        }

        [Test]
        public void Lettura_CampiMancanti_Lancia()
        {
            var testo = File("piazza\t44.494\t11.343\t1.7\t180\t0");
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(testo));
        }

        [Test]
        public void Lettura_OttavoCampoSconosciuto_Lancia()
        {
            var testo = File("piazza\t44.494\t11.343\t1.7\t180\t0\t70\trelativa");
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(testo));
        }

        [Test]
        public void Lettura_NumeroStorto_Lancia()
        {
            var testo = File("piazza\tquarantaquattro\t11.343\t1.7\t180\t0\t70");
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(testo));
        }

        [Test]
        public void Lettura_NomeDoppio_Lancia()
        {
            var testo = File(
                "piazza\t44.494\t11.343\t1.7\t180\t0\t70",
                "piazza\t44.494\t11.344\t1.7\t180\t0\t70");
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(testo));
        }

        [Test]
        public void Lettura_NomeConSeparatore_Lancia()
        {
            var testo = File("piazza/1\t44.494\t11.343\t1.7\t180\t0\t70");
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(testo));
        }

        [Test]
        public void Lettura_CampoFuoriScala_Lancia()
        {
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(File("piazza\t44.494\t11.343\t1.7\t180\t0\t200")));
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(File("piazza\t44.494\t11.343\t1.7\t180\t0\t0")));
        }

        [Test]
        public void Lettura_BeccheggioOltreIlVerticale_Lancia()
        {
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(File("piazza\t44.494\t11.343\t1.7\t180\t95\t70")));
        }

        [Test]
        public void Lettura_Vuoto_Lancia()
        {
            Assert.Throws<FormatException>(() => LettoreInquadrature.Leggi(LettoreInquadrature.Intestazione + "\n# niente\n"));
        }

        [Test]
        public void Direzione_AzimutZero_EIlNord()
        {
            Assert.AreEqual(new Vector3(0f, 0f, 1f), Inquadratura.Direzione(0f, 0f));
        }

        [Test]
        public void Direzione_Azimut90_ELEst()
        {
            var est = Inquadratura.Direzione(90f, 0f);
            Uguali(1f, est.x);
            Uguali(0f, est.z);
            Uguali(0f, est.y);
        }

        [Test]
        public void Direzione_BeccheggioPositivo_GuardaInAlto()
        {
            var su = Inquadratura.Direzione(0f, 45f);
            Uguali(0f, su.x);
            Uguali(Mathf.Sqrt(0.5f), su.y);
            Uguali(Mathf.Sqrt(0.5f), su.z);
        }

        [Test]
        public void Rotazione_AvantiSegueLoSguardo()
        {
            var inquadratura = new Inquadratura { Azimut = 255f, Beccheggio = -25f };
            var avanti = inquadratura.Rotazione * Vector3.forward;
            var atteso = Inquadratura.Direzione(255f, -25f);
            Uguali(atteso.x, avanti.x, TolleranzaGradi);
            Uguali(atteso.y, avanti.y, TolleranzaGradi);
            Uguali(atteso.z, avanti.z, TolleranzaGradi);
        }

        [Test]
        public void Posizione_SullOrigine_StaAlCentroDelPiano()
        {
            var proiezione = new ProiezioneLocale(Origine, 0.5f);
            var inquadratura = new Inquadratura { Punto = Origine, QuotaOcchio = 1.7f };
            var posizione = inquadratura.Posizione(proiezione, 12f);
            Uguali(0f, posizione.x, 0.01f);
            Uguali(0f, posizione.z, 0.01f);
            Uguali(13.7f, posizione.y);
        }

        [Test]
        public void Posizione_Assoluta_IgnoraIlSuolo()
        {
            var proiezione = new ProiezioneLocale(Origine, 0.5f);
            var inquadratura = new Inquadratura { Punto = Origine, QuotaOcchio = 98.9f, Assoluta = true };
            Uguali(98.9f, inquadratura.Posizione(proiezione, 12f).y);
        }

        [Test]
        public void Posizione_LatLonNonCambiaColCambioDiScala()
        {
            var punto = new PuntoGeo(44.494186, 11.346760);
            var piccola = new ProiezioneLocale(Origine, 0.5f);
            var grande = new ProiezioneLocale(Origine, 1f);
            var inquadratura = new Inquadratura { Punto = punto, QuotaOcchio = 1.7f };
            var a = inquadratura.Posizione(piccola, 0f);
            var b = inquadratura.Posizione(grande, 0f);
            Uguali(2f, b.x / a.x, 1e-3f);
            Uguali(2f, b.z / a.z, 1e-3f);
            Assert.Greater(a.z, 0f, "le Due Torri stanno a nord dell'origine");
            Assert.Greater(a.x, 0f, "le Due Torri stanno a est dell'origine");
        }

        [Test]
        public void Lettura_UsaLaVirgolaComeDecimale()
        {
            var inquadrature = LettoreInquadrature.Leggi(File("piazza\t44,494\t11,343\t1,7\t180\t0\t70"));
            Uguali(44.494f, (float)inquadrature[0].Punto.Lat);
            Uguali(1.7f, inquadrature[0].QuotaOcchio);
        }

        [Test]
        public void Lettura_ConservaDiverseInquadrature()
        {
            var inquadrature = new List<Inquadratura>(LettoreInquadrature.Leggi(File(
                "a\t44.494\t11.343\t1.7\t180\t0\t70",
                "b\t44.4942\t11.3453\t1.7\t104\t28\t70")));
            Assert.AreEqual(2, inquadrature.Count);
            Assert.AreEqual("b", inquadrature[1].Nome);
        }
    }
}
