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

        static void DentroLArea(Vector3 centro, Vector2 dimensione, Vector3 punto, string cosa)
        {
            var scarto = new Vector2(punto.x - centro.x, punto.z - centro.z);
            Assert.That(Mathf.Abs(scarto.x), Is.LessThanOrEqualTo(dimensione.x * 0.5f), $"{cosa}: fuori in x");
            Assert.That(Mathf.Abs(scarto.y), Is.LessThanOrEqualTo(dimensione.y * 0.5f), $"{cosa}: fuori in z");
        }

        [Test]
        public void LAreaDellaNavMesh_ContieneAncheIlCamminoDiFerracane()
        {
            // Nella build Web Ferracane nasceva 27 m fuori dal riquadro cotto e il suo agente non si creava.
            var piano = Piano();

            DentroLArea(piano.CentroNavMesh, piano.DimensioneNavMesh, piano.CamminoFerracane[0].Posizione,
                "la partenza di Ferracane");
            foreach (var tappa in piano.CamminoFerracane)
                DentroLArea(piano.CentroNavMesh, piano.DimensioneNavMesh, tappa.Posizione, "una tappa di Ferracane");
            foreach (var punto in new[] { piano.Serva, piano.Cappella, piano.Marescotti, piano.PartenzaLucio })
                DentroLArea(piano.CentroNavMesh, piano.DimensioneNavMesh, punto, "un posto della missione");
        }

        [Test]
        public void LaRondaSuiTetti_StaAllaQuotaDelCammino()
        {
            var piano = Piano();
            var (a, b) = PianoMissioneGuasto.RondaSuiTetti(piano, AltezzaPalazzo);
            var quota = PianoMissioneGuasto.QuotaCamminoTetti(AltezzaPalazzo);

            Assert.AreEqual(quota, a.y, 0.001f);
            Assert.AreEqual(quota, b.y, 0.001f);
            Assert.That(Vector2.Distance(InPianta(a), InPianta(b)), Is.GreaterThan(2f), "i due punti sono distinti");
            Assert.AreEqual(AltezzaPalazzo, piano.UscitaTetti.y, 0.01f);
        }

        [Test]
        public void LaRondaSuiTetti_StaDentroIlCammino()
        {
            // La NavMesh dei tetti è cotta dal cammino, che è un rettangolo ruotato: se la ronda ne uscisse, l'agente
            // dell'uomo di Ferracane nascerebbe fuori dal reticolo (l'errore della build Web).
            var piano = Piano();
            var cammino = PianoMissioneGuasto.CamminoDeiTetti(piano, AltezzaPalazzo);
            var (a, b) = PianoMissioneGuasto.RondaSuiTetti(piano, AltezzaPalazzo);

            Assert.IsTrue(cammino.Contiene(a), "il primo punto della ronda è sul cammino");
            Assert.IsTrue(cammino.Contiene(b), "il secondo punto della ronda è sul cammino");
            Assert.AreEqual(PianoMissioneGuasto.QuotaCamminoTetti(AltezzaPalazzo), a.y, 0.001f);
            Assert.AreEqual(PianoMissioneGuasto.QuotaCamminoTetti(AltezzaPalazzo), b.y, 0.001f);
            Assert.That(Vector2.Distance(InPianta(a), InPianta(b)), Is.GreaterThan(2f), "i due punti sono distinti");
        }

        [Test]
        public void IlCamminoDeiTetti_VaSullaFacciataVersoLuscita()
        {
            // Segue l'asse vero del cammino, non le assi della scena: è ruotato, se no resta un rettangolo dritto che
            // attraversa il vuoto tra i tetti.
            var piano = Piano();
            var cammino = PianoMissioneGuasto.CamminoDeiTetti(piano, AltezzaPalazzo);
            var direzione = Quaternion.Euler(0f, cammino.Rotazione, 0f) * Vector3.forward;
            var versoUscita = new Vector2(piano.UscitaTetti.x - cammino.Centro.x, piano.UscitaTetti.z - cammino.Centro.z);

            Assert.AreEqual(PianoMissioneGuasto.QuotaCamminoTetti(AltezzaPalazzo), cammino.Centro.y, 0.001f);
            Assert.AreEqual(PianoMissioneGuasto.LarghezzaCammino, cammino.Larghezza, 0.001f);
            Assert.That(cammino.Lunghezza, Is.GreaterThan(10f), "il cammino attraversa il palazzo");
            Assert.That(Vector2.Dot(new Vector2(direzione.x, direzione.z).normalized, versoUscita.normalized),
                Is.GreaterThan(0.99f), "l'asse del cammino punta all'uscita");
            Assert.IsTrue(cammino.Contiene(piano.UscitaTetti), "l'uscita sui tetti è in fondo al cammino");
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
