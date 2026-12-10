using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il piano della missione 7 su impronte finte, come quello del banco di Torrani: la parte A attorno alla rocca di
    /// Galliera in rovina (folla davanti, Ferracane tra le rovine, Lucio lontano, Nerina su un tetto) e la parte B davanti a
    /// San Petronio (ponteggi fino alla statua, Torrani in cima, il punto dove cade la statua fuori dalla folla).
    /// </summary>
    public class PianoMissioneRitornoTest
    {
        const float Tolleranza = 1e-2f;
        const float AltezzaStatua = 30f;

        ConfigCitta config;
        ConfigRitorno ritorno;
        readonly List<Object> daDistruggere = new();

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigCitta>();
            ritorno = ScriptableObject.CreateInstance<ConfigRitorno>();
            daDistruggere.Add(config);
            daDistruggere.Add(ritorno);
        }

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        /// <summary>La rocca di Galliera: 70 m lungo la facciata, 60 in profondità, facciata a sud.</summary>
        static ImprontaLuogo Rocca() => new(new Vector2(0f, 0f), 200f, 70f, 60f);

        static ImprontaLuogo SanPetronio() => new(new Vector2(0f, -40f), 0f, 60f, 30f);

        static TracciatoPianta Piazza() => new()
        {
            Nome = PianoMissioneRitorno.NomePiazza,
            Punti = new List<Vector2> { new(-25f, -25f), new(25f, -25f), new(25f, 25f), new(-25f, 25f) },
        };

        static Casa Casa(Vector2 origine, Vector2 avanti, float altezza = 10f, float profondita = 8f, float larghezza = 6f) => new()
        {
            Origine = new Vector3(origine.x, 0f, origine.y),
            Avanti = new Vector3(avanti.x, 0f, avanti.y),
            Profondita = profondita,
            Larghezza = larghezza,
            AltezzaFacciata = altezza,
        };

        static CittaStorica Citta(params Casa[] caseDiProva)
        {
            var isolato = new IsolatoCostruito { Tipo = TipoIsolato.Case, Centro = Vector2.zero };
            isolato.Case.AddRange(caseDiProva);
            var citta = new CittaStorica();
            citta.Isolati.Add(isolato);
            return citta;
        }

        PiantaStorica Pianta() => new()
        {
            Confine = new List<Vector2> { new(-100f, -100f), new(100f, -100f), new(100f, 100f), new(-100f, 100f) },
            Strade = new List<TracciatoPianta>(),
            Piazze = new List<TracciatoPianta> { Piazza() },
        };

        CittaStorica CittaDiProva() => Citta(Casa(new Vector2(-30f, 10f), Vector2.right));

        PostiMissioneRocca RoccaPiano() => PianoMissioneRitorno.CalcolaRocca(Rocca(), CittaDiProva(), config, ritorno);

        PostiMissioneStatua StatuaPiano() => PianoMissioneRitorno.CalcolaStatua(SanPetronio(), Pianta(),
            CittaDiProva(), config, ritorno, 0f, AltezzaStatua);

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);

        // --- Parte A: la rocca ---

        [Test]
        public void Ferracane_StaTraLeRovine()
        {
            var rocca = Rocca();
            var piano = RoccaPiano();

            Assert.IsTrue(rocca.Contiene(InPianta(piano.Ferracane)), "il capitano aspetta dentro l'impronta della rocca");
            Assert.AreEqual(0f, piano.Ferracane.y, Tolleranza, "a terra, tra le macerie");
        }

        [Test]
        public void LaFolla_StaDavantiAiRuderi()
        {
            var rocca = Rocca();
            var piano = RoccaPiano();

            Assert.IsFalse(rocca.Contiene(InPianta(piano.Folla)), "la folla resta fuori dalle mura cadute");
            Assert.That(Vector2.Dot(InPianta(piano.Folla) - rocca.Facciata, rocca.Avanti),
                Is.EqualTo(ritorno.DistanzaFollaDaiRuderi).Within(Tolleranza),
                "davanti alla facciata, dove si raduna chi vuole abbatterla");
            Assert.That(Vector2.Distance(InPianta(piano.Capopopolo), InPianta(piano.Folla)), Is.LessThan(5f),
                "chi parla è nella folla");
        }

        [Test]
        public void Lucio_ParteLontanoDaiRuderi()
        {
            var piano = RoccaPiano();

            Assert.That(Vector2.Distance(InPianta(piano.PartenzaLucio), InPianta(piano.Ferracane)),
                Is.GreaterThanOrEqualTo(ritorno.DistanzaMinimaPartenzaRocca),
                "venti metri almeno: il duello non si apre di sorpresa");
            Assert.AreEqual(0f, piano.PartenzaLucio.y, Tolleranza);
        }

        [Test]
        public void LaFuga_SiAllontanaDaiRuderi()
        {
            var piano = RoccaPiano();
            var rocca = Rocca();

            Assert.That(Vector2.Distance(InPianta(piano.PuntoDiFuga), InPianta(piano.Folla)),
                Is.GreaterThan(Vector2.Distance(InPianta(piano.PartenzaLucio), InPianta(piano.Folla))),
                "si fugge oltre la partenza, lontano dalla rocca");
            Assert.IsFalse(rocca.Contiene(InPianta(piano.PuntoDiFuga)));
        }

        [Test]
        public void Nerina_StaSuUnTettoVicinoAllaRocca()
        {
            var casa = Casa(new Vector2(-30f, 10f), Vector2.right);
            var piano = RoccaPiano();
            var colmo = casa.Origine - casa.Avanti * (casa.Profondita * 0.5f);
            var quota = casa.AltezzaFacciata + Mathf.Tan(config.PendenzaFalde * Mathf.Deg2Rad) * (casa.Profondita * 0.5f);

            Assert.That(Vector2.Distance(InPianta(piano.Nerina), new Vector2(colmo.x, colmo.z)),
                Is.LessThanOrEqualTo(ritorno.ScostamentoNerina + Tolleranza), "Nerina è sul colmo");
            Assert.That(piano.Nerina.y, Is.GreaterThanOrEqualTo(quota), "sul colmo, non a metà falda");
        }

        // --- Parte B: la statua ---

        [Test]
        public void IlPuntoDiCaduta_StaInPiazzaAllaLarghezzaDellaStatua()
        {
            var piano = StatuaPiano();
            var chiesa = SanPetronio();

            Assert.IsTrue(Geometria2D.Contiene(Piazza().Punti, InPianta(piano.PuntoCadutaStatua)),
                "la statua cade in piazza, non sul tetto della chiesa");
            Assert.That(Vector2.Distance(InPianta(piano.PuntoCadutaStatua), chiesa.Facciata),
                Is.EqualTo(AltezzaStatua + ritorno.SporgenzaBaseStatua).Within(Tolleranza),
                "dal perno sulla facciata arriva tanto lontano quanto è alta");
            Assert.AreEqual(0f, piano.PuntoCadutaStatua.y, Tolleranza);
        }

        const float QuotaStatua = 12f;
        const float StatuaAltezza = 3.2f;

        [Test]
        public void IlPuntoDiCaduta_StaDoveArrivaLaStatua()
        {
            // La statua vera: base a 12 m sulla facciata, alta 3,2 m. Ruota sul perno della base, quindi la cima arriva
            // a 3,2 m dal muro, non a 15,2: il piano deve aspettarla lì, e la folla starne fuori.
            var piano = PianoMissioneRitorno.CalcolaStatua(SanPetronio(), Pianta(), CittaDiProva(), config, ritorno,
                QuotaStatua, StatuaAltezza);
            var chiesa = SanPetronio();

            Assert.That(Vector2.Distance(InPianta(piano.PuntoCadutaStatua), chiesa.Facciata),
                Is.EqualTo(StatuaAltezza + ritorno.SporgenzaBaseStatua).Within(Tolleranza),
                "l'atterraggio è alla distanza della statua, non alla quota della sua base");
            Assert.That(piano.PuntoCadutaStatua.y, Is.EqualTo(0f).Within(Tolleranza));
            Assert.That(Vector2.Distance(InPianta(piano.PiazzaPiena), InPianta(piano.PuntoCadutaStatua)),
                Is.GreaterThanOrEqualTo(ritorno.MargineCadutaDallaFolla), "la folla resta fuori dal punto vero");
        }

        [Test]
        public void IPonteggi_SalgonoLungoLaFacciataFinoAllaStatua()
        {
            var piano = StatuaPiano();
            var chiesa = SanPetronio();

            Assert.That(piano.Ponteggi.Length, Is.GreaterThanOrEqualTo(4), "un ponteggio, non una scala a un gradino");
            Assert.AreEqual(0f, piano.Ponteggi[0].y, Tolleranza, "si comincia da terra");
            Assert.AreEqual(AltezzaStatua, piano.Ponteggi[^1].y, Tolleranza, "l'ultimo è all'altezza della statua");
            for (var i = 1; i < piano.Ponteggi.Length; i++)
                Assert.That(piano.Ponteggi[i].y, Is.GreaterThan(piano.Ponteggi[i - 1].y), $"tratto {i}");
            foreach (var ponteggio in piano.Ponteggi)
                Assert.That(Vector2.Distance(InPianta(ponteggio), chiesa.Facciata),
                    Is.EqualTo(ritorno.DistanzaPonteggiDallaFacciata).Within(Tolleranza),
                    "i ponteggi stanno davanti alla facciata");
        }

        [Test]
        public void LaCima_ELaStatuaETorrani()
        {
            var piano = StatuaPiano();

            Assert.AreEqual(AltezzaStatua, piano.CimaPonteggi.y, Tolleranza);
            var chiesa = SanPetronio();
            Assert.That(Vector2.Distance(InPianta(piano.CimaPonteggi), chiesa.Facciata),
                Is.EqualTo(ritorno.DistanzaPonteggiDallaFacciata * 0.5f).Within(Tolleranza),
                "in cima si sta al centro dell'asse, non sul bordo esterno");
            Assert.That(Vector2.Distance(InPianta(piano.Torrani), InPianta(piano.CimaPonteggi)), Is.LessThan(2f),
                "Torrani aspetta in cima ai ponteggi");
            Assert.AreEqual(AltezzaStatua, piano.Torrani.y, Tolleranza);
        }

        [Test]
        public void LaFolla_RestaFuoriDallaCaduta()
        {
            var piano = StatuaPiano();

            Assert.IsTrue(Geometria2D.Contiene(Piazza().Punti, InPianta(piano.PiazzaPiena)));
            Assert.That(Vector2.Distance(InPianta(piano.PiazzaPiena), InPianta(piano.PuntoCadutaStatua)),
                Is.GreaterThanOrEqualTo(ritorno.MargineCadutaDallaFolla),
                "la statua non deve cadere addosso a chi guarda");
        }

        [Test]
        public void LaPartenza_EInPiazzaELontanaDaiPonteggi()
        {
            var piano = StatuaPiano();

            Assert.IsTrue(Geometria2D.Contiene(Piazza().Punti, InPianta(piano.PartenzaLucio)));
            Assert.That(Vector2.Distance(InPianta(piano.PartenzaLucio), InPianta(piano.Torrani)),
                Is.GreaterThanOrEqualTo(ritorno.DistanzaMinimaPartenzaStatua));
            Assert.AreEqual(0f, piano.PartenzaLucio.y, Tolleranza);
            Assert.That(Vector2.Distance(InPianta(piano.PartenzaLucio), InPianta(piano.PiazzaPiena)),
                Is.GreaterThan(1f), "la partenza non è il punto della folla");
        }

        [Test]
        public void LaFugaEsceDallaPiazza_DallaParteOppostaAllaChiesa()
        {
            var piano = StatuaPiano();

            Assert.IsFalse(Geometria2D.Contiene(Piazza().Punti, InPianta(piano.PuntoDiFuga)));
            Assert.That(Vector2.Distance(InPianta(piano.PuntoDiFuga), InPianta(piano.PuntoCadutaStatua)),
                Is.GreaterThan(ritorno.DistanzaMinimaPartenzaStatua), "lontano dal caos");
        }

        [Test]
        public void Nerina_StaSuUnTettoVicinoAllaPiazza()
        {
            var piano = StatuaPiano();

            Assert.That(piano.Nerina.y, Is.GreaterThan(0f), "Nerina aspetta in quota");
            Assert.That(Vector2.Distance(InPianta(piano.Nerina), Vector2.zero), Is.LessThan(45f), "una casa vicina");
        }

        // --- La verifica dei dati ---

        [Test]
        public void Verifica_LeDueMissioniHannoTuttiIPosti()
        {
            var rocca = MissioniDelGioco.IlRitornoRocca();
            var statua = MissioniDelGioco.IlRitornoStatua();
            daDistruggere.Add(rocca);
            daDistruggere.Add(statua);

            CollectionAssert.IsEmpty(PianoMissioneRitorno.VerificaRocca(rocca, RoccaPiano()));
            CollectionAssert.IsEmpty(PianoMissioneRitorno.VerificaStatua(statua, StatuaPiano()));
        }

        [Test]
        public void Verifica_SegnalaUnBersaglioCheAPostoNonCe()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi, Descrizione = "Vai chissà dove", IdBersaglio = "un-posto-inventato", Raggio = 3f,
            });

            Assert.That(PianoMissioneRitorno.VerificaRocca(missione, RoccaPiano()), Has.Some.Contains("un-posto-inventato"));
            Assert.That(PianoMissioneRitorno.VerificaStatua(missione, StatuaPiano()), Has.Some.Contains("un-posto-inventato"));
        }

        [Test]
        public void SenzaPiazzaMaggiore_IlPianoDellaStatuaNonSiFa()
        {
            var pianta = Pianta();
            pianta.Piazze.Clear();

            Assert.Throws<System.InvalidOperationException>(() => PianoMissioneRitorno.CalcolaStatua(SanPetronio(),
                pianta, CittaDiProva(), config, ritorno, 0f, AltezzaStatua));
        }

        [Test]
        public void SenzaCase_NerinaNonHaUnTetto()
        {
            var pianta = Pianta();
            Assert.Throws<System.InvalidOperationException>(() =>
                PianoMissioneRitorno.CalcolaStatua(SanPetronio(), pianta, new CittaStorica(), config, ritorno, 0f, AltezzaStatua));
        }
    }
}
