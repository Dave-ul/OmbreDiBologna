using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il file vero del conto: una regola per ogni missione dell'ordine, almeno un momento che dipende dal giocatore e le tre
    /// battute di Nerina, coi momenti senza-caccia e solo-bersaglio dove servono secondo Docs/prompt.md 5.11.
    /// </summary>
    public class DatiContoTest
    {
        ContoDiProva prova;
        RegoleConto regole;

        [SetUp]
        public void Prepara()
        {
            prova = new ContoDiProva();
            regole = LettoreConto.Leggi(ContoDiProva.Testo(ContoDiProva.FileConto), prova.Dialogo, prova.Missione);
        }

        [TearDown]
        public void Pulisci() => prova.Dispose();

        [Test]
        public void OgniMissioneDellOrdine_HaMomentiEBattute()
        {
            foreach (var id in MissioniDelGioco.Ordine)
            {
                var regola = regole.Di(id);
                Assert.IsNotNull(regola, $"manca la missione {id}");
                CollectionAssert.IsNotEmpty(regola.Momenti, $"la missione {id} non ha momenti");
                Assert.IsFalse(string.IsNullOrWhiteSpace(regola.Battute.Alto), $"{id}: manca la battuta alta");
                Assert.IsFalse(string.IsNullOrWhiteSpace(regola.Battute.Pari), $"{id}: manca la battuta pari");
                Assert.IsFalse(string.IsNullOrWhiteSpace(regola.Battute.Basso), $"{id}: manca la battuta bassa");
            }
        }

        [Test]
        public void OgniMissione_HaUnMomentoCheDipendeDalGiocatore()
        {
            foreach (var id in MissioniDelGioco.Ordine)
            {
                var regola = regole.Di(id);
                Assert.IsTrue(regola.Momenti.Any(m => m.Tipo is TipoMomento.Scelta or TipoMomento.Facoltativo
                        or TipoMomento.SenzaCaccia or TipoMomento.SoloBersaglio),
                    $"la missione {id} non ha un momento che dipende dal giocatore");
                Assert.IsTrue(regola.Momenti.Any(m => m.Peso != 0),
                    $"la missione {id} ha solo momenti a peso zero");
            }
        }

        [Test]
        public void IMomentiSenzaCaccia_StannoDoveCEGente()
        {
            foreach (var id in new[]
                     {
                         MissioniDelGioco.IdLaNotteDellaFuga, MissioniDelGioco.IdLIngressoDelPapa,
                         MissioniDelGioco.IdIlBancoDiTorrani, MissioniDelGioco.IdIlRitornoRocca,
                         MissioniDelGioco.IdIlRitornoStatua,
                     })
                Assert.IsTrue(regole.Di(id).Momenti.Any(m => m.Tipo == TipoMomento.SenzaCaccia),
                    $"la missione {id} ha gente attorno e vuole il momento senza-caccia");
        }

        [Test]
        public void IlLumeELaRocca_VoglionoSoloIlBersaglio()
        {
            Assert.IsTrue(regole.Di(MissioniDelGioco.IdIlLumeDellAsinelli).Momenti
                .Any(m => m.Tipo == TipoMomento.SoloBersaglio));
            Assert.IsTrue(regole.Di(MissioniDelGioco.IdIlRitornoRocca).Momenti
                .Any(m => m.Tipo == TipoMomento.SoloBersaglio));
        }

        [Test]
        public void IlGuasto_HaITreFacoltativiConIPesi()
        {
            var guasto = regole.Di(MissioniDelGioco.IdIlGuasto);
            var pesi = guasto.Momenti.Where(m => m.Tipo == TipoMomento.Facoltativo)
                .ToDictionary(m => m.Facoltativo, m => m.Peso);

            Assert.AreEqual(2, pesi["serva"], "la serva è la cosa che conta di più");
            Assert.AreEqual(-1, pesi["carte"], "le carte sono memoria, ma non una vita");
            Assert.AreEqual(1, pesi["cappella"]);
        }

        [Test]
        public void LEpilogo_ScelgieTraPartireERestare()
        {
            var epilogo = regole.Di(MissioniDelGioco.IdEpilogo);
            CollectionAssert.AreEquivalent(new[] { "parti", "resta" }, epilogo.Momenti
                .Where(m => m.Tipo == TipoMomento.Scelta)
                .Select(m => m.Nodo)
                .Distinct());
        }

        [Test]
        public void OgniMomentoFacoltativo_CitaUnFacoltativoDellaMissione()
        {
            var visti = new List<string>();
            foreach (var regola in regole.Missioni)
            {
                var missione = prova.Missione(regola.Missione);
                foreach (var momento in regola.Momenti.Where(m => m.Tipo == TipoMomento.Facoltativo))
                    Assert.IsTrue(missione.Facoltativi.Any(f => f.Id == momento.Facoltativo),
                        $"{regola.Missione}: {momento.Facoltativo} non è un suo facoltativo");
                visti.Add(regola.Missione);
            }
            CollectionAssert.AreEquivalent(MissioniDelGioco.Ordine, visti);
        }
    }
}
