using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il piano dell'epilogo: Lucio parte da una strada a 50-80 m dalle vasche dei tintori della missione 2 (fuori dalle case),
    /// Nerina l'aspetta alle vasche, la Compagnia sta sulla riva, i fratelli alla porta verso nord-est e il destino va alla
    /// porta o sui tetti dei tintori.
    /// </summary>
    public class PianoMissioneEpilogoTest
    {
        const float Tolleranza = 1e-2f;
        const float AltezzaCasotto = 4.5f;

        ConfigEpilogo config;
        ConfigCanali canali;
        ConfigAcqua acqua;
        readonly List<Object> daDistruggere = new();

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigEpilogo>();
            canali = ScriptableObject.CreateInstance<ConfigCanali>();
            acqua = ScriptableObject.CreateInstance<ConfigAcqua>();
            daDistruggere.Add(config);
            daDistruggere.Add(canali);
            daDistruggere.Add(acqua);
        }

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        /// <summary>Una strada lunga a nord delle vasche: i punti a 50-80 m da loro stanno tutti qui.</summary>
        static TracciatoPianta Via() => new()
        {
            Nome = "Via di prova",
            Larghezza = 6f,
            Punti = new List<Vector2> { new(-90f, 95f), new(90f, 95f) },
        };

        static PiantaStorica Pianta(bool conStrada = true) => new()
        {
            Confine = new List<Vector2> { new(-100f, -100f), new(100f, -100f), new(100f, 100f), new(-100f, 100f) },
            Piazze = new List<TracciatoPianta>(),
            Strade = conStrada ? new List<TracciatoPianta> { Via() } : new List<TracciatoPianta>(),
        };

        /// <summary>Una casa a cavallo della strada, con la facciata rivolta a sud e il corpo verso nord.</summary>
        static Casa CasaSullaVia(float sinistra, float destra) => new()
        {
            Origine = new Vector3((sinistra + destra) * 0.5f, 0f, 98f),
            Avanti = new Vector3(0f, 0f, 1f),
            Larghezza = destra - sinistra,
            Profondita = 8f,
            AltezzaFacciata = 9f,
        };

        static CittaStorica Citta(params Casa[] caseDiProva)
        {
            var isolato = new IsolatoCostruito { Tipo = TipoIsolato.Case, Centro = Vector2.zero };
            isolato.Case.AddRange(caseDiProva);
            var citta = new CittaStorica();
            citta.Isolati.Add(isolato);
            return citta;
        }

        /// <summary>Le vasche della missione 2, a nord-est della piazza: la tintoria guarda il canale verso nord.</summary>
        static PostiMissioneFuga PostiFuga() => new()
        {
            Vasche = new Vector3(40f, 0.2f, 40f),
            Nerina = new Vector3(38f, 0f, 36f),
            Canale = new Vector3(40f, 0f, 30f),
            BersaglioTuffo = new Vector3(40f, 0.2f, 35f),
        };

        static Tintoria TintoriaDiProva() => new()
        {
            Centro = new Vector2(40f, 44f),
            Casotto = new List<Vector2>
            {
                new(38f, 43f), new(42f, 43f), new(42f, 45f), new(38f, 45f),
            },
            Impronta = new List<Vector2>
            {
                new(36f, 36f), new(44f, 36f), new(44f, 45f), new(36f, 45f),
            },
        };

        static List<PortaPosata> Porte() => new()
        {
            new()
            {
                Nome = "Porta San Donato", Tipo = TipoPorta.Porta, Centro = new Vector2(0f, 60f),
                Avanti = Vector2.up, Larghezza = 6f,
            },
            new()
            {
                Nome = "Porta Mascarella", Tipo = TipoPorta.Porta, Centro = new Vector2(60f, 60f),
                Avanti = new Vector2(0.7071f, 0.7071f), Larghezza = 6f,
            },
            new()
            {
                Nome = "Porta Galliera", Tipo = TipoPorta.Porta, Centro = new Vector2(55f, -10f),
                Avanti = Vector2.right, Larghezza = 6f,
            },
        };

        PostiMissioneEpilogo Piano() => PianoMissioneEpilogo.Calcola(Pianta(), PostiFuga(), TintoriaDiProva(),
            Porte(), Citta(), config, AltezzaCasotto);

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);

        [Test]
        public void LaPorta_ELaPiuVicinaVersoNordEst()
        {
            var piano = Piano();

            Assert.AreEqual("Porta Mascarella", piano.NomePorta,
                "si parte per Ferrara verso nord-est, non verso nord o a sud");
        }

        [Test]
        public void Lucio_ParteSuUnaStradaATra50E80MetriDalleVasche()
        {
            var piano = Piano();
            var partenza = InPianta(piano.PartenzaLucio);

            Assert.AreEqual(0f, piano.PartenzaLucio.y, Tolleranza, "a terra, in strada");
            Assert.That(Vector2.Distance(partenza, InPianta(PostiFuga().Vasche)),
                Is.InRange(config.DistanzaMinimaDalleVasche, config.DistanzaMassimaDalleVasche),
                "né addosso alle vasche né dall'altra parte della città");
            Assert.That(DistanzaDallaVia(partenza), Is.LessThanOrEqualTo(Via().Larghezza * 0.5f + Tolleranza),
                "la partenza sta sulla strada, sotto le insegne del duca");
        }

        /// <summary>La distanza dal mezzo della strada di prova (un segmento orizzontale).</summary>
        static float DistanzaDallaVia(Vector2 punto) => Mathf.Abs(punto.y - 95f);

        [Test]
        public void LaPartenza_NonStaDentroLeCase()
        {
            // Una casa copre la metà ovest della strada: il punto che sarebbe più vicino alle vasche cade lì dentro.
            var casa = CasaSullaVia(-10f, 10f);
            var piano = PianoMissioneEpilogo.Calcola(Pianta(), PostiFuga(), TintoriaDiProva(), Porte(), Citta(casa),
                config, AltezzaCasotto);
            var partenza = InPianta(piano.PartenzaLucio);

            Assert.IsFalse(Geometria2D.Contiene(casa.ImprontaSullaPianta(), partenza), "fuori dall'impronta della casa");
            Assert.That(Vector2.Distance(partenza, InPianta(PostiFuga().Vasche)),
                Is.InRange(config.DistanzaMinimaDalleVasche, config.DistanzaMassimaDalleVasche));
        }

        [Test]
        public void SenzaStradeNellaBanda_IlPianoNonSiFa()
        {
            Assert.Throws<System.InvalidOperationException>(() => PianoMissioneEpilogo.Calcola(Pianta(false), PostiFuga(),
                TintoriaDiProva(), Porte(), Citta(), config, AltezzaCasotto));
        }

        [Test]
        public void Nerina_EAlLeVascheDellaMissione2()
        {
            var piano = Piano();

            Assert.AreEqual(PostiFuga().Nerina, piano.Nerina, "Nerina aspetta dove aspettava la prima notte");
        }

        [Test]
        public void LaCompagnia_StaSullaRivaVicinoAlleVasche()
        {
            var piano = Piano();

            Assert.AreEqual(config.FigureCompagnia, piano.Compagnia.Length);
            var riva = (InPianta(piano.Nerina) - InPianta(PostiFuga().Vasche)).normalized;
            foreach (var figura in piano.Compagnia)
            {
                Assert.That(Vector2.Distance(InPianta(figura), InPianta(piano.Nerina)),
                    Is.LessThanOrEqualTo(config.RaggioCompagnia + Tolleranza), "le figure stanno attorno a Nerina, sulla riva");
                Assert.That(Vector2.Dot(InPianta(figura) - InPianta(piano.Nerina), riva), Is.GreaterThanOrEqualTo(-Tolleranza),
                    "dal lato della terra, non dentro l'acqua");
                Assert.That(Vector2.Distance(InPianta(figura), InPianta(piano.Nerina)), Is.GreaterThan(0.5f),
                    "nessuno sta dentro Nerina");
            }
        }

        [Test]
        public void IlDestinoAllaPorta_StaDentroLeMura()
        {
            var piano = Piano();
            var mascarella = Porte()[1];

            var scarto = InPianta(piano.DestinoAllaPorta) - mascarella.Centro;
            Assert.That(Vector2.Dot(scarto, mascarella.Avanti), Is.LessThan(0f), "dentro la città, non fuori");
            Assert.AreEqual(0f, piano.DestinoAllaPorta.y, Tolleranza);
            Assert.That(Vector2.Distance(InPianta(piano.DestinoAllaPorta), mascarella.Centro),
                Is.EqualTo(config.DistanzaDestinoDallaPorta).Within(Tolleranza));
        }

        [Test]
        public void IlDestinoSuiTetti_StaSulTettoDelCasottoDeiTintori()
        {
            var piano = Piano();

            Assert.AreEqual(AltezzaCasotto, piano.DestinoSuiTetti.y, Tolleranza);
            Assert.IsTrue(Geometria2D.Contiene(TintoriaDiProva().Casotto, InPianta(piano.DestinoSuiTetti)),
                "si resta sul tetto della tintoria, non a terra");
        }

        [Test]
        public void IFratelli_EAiCavalli_StannoAllaPortaDaCuiSiParte()
        {
            var piano = Piano();
            var mascarella = Porte()[1];

            Assert.AreEqual(2, piano.Cavalli.Length);
            Assert.That(Vector2.Dot(InPianta(piano.Fratelli) - mascarella.Centro, mascarella.Avanti), Is.LessThan(0f),
                "i fratelli aspettano dentro la porta");
            foreach (var cavallo in piano.Cavalli)
                Assert.That(Vector2.Distance(InPianta(cavallo), InPianta(piano.Fratelli)),
                    Is.LessThan(config.ScostamentoCavalli * 2f + Tolleranza));
        }

        [Test]
        public void Verifica_LEpilogoHaTuttiIPosti()
        {
            var missione = MissioniDelGioco.Epilogo();
            daDistruggere.Add(missione);

            CollectionAssert.IsEmpty(PianoMissioneEpilogo.Verifica(missione, Piano()));
        }

        [Test]
        public void Verifica_SegnalaUnBersaglioSenzaPosto()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi, Descrizione = "Vai chissà dove", IdBersaglio = "inventato", Raggio = 3f,
            });

            Assert.That(PianoMissioneEpilogo.Verifica(missione, Piano()), Has.Some.Contains("inventato"));
        }

    }
}
