using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il piano della missione 5 sulla pianta vera del palazzo: la folla e Marescotti in strada davanti alla facciata,
    /// cortile e studio come la missione 2, cappella e serva ai lati del cortile, le carte nello studio, l'uscita sui
    /// tetti in quota, Nerina su un tetto vicino, l'area della NavMesh più larga del cortile e Ferracane che esce lontano da Lucio.
    /// </summary>
    public class PianoMissioneGuastoTest
    {
        const float AltezzaPalazzo = 18f;
        const float AltezzaTetti = 12f;

        static ImprontaLuogo Palazzo() => new(new Vector2(0f, 0f), 180f, 40f, 18f);

        static PostiMissioneGuasto Piano() => PianoMissioneGuasto.Calcola(Palazzo(), AltezzaPalazzo, AltezzaTetti);

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);

        [Test]
        public void FollaEMarescotti_StannoInStradaDavantiAllaFacciata()
        {
            var palazzo = Palazzo();
            var piano = Piano();

            Assert.IsFalse(palazzo.Contiene(InPianta(piano.Folla)), "la folla è in strada, non dentro il palazzo");
            Assert.IsFalse(palazzo.Contiene(InPianta(piano.Marescotti)));
            Assert.That(Vector2.Distance(InPianta(piano.Folla), palazzo.Facciata),
                Is.LessThan(PianoMissioneGuasto.DistanzaFollaDallaFacciata + 1f),
                "la folla tocca la facciata");
            Assert.That(DistanzaDallaFacciata(piano.Marescotti, palazzo.Facciata),
                Is.LessThan(PianoMissioneGuasto.DistanzaMarescottiDallaFacciata + 1f),
                "Marescotti arringa da sotto la facciata");
            Assert.That(Vector2.Distance(InPianta(piano.PartenzaLucio), InPianta(piano.Folla)),
                Is.LessThan(15f), "Lucio parte con la folla davanti");
        }

        static float DistanzaDallaFacciata(Vector3 punto, Vector2 facciata) => Vector2.Distance(InPianta(punto), facciata);

        [Test]
        public void CortileEStudio_SonoQuelliDellaMissioneFuga()
        {
            var palazzo = Palazzo();
            var piano = Piano();
            var cortile = palazzo.Facciata + palazzo.Avanti * PianoMissioneFuga.DistanzaCortileDallaFacciata;
            var studio = cortile - palazzo.Avanti *
                (PianoMissioneFuga.LatoCortile * 0.5f - PianoMissioneFuga.ProfonditaStudio * 0.5f);

            Assert.That(Vector2.Distance(InPianta(piano.Cortile), cortile), Is.LessThan(0.01f));
            Assert.That(Vector2.Distance(InPianta(piano.Studio), studio), Is.LessThan(0.01f));
        }

        [Test]
        public void CappellaServaECarte_SonoNelCortileDavantiAlPalazzo()
        {
            var palazzo = Palazzo();
            var piano = Piano();
            var raggioCortile = PianoMissioneFuga.LatoCortile * 0.5f;

            // Il palazzo generato è un blocco pieno, senza stanze: le tre cose stanno nei locali del cortile.
            Assert.IsFalse(palazzo.Contiene(InPianta(piano.Cappella)), "la cappella è fuori dal corpo del palazzo");
            Assert.IsFalse(palazzo.Contiene(InPianta(piano.Serva)), "la serva è fuori dal corpo del palazzo");
            Assert.That(Vector2.Distance(InPianta(piano.Cappella), InPianta(piano.Cortile)), Is.LessThan(raggioCortile),
                "la cappella è dentro i muri del cortile");
            Assert.That(Vector2.Distance(InPianta(piano.Serva), InPianta(piano.Cortile)), Is.LessThan(raggioCortile),
                "la serva è dentro i muri del cortile");
            Assert.That(Vector2.Distance(InPianta(piano.Carte), InPianta(piano.Studio)), Is.LessThan(0.01f),
                "le carte stanno nello studio della missione 2");
            Assert.That(Vector2.Distance(InPianta(piano.Cappella), InPianta(piano.Serva)),
                Is.GreaterThan(3f), "le tre cose sono in tre posti diversi");
        }

        [Test]
        public void LUscitaSuiTetti_EInQuotaSulPalazzo()
        {
            var palazzo = Palazzo();
            var piano = Piano();

            Assert.IsTrue(palazzo.Contiene(InPianta(piano.UscitaTetti)));
            Assert.AreEqual(AltezzaPalazzo, piano.UscitaTetti.y, 0.01f, "si esce sul tetto del palazzo");
        }

        [Test]
        public void Nerina_AspettaSuUnTettoVicino()
        {
            var palazzo = Palazzo();
            var piano = Piano();

            Assert.IsFalse(palazzo.Contiene(InPianta(piano.Nerina)), "Nerina aspetta sul tetto della casa accanto");
            Assert.AreEqual(AltezzaTetti, piano.Nerina.y, 0.01f);
        }

        [Test]
        public void LAreaDellaNavMesh_ECopreIlCortileELaStrada()
        {
            var piano = Piano();

            Assert.That(piano.DimensioneNavMesh.x, Is.GreaterThan(PianoMissioneFuga.LatoCortile),
                "la fuga ha bisogno di più del cortile");
            Assert.That(piano.DimensioneNavMesh.y, Is.GreaterThan(PianoMissioneFuga.LatoCortile));
            foreach (var punto in new[] { piano.Cortile, piano.PartenzaLucio, piano.Studio })
            {
                var scarto = new Vector2(punto.x - piano.CentroNavMesh.x, punto.z - piano.CentroNavMesh.z);
                Assert.That(Mathf.Abs(scarto.x), Is.LessThanOrEqualTo(piano.DimensioneNavMesh.x * 0.5f));
                Assert.That(Mathf.Abs(scarto.y), Is.LessThanOrEqualTo(piano.DimensioneNavMesh.y * 0.5f));
            }
        }

        [Test]
        public void Ferracane_EsceLontanoDaLucio()
        {
            var piano = Piano();

            Assert.That(piano.CamminoFerracane.Length, Is.GreaterThanOrEqualTo(2));
            var uscita = piano.CamminoFerracane[^1].Posizione;
            Assert.That(Vector2.Distance(InPianta(uscita), InPianta(piano.PartenzaLucio)),
                Is.GreaterThanOrEqualTo(PianoMissioneGuasto.DistanzaMinimaUscitaFerracane),
                "Ferracane si salva: la sua uscita è lontana da dove sta Lucio");
            Assert.That(piano.Ferracane.z, Is.EqualTo(uscita.z));
        }
    }
}
