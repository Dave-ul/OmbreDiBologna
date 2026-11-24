using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class TettoTest
    {
        const float Tolleranza = 1e-3f;
        const float Profondita = 10f;
        const float Gronda = 0.6f;
        const float Pendenza = 28f;

        static float Colmo => (Profondita * 0.5f + Gronda) * Mathf.Tan(Pendenza * Mathf.Deg2Rad);

        [Test]
        public void AltezzaColmo_DallaPendenzaEDallaMezzaProfondita()
        {
            Assert.AreEqual(Colmo, Tetto.AltezzaColmo(Profondita, Gronda, Pendenza), Tolleranza);
        }

        [Test]
        public void QuotaFalda_ZeroSulleGrondeEMassimaAlColmo()
        {
            Assert.AreEqual(0f, Tetto.QuotaFalda(Gronda, Profondita, Gronda, Pendenza), Tolleranza);
            Assert.AreEqual(0f, Tetto.QuotaFalda(-Profondita - Gronda, Profondita, Gronda, Pendenza), Tolleranza);
            Assert.AreEqual(Colmo, Tetto.QuotaFalda(-Profondita * 0.5f, Profondita, Gronda, Pendenza), Tolleranza);
        }

        [Test]
        public void QuotaFalda_SullaFacciataSaleDellaGrondaPerLaPendenza()
        {
            var attesa = Gronda * Mathf.Tan(Pendenza * Mathf.Deg2Rad);
            Assert.AreEqual(attesa, Tetto.QuotaFalda(0f, Profondita, Gronda, Pendenza), Tolleranza);
            Assert.AreEqual(attesa, Tetto.QuotaFalda(-Profondita, Profondita, Gronda, Pendenza), Tolleranza);
        }

        [Test]
        public void Capanna_TriangoliValidiEFacceVersoLEsterno()
        {
            var mesh = MeshTetto.Capanna(7f, Profondita, Gronda, Pendenza);
            var centro = new Vector3(0f, Colmo / 3f, -Profondita * 0.5f);
            MeshAffidabile.Controlla(mesh);
            for (var t = 0; t < mesh.Triangoli.Count; t += 3)
            {
                var (a, b, c) = MeshAffidabile.Vertici(mesh, t);
                var esterno = (a + b + c) / 3f - centro;
                Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), esterno), 0f, $"triangolo {t / 3} rivolto all'interno");
            }
        }

        [Test]
        public void Capanna_LeFaldeHannoLaPendenzaData()
        {
            var mesh = MeshTetto.Capanna(7f, Profondita, Gronda, Pendenza);
            var falde = mesh.Normali.Where(n => n.y > 0.01f).Distinct().ToArray();
            Assert.AreEqual(2, falde.Length);
            foreach (var normale in falde) Assert.AreEqual(Pendenza, Vector3.Angle(normale, Vector3.up), 0.01f);
        }

        [Test]
        public void Capanna_StaNellIngombroDelTetto()
        {
            var mesh = MeshTetto.Capanna(7f, Profondita, Gronda, Pendenza);
            foreach (var v in mesh.Vertici)
            {
                Assert.That(v.x, Is.InRange(-3.5f - Tolleranza, 3.5f + Tolleranza));
                Assert.That(v.y, Is.InRange(-Tolleranza, Colmo + Tolleranza));
                Assert.That(v.z, Is.InRange(-Profondita - Gronda - Tolleranza, Gronda + Tolleranza));
            }
        }
    }

    public class MeshArcoTest
    {
        const float Tolleranza = 1e-3f;
        const float Luce = 3f;
        const float Altezza = 1.9f;
        const float Spessore = 0.6f;
        const int Segmenti = 24;

        [Test]
        public void Pannello_TriangoliValidiENormaliCoerenti()
        {
            MeshAffidabile.Controlla(MeshArco.Pannello(Luce, Altezza, Spessore, Segmenti));
        }

        [Test]
        public void Pannello_NessunVerticeDentroLApertura()
        {
            var raggio = Luce * 0.5f;
            foreach (var v in MeshArco.Pannello(Luce, Altezza, Spessore, Segmenti).Vertici)
                Assert.GreaterOrEqual(new Vector2(v.x, v.y).magnitude, raggio - Tolleranza, $"vertice {v}");
        }

        [Test]
        public void Pannello_LaFacciataCopreIlRettangoloMenoLArco()
        {
            var mesh = MeshArco.Pannello(Luce, Altezza, Spessore, Segmenti);
            var area = 0f;
            for (var t = 0; t < mesh.Triangoli.Count; t += 3)
            {
                if (mesh.Normali[mesh.Triangoli[t]] != Vector3.forward) continue;
                var (a, b, c) = MeshAffidabile.Vertici(mesh, t);
                area += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            }
            var raggio = Luce * 0.5f;
            var attesa = Luce * Altezza - Mathf.PI * raggio * raggio * 0.5f;
            Assert.AreEqual(attesa, area, attesa * 0.01f);
        }

        [Test]
        public void Pannello_StaTraImpostaFasciaESpessore()
        {
            foreach (var v in MeshArco.Pannello(Luce, Altezza, Spessore, Segmenti).Vertici)
            {
                Assert.That(v.x, Is.InRange(-Luce * 0.5f - Tolleranza, Luce * 0.5f + Tolleranza));
                Assert.That(v.y, Is.InRange(-Tolleranza, Altezza + Tolleranza));
                Assert.That(v.z, Is.InRange(-Spessore - Tolleranza, Tolleranza));
            }
        }

        [Test]
        public void Pannello_PiuBassoDelRaggio_Errore()
        {
            Assert.Throws<ArgumentException>(() => MeshArco.Pannello(Luce, Luce * 0.4f, Spessore, Segmenti));
        }
    }

    static class MeshAffidabile
    {
        public static (Vector3, Vector3, Vector3) Vertici(DatiMesh mesh, int primo) =>
            (mesh.Vertici[mesh.Triangoli[primo]], mesh.Vertici[mesh.Triangoli[primo + 1]], mesh.Vertici[mesh.Triangoli[primo + 2]]);

        /// <summary>Indici nei limiti, triangoli non degeneri e girati nel verso della normale.</summary>
        public static void Controlla(DatiMesh mesh)
        {
            Assert.Greater(mesh.Triangoli.Count, 0);
            Assert.AreEqual(0, mesh.Triangoli.Count % 3);
            Assert.AreEqual(mesh.Vertici.Count, mesh.Normali.Count);
            Assert.AreEqual(mesh.Vertici.Count, mesh.Uv.Count);
            Assert.That(mesh.Triangoli, Is.All.InRange(0, mesh.Vertici.Count - 1));
            for (var t = 0; t < mesh.Triangoli.Count; t += 3)
            {
                var (a, b, c) = Vertici(mesh, t);
                var prodotto = Vector3.Cross(b - a, c - a);
                Assert.Greater(prodotto.magnitude, 1e-6f, $"triangolo {t / 3} degenere");
                Assert.Greater(Vector3.Dot(prodotto, mesh.Normali[mesh.Triangoli[t]]), 0f, $"triangolo {t / 3} girato al contrario");
            }
        }
    }
}
