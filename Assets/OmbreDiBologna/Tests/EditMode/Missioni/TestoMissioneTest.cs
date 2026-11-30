using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I testi delle missioni per l'HUD: ogni motivo di fallimento ha la sua riga in italiano, e i messaggi di completamento,
    /// riuscita e fallimento hanno la forma del design.
    /// </summary>
    public class TestoMissioneTest
    {
        [Test]
        public void Motivo_OgniCondizioneHaIlSuoTesto()
        {
            var testi = new HashSet<string>();
            foreach (CondizioneFallimento condizione in Enum.GetValues(typeof(CondizioneFallimento)))
            {
                var testo = TestoMissione.Motivo(condizione);
                if (condizione == CondizioneFallimento.Nessuna)
                {
                    Assert.IsEmpty(testo, "Nessuna non è un fallimento e non ha testo");
                    continue;
                }
                Assert.IsNotEmpty(testo, $"{condizione} senza testo");
                Assert.IsTrue(testi.Add(testo), $"due condizioni dicono la stessa cosa: \"{testo}\"");
            }
        }

        [Test]
        public void Motivo_DiceLaCosaGiusta()
        {
            StringAssert.Contains("sconfitto", TestoMissione.Motivo(CondizioneFallimento.LucioSconfitto));
            StringAssert.Contains("visto", TestoMissione.Motivo(CondizioneFallimento.Avvistato));
            StringAssert.Contains("bersaglio", TestoMissione.Motivo(CondizioneFallimento.BersaglioPerso));
            StringAssert.Contains("ucciso", TestoMissione.Motivo(CondizioneFallimento.BersaglioUcciso));
            StringAssert.Contains("tempo", TestoMissione.Motivo(CondizioneFallimento.TempoScaduto));
            StringAssert.Contains("allarme", TestoMissione.Motivo(CondizioneFallimento.Allarme));
        }

        [Test]
        public void Fallimento_MetteIlMotivoDopoDuePunti()
        {
            var testo = TestoMissione.Fallimento(CondizioneFallimento.Avvistato);
            StringAssert.StartsWith("Missione fallita: ", testo);
            StringAssert.Contains("visto", testo);
        }

        [Test]
        public void Completato_NominaLObiettivo()
        {
            Assert.AreEqual("Obiettivo completato: Raggiungi i bandi",
                TestoMissione.Completato("Raggiungi i bandi"));
        }

        [Test]
        public void Riuscita_HaIlSuoTesto()
        {
            Assert.AreEqual("Missione riuscita", TestoMissione.Riuscita);
        }
    }
}
