using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La valutazione del conto: ogni tipo di momento vale nel verso giusto (preso o no, caccia o no, bersaglio solo o no),
    /// i valori si sommano, e il giudizio e la battuta di Nerina usano le soglie della config.
    /// </summary>
    public class ContoNerinaTest
    {
        const string Missione = "prova";

        ConfigConto config;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigConto>();
            config.SogliaAlto = 10;
            config.SogliaBasso = 0;
            config.SogliaMomentoAlto = 2;
            config.SogliaMomentoBasso = 0;
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static RegoleConto Regole()
        {
            var regole = new RegoleConto();
            var missione = new RegolaMissione
            {
                Missione = Missione,
                Battute = new BattuteNerina { Alto = "alto", Pari = "pari", Basso = "basso" },
            };
            missione.Momenti.Add(new MomentoConto
            {
                Id = "scelta", Tipo = TipoMomento.Scelta, Peso = 1, Dialogo = "nerina", Nodo = "nessuno",
            });
            missione.Momenti.Add(new MomentoConto
            {
                Id = "facoltativo", Tipo = TipoMomento.Facoltativo, Peso = 2, Facoltativo = "serva",
            });
            missione.Momenti.Add(new MomentoConto
            {
                Id = "caccia", Tipo = TipoMomento.SenzaCaccia, Peso = 3, IndiceObiettivo = 2,
            });
            missione.Momenti.Add(new MomentoConto { Id = "solo", Tipo = TipoMomento.SoloBersaglio, Peso = 2 });
            regole.Missioni.Add(missione);
            return regole;
        }

        [Test]
        public void Scelta_FattaValeIlPeso_NonFattaZero()
        {
            var fatti = new FattiMissione();
            fatti.SegnaNodo("nerina", "nessuno");

            Assert.AreEqual(1, ContoNerina.Valuta(Regole(), Missione, fatti).Valore("scelta"));
            Assert.AreEqual(0, ContoNerina.Valuta(Regole(), Missione, new FattiMissione()).Valore("scelta"));
        }

        [Test]
        public void Facoltativo_PresoValeIlPeso_NonPresoZero()
        {
            var fatti = new FattiMissione();
            fatti.SegnaFacoltativo("serva");

            Assert.AreEqual(2, ContoNerina.Valuta(Regole(), Missione, fatti).Valore("facoltativo"));
            Assert.AreEqual(0, ContoNerina.Valuta(Regole(), Missione, new FattiMissione()).Valore("facoltativo"));
        }

        [Test]
        public void SenzaCaccia_NessunaGuardiaInCaccia_Peso_AltrimentiMenoPeso()
        {
            var tranquilla = new FattiMissione();
            Assert.AreEqual(3, ContoNerina.Valuta(Regole(), Missione, tranquilla).Valore("caccia"),
                "nessuna caccia durante l'obiettivo: il peso va a favore");

            var conCaccia = new FattiMissione();
            conCaccia.SegnaCaccia(2);
            Assert.AreEqual(-3, ContoNerina.Valuta(Regole(), Missione, conCaccia).Valore("caccia"),
                "la caccia durante l'obiettivo toglie il peso");
        }

        [Test]
        public void SenzaCaccia_CacciaInUnAltroObiettivo_NonConta()
        {
            var fatti = new FattiMissione();
            fatti.SegnaCaccia(4);

            Assert.AreEqual(3, ContoNerina.Valuta(Regole(), Missione, fatti).Valore("caccia"));
        }

        [Test]
        public void SoloBersaglio_NessunAbbattutoInPiu_Peso_AltrimentiMenoPeso()
        {
            var pulito = new FattiMissione();
            Assert.AreEqual(2, ContoNerina.Valuta(Regole(), Missione, pulito).Valore("solo"));

            var sporco = new FattiMissione();
            sporco.GuardiaAbbattuta(eraBersaglio: false);
            Assert.AreEqual(-2, ContoNerina.Valuta(Regole(), Missione, sporco).Valore("solo"));
        }

        [Test]
        public void SoloBersaglio_LaVittimaDelBersaglio_NonConta()
        {
            var fatti = new FattiMissione();
            fatti.GuardiaAbbattuta(eraBersaglio: true);

            Assert.AreEqual(2, ContoNerina.Valuta(Regole(), Missione, fatti).Valore("solo"));
        }

        [Test]
        public void Valuta_SommaITreMomentiInUnTotale()
        {
            var fatti = new FattiMissione();
            fatti.SegnaNodo("nerina", "nessuno");
            fatti.SegnaFacoltativo("serva");

            var valutazione = ContoNerina.Valuta(Regole(), Missione, fatti);

            Assert.AreEqual(1 + 2 + 3 + 2, valutazione.Totale);
            Assert.AreEqual(4, valutazione.Momenti.Count);
        }

        [Test]
        public void Valuta_MissioneSconosciuta_Niente()
        {
            Assert.IsNull(ContoNerina.Valuta(Regole(), "inventata", new FattiMissione()));
            Assert.IsNull(ContoNerina.Valuta(Regole(), "inventata", null));
            Assert.IsNull(ContoNerina.Valuta(null, Missione, new FattiMissione()));
        }

        [Test]
        public void Valuta_SenzaFatti_NonLLancia()
        {
            var valutazione = ContoNerina.Valuta(Regole(), Missione, null);
            Assert.IsNotNull(valutazione);
        }

        [Test]
        public void Totale_SommaLeMissioniSalvate()
        {
            var dati = new DatiSalvataggio();
            dati.Conto["il-bando"] = new Dictionary<string, int> { ["scelta"] = 2, ["caccia"] = 3 };
            dati.Conto["il-guasto"] = new Dictionary<string, int> { ["serva"] = 2, ["carte"] = -1 };

            Assert.AreEqual(6, ContoNerina.Totale(dati));
            Assert.AreEqual(0, ContoNerina.Totale(new DatiSalvataggio()));
            Assert.AreEqual(0, ContoNerina.Totale(null));
        }

        [Test]
        public void Giudizio_TreFasceConLeSoglieDellaConfig()
        {
            Assert.AreEqual(Giudizio.Alto, ContoNerina.Giudizio(12, config));
            Assert.AreEqual(Giudizio.Alto, ContoNerina.Giudizio(10, config));
            Assert.AreEqual(Giudizio.Pari, ContoNerina.Giudizio(5, config));
            Assert.AreEqual(Giudizio.Pari, ContoNerina.Giudizio(1, config));
            Assert.AreEqual(Giudizio.Basso, ContoNerina.Giudizio(0, config));
            Assert.AreEqual(Giudizio.Basso, ContoNerina.Giudizio(-4, config));
        }

        [Test]
        public void BattutaDopo_ScegleLaBattutaDellaMissioneConLeSueSoglie()
        {
            var regole = Regole();

            Assert.AreEqual("alto", ContoNerina.BattutaDopo(regole, Missione, 2, config));
            Assert.AreEqual("pari", ContoNerina.BattutaDopo(regole, Missione, 1, config));
            Assert.AreEqual("basso", ContoNerina.BattutaDopo(regole, Missione, 0, config));
            Assert.AreEqual("basso", ContoNerina.BattutaDopo(regole, Missione, -3, config));
            Assert.IsNull(ContoNerina.BattutaDopo(regole, "inventata", 3, config));
        }

        [Test]
        public void BattutaDopo_ConLeSoglieDiDefault_UnaRispostaNeutraNonERimproverata()
        {
            var predefinita = ScriptableObject.CreateInstance<ConfigConto>();
            try
            {
                var regole = Regole();
                Assert.AreEqual("pari", ContoNerina.BattutaDopo(regole, Missione, 0, predefinita));
                Assert.AreEqual("basso", ContoNerina.BattutaDopo(regole, Missione, -1, predefinita));
            }
            finally
            {
                Object.DestroyImmediate(predefinita);
            }
        }

        [Test]
        public void DaFacoltativi_PrendeSoloIMomentiFacoltativiPresi()
        {
            var regole = Regole();
            var dati = new DatiSalvataggio();
            dati.Facoltativi["prova"] = new List<string> { "serva" };

            var conto = ContoNerina.DaFacoltativi(regole, dati);

            Assert.AreEqual(2, conto[Missione]["facoltativo"]);
            Assert.AreEqual(1, conto[Missione].Count, "gli altri momenti non si inventano");
        }

        [Test]
        public void DaFacoltativi_UnFacoltativoSenzaMomento_NonEntra()
        {
            var dati = new DatiSalvataggio();
            dati.Facoltativi["prova"] = new List<string> { "cappella" };

            Assert.IsEmpty(ContoNerina.DaFacoltativi(Regole(), dati));
        }
    }
}
