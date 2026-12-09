using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il piano della missione 6 su una pianta finta: Bice e il canto davanti alla facciata di San Petronio, il banco di
    /// Torrani a metà del Mercato di Mezzo lungo i banchi veri di <see cref="DisposizioneBanchi"/>, Guarnaschi a qualche
    /// banco di distanza, la partenza di Lucio in piazza lontano dal banco e Nerina sul tetto di una casa vicina.
    /// </summary>
    public class PianoMissioneTorraniTest
    {
        const float Tolleranza = 1e-2f;
        const float LarghezzaVia = 6f;

        ConfigCitta config;
        ConfigLuoghi luoghi;
        readonly List<Object> daDistruggere = new();

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigCitta>();
            luoghi = ScriptableObject.CreateInstance<ConfigLuoghi>();
        }

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
            if (config != null) Object.DestroyImmediate(config);
            if (luoghi != null) Object.DestroyImmediate(luoghi);
        }

        static ImprontaLuogo SanPetronio() => new(new Vector2(0f, -40f), 0f, 60f, 30f);

        static TracciatoPianta Piazza() => new()
        {
            Nome = PianoMissioneTorrani.NomePiazza,
            Punti = new List<Vector2> { new(-25f, -25f), new(25f, -25f), new(25f, 25f), new(-25f, 25f) },
        };

        static TracciatoPianta Mercato() => new()
        {
            Nome = "Via Francesco Rizzoli",
            Larghezza = LarghezzaVia,
            Punti = new List<Vector2> { new(30f, -60f), new(30f, 60f) },
        };

        static Casa Casa(Vector2 origine, Vector2 avanti, float altezza = 9f, float profondita = 8f, float larghezza = 6f) => new()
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
            Strade = new List<TracciatoPianta> { Mercato() },
            Piazze = new List<TracciatoPianta> { Piazza() },
        };

        PostiMissioneTorrani Piano() => PianoMissioneTorrani.Calcola(Pianta(), SanPetronio(),
            Citta(Casa(new Vector2(-30f, 10f), Vector2.right, altezza: 10f)), config, luoghi);

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);

        /// <summary>La distanza dal banco alla mezzeria della via: dentro il mezzo largo della strada.</summary>
        static float DistanzaDalMezzo(Vector2 punto, TracciatoPianta via)
        {
            var minima = float.PositiveInfinity;
            for (var i = 1; i < via.Punti.Count; i++)
            {
                Geometria2D.Proiezione(via.Punti[i - 1], via.Punti[i], punto, out var distanza);
                minima = Mathf.Min(minima, distanza);
            }
            return minima;
        }

        [Test]
        public void Bice_StaDavantiAllaFacciataDiSanPetronioFuoriDallaChiesa()
        {
            var sanPetronio = SanPetronio();
            var piano = Piano();
            var bice = InPianta(piano.Bice);

            Assert.IsFalse(sanPetronio.Contiene(bice), "Bice sta in piazza, fuori dall'ingombro della chiesa");
            Assert.That(Vector2.Dot(bice - sanPetronio.Facciata, sanPetronio.Avanti), Is.GreaterThan(0f),
                "davanti alla facciata, non dietro");
            Assert.That(Vector2.Distance(bice, sanPetronio.Facciata),
                Is.EqualTo(PianoMissioneTorrani.DistanzaBiceDallaFacciata).Within(Tolleranza));
        }

        [Test]
        public void IlCanto_StaVicinoABiceEDentroLaPiazza()
        {
            var piazza = Piazza();
            var piano = Piano();

            Assert.That(Vector2.Distance(InPianta(piano.Canto), InPianta(piano.Bice)),
                Is.LessThan(PianoMissioneTorrani.ScostamentoCanto + 1f), "Bice canta dove riceve le lettere");
            Assert.IsTrue(Geometria2D.Contiene(piazza.Punti, InPianta(piano.Canto)), "il canto si sente in piazza");
            Assert.IsTrue(Geometria2D.Contiene(piazza.Punti, InPianta(piano.Bice)));
        }

        [Test]
        public void IlBanco_StaAMetaDelMercatoLungoIBanchi()
        {
            var via = Mercato();
            var banchi = DisposizioneBanchi.Lungo(via.Punti, via.Larghezza, luoghi.PassoBanchi, luoghi.MargineBanchi,
                luoghi.ProfonditaBanco);
            var piano = Piano();
            var banco = InPianta(piano.Banco);

            Assert.That(DistanzaDalMezzo(banco, via), Is.LessThanOrEqualTo(LarghezzaVia * 0.5f),
                "il banco è dentro la via del mercato");

            // È un banco vero, non un posto inventato: la posizione coincide con uno di quelli che il builder poserebbe.
            Assert.IsTrue(banchi.Any(b => Vector2.Distance(b.Posizione, banco) < Tolleranza),
                "il banco di Torrani è uno dei banchi di DisposizioneBanchi");

            // A metà del mercato, non a un capo.
            var centro = (via.Punti[0] + via.Punti[^1]) * 0.5f;
            Assert.That(Mathf.Abs(banco.y - centro.y), Is.LessThan(PianoMissioneTorrani.PassoBancoMassimoDallaMeta),
                "il banco sta a metà del mercato");
        }

        [Test]
        public void Torrani_StaDietroIlSuoBanco()
        {
            var via = Mercato();
            var banchi = DisposizioneBanchi.Lungo(via.Punti, via.Larghezza, luoghi.PassoBanchi, luoghi.MargineBanchi,
                luoghi.ProfonditaBanco);
            var piano = Piano();
            var banco = InPianta(piano.Banco);
            var torrani = InPianta(piano.Torrani);
            var versoLaVia = banchi.Single(b => Vector2.Distance(b.Posizione, banco) < Tolleranza).VersoLaVia;

            Assert.That(Vector2.Distance(torrani, banco), Is.LessThan(2f), "il banchiere è al suo banco");
            Assert.That(Vector2.Dot(torrani - banco, versoLaVia), Is.LessThan(0f),
                "Torrani sta dietro il banco, dalla parte della casa");
        }

        [Test]
        public void Guarnaschi_StaAQualcheBancoDiDistanza()
        {
            var piano = Piano();
            var distanza = Vector2.Distance(InPianta(piano.Guarnaschi), InPianta(piano.Banco));

            Assert.That(distanza, Is.GreaterThan(4f), "non è addosso a Torrani");
            Assert.That(distanza, Is.LessThan(25f), "resta nello stesso tratto di mercato");
        }

        [Test]
        public void LaPartenzaDiLucio_EInPiazzaELontanaDalBanco()
        {
            var piano = Piano();
            var partenza = InPianta(piano.PartenzaLucio);

            Assert.IsTrue(Geometria2D.Contiene(Piazza().Punti, partenza), "Lucio parte dalla piazza");
            Assert.That(Vector2.Distance(partenza, InPianta(piano.Banco)),
                Is.GreaterThanOrEqualTo(PianoMissioneTorrani.DistanzaMinimaPartenzaDalBanco),
                "parte lontano dal banco: al mercato ci arriva camminando");
            Assert.AreEqual(0f, piano.PartenzaLucio.y, Tolleranza, "a terra");
        }

        [Test]
        public void Nerina_StaSuUnTettoVicinoAllaPiazza()
        {
            var casa = Casa(new Vector2(-30f, 10f), Vector2.right, altezza: 10f);
            var piano = Piano();
            var colmo = casa.Origine - casa.Avanti * (casa.Profondita * 0.5f);
            var quota = casa.AltezzaFacciata + Mathf.Tan(config.PendenzaFalde * Mathf.Deg2Rad) * (casa.Profondita * 0.5f);

            Assert.That(Vector2.Distance(InPianta(piano.Nerina), new Vector2(colmo.x, colmo.z)),
                Is.LessThanOrEqualTo(PianoMissioneTorrani.ScostamentoNerina + Tolleranza), "Nerina è sul colmo");
            Assert.That(piano.Nerina.y, Is.GreaterThanOrEqualTo(quota), "sul colmo, non a metà falda");
            Assert.That(Vector2.Distance(InPianta(piano.Nerina), Vector2.zero), Is.LessThan(45f), "una casa vicina");
        }

        [Test]
        public void Verifica_LaMissioneDelGiocoHaTuttiIPosti()
        {
            var missione = MissioniDelGioco.IlBancoDiTorrani();
            daDistruggere.Add(missione);

            CollectionAssert.IsEmpty(PianoMissioneTorrani.Verifica(missione, Piano()));
        }

        [Test]
        public void Verifica_SegnalaUnBersaglioCheABolognaNonCe()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi, Descrizione = "Vai chissà dove", IdBersaglio = "un-posto-inventato", Raggio = 3f,
            });

            Assert.That(PianoMissioneTorrani.Verifica(missione, Piano()), Has.Some.Contains("un-posto-inventato"));
        }

        [Test]
        public void SenzaIlMercato_IlPianoNonSiFa()
        {
            var pianta = Pianta();
            pianta.Strade.Clear();

            Assert.Throws<System.InvalidOperationException>(() => PianoMissioneTorrani.Calcola(pianta, SanPetronio(),
                Citta(Casa(new Vector2(-30f, 10f), Vector2.right)), config, luoghi));
        }

        [Test]
        public void SenzaPiazzaMaggiore_IlPianoNonSiFa()
        {
            var pianta = Pianta();
            pianta.Piazze.Clear();

            Assert.Throws<System.InvalidOperationException>(() => PianoMissioneTorrani.Calcola(pianta, SanPetronio(),
                Citta(Casa(new Vector2(-30f, 10f), Vector2.right)), config, luoghi));
        }
    }
}
