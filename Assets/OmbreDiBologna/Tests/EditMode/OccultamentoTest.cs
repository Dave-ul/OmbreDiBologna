using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Regole di occultamento di Lucio: confuso in un gruppo di popolani camminando piano, accovacciato nelle tende dei banchi,
    /// nel pozzo di luce e nell'acqua; volumi dei nascondigli, popolani vicini e passo tenuto in gruppo.
    /// </summary>
    public class OccultamentoTest
    {
        const float Tolleranza = 1e-4f;

        ConfigOccultamento config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigOccultamento>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        /// <summary>Lucio a terra che cammina piano tra <paramref name="vicini"/> popolani.</summary>
        SituazioneLucio InGruppo(int vicini) => new()
        {
            ATerra = true,
            Movimento = StatoMovimento.Camminata,
            Velocita = config.VelocitaMassimaConfuso * 0.8f,
            PopolaniVicini = vicini,
        };

        static SituazioneLucio InNascondiglio(TipoNascondiglio tipo, StatoMovimento movimento, bool aTerra = true) => new()
        {
            ATerra = aTerra,
            Movimento = movimento,
            Nascondiglio = tipo,
        };

        Copertura Di(in SituazioneLucio situazione) => RegoleOccultamento.Calcola(situazione, config);

        [Test]
        public void DaSoloAllAperto_NonENascosto() => Assert.AreEqual(Copertura.Nessuna, Di(InGruppo(0)));

        [Test]
        public void Folla_DaTrePopolaniInSu_SiConfonde()
        {
            Assert.AreEqual(3, config.MinimoGruppo, "il prompt chiede un gruppo di almeno 3 persone");
            Assert.AreEqual(Copertura.Folla, Di(InGruppo(3)));
            Assert.AreEqual(Copertura.Folla, Di(InGruppo(6)));
        }

        [Test]
        public void Folla_InDueNonBasta() => Assert.AreEqual(Copertura.Nessuna, Di(InGruppo(config.MinimoGruppo - 1)));

        [Test]
        public void Folla_FermoTraIPopolani_SiConfonde()
        {
            var fermo = InGruppo(3);
            fermo.Movimento = StatoMovimento.Fermo;
            fermo.Velocita = 0f;
            Assert.AreEqual(Copertura.Folla, Di(fermo));
        }

        [Test]
        public void Folla_TroppoSvelto_SiVede()
        {
            var svelto = InGruppo(3);
            svelto.Velocita = config.VelocitaMassimaConfuso + 0.05f;
            Assert.AreEqual(Copertura.Nessuna, Di(svelto));
            svelto.Velocita = config.VelocitaMassimaConfuso;
            Assert.AreEqual(Copertura.Folla, Di(svelto), "al limite vale ancora");
        }

        [TestCase(StatoMovimento.Corsa)]
        [TestCase(StatoMovimento.Accovacciata)]
        [TestCase(StatoMovimento.InAria)]
        [TestCase(StatoMovimento.Scivolata)]
        public void Folla_SoloCamminandoOFermo(StatoMovimento movimento)
        {
            var situazione = InGruppo(4);
            situazione.Movimento = movimento;
            Assert.AreEqual(Copertura.Nessuna, Di(situazione), movimento.ToString());
        }

        [Test]
        public void Folla_StaccatoDaTerra_NonVale()
        {
            var appeso = InGruppo(4);
            appeso.ATerra = false;
            Assert.AreEqual(Copertura.Nessuna, Di(appeso), "appeso a un appiglio sopra il gruppo");
        }

        [Test]
        public void Tenda_SoloAccovacciato()
        {
            Assert.AreEqual(Copertura.Nessuna, Di(InNascondiglio(TipoNascondiglio.Tenda, StatoMovimento.Fermo)),
                "in piedi dietro il banco la testa sporge");
            Assert.AreEqual(Copertura.Tenda, Di(InNascondiglio(TipoNascondiglio.Tenda, StatoMovimento.Accovacciata)));
            var strisciando = InNascondiglio(TipoNascondiglio.Tenda, StatoMovimento.Accovacciata);
            strisciando.Velocita = 1f;
            Assert.AreEqual(Copertura.Tenda, Di(strisciando), "anche muovendosi accovacciato");
        }

        [Test]
        public void Tenda_StaccatoDaTerra_NonVale() =>
            Assert.AreEqual(Copertura.Nessuna, Di(InNascondiglio(TipoNascondiglio.Tenda, StatoMovimento.Accovacciata, aTerra: false)));

        [TestCase(StatoMovimento.Fermo, true)]
        [TestCase(StatoMovimento.Camminata, true)]
        [TestCase(StatoMovimento.Corsa, true)]
        [TestCase(StatoMovimento.Accovacciata, true)]
        [TestCase(StatoMovimento.InAria, false)]
        public void PozzoDiLuce_NascondeComunque(StatoMovimento movimento, bool aTerra) =>
            Assert.AreEqual(Copertura.PozzoDiLuce, Di(InNascondiglio(TipoNascondiglio.PozzoDiLuce, movimento, aTerra)), movimento.ToString());

        [Test]
        public void Acqua_ImmersoONelColoreDellaVasca()
        {
            Assert.IsFalse(RegoleOccultamento.NascostoInAcqua(false, false, false), "all'asciutto");
            Assert.IsFalse(RegoleOccultamento.NascostoInAcqua(true, false, false), "a galla nel canale");
            Assert.IsTrue(RegoleOccultamento.NascostoInAcqua(true, true, false), "immerso nel canale");
            Assert.IsTrue(RegoleOccultamento.NascostoInAcqua(true, false, true), "a galla nella vasca dei tintori");
            Assert.IsFalse(RegoleOccultamento.NascostoInAcqua(false, true, true), "fuori dall'acqua il resto non conta");
        }

        [Test]
        public void Acqua_DaLaCoperturaDellAcqua()
        {
            Assert.AreEqual(Copertura.Acqua, Di(new SituazioneLucio { InAcqua = true, Immerso = true }));
            Assert.AreEqual(Copertura.Acqua, Di(new SituazioneLucio { InAcqua = true, AcquaCopre = true }));
            Assert.AreEqual(Copertura.Nessuna, Di(new SituazioneLucio { InAcqua = true }), "a galla nel canale si vede");
        }

        [Test]
        public void Nascondigli_VengonoPrimaDellaFolla()
        {
            var tendaTraLaGente = InNascondiglio(TipoNascondiglio.Tenda, StatoMovimento.Accovacciata);
            tendaTraLaGente.PopolaniVicini = 4;
            Assert.AreEqual(Copertura.Tenda, Di(tendaTraLaGente));
            var pozzoTraLaGente = InGruppo(4);
            pozzoTraLaGente.Nascondiglio = TipoNascondiglio.PozzoDiLuce;
            Assert.AreEqual(Copertura.PozzoDiLuce, Di(pozzoTraLaGente));
            var inPiediNellaTendaTraLaGente = InGruppo(4);
            inPiediNellaTendaTraLaGente.Nascondiglio = TipoNascondiglio.Tenda;
            Assert.AreEqual(Copertura.Folla, Di(inPiediNellaTendaTraLaGente), "in piedi nella tenda vale ancora la folla");
        }

        [Test]
        public void Combattimento_ChiCombatteNonSiNasconde()
        {
            var inGruppo = InGruppo(4);
            inGruppo.Combatte = true;
            Assert.AreEqual(Copertura.Nessuna, Di(inGruppo), "in mezzo alla folla, ma sta combattendo");

            var nelPozzo = InNascondiglio(TipoNascondiglio.PozzoDiLuce, StatoMovimento.Fermo);
            nelPozzo.Combatte = true;
            Assert.AreEqual(Copertura.Nessuna, Di(nelPozzo), "nemmeno il pozzo di luce copre chi combatte");
        }

        [Test]
        public void Vicino_EntroIlRaggioEAllaStessaQuota()
        {
            var lucio = new Vector3(5f, 2f, -3f);
            Assert.IsTrue(RegoleOccultamento.Vicino(lucio, lucio + new Vector3(config.RaggioGruppo - 0.01f, 0f, 0f), config));
            Assert.IsFalse(RegoleOccultamento.Vicino(lucio, lucio + new Vector3(config.RaggioGruppo + 0.01f, 0f, 0f), config));
            var diagonale = config.RaggioGruppo * 0.7f;
            Assert.IsTrue(RegoleOccultamento.Vicino(lucio, lucio + new Vector3(diagonale, 0f, -diagonale), config), "conta la distanza in pianta");
            Assert.IsTrue(RegoleOccultamento.Vicino(lucio, lucio + new Vector3(0.5f, config.DislivelloGruppo - 0.05f, 0f), config));
            Assert.IsFalse(RegoleOccultamento.Vicino(lucio, lucio + new Vector3(0.5f, -config.DislivelloGruppo - 0.05f, 0f), config),
                "Lucio sul portico, il gruppo sotto");
        }

        [Test]
        public void ContaVicini_SoloQuelliEntroIlRaggio()
        {
            var popolani = new[]
            {
                new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0.5f), new Vector3(0f, 0.3f, -1.5f),
                new Vector3(10f, 0f, 0f), new Vector3(0f, 4f, 0f),
            };
            Assert.AreEqual(3, RegoleOccultamento.ContaVicini(Vector3.zero, popolani, config));
            Assert.AreEqual(0, RegoleOccultamento.ContaVicini(new Vector3(30f, 0f, 0f), popolani, config));
        }

        [Test]
        public void PassoInGruppo_SegueIPopolaniFinoAlPassoCheConfonde()
        {
            Assert.AreEqual(0f, RegoleOccultamento.PassoInGruppo(config.MinimoGruppo - 1, 1.2f, config), "senza gruppo nessun limite");
            Assert.AreEqual(1.2f, RegoleOccultamento.PassoInGruppo(config.MinimoGruppo, 1.2f, config), Tolleranza, "al passo del gruppo");
            Assert.AreEqual(config.PassoMinimoInFolla, RegoleOccultamento.PassoInGruppo(config.MinimoGruppo, 0f, config), Tolleranza,
                "tra la gente ferma si muove piano");
            Assert.AreEqual(config.VelocitaMassimaConfuso, RegoleOccultamento.PassoInGruppo(5, 4f, config), Tolleranza,
                "mai oltre il passo che confonde");
        }

        [Test]
        public void Configurazione_LaCamminataNormaleNonConfonde()
        {
            var movimento = ScriptableObject.CreateInstance<ConfigMovimento>();
            try
            {
                Assert.Less(config.VelocitaMassimaConfuso, movimento.VelocitaCamminata, "in gruppo Lucio deve rallentare");
                Assert.LessOrEqual(config.PassoMinimoInFolla, config.VelocitaMassimaConfuso);
            }
            finally
            {
                Object.DestroyImmediate(movimento);
            }
        }

        [Test]
        public void Volume_ContieneIlPuntoAncheRuotato()
        {
            // Ruotato di 90°: la larghezza (X locale, 3 m) sta lungo Z, la profondità (1 m) lungo X.
            var volume = new VolumeNascondiglio(new Vector3(10f, 1f, 5f), new Vector3(3f, 2f, 1f), 90f, TipoNascondiglio.Tenda);
            Assert.AreEqual(TipoNascondiglio.Tenda, volume.Tipo);
            Assert.IsTrue(volume.Contiene(new Vector3(10f, 1f, 5f)), "il centro");
            Assert.IsTrue(volume.Contiene(new Vector3(10.4f, 0.5f, 6.4f)), "verso un capo");
            Assert.IsFalse(volume.Contiene(new Vector3(11.4f, 0.5f, 5f)), "fuori dalla profondità");
            Assert.IsFalse(volume.Contiene(new Vector3(10f, 0.5f, 6.6f)), "oltre la larghezza");
            Assert.IsFalse(volume.Contiene(new Vector3(10f, 2.1f, 5f)), "sopra");
            Assert.IsFalse(volume.Contiene(new Vector3(10f, -0.1f, 5f)), "sotto");
        }
    }
}
