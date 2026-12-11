using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I suggerimenti dei tasti: ognuno si vede la prima volta che serve, i tasti vengono dall'elenco dei comandi (non
    /// scritti a mano), la maschera si salva e rilegge, e non escono due suggerimenti a raffica: la coda aspetta l'intervallo
    /// e serve prima il più importante.
    /// </summary>
    public class SuggerimentiTastiTest
    {
        InputActionMap mappa;
        SuggerimentiTasti suggerimenti;

        [SetUp]
        public void Prepara()
        {
            mappa = MappaGiocatore.Crea();
            suggerimenti = new SuggerimentiTasti(ElencoComandi.Da(mappa), 5f);
        }

        [TearDown]
        public void Pulisci() => mappa.Dispose();

        [Test]
        public void LaPrimaVolta_IlTestoHaITasti()
        {
            var testo = suggerimenti.Chiedi(Abilita.Salto, 0f);

            StringAssert.Contains("Spazio", testo);
            Assert.IsTrue(suggerimenti.Visto(Abilita.Salto));
        }

        [Test]
        public void LaSecondaVolta_NonRipete()
        {
            suggerimenti.Chiedi(Abilita.Salto, 0f);

            Assert.AreEqual("", suggerimenti.Chiedi(Abilita.Salto, 100f));
        }

        [Test]
        public void ITasti_VengonoDallElencoComandi()
        {
            StringAssert.Contains("Maiusc", suggerimenti.Chiedi(Abilita.CorsaLibera, 0f));
            StringAssert.Contains("Clic sinistro", suggerimenti.Chiedi(Abilita.Attacco, 100f));
            StringAssert.Contains("Z", suggerimenti.Chiedi(Abilita.Schivata, 200f));
            StringAssert.Contains("W A S D", suggerimenti.Chiedi(Abilita.Muoversi, 300f));
        }

        [Test]
        public void UnSuggerimentoOgniIntervallo()
        {
            Assert.IsNotEmpty(suggerimenti.Chiedi(Abilita.Salto, 0f));
            Assert.AreEqual("", suggerimenti.Chiedi(Abilita.Attacco, 1f), "prima dell'intervallo non esce");
            Assert.AreEqual("", suggerimenti.Aggiorna(4f), "nemmeno appena prima");
            var dopo = suggerimenti.Aggiorna(5f);
            StringAssert.Contains("Clic sinistro", dopo, "passato l'intervallo esce quello in coda");
            Assert.IsTrue(suggerimenti.Visto(Abilita.Attacco));
        }

        [Test]
        public void InCoda_VinceIlPiuImportante()
        {
            suggerimenti.Chiedi(Abilita.Salto, 0f);
            suggerimenti.Chiedi(Abilita.Schivata, 1f);
            suggerimenti.Chiedi(Abilita.Muoversi, 1f);

            var primo = suggerimenti.Aggiorna(10f);
            var secondo = suggerimenti.Aggiorna(20f);

            StringAssert.Contains("W A S D", primo, "muoversi viene prima di schivare");
            StringAssert.Contains("Z", secondo);
            Assert.IsTrue(suggerimenti.Visto(Abilita.Muoversi));
            Assert.IsTrue(suggerimenti.Visto(Abilita.Schivata));
        }

        [Test]
        public void LoStessoSuggerimento_NonEntraDueVolteInCoda()
        {
            suggerimenti.Chiedi(Abilita.Salto, 0f);
            suggerimenti.Chiedi(Abilita.Attacco, 1f);
            suggerimenti.Chiedi(Abilita.Attacco, 1f);
            Assert.AreEqual(1, suggerimenti.InCoda.Count, "lo stesso suggerimento non entra due volte in coda");

            StringAssert.Contains("Clic sinistro", suggerimenti.Aggiorna(10f));
            Assert.AreEqual("", suggerimenti.Aggiorna(20f), "in coda ce n'era uno solo");
            Assert.IsEmpty(suggerimenti.InCoda);
        }

        [Test]
        public void LaMaschera_SiSalvaESiRilegge()
        {
            suggerimenti.Chiedi(Abilita.Salto, 0f);
            suggerimenti.Chiedi(Abilita.Accovacciata, 100f);
            var maschera = suggerimenti.Maschera;
            Assert.That(maschera, Is.Not.EqualTo(0));

            var letti = new SuggerimentiTasti(ElencoComandi.Da(mappa), 5f);
            letti.Imposta(maschera);

            Assert.IsTrue(letti.Visto(Abilita.Salto));
            Assert.IsTrue(letti.Visto(Abilita.Accovacciata));
            Assert.IsFalse(letti.Visto(Abilita.Distrazioni));
            Assert.IsFalse(letti.Visto(Abilita.Attacco));
            Assert.AreEqual("", letti.Chiedi(Abilita.Salto, 0f));
            Assert.IsNotEmpty(letti.Chiedi(Abilita.Attacco, 100f));
        }

        [Test]
        public void UnaMascheraConBitSconosciuti_NonCambiaNiente()
        {
            suggerimenti.Imposta(-1);

            Assert.IsFalse(suggerimenti.Visto(Abilita.Salto));
            Assert.IsNotEmpty(suggerimenti.Chiedi(Abilita.Salto, 0f), "i bit che non esistono si scartano");
        }

        [Test]
        public void NessunSuggerimento_NonEUnAbilita()
        {
            Assert.AreEqual("", suggerimenti.Chiedi(Abilita.Nessuna, 0f));
            Assert.AreEqual(0, suggerimenti.Maschera);
        }

        [Test]
        public void OgniAbilita_HaIlSuoTesto()
        {
            var abilita = System.Enum.GetValues(typeof(Abilita)).Cast<Abilita>().Where(a => a != Abilita.Nessuna);

            var adesso = 0f;
            foreach (var una in abilita)
            {
                var testo = suggerimenti.Chiedi(una, adesso);
                Assert.IsNotEmpty(testo, $"l'abilità {una} non ha un testo");
                adesso += 10f;
            }
        }
    }
}
