using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La missione 5 del design, il Guasto: 5 maggio 1507, sera, Strada San Donato. La folla di Ercole Marescotti
    /// rade al suolo il palazzo Bentivoglio mentre il tetto crolla a tratti; Lucio salva quello che può (cappella,
    /// serva, carte), fugge sui tetti con la notorietà al massimo e chiude con Nerina.
    /// </summary>
    public class Missione5Test
    {
        readonly List<Object> daDistruggere = new();

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        Missione Guasto()
        {
            var missione = MissioniDelGioco.IlGuasto();
            daDistruggere.Add(missione);
            return missione;
        }

        static StatoMondoMissione Mondo(Vector3 lucio, Vector3 bersaglio) => new()
        {
            PosizioneLucio = lucio,
            PosizioneBersaglio = bersaglio,
            BersaglioVivo = true,
        };

        [Test]
        public void IlGuasto_Valida()
        {
            CollectionAssert.IsEmpty(Guasto().Valida());
        }

        [Test]
        public void IlGuasto_VieneDopoIlLume()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.IdIlBando, MissioniDelGioco.IdLaNotteDellaFuga,
                    MissioniDelGioco.IdLIngressoDelPapa, MissioniDelGioco.IdIlLumeDellAsinelli,
                    MissioniDelGioco.IdIlGuasto, MissioniDelGioco.IdIlBancoDiTorrani,
                    MissioniDelGioco.IdIlRitornoRocca, MissioniDelGioco.IdIlRitornoStatua,
                    MissioniDelGioco.IdEpilogo,
                },
                MissioniDelGioco.Ordine.ToArray());
            Assert.AreEqual(MissioniDelGioco.IdIlGuasto,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlLumeDellAsinelli),
                "dal lume si passa al guasto come fra le altre missioni");
            Assert.AreEqual(MissioniDelGioco.IdIlBancoDiTorrani, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlGuasto),
                "dopo il guasto c'è il banco di Torrani");

            var missione = MissioniDelGioco.PerId(MissioniDelGioco.IdIlGuasto);
            try
            {
                Assert.IsNotNull(missione);
                Assert.AreEqual("il-guasto", missione.Id);
                Assert.AreEqual("Il Guasto", missione.Titolo);
            }
            finally
            {
                if (missione != null) Object.DestroyImmediate(missione);
            }
        }

        [Test]
        public void IlGuasto_HaGliObiettiviInOrdine()
        {
            var missione = Guasto();

            CollectionAssert.AreEqual(
                new[]
                {
                    TipoObiettivo.Raggiungi, TipoObiettivo.Ascolta, TipoObiettivo.Raggiungi,
                    TipoObiettivo.Raggiungi, TipoObiettivo.Fuggi, TipoObiettivo.Parla,
                },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());
            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.FollaSanDonato, MissioniDelGioco.Marescotti,
                    MissioniDelGioco.CortileBentivoglio, MissioniDelGioco.UscitaTetti,
                    MissioniDelGioco.PuntoFugaGuasto, MissioniDelGioco.Nerina,
                },
                missione.Obiettivi.Select(o => o.IdBersaglio).ToArray());
        }

        [Test]
        public void IlGuasto_HaLaDataELOraDellaStoria()
        {
            var missione = Guasto();

            Assert.AreEqual("1507", missione.Anno);
            Assert.AreEqual("5 maggio 1507", missione.Data);
            Assert.AreEqual("sera", missione.Ora);
            Assert.AreEqual(18f, missione.OraDelGiorno);
            Assert.AreEqual(MissioniDelGioco.DialogoMarescotti, missione.Obiettivi[1].IdDialogo);
            Assert.AreEqual(MissioniDelGioco.DialogoNerinaGuasto, missione.Obiettivi[5].IdDialogo);
        }

        [Test]
        public void IlGuasto_HaTreFacoltativiNellIntervalloDelCrollo()
        {
            var missione = Guasto();

            Assert.AreEqual(3, missione.Facoltativi.Count);
            CollectionAssert.AreEqual(
                new[] { "cappella", "serva", "carte" },
                missione.Facoltativi.Select(f => f.Id).ToArray());
            foreach (var facoltativo in missione.Facoltativi)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(facoltativo.Id), "ogni facoltativo ha un id stabile");
                Assert.AreEqual(3, facoltativo.DaObiettivo, "attivi solo durante il quarto obiettivo");
                Assert.AreEqual(3, facoltativo.AObiettivo, "attivi solo durante il quarto obiettivo");
                Assert.AreEqual(TipoObiettivo.Ruba, facoltativo.Tipo, "si prendono con E e l'interazione");
            }
        }

        [Test]
        public void IlGuasto_HaIlTempoDelCrolloFinale()
        {
            var missione = Guasto();

            Assert.AreEqual(MissioniDelGioco.SecondiDelCrollo, missione.Obiettivi[3].TempoLimite,
                "il crollo finale chiude l'obiettivo del salvataggio");
        }

        [Test]
        public void IlGuasto_IlFuggiPortaLaNotorietaAlMassimo()
        {
            var missione = Guasto();

            Assert.IsTrue(missione.Obiettivi[4].NotorietaMassima,
                "il fuggi sui tetti comincia con la notorietà al massimo");
            for (var i = 0; i < missione.Obiettivi.Count; i++)
                if (i != 4)
                    Assert.IsFalse(missione.Obiettivi[i].NotorietaMassima);
        }

        [Test]
        public void LaNotorieta_PortaAlMassimo_SaleAlMassimoELivelloPieno()
        {
            var config = ScriptableObject.CreateInstance<ConfigNotorieta>();
            daDistruggere.Add(config);
            var notorieta = new Notorieta(config, 10f);

            notorieta.PortaAlMassimo();

            Assert.AreEqual(config.Massimo, notorieta.Punti);
            Assert.AreEqual(Notorieta.LivelloMassimo(config), notorieta.Livello);
        }

        [Test]
        public void Validazione_FacoltativoConIdDoppio_NonPassa()
        {
            var missione = Guasto();
            var doppio = new ObiettivoMissione
            {
                Id = missione.Facoltativi[0].Id,
                Tipo = TipoObiettivo.Ruba,
                Descrizione = "Un altro reliquiario",
                IdBersaglio = "altro",
                DaObiettivo = 3,
                AObiettivo = 3,
            };
            missione.Facoltativi.Add(doppio);

            Assert.That(missione.Valida(), Has.Some.Contains("doppio"));
        }

        [Test]
        public void Validazione_IntervalloFuoriDagliObiettivi_NonPassa()
        {
            var missione = Guasto();
            missione.Facoltativi[0].AObiettivo = missione.Obiettivi.Count;

            Assert.That(missione.Valida(), Has.Some.Contains("intervallo"));
        }

        [Test]
        public void Validazione_FacoltativoSenzaId_NonPassa()
        {
            var missione = Guasto();
            missione.Facoltativi[1].Id = " ";

            Assert.That(missione.Valida(), Has.Some.Contains("id"));
        }

        [Test]
        public void TuttiIFacoltativi_LaMissioneRiesce()
        {
            AssertMissioneRiuscita(new[] { "cappella", "serva", "carte" });
        }

        [Test]
        public void AlcuniFacoltativi_LaMissioneRiesce()
        {
            AssertMissioneRiuscita(new[] { "serva" });
        }

        [Test]
        public void NessunFacoltativo_LaMissioneRiesce()
        {
            AssertMissioneRiuscita(new string[0]);
        }

        void AssertMissioneRiuscita(IEnumerable<string> salvati)
        {
            var missione = Guasto();
            var avanzamento = new AvanzamentoMissione(missione);
            var facoltativi = new FacoltativiMissione(missione);
            var mondo = Mondo(Vector3.zero, Vector3.zero);

            // 1 e 2: la folla e l'arringa di Marescotti.
            avanzamento.Aggiorna(0.1f, mondo);
            Assert.AreEqual(1, avanzamento.IndiceObiettivo);
            mondo.DialoghiConclusi = new[] { MissioniDelGioco.DialogoMarescotti };
            avanzamento.Aggiorna(0.1f, mondo);
            Assert.AreEqual(2, avanzamento.IndiceObiettivo);
            mondo.DialoghiConclusi = null;

            // 3: il cortile.
            avanzamento.Aggiorna(0.1f, mondo);
            Assert.AreEqual(3, avanzamento.IndiceObiettivo);

            // 4: il salvataggio, coi facoltativi presi nell'ordine dato, uno per fotogramma.
            foreach (var id in salvati)
            {
                var bersaglio = missione.Facoltativi.First(f => f.Id == id).IdBersaglio;
                facoltativi.Aggiorna(3, new StatoMondoMissione { PosizioneLucio = Vector3.zero, OggettoRubato = bersaglio });
                Assert.IsTrue(facoltativi.Fatto(id), $"il facoltativo {id} si segna");
            }
            Assert.AreEqual(salvati.Count(), facoltativi.Compiuti.Count);
            avanzamento.Aggiorna(0.1f, mondo);
            Assert.AreEqual(4, avanzamento.IndiceObiettivo, "l'uscita sui tetti chiude il salvataggio");

            // 5: il fuggi, senza guardie addosso.
            avanzamento.Aggiorna(0.1f, mondo);
            Assert.AreEqual(5, avanzamento.IndiceObiettivo, "al luogo di fuga la fuga è finita");

            // 6: Nerina.
            mondo.DialoghiConclusi = new[] { MissioniDelGioco.DialogoNerinaGuasto };
            avanzamento.Aggiorna(0.1f, mondo);

            Assert.AreEqual(StatoMissione.Riuscita, avanzamento.Stato,
                "i facoltativi non fanno mai fallire la missione, e la missione riesce anche senza");
        }

        // --- I dialoghi nuovi ---

        static string Cartella => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Dialoghi");

        static Dialogo Leggi(string id) => LettoreDialoghi.Leggi(File.ReadAllText(Path.Combine(Cartella, id + ".json")));

        [Test]
        public void IDialoghiDellaMissione5_SiCaricano()
        {
            foreach (var id in new[] { MissioniDelGioco.DialogoMarescotti, MissioniDelGioco.DialogoNerinaGuasto })
            {
                var dialogo = Leggi(id);
                Assert.AreEqual(id, dialogo.Id);
                Assert.That(dialogo.Nodi.Count, Is.GreaterThan(3));
            }
        }

        [Test]
        public void IlDialogoDiMarescotti_ParlaDellaFollaEDelGuasto()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoMarescotti);
            var testi = string.Join(" ", dialogo.Nodi.Select(n => n.Testo));

            StringAssert.Contains("Bentivoglio", testi);
            StringAssert.Contains("Guasto", testi);
            StringAssert.Contains("Ferracane", testi);
            CollectionAssert.Contains(dialogo.Personaggi.Values, "Ercole Marescotti");
        }

        [Test]
        public void IlDialogoDiNerina_HaLaSceltaDiCioCheLucioHaSalvato()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoNerinaGuasto);
            var testi = string.Join(" ", dialogo.Nodi.Select(n => n.Testo));
            var scelte = dialogo.Nodi.SelectMany(n => n.Scelte).Select(s => s.Testo).ToArray();

            StringAssert.Contains("Casalecchio", testi, "i fratelli respinti fuori dalle mura");
            StringAssert.Contains("carro", testi, "Ferracane è scappato con un carro");
            Assert.That(scelte, Has.Some.Contains("reliquiario"), "Lucio dice cosa ha salvato dalla cappella");
            Assert.That(scelte, Has.Some.Contains("serva"), "Lucio dice della serva");
            Assert.That(scelte, Has.Some.Contains("carte"), "Lucio dice delle carte");
            CollectionAssert.Contains(dialogo.Personaggi.Values, "Nerina");
        }

        [Test]
        public void IDialoghiDellaMissione5_HannoTuttiIlFile()
        {
            var chiesti = Guasto().Obiettivi
                .Where(o => !string.IsNullOrWhiteSpace(o.IdDialogo))
                .Select(o => o.IdDialogo)
                .Distinct()
                .ToArray();
            var file = Directory.GetFiles(Cartella, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .ToArray();

            CollectionAssert.IsSubsetOf(chiesti, file);
        }
    }
}
