using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le regole pure dei personaggi delle missioni: il cammino a passo d'uomo e lo sguardo di chi sta seguendo (distanza e cono,
    /// con i muri e i nascondigli che lo fermano).
    /// </summary>
    public class RegolePersonaggioTest
    {
        const float Tolleranza = 1e-3f;

        // --- Cammino ---

        [Test]
        public void Cammino_AvanzaAlPasso()
        {
            var dopo = CamminoPersonaggio.Verso(Vector3.zero, new Vector3(10f, 0f, 0f), 2f, 0.5f, out var raggiunta);
            Assert.IsFalse(raggiunta);
            Assert.AreEqual(1f, dopo.x, Tolleranza);
            Assert.AreEqual(0f, dopo.y, Tolleranza);
            Assert.AreEqual(0f, dopo.z, Tolleranza);
        }

        [Test]
        public void Cammino_NonSuperaLaTappa()
        {
            var dopo = CamminoPersonaggio.Verso(Vector3.zero, new Vector3(0.5f, 0f, 0f), 2f, 0.5f, out var raggiunta);
            Assert.IsTrue(raggiunta);
            Assert.AreEqual(0.5f, dopo.x, Tolleranza);
        }

        [Test]
        public void Cammino_TieneLaQuotaDiChiCammina()
        {
            var dopo = CamminoPersonaggio.Verso(new Vector3(0f, 3f, 0f), new Vector3(10f, 0f, 0f), 2f, 0.5f, out _);
            Assert.AreEqual(3f, dopo.y, Tolleranza, "la tappa dà la direzione in pianta, non la quota");
        }

        [Test]
        public void Cammino_PassoNullo_Resta()
        {
            var dopo = CamminoPersonaggio.Verso(new Vector3(1f, 0f, 1f), new Vector3(5f, 0f, 1f), 0f, 1f, out var raggiunta);
            Assert.IsFalse(raggiunta);
            Assert.AreEqual(1f, dopo.x, Tolleranza);
        }

        [Test]
        public void Cammino_SullaTappa_EArrivato()
        {
            var punto = new Vector3(4f, 0f, 7f);
            var dopo = CamminoPersonaggio.Verso(punto, punto, 1.4f, 0.05f, out var raggiunta);
            Assert.IsTrue(raggiunta);
            Assert.AreEqual(punto.x, dopo.x, Tolleranza);
            Assert.AreEqual(punto.z, dopo.z, Tolleranza);
        }

        // --- Sguardo ---

        [Test]
        public void Sguardo_VedeDavantiEntroLaDistanza()
        {
            Assert.IsTrue(SguardoPersonaggio.Vede(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 5f), 10f, 100f,
                coperto: false, nascosto: false));
        }

        [Test]
        public void Sguardo_NonVedeAlleSpalle()
        {
            Assert.IsFalse(SguardoPersonaggio.Vede(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -5f), 10f, 100f,
                coperto: false, nascosto: false));
        }

        [Test]
        public void Sguardo_NonVedeOltreLaDistanzaMassima()
        {
            Assert.IsFalse(SguardoPersonaggio.Vede(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 10.5f), 10f, 100f,
                coperto: false, nascosto: false));
        }

        [Test]
        public void Sguardo_IlConoSiMisuraDaUnLatoAllAltro()
        {
            var sessantaGradi = Quaternion.Euler(0f, 60f, 0f) * Vector3.forward * 5f;
            Assert.IsFalse(SguardoPersonaggio.Vede(Vector3.zero, Vector3.forward, sessantaGradi, 10f, 100f,
                coperto: false, nascosto: false), "60° sono fuori da un cono di 100° (50 per lato)");
            Assert.IsTrue(SguardoPersonaggio.Vede(Vector3.zero, Vector3.forward, sessantaGradi, 10f, 140f,
                coperto: false, nascosto: false), "con 140° (70 per lato) lo vede");
        }

        [Test]
        public void Sguardo_MuriENascondigliLoNascondono()
        {
            var bersaglio = new Vector3(0f, 0f, 5f);
            Assert.IsFalse(SguardoPersonaggio.Vede(Vector3.zero, Vector3.forward, bersaglio, 10f, 100f,
                coperto: true, nascosto: false), "un muro in mezzo");
            Assert.IsFalse(SguardoPersonaggio.Vede(Vector3.zero, Vector3.forward, bersaglio, 10f, 100f,
                coperto: false, nascosto: true), "nella tenda o nella folla");
        }

        [Test]
        public void Sguardo_IlDislivelloNonConta()
        {
            Assert.IsTrue(SguardoPersonaggio.Vede(Vector3.zero, Vector3.forward, new Vector3(0f, 40f, 5f), 10f, 100f,
                coperto: false, nascosto: false), "distanza e cono si misurano in pianta");
        }
    }
}
