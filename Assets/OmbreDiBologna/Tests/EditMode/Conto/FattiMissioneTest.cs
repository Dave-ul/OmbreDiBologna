using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I fatti di una missione per il conto di Nerina: ogni fatto ricorda l'obiettivo in cui è successo, così dopo un Riprova
    /// o un Riprendi restano solo quelli degli obiettivi già chiusi.
    /// </summary>
    public class FattiMissioneTest
    {
        [Test]
        public void TieniFinoA_ToglieIFattiDellObiettivoRipreso()
        {
            var fatti = new FattiMissione();
            fatti.SegnaNodo("nerina", "nessuno", 0);
            fatti.SegnaFacoltativo("serva", 1);
            fatti.SegnaNodo("nerina", "bando", 2);
            fatti.SegnaFacoltativo("carte", 2);
            fatti.SegnaCaccia(2);
            fatti.GuardiaAbbattuta(eraBersaglio: false, indiceObiettivo: 1);
            fatti.GuardiaAbbattuta(eraBersaglio: false, indiceObiettivo: 2);

            fatti.TieniFinoA(2);

            Assert.IsTrue(fatti.NodoRaggiunto("nerina", "nessuno"), "l'obiettivo chiuso resta");
            Assert.IsTrue(fatti.FacoltativoPreso("serva"), "il facoltativo dell'obiettivo chiuso resta");
            Assert.IsFalse(fatti.NodoRaggiunto("nerina", "bando"), "il nodo dell'obiettivo ripreso sparisce");
            Assert.IsFalse(fatti.FacoltativoPreso("carte"), "il facoltativo dell'obiettivo ripreso sparisce");
            Assert.IsFalse(fatti.ObiettivoConCaccia(2), "la caccia dell'obiettivo ripreso sparisce");
            Assert.AreEqual(1, fatti.GuardieAbbattuteNonBersaglio,
                "resta solo la guardia abbattuta nell'obiettivo chiuso");
        }

        [Test]
        public void TieniFinoA_Zero_NonTieneNiente()
        {
            var fatti = new FattiMissione();
            fatti.SegnaNodo("nerina", "nessuno", 0);
            fatti.SegnaCaccia(0);

            fatti.TieniFinoA(0);

            Assert.IsFalse(fatti.NodoRaggiunto("nerina", "nessuno"));
            Assert.IsFalse(fatti.ObiettivoConCaccia(0));
        }

        [Test]
        public void FattiSenzaIndice_ValgonoPerIlPrimoObiettivo()
        {
            var fatti = new FattiMissione();
            fatti.SegnaNodo("nerina", "nessuno");
            fatti.GuardiaAbbattuta(eraBersaglio: false);

            fatti.TieniFinoA(1);

            Assert.IsTrue(fatti.NodoRaggiunto("nerina", "nessuno"), "le chiamate senza indice restano sul primo obiettivo");
            Assert.AreEqual(1, fatti.GuardieAbbattuteNonBersaglio);
        }

        [Test]
        public void Valuta_DopoUnRiprova_NonContaIFattiButtati()
        {
            var regole = new RegoleConto();
            var regola = new RegolaMissione
            {
                Missione = "prova",
                Battute = new BattuteNerina { Alto = "a", Pari = "p", Basso = "b" },
            };
            regola.Momenti.Add(new MomentoConto
            {
                Id = "scelta", Tipo = TipoMomento.Scelta, Peso = 1, Dialogo = "nerina", Nodo = "nessuno",
            });
            regole.Missioni.Add(regola);
            var fatti = new FattiMissione();
            fatti.SegnaNodo("nerina", "nessuno", 0);
            fatti.SegnaNodo("nerina", "bando", 1);

            fatti.TieniFinoA(1);

            Assert.AreEqual(1, ContoNerina.Valuta(regole, "prova", fatti).Totale,
                "il nodo del dialogo vero dell'obiettivo ripreso non si inventa");
        }
    }
}
