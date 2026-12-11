using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I titoli di coda: il markdown dei crediti diventa righe da mostrare (titoli, voci, link come testo) e lo scorrimento
    /// dice dove siamo dal tempo e quando l'ultima riga è uscita.
    /// </summary>
    public class TitoliDiCodaTest
    {
        const string Markdown = @"# Crediti

## Dati cartografici

- Pianta © OpenStreetMap, [licenza ODbL](https://example.org/odbl) e <https://example.org/copyright>.
**Audio** e *musica* con `OGG`.
";

        static string FileCrediti => Path.Combine(Application.dataPath, "..", "Docs", "crediti.md");

        [Test]
        public void Righe_LeggeTitoliVociESaltaLeRigheVuote()
        {
            var righe = TitoliDiCoda.Righe(Markdown);

            CollectionAssert.AreEqual(
                new[] { TipoRigaTitoli.Titolo, TipoRigaTitoli.Sottotitolo, TipoRigaTitoli.Voce, TipoRigaTitoli.Voce },
                righe.Select(r => r.Tipo).ToArray());
            Assert.AreEqual("Crediti", righe[0].Testo);
            Assert.AreEqual("Dati cartografici", righe[1].Testo);
        }

        [Test]
        public void Righe_ToglieLaSintassiMarkdown_EILinkRestanoTesto()
        {
            var righe = TitoliDiCoda.Righe(Markdown);
            var testo = string.Join(" | ", righe.Select(r => r.Testo));

            StringAssert.DoesNotContain("#", testo);
            StringAssert.DoesNotContain("**", testo);
            StringAssert.DoesNotContain("`", testo);
            StringAssert.DoesNotContain("](", testo);
            StringAssert.DoesNotContain("<http", testo);
            StringAssert.Contains("licenza ODbL", testo, "il link tiene il testo");
            StringAssert.DoesNotContain("https://example.org/odbl", testo, "l'indirizzo del link non si legge");
            StringAssert.Contains("https://example.org/copyright", testo, "l'indirizzo fra parentesi angolari resta");
            StringAssert.Contains("Audio e musica con OGG.", testo);
        }

        [Test]
        public void Righe_IlFileDeiCreditiVero_SiLeggeTutto()
        {
            var righe = TitoliDiCoda.Righe(File.ReadAllText(FileCrediti));

            CollectionAssert.IsNotEmpty(righe);
            Assert.IsTrue(righe.Any(r => r.Tipo == TipoRigaTitoli.Titolo));
            Assert.IsTrue(righe.Any(r => r.Tipo == TipoRigaTitoli.Voce));
            foreach (var riga in righe)
            {
                StringAssert.DoesNotContain("](", riga.Testo);
                StringAssert.DoesNotContain("**", riga.Testo);
                StringAssert.DoesNotContain("\\_", riga.Testo, "i caratteri di fuga del markdown spariscono");
            }
        }

        [Test]
        public void Scorrimento_ParteDaZeroEVaAvantiColTempo()
        {
            var scorrimento = new Scorrimento(TitoliDiCoda.Righe(Markdown), 10f);

            Assert.AreEqual(0f, scorrimento.Posizione(0f), 0.001f);
            Assert.AreEqual(10f, scorrimento.Posizione(1f), 0.001f);
            Assert.AreEqual(25f, scorrimento.Posizione(2.5f), 0.001f);
            Assert.IsFalse(scorrimento.Finito(0f));
        }

        [Test]
        public void Scorrimento_AltezzaTotale_SommaLeRighe()
        {
            var scorrimento = new Scorrimento(TitoliDiCoda.Righe(Markdown), 10f);

            var attesa = Scorrimento.AltezzaTitolo + Scorrimento.AltezzaSottotitolo +
                         Scorrimento.AltezzaVoce * 2;
            Assert.AreEqual(attesa, scorrimento.AltezzaTotale, 0.001f);
            Assert.AreEqual(attesa / 10f, scorrimento.Durata, 0.001f);
        }

        [Test]
        public void Scorrimento_Finito_QuandoLUltimaRigaEUscita()
        {
            var scorrimento = new Scorrimento(TitoliDiCoda.Righe(Markdown), 10f);

            Assert.IsFalse(scorrimento.Finito(scorrimento.Durata - 0.01f));
            Assert.IsTrue(scorrimento.Finito(scorrimento.Durata));
            Assert.IsTrue(scorrimento.Finito(scorrimento.Durata + 5f));
        }

        [Test]
        public void Scorrimento_ConLaFinestra_FinisceDopoAncheLAltezzaDellaFinestra()
        {
            var scorrimento = new Scorrimento(TitoliDiCoda.Righe(Markdown), 10f);
            const float finestra = 300f;

            Assert.IsFalse(scorrimento.Finito((scorrimento.AltezzaTotale + finestra) / 10f - 0.1f, finestra));
            Assert.IsTrue(scorrimento.Finito((scorrimento.AltezzaTotale + finestra) / 10f, finestra));
            Assert.IsTrue(scorrimento.Finito(0f, 0f) == scorrimento.Finito(0f));
        }

        [Test]
        public void Scorrimento_SenzaRighe_EsubitoFinito()
        {
            var scorrimento = new Scorrimento(TitoliDiCoda.Righe(""), 10f);

            Assert.AreEqual(0f, scorrimento.AltezzaTotale, 0.001f);
            Assert.IsTrue(scorrimento.Finito(0f));
        }
    }

    /// <summary>
    /// Le fasi dei titoli di coda: il testo finale da solo per i suoi secondi, con la dissolvenza in entrata e in uscita,
    /// poi i crediti, che finiscono quando lo dice lo scorrimento.
    /// </summary>
    public class FasiTitoliTest
    {
        [Test]
        public void Fase_PrimaIlTesto_PoiICrediti_PoiLaFine()
        {
            var fasi = new FasiTitoli(4f, 0.5f);

            Assert.AreEqual(FaseTitoli.TestoFinale, fasi.Fase(0f, false));
            Assert.AreEqual(FaseTitoli.TestoFinale, fasi.Fase(3.9f, false));
            Assert.AreEqual(FaseTitoli.Crediti, fasi.Fase(4f, false));
            Assert.AreEqual(FaseTitoli.Crediti, fasi.Fase(10f, false));
            Assert.AreEqual(FaseTitoli.Fine, fasi.Fase(10f, true));
        }

        [Test]
        public void Fase_ICreditiFinitiContanoSoloDopoIlTesto()
        {
            var fasi = new FasiTitoli(4f, 0.5f);

            // Anche se lo scorrimento dicesse che è tutto scorso, durante il testo la fase resta quella del testo.
            Assert.AreEqual(FaseTitoli.TestoFinale, fasi.Fase(1f, true));
        }

        [Test]
        public void SecondiCrediti_PartonoDopoIlTestoFinale()
        {
            var fasi = new FasiTitoli(4f, 0.5f);

            Assert.AreEqual(0f, fasi.SecondiCrediti(0f), 0.001f);
            Assert.AreEqual(0f, fasi.SecondiCrediti(4f), 0.001f);
            Assert.AreEqual(0f, fasi.SecondiCrediti(-2f), 0.001f);
            Assert.AreEqual(3f, fasi.SecondiCrediti(7f), 0.001f);
            Assert.AreEqual(4f, fasi.InizioCrediti, 0.001f);
        }

        [Test]
        public void OpacitaTesto_SaleRestaPienaEScende()
        {
            var fasi = new FasiTitoli(4f, 0.5f);

            Assert.AreEqual(0f, fasi.OpacitaTesto(0f), 0.001f);
            Assert.AreEqual(0.5f, fasi.OpacitaTesto(0.25f), 0.001f);
            Assert.AreEqual(1f, fasi.OpacitaTesto(0.5f), 0.001f);
            Assert.AreEqual(1f, fasi.OpacitaTesto(2f), 0.001f);
            Assert.AreEqual(0.5f, fasi.OpacitaTesto(3.75f), 0.001f);
            Assert.AreEqual(0f, fasi.OpacitaTesto(4.1f), 0.001f);
        }

        [Test]
        public void OpacitaTesto_SenzaDissolvenza_EsubitoPiena()
        {
            var fasi = new FasiTitoli(4f, 0f);

            Assert.AreEqual(1f, fasi.OpacitaTesto(0f), 0.001f);
            Assert.AreEqual(1f, fasi.OpacitaTesto(2f), 0.001f);
            Assert.AreEqual(1f, fasi.OpacitaTesto(3.99f), 0.001f);
        }

        [Test]
        public void Dissolvenza_NonSuperaMetaTesto()
        {
            var fasi = new FasiTitoli(2f, 5f);

            Assert.AreEqual(1f, fasi.Dissolvenza, 0.001f, "altrimenti il testo non resterebbe mai pieno");
            Assert.AreEqual(0.5f, fasi.OpacitaTesto(0.5f), 0.001f);
        }

        [Test]
        public void SecondiTesto_NonPositivi_UsanoIlPredefinito()
        {
            var fasi = new FasiTitoli(0f);

            Assert.AreEqual(FasiTitoli.SecondiTestoPredefiniti, fasi.SecondiTesto, 0.001f);
            Assert.AreEqual(FasiTitoli.DissolvenzaPredefinita, fasi.Dissolvenza, 0.001f);
        }
    }
}
