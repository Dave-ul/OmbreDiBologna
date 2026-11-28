using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Impronte dei luoghi principali, banchi del Mercato di Mezzo, torrioni, macerie e appigli delle facciate.</summary>
    public class LuoghiTest
    {
        const float Tolleranza = 1e-3f;

        static void Uguali(Vector2 atteso, Vector2 vero, string messaggio = "") =>
            Assert.Less(Vector2.Distance(atteso, vero), Tolleranza, $"{messaggio} atteso {atteso}, ottenuto {vero}");

        [Test]
        public void Direzione_AzimutDaNordInSensoOrario()
        {
            Uguali(Vector2.up, ImprontaLuogo.Direzione(0f), "nord");
            Uguali(Vector2.right, ImprontaLuogo.Direzione(90f), "est");
            Uguali(Vector2.down, ImprontaLuogo.Direzione(180f), "sud");
            Uguali(Vector2.left, ImprontaLuogo.Direzione(270f), "ovest");
        }

        [Test]
        public void Impronta_FacciataVersoIlFronte_ContornoAntiorario()
        {
            var impronta = new ImprontaLuogo(new Vector2(10f, 20f), 90f, 4f, 6f);
            Uguali(new Vector2(13f, 20f), impronta.Facciata, "la facciata sta a mezza profondità verso est");
            var contorno = impronta.Contorno();
            Assert.AreEqual(4, contorno.Count);
            Assert.Greater(Geometria2D.AreaConSegno(contorno), 0f, "antiorario come gli isolati");
            Assert.AreEqual(24f, Geometria2D.Area(contorno), Tolleranza);
            Assert.IsTrue(impronta.Contiene(new Vector2(12.9f, 21.9f)));
            Assert.IsFalse(impronta.Contiene(new Vector2(13.1f, 20f)));
        }

        [Test]
        public void Impronta_Accorciata_TieneFermaLaFacciata()
        {
            var intera = new ImprontaLuogo(Vector2.zero, 0f, 30f, 60f);
            var costruita = intera.Accorciata(40f);
            Uguali(intera.Facciata, costruita.Facciata, "la facciata resta dov'è");
            Uguali(new Vector2(0f, 10f), costruita.Centro, "il centro arretra verso la facciata");
            Assert.AreEqual(40f, costruita.Profondita, Tolleranza);
        }

        [Test]
        public void Impronta_DaiDati_ScalaSoloSeInPianta()
        {
            var proiezione = new ProiezioneLocale(new PuntoGeo(44.49, 11.34), 0.5f);
            var palazzo = new LuogoDati { Punto = new PuntoGeo(44.49, 11.34), Fronte = 180f, Larghezza = 80f, Profondita = 40f, InScalaPianta = true };
            var torre = new LuogoDati { Punto = new PuntoGeo(44.49, 11.34), Fronte = 0f, Larghezza = 8f, Profondita = 8f, InScalaPianta = false };
            var p = ImprontaLuogo.Da(palazzo, proiezione);
            Assert.AreEqual(40f, p.Larghezza, Tolleranza);
            Assert.AreEqual(20f, p.Profondita, Tolleranza);
            Assert.AreEqual(180f, p.Fronte, Tolleranza);
            Assert.AreEqual(8f, ImprontaLuogo.Da(torre, proiezione).Larghezza, Tolleranza, "le torri restano a grandezza vera come quelle gentilizie");
        }

        [Test]
        public void Banchi_SuiDueLatiVersoIlMezzoDellaVia()
        {
            var via = new[] { new Vector2(0f, 0f), new Vector2(0f, 20f) };
            var banchi = DisposizioneBanchi.Lungo(via, 6f, 4f, 2f, 1f);
            Assert.AreEqual(9, banchi.Count, "a sinistra da 2 a 18 ogni 4 m (5), a destra sfalsati di mezzo passo (4)");
            foreach (var banco in banchi)
            {
                Assert.AreEqual(2.5f, Mathf.Abs(banco.Posizione.x), Tolleranza, "contro le case: mezza via meno mezzo banco");
                Assert.Less(Vector2.Dot(banco.VersoLaVia, banco.Posizione - new Vector2(0f, banco.Posizione.y)), 0f, "girato verso il mezzo");
                Assert.That(banco.Posizione.y, Is.InRange(2f - Tolleranza, 18f + Tolleranza));
            }
            Assert.AreEqual(5, banchi.Count(b => b.Posizione.x < 0f));
        }

        [Test]
        public void Banchi_ViaTroppoCortaONessunPasso_NessunBanco()
        {
            Assert.IsEmpty(DisposizioneBanchi.Lungo(new[] { Vector2.zero, new Vector2(3f, 0f) }, 6f, 4f, 2f, 1f));
            Assert.IsEmpty(DisposizioneBanchi.Lungo(new[] { Vector2.zero }, 6f, 4f, 2f, 1f));
        }

        [Test]
        public void Torrioni_OttoSuAngoliEMezziLati()
        {
            var torrioni = Fortezza.Torrioni(40f, 20f);
            Assert.AreEqual(8, torrioni.Count);
            Assert.AreEqual(8, torrioni.Distinct().Count());
            Assert.IsTrue(torrioni.All(t => Mathf.Approximately(Mathf.Abs(t.x), 20f) || Mathf.Approximately(Mathf.Abs(t.y), 10f)), "tutti sul perimetro");
            CollectionAssert.Contains(torrioni, new Vector2(20f, 10f));
            CollectionAssert.Contains(torrioni, new Vector2(0f, -10f));
        }

        [Test]
        public void Macerie_DentroLImpronta_SempreUguali()
        {
            var cumuli = Macerie.Cumuli(20f, 30f, 25, 7, 1f, 3f, 2f);
            Assert.AreEqual(25, cumuli.Count);
            foreach (var c in cumuli)
            {
                var raggio = new Vector2(c.Dimensioni.x, c.Dimensioni.z).magnitude * 0.5f;
                Assert.LessOrEqual(Mathf.Abs(c.Centro.x) + raggio, 10f + Tolleranza);
                Assert.LessOrEqual(Mathf.Abs(c.Centro.y) + raggio, 15f + Tolleranza);
                Assert.That(c.Dimensioni.y, Is.InRange(0f, 2f));
            }
            var ancora = Macerie.Cumuli(20f, 30f, 25, 7, 1f, 3f, 2f);
            Assert.AreEqual(cumuli.Select(c => c.Centro), ancora.Select(c => c.Centro), "stesso seme, stesse macerie");
        }

        [Test]
        public void Facciata_RigheDiAppigliFinoAllaCimaConLaSommita()
        {
            var appigli = GrigliaAppigli.Facciata(10f, 12f, 2.5f, 2f, 0.5f);
            Assert.AreEqual(5, appigli.Count, "da 2 a 12 m in passi non più lunghi di 2,5: 4 intervalli, 5 righe, l'ultima in cima");
            Assert.AreEqual(2f, appigli[0].Posizione.y, Tolleranza);
            Assert.AreEqual(12f, appigli[^1].Posizione.y, Tolleranza);
            Assert.IsTrue(appigli[^1].Sommita);
            Assert.IsFalse(appigli.Take(appigli.Count - 1).Any(a => a.Sommita));
            Assert.IsTrue(appigli.All(a => Mathf.Approximately(a.Larghezza, 9f) && a.Imbardata == 0f));
            for (var i = 1; i < appigli.Count; i++)
                Assert.LessOrEqual(appigli[i].Posizione.y - appigli[i - 1].Posizione.y, 2.5f + Tolleranza);
        }

        [Test]
        public void Pendenza_DelloStrapiombo()
        {
            Assert.AreEqual(Mathf.Atan(3.22f / 48f) * Mathf.Rad2Deg, TorrePendente.Inclinazione(3.22f, 48f), Tolleranza);
            Assert.AreEqual(0f, TorrePendente.Inclinazione(0f, 48f));
        }
    }
}
