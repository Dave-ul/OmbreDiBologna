using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Controlla i file veri dei luoghi in Dati/ e l'elenco dei portici: fonti note, nomi e punti dentro la città.</summary>
    public class DatiIsolatiTest
    {
        static string Dati(string file) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", file);
        static string Storia() => File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "storia-1506.md"));

        [Test]
        public void LettoreTorri_LeggeLeRigheESaltaICommenti()
        {
            var torri = LettoreLuoghi.Torri(LettoreLuoghi.IntestazioneTorri + "\n# commento\nTorre A\t44.49\t11.34\t61\t\tWP-Torri\t\nTorre B\t44.5\t11.35\t20,5\t8\tWP-Torri\tnota\n");
            Assert.AreEqual(2, torri.Count);
            Assert.AreEqual("Torre A", torri[0].Nome);
            Assert.AreEqual(61f, torri[0].Altezza);
            Assert.IsNull(torri[0].Lato);
            Assert.AreEqual(20.5f, torri[1].Altezza, 1e-4f, "si accetta anche la virgola");
            Assert.AreEqual(8f, torri[1].Lato);
            Assert.AreEqual(44.49, torri[0].Punto.Lat, 1e-9);
        }

        [Test]
        public void LettoreConventi_ChiostroSiONo()
        {
            var conventi = LettoreLuoghi.Conventi(LettoreLuoghi.IntestazioneConventi + "\nSan A\t44.49\t11.34\tsi\tWP-Torri\t\nSan B\t44.49\t11.34\tno\tWP-Torri\t\n");
            Assert.IsTrue(conventi[0].Chiostro);
            Assert.IsFalse(conventi[1].Chiostro);
        }

        [Test]
        public void LettoreLuoghi_RigaSbagliataDiceDove()
        {
            var errore = Assert.Throws<System.FormatException>(() =>
                LettoreLuoghi.Torri(LettoreLuoghi.IntestazioneTorri + "\nTorre A\tnord\t11.34\t61\t\tWP-Torri\t\n"));
            StringAssert.Contains("riga 2", errore.Message);
        }

        [Test]
        public void OgniFonteDeiLuoghiEDeiPortici_EInStoria1506()
        {
            var storia = Storia();
            var config = ScriptableObject.CreateInstance<ConfigIsolati>();
            var sigle = LettoreLuoghi.Torri(File.ReadAllText(Dati("torri-1506.tsv"))).Select(t => t.Fonte)
                .Concat(LettoreLuoghi.Conventi(File.ReadAllText(Dati("conventi-1506.tsv"))).Select(c => c.Fonte))
                .Concat(config.StradePorticate.Select(s => s.Fonte))
                .Distinct().ToList();
            Object.DestroyImmediate(config);
            CollectionAssert.IsEmpty(sigle.Where(s => !storia.Contains($"**{s}**")));
        }

        [Test]
        public void LeStradePorticate_EsistonoNellaPianta()
        {
            var config = ScriptableObject.CreateInstance<ConfigIsolati>();
            var osm = LettoreGeoJson.Leggi(File.ReadAllText(Dati("pianta-osm.geojson")));
            var nomi = osm.Select(e => e.Nome).ToHashSet();
            var mancanti = config.StradePorticate.Select(s => s.Nome).Where(n => !nomi.Contains(n)).ToList();
            Object.DestroyImmediate(config);
            CollectionAssert.IsEmpty(mancanti);
        }

        [Test]
        public void TorriEConventi_StannoDentroLeMura()
        {
            var pianta = ScriptableObject.CreateInstance<ConfigPianta>();
            var osm = LettoreGeoJson.Leggi(File.ReadAllText(Dati("pianta-osm.geojson")));
            var correzioni = LettoreCorrezioni.Leggi(File.ReadAllText(Dati("correzioni-1506.tsv")));
            var confine = PiantaStorica.Costruisci(osm, correzioni, pianta).Confine;
            var proiezione = new ProiezioneLocale(pianta.Origine, pianta.Scala);
            var punti = LettoreLuoghi.Torri(File.ReadAllText(Dati("torri-1506.tsv"))).Select(t => (t.Nome, t.Punto))
                .Concat(LettoreLuoghi.Conventi(File.ReadAllText(Dati("conventi-1506.tsv"))).Select(c => (c.Nome, c.Punto)));
            var fuori = punti.Where(p => !Geometria2D.Contiene(confine, proiezione.InMetri(p.Punto))).Select(p => p.Nome).ToList();
            Object.DestroyImmediate(pianta);
            CollectionAssert.IsEmpty(fuori);
        }
    }
}
