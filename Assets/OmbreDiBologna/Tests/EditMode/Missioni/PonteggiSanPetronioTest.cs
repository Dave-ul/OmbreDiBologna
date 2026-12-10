using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I ponteggi della facciata di San Petronio: i pianerottoli salgono a passi regolari fino alla statua e gli appigli
    /// stanno sul bordo delle assi, con le traverse a metà fra un piano e l'altro. Tra due appigli contigui resta sempre
    /// uno spazio, il primo si prende da terra e l'ultimo ha la sommità sul piano in cima.
    /// </summary>
    public class PonteggiSanPetronioTest
    {
        const float Tolleranza = 1e-3f;
        static readonly Vector3 BaseFacciata = new(3f, 0f, -12f);
        static readonly Vector3 Avanti = Vector3.forward;
        const float Altezza = 15.2f;

        readonly List<Object> daDistruggere = new();
        ConfigRitorno config;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigRitorno>();
            daDistruggere.Add(config);
        }

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        List<PianoPonteggio> Piani(float altezza = Altezza) =>
            PonteggiSanPetronio.Piani(BaseFacciata, Avanti, altezza, config);

        List<AppiglioPonteggio> Appigli(float altezza = Altezza) =>
            PonteggiSanPetronio.Appigli(BaseFacciata, Avanti, Piani(altezza), config);

        [Test]
        public void IPiani_SalgonoDaTerraAllaStatua()
        {
            var piani = Piani();

            Assert.That(piani.Count, Is.GreaterThanOrEqualTo(3), "servono almeno il primo piano, uno di mezzo e la cima");
            Assert.AreEqual(0f, piani[0].Quota, Tolleranza, "il primo piano è a terra");
            Assert.AreEqual(Altezza, piani[^1].Quota, Tolleranza, "l'ultimo piano è alla base della statua");
            for (var i = 1; i < piani.Count; i++)
            {
                var passo = piani[i].Quota - piani[i - 1].Quota;
                Assert.That(passo, Is.GreaterThan(0f), "i piani salgono");
                Assert.That(passo, Is.LessThanOrEqualTo(config.PassoPonteggi + Tolleranza), "nessun salto più alto del passo");
            }
        }

        [Test]
        public void IPiani_StannoDavantiAllaFacciata()
        {
            foreach (var piano in Piani())
            {
                Assert.That(piano.Centro.z, Is.GreaterThan(BaseFacciata.z), "il piano sporge dalla facciata");
                Assert.That(piano.Bordo.z, Is.EqualTo(BaseFacciata.z + config.DistanzaPonteggiDallaFacciata).Within(Tolleranza),
                    "il bordo esterno è alla distanza dei ponteggi");
                Assert.That(piano.Centro.y, Is.EqualTo(piano.Quota).Within(Tolleranza));
                Assert.That(piano.Bordo.y, Is.EqualTo(piano.Quota).Within(Tolleranza));
            }
        }

        [Test]
        public void GliAppigli_MaiPiuLontaniDiUnSalto()
        {
            var appigli = Appigli();
            Assert.That(appigli.Count, Is.GreaterThan(3));
            for (var i = 1; i < appigli.Count; i++)
            {
                var distanza = Vector3.Distance(appigli[i - 1].Posizione, appigli[i].Posizione);
                Assert.That(distanza, Is.LessThanOrEqualTo(config.PassoMassimoAppigli + Tolleranza),
                    $"l'appiglio {i} è troppo lontano dal precedente ({distanza:0.00} m)");
                Assert.That(distanza, Is.GreaterThanOrEqualTo(config.SpazioMinimoTraAppigli - Tolleranza),
                    $"l'appiglio {i} tocca il precedente: due bordi che si toccano non si raggiungono");
            }
        }

        [Test]
        public void GliAppigli_SonoUnaFilaSullaFacciata()
        {
            foreach (var appiglio in Appigli())
            {
                Assert.That(appiglio.Posizione.z, Is.EqualTo(BaseFacciata.z + config.DistanzaPonteggiDallaFacciata)
                    .Within(Tolleranza), "le mani stanno sul bordo esterno, fuori dal muro");
                Assert.That(appiglio.Posizione.x, Is.EqualTo(BaseFacciata.x).Within(Tolleranza));
            }
        }

        [Test]
        public void IlPrimoAppiglio_SiPrendeDaTerra() =>
            Assert.That(Appigli()[0].Posizione.y, Is.InRange(1.5f, 2.6f), "chi sta a terra lo prende saltando");

        [Test]
        public void SoloLaCima_HaLaSommita()
        {
            var appigli = Appigli();
            for (var i = 0; i < appigli.Count; i++)
                Assert.AreEqual(i == appigli.Count - 1, appigli[i].Sommita, $"sommità solo sull'ultimo appiglio ({i})");
            Assert.That(appigli[^1].Posizione.y, Is.EqualTo(Altezza).Within(Tolleranza), "la cima è alla statua");
            Assert.AreEqual(config.LarghezzaPonteggi, appigli[^1].Larghezza, Tolleranza);
        }

        [Test]
        public void LeTraverse_SonoPiuStretteDelleAssi()
        {
            var traverse = 0;
            foreach (var appiglio in Appigli())
                if (appiglio.Larghezza < config.LarghezzaPonteggi - Tolleranza) traverse++;

            Assert.That(traverse, Is.GreaterThan(0), "tra un piano e l'altro c'è almeno una traversa");
            foreach (var appiglio in Appigli())
                Assert.That(appiglio.Larghezza, Is.GreaterThan(config.SpazioMinimoTraAppigli));
        }

        [Test]
        public void ConUnAltezzaBassa_RestanoSoloDueAppigli()
        {
            var appigli = Appigli(3f);

            Assert.AreEqual(2, appigli.Count, "solo il bordo del primo piano e la cima");
            Assert.AreEqual(3f, appigli[^1].Posizione.y, Tolleranza);
            Assert.IsTrue(appigli[^1].Sommita);
        }

        [Test]
        public void AltezzeNonValide_Levantano()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Piani(0f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Piani(-2f));
            Assert.Throws<System.ArgumentNullException>(() =>
                PonteggiSanPetronio.Appigli(BaseFacciata, Avanti, null, config));
        }

        [Test]
        public void AvantiNonNormale_Levanta()
        {
            Assert.Throws<System.ArgumentException>(() =>
                PonteggiSanPetronio.Piani(BaseFacciata, new Vector3(0f, 1f, 0f), Altezza, config));
        }
    }
}
