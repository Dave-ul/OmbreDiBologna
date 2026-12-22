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

        float Pezzo => (config.LarghezzaPonteggi - config.LarghezzaVarcoPonteggi) * 0.5f;
        float OffsetPiano => config.LarghezzaVarcoPonteggi * 0.5f + Pezzo * 0.5f;
        float OffsetTraversa => config.LarghezzaVarcoPonteggi * 0.5f + config.LarghezzaTraversa * 0.5f;

        List<PezzoPonteggio> Pezzi() =>
            PonteggiSanPetronio.Pezzi(BaseFacciata, Avanti, Piani(), config);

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
        public void GliAppigli_StannoSulLatoDestroDelVarco()
        {
            foreach (var appiglio in Appigli())
            {
                Assert.That(appiglio.Posizione.z, Is.EqualTo(BaseFacciata.z + config.DistanzaPonteggiDallaFacciata)
                    .Within(Tolleranza), "le mani stanno sul bordo esterno, fuori dal muro");
                Assert.That(appiglio.Posizione.x, Is.EqualTo(BaseFacciata.x + (appiglio.Larghezza >= Pezzo - Tolleranza
                    ? OffsetPiano : OffsetTraversa)).Within(Tolleranza));
                Assert.That(appiglio.Posizione.x - BaseFacciata.x, Is.GreaterThan(config.LarghezzaVarcoPonteggi * 0.5f),
                    "la salita resta fuori dal varco davanti alla statua");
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
            Assert.AreEqual(Pezzo, appigli[^1].Larghezza, Tolleranza);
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
        public void IPezzi_LascianoUnVarcoDavantiAllaStatua()
        {
            var pezzi = Pezzi();
            Assert.That(pezzi.FindAll(p => p.Tipo == TipoPezzoPonteggio.Asse).Count, Is.GreaterThanOrEqualTo(6),
                "due assi per pianerottolo, ai lati del varco");
            Assert.That(pezzi.FindAll(p => p.Tipo == TipoPezzoPonteggio.Montante).Count, Is.EqualTo(4),
                "due montanti ai lati esterni e due al bordo del varco");
            Assert.That(pezzi.FindAll(p => p.Tipo == TipoPezzoPonteggio.Traversa).Count, Is.GreaterThan(0));
            foreach (var pezzo in pezzi)
            {
                var centro = pezzo.CentroLocale;
                var bordoInterno = Mathf.Abs(centro.x) - pezzo.Dimensioni.x * 0.5f;
                var atteso = pezzo.Tipo == TipoPezzoPonteggio.Montante
                    ? config.LarghezzaVarcoPonteggi * 0.5f - config.LatoPalo * 0.5f
                    : config.LarghezzaVarcoPonteggi * 0.5f;
                Assert.That(bordoInterno, Is.GreaterThanOrEqualTo(atteso - Tolleranza),
                    $"il {pezzo.Tipo} entra nel varco");
            }
        }

        [Test]
        public void IlVolumeDellaStatua_NonAttraversaIPonteggi()
        {
            var baseIniziale = BaseFacciata + Avanti * config.SporgenzaBaseStatua + Vector3.up * 12f;
            var terra = BaseFacciata + Avanti * (config.SporgenzaBaseStatua + 3.2f);
            var rotazione = Quaternion.LookRotation(Avanti, Vector3.up);
            var pezzi = Pezzi();
            var punti = new List<Vector3>();
            const int Passi = 100;
            for (var passo = 0; passo <= Passi; passo++)
            {
                var angolo = VolumeStatua.AngoloATerra * passo / Passi;
                var posa = VolumeStatua.Posa(baseIniziale, rotazione, terra, angolo);
                VolumeStatua.Campiona(posa, 3.2f, punti);
                foreach (var punto in punti)
                {
                    var d = punto - BaseFacciata;
                    var locale = new Vector3(Vector3.Dot(d, Vector3.right), punto.y, Vector3.Dot(d, Avanti));
                    foreach (var pezzo in pezzi)
                        Assert.IsFalse(pezzo.Contiene(locale),
                            $"la statua attraversa il {pezzo.Tipo} a {angolo:0.#} gradi (punto {locale})");
                }
            }
        }

        [Test]
        public void UnVarcoFuoriDalleAssi_Levanta()
        {
            config.LarghezzaVarcoPonteggi = config.LarghezzaPonteggi;
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Appigli());
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Pezzi());
        }

        [Test]
        public void AvantiNonNormale_Levanta()
        {
            Assert.Throws<System.ArgumentException>(() =>
                PonteggiSanPetronio.Piani(BaseFacciata, new Vector3(0f, 1f, 0f), Altezza, config));
        }
    }
}
