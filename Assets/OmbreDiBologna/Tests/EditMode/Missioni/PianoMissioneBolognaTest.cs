using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I posti della missione 1 calcolati sulla pianta, senza scena: i bandi sotto il portico del Podestà, il cammino di ser
    /// Anselmo verso una casa dall'altra parte della piazza, i tetti dei tintori e Nerina sopra, la partenza di Lucio e le ronde.
    /// </summary>
    public class PianoMissioneBolognaTest
    {
        const float Tolleranza = 1e-2f;

        ConfigCitta config;
        readonly List<Object> daDistruggere = new();

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigCitta>();

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
            if (config != null) Object.DestroyImmediate(config);
        }

        static ImprontaLuogo Podesta() => new(new Vector2(0f, 20f), 180f, 60f, 18f);

        static TracciatoPianta Piazza() => new()
        {
            Nome = "Piazza Maggiore",
            Punti = new List<Vector2> { new(-20f, -20f), new(20f, -20f), new(20f, 20f), new(-20f, 20f) },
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

        static Opifici ConTintoria(float x, float z) => new() { Tintorie = { new Tintoria { Centro = new Vector2(x, z) } } };

        /// <summary>La distanza di vista delle guardie, dal loro asset di configurazione (22 m di scena).</summary>
        static float DistanzaVista()
        {
            var guardie = ScriptableObject.CreateInstance<ConfigGuardie>();
            var distanza = guardie.DistanzaVista;
            Object.DestroyImmediate(guardie);
            return distanza;
        }

        PostiMissioneBologna Piano(Opifici opifici = null) => PianoMissioneBologna.Calcola(Podesta(), new[] { Piazza() },
            Citta(
                Casa(new Vector2(-18f, -12f), Vector2.up), // la casa dove arriva ser Anselmo: di là dalla piazza
                Casa(new Vector2(30f, -25f), Vector2.left, altezza: 10f)), // vicino alla tintoria
            opifici ?? ConTintoria(40f, -30f), config, DistanzaVista());

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);

        [Test]
        public void Bandi_StannoSottoIlPorticoDelPodesta()
        {
            var podesta = Podesta();
            var piano = Piano();
            var bandi = InPianta(piano.Bandi);
            Assert.AreEqual(PianoMissioneBologna.DistanzaBandiDallaFacciata, Vector2.Distance(bandi, podesta.Facciata), Tolleranza);
            Assert.That(Vector2.Dot(bandi - podesta.Facciata, podesta.Avanti), Is.GreaterThan(0f), "davanti alla facciata, non dentro");
            Assert.AreEqual(0f, piano.Bandi.y, Tolleranza, "a terra, sotto i portici");
        }

        [Test]
        public void SerAnselmo_ParteDaiBandiEAvanzaVersoLaCasaDallAltraParte()
        {
            var piano = Piano();
            Assert.AreEqual(piano.SerAnselmoPartenza, piano.TappeSerAnselmo.First());
            Assert.AreEqual(piano.ArrivoSerAnselmo, piano.TappeSerAnselmo.Last());
            Assert.That(piano.TappeSerAnselmo.Length, Is.GreaterThanOrEqualTo(3), "servono alcune tappe, non un salto solo");
            for (var i = 1; i < piano.TappeSerAnselmo.Length; i++)
                Assert.That(Vector3.Distance(piano.TappeSerAnselmo[i - 1], piano.TappeSerAnselmo[i]), Is.GreaterThan(0.5f));
            Assert.That(Vector3.Distance(piano.SerAnselmoPartenza, piano.Bandi), Is.LessThan(4f), "parte da lì vicino");
        }

        [Test]
        public void Arrivo_StaDavantiAUnaCasaDellaPiazza()
        {
            var casa = Casa(new Vector2(-18f, -12f), Vector2.up);
            var atteso = casa.Origine + casa.Avanti * PianoMissioneBologna.DistanzaArrivoDallaCasa;
            var piano = Piano();
            Assert.AreEqual(atteso.x, piano.ArrivoSerAnselmo.x, Tolleranza);
            Assert.AreEqual(atteso.z, piano.ArrivoSerAnselmo.z, Tolleranza);
            Assert.AreEqual(0f, piano.ArrivoSerAnselmo.y, Tolleranza);
        }

        [Test]
        public void Tetti_StannoSulColmoDellaCasaVicinoAllaTintoria()
        {
            var casa = Casa(new Vector2(30f, -25f), Vector2.left, altezza: 10f);
            var colmo = casa.Origine - casa.Avanti * (casa.Profondita * 0.5f);
            var quota = casa.AltezzaFacciata + Mathf.Tan(config.PendenzaFalde * Mathf.Deg2Rad) * (casa.Profondita * 0.5f);
            var piano = Piano();
            Assert.AreEqual(colmo.x, piano.TettiTintori.x, Tolleranza);
            Assert.AreEqual(colmo.z, piano.TettiTintori.z, Tolleranza);
            Assert.That(piano.TettiTintori.y, Is.GreaterThanOrEqualTo(quota), "sul colmo, non a metà falda");
        }

        [Test]
        public void Nerina_StaSuQueiTetti()
        {
            var piano = Piano();
            Assert.That(Vector3.Distance(piano.Nerina, piano.TettiTintori), Is.LessThan(3f));
            Assert.AreEqual(piano.TettiTintori.y, piano.Nerina.y, Tolleranza, "sullo stesso tetto");
        }

        [Test]
        public void Partenza_DiLucio_SulTettoDiUnaCasaVicinoAllaPiazza()
        {
            // Non in mezzo alle ronde: sul colmo della casa affacciata più vicina, lontano da quella dove arriva ser Anselmo.
            var casa = Casa(new Vector2(30f, -25f), Vector2.left, altezza: 10f);
            var colmo = casa.Origine - casa.Avanti * (casa.Profondita * 0.5f);
            var quota = casa.AltezzaFacciata + Mathf.Tan(config.PendenzaFalde * Mathf.Deg2Rad) * (casa.Profondita * 0.5f);
            var piano = Piano();
            Assert.AreEqual(colmo.x, piano.PartenzaLucio.x, Tolleranza);
            Assert.AreEqual(colmo.z, piano.PartenzaLucio.z, Tolleranza);
            Assert.That(piano.PartenzaLucio.y, Is.GreaterThanOrEqualTo(quota), "sul colmo, non a terra");
            Assert.That(Vector2.Distance(InPianta(piano.PartenzaLucio), Vector2.zero), Is.LessThan(60f), "vicino alla piazza");
            Assert.That(Vector3.Distance(piano.PartenzaLucio, piano.Bandi), Is.GreaterThan(10f), "non parte sui bandi");
        }

        [Test]
        public void Ronde_QuattroBreviAttornoAllaPiazza()
        {
            var piano = Piano();
            Assert.AreEqual(4, piano.Ronde.Length);
            foreach (var ronda in piano.Ronde)
            {
                Assert.That(ronda.Length, Is.InRange(2, 4), "una ronda breve");
                foreach (var tappa in ronda)
                {
                    Assert.That(Mathf.Abs(tappa.Posizione.x), Is.LessThanOrEqualTo(20.5f), "dentro la piazza");
                    Assert.That(Mathf.Abs(tappa.Posizione.z), Is.LessThanOrEqualTo(20.5f), "dentro la piazza");
                    Assert.AreEqual(0f, tappa.Posizione.y, Tolleranza);
                    Assert.IsTrue(tappa.Orienta, "la guardia guarda lungo la ronda, non verso nord");
                }
                var giro = Mathf.Abs(Mathf.DeltaAngle(ronda[0].Imbardata, ronda[1].Imbardata));
                Assert.That(giro, Is.InRange(179f, 181f), "all'andata e al ritorno guarda nei due versi del lato");
                // Il lato della ronda corre parallelo a un lato della piazza: di traverso la guardia guarderebbe la facciata dei bandi.
                Assert.IsTrue(Mathf.Approximately(ronda[0].Posizione.x, ronda[1].Posizione.x) ||
                              Mathf.Approximately(ronda[0].Posizione.z, ronda[1].Posizione.z),
                    "il lato della ronda è parallelo a un lato della piazza");
            }
        }

        [Test]
        public void Ronde_NonVedonoIBandiNeIlCamminoDiSerAnselmo()
        {
            // Le ronde devono stare fuori dalla distanza di vista delle guardie (più un margine) da ogni punto dei bandi e
            // del cammino: se no, all'ascolto Lucio viene visto e la missione fallisce.
            var distanza = DistanzaVista() + PianoMissioneBologna.MargineRonde;
            Assert.That(PianoMissioneBologna.DistanzaMinimaRonde(Piano()), Is.GreaterThanOrEqualTo(distanza));
        }

        [Test]
        public void AreaNavMesh_CopreTutteLeRondeELCammino()
        {
            // A scala 1 la piazza è grande il doppio: un lato fisso lasciava le ronde fuori dalla NavMesh, ferme.
            var piano = Piano();
            var (centro, lato) = PianoMissioneBologna.AreaNavMesh(piano);
            var mezzo = lato * 0.5f;
            foreach (var punto in piano.TappeSerAnselmo)
            {
                Assert.That(Mathf.Abs(punto.x - centro.x), Is.LessThanOrEqualTo(mezzo), "ser Anselmo cammina dentro l'area");
                Assert.That(Mathf.Abs(punto.z - centro.z), Is.LessThanOrEqualTo(mezzo), "ser Anselmo cammina dentro l'area");
            }
            foreach (var ronda in piano.Ronde)
                foreach (var tappa in ronda)
                {
                    Assert.That(Mathf.Abs(tappa.Posizione.x - centro.x), Is.LessThanOrEqualTo(mezzo), "la ronda gira dentro l'area");
                    Assert.That(Mathf.Abs(tappa.Posizione.z - centro.z), Is.LessThanOrEqualTo(mezzo), "la ronda gira dentro l'area");
                }
        }

        [Test]
        public void SenzaTintorie_ITettiSonoComunqueSullaPianta()
        {
            var piano = Piano(new Opifici());
            Assert.That(piano.TettiTintori.y, Is.GreaterThan(0f));
            Assert.IsFalse(float.IsNaN(piano.TettiTintori.x));
        }

        [Test]
        public void IlPiano_NonCambiaTraDueChiamate()
        {
            var primo = Piano();
            var secondo = Piano();
            CollectionAssert.AreEqual(primo.TappeSerAnselmo, secondo.TappeSerAnselmo);
            Assert.AreEqual(primo.TettiTintori, secondo.TettiTintori);
            Assert.AreEqual(primo.PartenzaLucio, secondo.PartenzaLucio);
        }

        [Test]
        public void Verifica_LaMissioneDelGiocoHaTuttiIPosti()
        {
            var missione = MissioniDelGioco.IlBando();
            daDistruggere.Add(missione);
            CollectionAssert.IsEmpty(PianoMissioneBologna.Verifica(missione, Piano()));
        }

        [Test]
        public void LAssetDelBuilder_HaGliStessiObiettiviDelGioco()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Missione>(
                "Assets/OmbreDiBologna/Generati/Missioni/IlBando.asset");
            Assert.IsNotNull(asset, "l'asset della missione 1 lo scrive CostruttoreMissioni");
            CollectionAssert.IsEmpty(PianoMissioneBologna.Verifica(asset, Piano()));
            var attesi = MissioniDelGioco.IlBando();
            daDistruggere.Add(attesi);
            CollectionAssert.AreEqual(attesi.Obiettivi.Select(o => o.IdBersaglio).ToList(),
                asset.Obiettivi.Select(o => o.IdBersaglio).ToList());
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
            var errori = PianoMissioneBologna.Verifica(missione, Piano());
            Assert.That(errori, Has.Some.Contains("un-posto-inventato"));
        }
    }
}
