using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Controlla i file veri in Dati/: correzioni leggibili e con fonti note, pianta credibile.</summary>
    public class DatiPiantaTest
    {
        const float CerchiaRealeKm = 7.6f;
        const float ScartoCerchia = 0.12f;
        const int IsolatiMinimi = 150;

        static string Dati(string file) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", file);

        static ConfigPianta config;
        static PiantaStorica pianta;

        [OneTimeSetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigPianta>();
            var osm = LettoreGeoJson.Leggi(File.ReadAllText(Dati("pianta-osm.geojson")));
            var correzioni = LettoreCorrezioni.Leggi(File.ReadAllText(Dati("correzioni-1506.tsv")));
            pianta = PiantaStorica.Costruisci(osm, correzioni, config);
        }

        [OneTimeTearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void OgniFonte_EIndicataInStoria1506()
        {
            var storia = File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "storia-1506.md"));
            var correzioni = LettoreCorrezioni.Leggi(File.ReadAllText(Dati("correzioni-1506.tsv")));
            var mancanti = correzioni.SelectMany(c => c.SigleFonti).Distinct().Where(s => !storia.Contains($"**{s}**")).ToList();
            CollectionAssert.IsEmpty(mancanti);
        }

        [Test]
        public void OgniCorrezione_TrovaQualcosa()
        {
            CollectionAssert.IsEmpty(pianta.CorrezioniInutili.Select(c => c.ToString()));
        }

        [Test]
        public void Confine_LungoQuantoLaTerzaCerchia()
        {
            var perimetro = 0f;
            for (var i = 0; i < pianta.Confine.Count; i++)
                perimetro += Vector2.Distance(pianta.Confine[i], pianta.Confine[(i + 1) % pianta.Confine.Count]);
            var km = perimetro / config.Scala / 1000f;
            Assert.AreEqual(CerchiaRealeKm, km, CerchiaRealeKm * ScartoCerchia);
        }

        [Test]
        public void Isolati_AbbastanzaETuttiDentroLeMura()
        {
            Assert.Greater(pianta.Isolati.Count, IsolatiMinimi);
            foreach (var isolato in pianta.Isolati)
                Assert.IsTrue(Geometria2D.Contiene(pianta.Confine, Geometria2D.PuntoInterno(isolato.Contorno)));
        }

        [Test]
        public void PiazzaMaggiore_NonEUnIsolato()
        {
            Assert.IsFalse(pianta.Isolati.Any(i => Geometria2D.Contiene(i.Contorno, Vector2.zero)));
        }

        [Test]
        public void StradeAperteDopo_NonCiSono()
        {
            var nomi = pianta.Strade.Select(s => s.Nome).ToHashSet();
            Assert.IsFalse(nomi.Contains("Via dell'Indipendenza"));
            Assert.IsFalse(nomi.Contains("Via Guglielmo Marconi"));
            Assert.IsFalse(nomi.Contains("Viale Carlo Pepoli"), "i viali sulle mura non sono strade");
            Assert.IsFalse(nomi.Contains("Piazza Cavour"));
        }

        [Test]
        public void ViaRizzoli_LargaComeIlMercatoDiMezzo()
        {
            var rizzoli = pianta.Strade.Where(s => s.Nome == "Via Francesco Rizzoli").ToList();
            Assert.IsNotEmpty(rizzoli);
            Assert.That(rizzoli.Select(s => s.Larghezza), Is.All.EqualTo(6f * config.Scala).Within(1e-4f));
        }

        [Test]
        public void MissioneIngresso_IlCorteoSullaStradaVera_StaDentroLeMuraEDallaPortaAllaPiazza()
        {
            var piano = PianoMissioneIngresso.Calcola(pianta);
            var punti = piano.PercorsoCorteo.Concat(piano.PercorsoSassoferri)
                .Concat(new[] { piano.PartenzaLucio, piano.FollaAllaPorta, piano.Accoglienza, piano.Vicolo, piano.Nerina });
            foreach (var punto in punti)
            {
                var inPianta = new Vector2(punto.x, punto.z);
                // Il capo del corteo sta sulla porta, cioè esattamente sul confine: lì "dentro" non basta.
                Assert.IsTrue(Geometria2D.Contiene(pianta.Confine, inPianta) || Facciate.DistanzaDalBordo(pianta.Confine, inPianta) < 1f,
                    $"{punto} è fuori dalle mura");
            }

            var prima = piano.PercorsoCorteo[0];
            Assert.Less(Facciate.DistanzaDalBordo(pianta.Confine, new Vector2(prima.x, prima.z)), 2f,
                "il corteo entra dalla porta sulle mura");

            var piazza = pianta.Piazze.First(p => p.Nome == PianoMissioneIngresso.NomePiazza);
            var ultima = piano.PercorsoCorteo[^1];
            Assert.IsTrue(Geometria2D.Contiene(piazza.Punti, new Vector2(ultima.x, ultima.z)),
                "il corteo finisce in Piazza Maggiore");
        }
    }
}
