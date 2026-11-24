using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    public class QuartieriTest
    {
        const float Tolleranza = 1e-3f;
        ConfigQuartieri config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigQuartieri>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static Vector3 Verso(float azimut, float distanza = 100f)
        {
            var radianti = azimut * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radianti), 0f, Mathf.Cos(radianti)) * distanza;
        }

        [Test]
        public void Azimut_DaNordInSensoOrario()
        {
            Assert.AreEqual(0f, Quartieri.Azimut(Vector3.forward), Tolleranza);
            Assert.AreEqual(90f, Quartieri.Azimut(Vector3.right), Tolleranza);
            Assert.AreEqual(180f, Quartieri.Azimut(Vector3.back), Tolleranza);
            Assert.AreEqual(270f, Quartieri.Azimut(Vector3.left), Tolleranza);
            Assert.AreEqual(45f, Quartieri.Azimut(new Vector3(1f, 7f, 1f)), Tolleranza, "la quota non conta");
        }

        [TestCase(45f, Quartiere.PortaPiera)]
        [TestCase(120f, Quartiere.PortaRavennate)]
        [TestCase(200f, Quartiere.PortaProcola)]
        [TestCase(260f, Quartiere.PortaProcola)]
        [TestCase(320f, Quartiere.PortaStiera)]
        [TestCase(0f, Quartiere.PortaStiera)]
        public void Di_SpicchioTraLeStradeDelleQuattroPorte(float azimut, Quartiere atteso)
        {
            Assert.AreEqual(atteso, Quartieri.Di(Verso(azimut), Vector3.zero, config));
        }

        [Test]
        public void Di_SulConfineVaAlQuartiereCheComincia()
        {
            Assert.AreEqual(Quartiere.PortaPiera, Quartieri.Di(Verso(config.AzimutGalliera), Vector3.zero, config));
            Assert.AreEqual(Quartiere.PortaRavennate, Quartieri.Di(Verso(config.AzimutSanVitale), Vector3.zero, config));
            Assert.AreEqual(Quartiere.PortaProcola, Quartieri.Di(Verso(config.AzimutCastiglione), Vector3.zero, config));
            Assert.AreEqual(Quartiere.PortaStiera, Quartieri.Di(Verso(config.AzimutSantIsaia), Vector3.zero, config));
        }

        [Test]
        public void Di_ContaLaDirezioneDalCentroDato()
        {
            var centro = new Vector3(500f, 0f, -300f);
            Assert.AreEqual(Quartiere.PortaRavennate, Quartieri.Di(centro + Verso(120f), centro, config));
        }

        [Test]
        public void ConfigPredefinita_Valida()
        {
            CollectionAssert.IsEmpty(config.Errori());
        }

        [Test]
        public void ConfiniFuoriOrdine_Segnalati()
        {
            config.AzimutCastiglione = config.AzimutSanVitale - 1f;
            Assert.IsNotEmpty(config.Errori());
            config.AzimutCastiglione = 154f;
            config.AzimutSantIsaia = 400f;
            Assert.IsNotEmpty(config.Errori());
        }

        [Test]
        public void NomiEScene_DistintiPerOgniQuartiere()
        {
            Assert.AreEqual(4, Quartieri.Tutti.Count);
            Assert.AreEqual(4, Quartieri.Tutti.Select(Quartieri.Nome).Distinct().Count());
            Assert.AreEqual(4, Quartieri.Tutti.Select(Quartieri.NomeScena).Distinct().Count());
            Assert.AreEqual("Porta Ravennate", Quartieri.Nome(Quartiere.PortaRavennate));
        }

        [Test]
        public void NomiDeiQuartieri_ScrittiInStoria1506()
        {
            var storia = File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "storia-1506.md"));
            CollectionAssert.IsEmpty(Quartieri.Tutti.Select(Quartieri.Nome).Where(n => !storia.Contains(n)));
        }

        [Test]
        public void CittaDiProva_OgniQuartiereHaAlmenoUnIsolato()
        {
            var citta = ScriptableObject.CreateInstance<ConfigCitta>();
            try
            {
                var pianta = new PianoCitta(citta);
                var usati = pianta.Isolati.Select(i => Quartieri.Di(i.Centro, pianta.Piazza.Centro, config)).Distinct();
                CollectionAssert.AreEquivalent(Quartieri.Tutti, usati);
            }
            finally
            {
                Object.DestroyImmediate(citta);
            }
        }

        [Test]
        public void DaCaricare_SoloLeSceneMancantiNellOrdineDato()
        {
            var richieste = new[] { "A", "B", "C", "B" };
            CollectionAssert.AreEqual(new[] { "A", "C" }, PianoCaricamento.DaCaricare(richieste, new[] { "B" }));
            CollectionAssert.IsEmpty(PianoCaricamento.DaCaricare(richieste, new[] { "A", "B", "C" }));
        }

        [Test]
        public void DaCaricare_NomiVuotiRifiutati()
        {
            Assert.Throws<ArgumentException>(() => PianoCaricamento.DaCaricare(new[] { "A", " " }, Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => PianoCaricamento.DaCaricare(null, Array.Empty<string>()));
        }
    }
}
