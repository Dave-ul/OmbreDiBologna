using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>L'indicatore della guardia fuori schermo: bordo del rettangolo ridotto e angolo verso di lei.</summary>
    public class IndicatoreFuoriSchermoTest
    {
        static readonly Vector2 Schermo = new(1920f, 1080f);
        const float Margine = 40f;

        [Test]
        public void AlCentro_DentroLoSchermo_NonMostraIndicatore()
        {
            var indicatore = IndicatoreFuoriSchermo.Calcola(new Vector2(0.5f, 0.5f), 5f, Schermo, Margine);
            Assert.IsFalse(indicatore.Visibile);
            Assert.AreEqual(Vector2.zero, indicatore.Posizione);
        }

        [Test]
        public void ADestraFuori_StaSulBordoDestroAllaStessaAltezza()
        {
            var indicatore = IndicatoreFuoriSchermo.Calcola(new Vector2(1.2f, 0.5f), 5f, Schermo, Margine);
            Assert.IsTrue(indicatore.Visibile);
            Assert.AreEqual(Schermo.x - Margine, indicatore.Posizione.x, 0.01f);
            Assert.AreEqual(Schermo.y * 0.5f, indicatore.Posizione.y, 0.01f);
            Assert.AreEqual(0f, indicatore.Angolo, 0.01f, "verso destra: zero gradi");
        }

        [Test]
        public void InAltoFuori_StaSulBordosuperioreERuotaVersoLAlto()
        {
            var indicatore = IndicatoreFuoriSchermo.Calcola(new Vector2(0.5f, 1.3f), 5f, Schermo, Margine);
            Assert.AreEqual(Schermo.x * 0.5f, indicatore.Posizione.x, 0.01f);
            Assert.AreEqual(Schermo.y - Margine, indicatore.Posizione.y, 0.01f);
            Assert.AreEqual(90f, indicatore.Angolo, 0.01f);
        }

        [Test]
        public void InDiagonale_RestaSullaStessaDirezione_SulBordo()
        {
            var indicatore = IndicatoreFuoriSchermo.Calcola(new Vector2(1.4f, 1.1f), 5f, Schermo, Margine);
            Assert.AreEqual(Schermo.x - Margine, indicatore.Posizione.x, 0.01f, "tocca il bordo destro");
            var centro = Schermo * 0.5f;
            var originale = new Vector2(1.4f * Schermo.x, 1.1f * Schermo.y) - centro;
            var scostamento = indicatore.Posizione - centro;
            Assert.AreEqual(originale.y / originale.x, scostamento.y / scostamento.x, 0.001f, "stessa retta dal centro");
        }

        [Test]
        public void DietroLaCamera_VaSulLatoOpposto()
        {
            var davanti = IndicatoreFuoriSchermo.Calcola(new Vector2(1.2f, 0.5f), 5f, Schermo, Margine);
            var dietro = IndicatoreFuoriSchermo.Calcola(new Vector2(1.2f, 0.5f), -5f, Schermo, Margine);
            Assert.IsTrue(dietro.Visibile);
            Assert.AreEqual(Margine, dietro.Posizione.x, 0.01f, "ribaltato rispetto al centro, finisce sul bordo sinistro");
            Assert.AreEqual(180f, Mathf.Abs(dietro.Angolo), 0.01f);
            Assert.Less(dietro.Posizione.x, davanti.Posizione.x);
        }

        [Test]
        public void DietroLaCamera_AncheSeRibaltatoDentro_VieneSpintoAlBordo()
        {
            var indicatore = IndicatoreFuoriSchermo.Calcola(new Vector2(0.6f, 0.5f), -5f, Schermo, Margine);
            Assert.AreEqual(Margine, indicatore.Posizione.x, 0.01f, "verso sinistra, sul bordo");
            Assert.AreEqual(Schermo.y * 0.5f, indicatore.Posizione.y, 0.01f);
            var drittoDietro = IndicatoreFuoriSchermo.Calcola(new Vector2(0.5f, 0.5f), -5f, Schermo, Margine);
            Assert.AreEqual(Margine, drittoDietro.Posizione.y, 0.01f, "senza direzione si sceglie il bordo in basso");
        }

        [Test]
        public void AgliSpigoli_RestaSulBordoNellaStessaDirezione()
        {
            var inAltoADestra = IndicatoreFuoriSchermo.Calcola(new Vector2(1.5f, 1.5f), 5f, Schermo, Margine);
            Assert.AreEqual(Schermo.y - Margine, inAltoADestra.Posizione.y, 0.01f, "tocca il bordo superiore");
            Assert.Less(inAltoADestra.Posizione.x, Schermo.x - Margine);
            Assert.Greater(inAltoADestra.Posizione.x, Schermo.x * 0.5f);
            var inBassoASinistra = IndicatoreFuoriSchermo.Calcola(new Vector2(-0.4f, -0.2f), 5f, Schermo, Margine);
            Assert.AreEqual(Margine, inBassoASinistra.Posizione.x, 0.01f, "tocca il bordo sinistro");
            Assert.Less(inBassoASinistra.Posizione.y, Schermo.y * 0.5f);
        }
    }
}
