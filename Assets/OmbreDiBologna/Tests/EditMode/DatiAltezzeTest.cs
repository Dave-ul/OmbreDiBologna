using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il vero altezze-1506.tsv contro gli altri file di Dati/ e contro la città generata sulla pianta vera: ogni casa, torre e
    /// campanile resta dentro la tolleranza della sua riga, e la scala della pianta vale anche per le basi dei luoghi.
    /// </summary>
    public class DatiAltezzeTest
    {
        static string Dati(string file) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", file);
        static string Leggi(string file) => File.ReadAllText(Dati(file));
        static string Storia() => File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "storia-1506.md"));
        static TabellaAltezze Tabella() => LettoreAltezze.Leggi(Leggi("altezze-1506.tsv"));

        static List<EdificioDaControllare> EdificiDegliAltriFile() =>
            ControlloAltezze.EdificiDaFile(Leggi("luoghi-1506.tsv"), Leggi("torri-1506.tsv"), Leggi("campanili-1506.tsv"), Leggi("porte-1506.tsv"));

        [Test]
        public void IlFileVero_SiLeggeEOgniFonteEInStoria1506()
        {
            var tabella = Tabella();
            Assert.Greater(tabella.Righe.Count, 60);
            var storia = Storia();
            var mancanti = tabella.Righe.SelectMany(r => r.Fonti).Distinct().Where(s => !storia.Contains($"**{s}**")).ToList();
            CollectionAssert.IsEmpty(mancanti);
        }

        [Test]
        public void OgniEdificioDegliAltriFile_HaLaSuaRigaConLaStessaAltezza()
        {
            CollectionAssert.IsEmpty(ControlloAltezze.Errori(Tabella(), EdificiDegliAltriFile()));
        }

        [Test]
        public void LeCategorieDelleCase_CiSonoTutte()
        {
            var config = ScriptableObject.CreateInstance<ConfigAltezze>();
            Assert.DoesNotThrow(() => AltezzeCase.Da(Tabella(), config));
            CollectionAssert.IsEmpty(config.Errori());
            Object.DestroyImmediate(config);
        }

        [Test]
        public void LeStradeMaggiori_EsistonoNellaPiantaEHannoLaFonte()
        {
            var config = ScriptableObject.CreateInstance<ConfigAltezze>();
            var nomi = LettoreGeoJson.Leggi(Leggi("pianta-osm.geojson")).Select(e => e.Nome).ToHashSet();
            var storia = Storia();
            CollectionAssert.IsEmpty(config.StradeMaggiori.Where(s => !nomi.Contains(s.Nome)).Select(s => s.Nome));
            CollectionAssert.IsEmpty(config.StradeMaggiori.Where(s => !storia.Contains($"**{s.Fonte}**")).Select(s => s.Fonte));
            Object.DestroyImmediate(config);
        }

        [Test]
        public void LaScalaDellaPianta_EUnoELeBasiDeiLuoghiSonoVere()
        {
            var pianta = ScriptableObject.CreateInstance<ConfigPianta>();
            Assert.AreEqual(1f, pianta.Scala, "soluzione scelta nel 6.2: pianta a grandezza vera");
            var proiezione = new ProiezioneLocale(pianta.Origine, pianta.Scala);
            foreach (var luogo in LettoreLuoghi.Principali(Leggi("luoghi-1506.tsv")))
            {
                var impronta = ImprontaLuogo.Da(luogo, proiezione);
                Assert.AreEqual(luogo.Larghezza, impronta.Larghezza, 1e-3f, luogo.Nome);
                Assert.AreEqual(luogo.Profondita, impronta.Profondita, 1e-3f, luogo.Nome);
            }
            Object.DestroyImmediate(pianta);
        }

        [Test]
        public void LeMuraELaGrada_StannoNellaTolleranzaDelleLoroRighe()
        {
            var tabella = Tabella();
            var config = ScriptableObject.CreateInstance<ConfigAltezze>();
            var mura = ScriptableObject.CreateInstance<ConfigMura>();
            var canali = ScriptableObject.CreateInstance<ConfigCanali>();
            AltezzeOpere.Applica(tabella, mura, canali);
            var scarti = AltezzeOpere.Confronta(tabella, mura, canali, config);
            Assert.GreaterOrEqual(scarti.Count, 6);
            CollectionAssert.IsEmpty(scarti.Where(s => !s.Dentro).Select(s => s.ToString()));
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(mura);
            Object.DestroyImmediate(canali);
        }

        [Test]
        public void LaCittaGenerataSullaPiantaVera_RispettaOgniRiga()
        {
            var configPianta = ScriptableObject.CreateInstance<ConfigPianta>();
            var citta = ScriptableObject.CreateInstance<ConfigCitta>();
            var isolati = ScriptableObject.CreateInstance<ConfigIsolati>();
            var configAltezze = ScriptableObject.CreateInstance<ConfigAltezze>();
            var tabella = Tabella();
            var altezze = AltezzeCase.Da(tabella, configAltezze);
            altezze.Applica(citta);
            var pianta = PiantaStorica.Costruisci(LettoreGeoJson.Leggi(Leggi("pianta-osm.geojson")),
                LettoreCorrezioni.Leggi(Leggi("correzioni-1506.tsv")), configPianta);
            var proiezione = new ProiezioneLocale(configPianta.Origine, configPianta.Scala);
            var torri = LettoreLuoghi.Torri(Leggi("torri-1506.tsv")).Concat(LettoreLuoghi.Torri(Leggi("campanili-1506.tsv")))
                .Select(t => new TorreSullaPianta { Nome = t.Nome, Punto = proiezione.InMetri(t.Punto), Altezza = tabella.Di(t.Nome).Altezza1506, Lato = t.Lato ?? 0f })
                .ToList();
            var conventi = LettoreLuoghi.Conventi(Leggi("conventi-1506.tsv"))
                .Select(c => new ConventoSullaPianta { Nome = c.Nome, Punto = proiezione.InMetri(c.Punto), Chiostro = c.Chiostro }).ToList();

            var disposta = DisposizioneBologna.Disponi(pianta, citta, isolati, altezze, configAltezze, torri, conventi);
            var scarti = ConfrontoAltezze.Citta(disposta, tabella, altezze, configAltezze);
            var case_ = disposta.Isolati.SelectMany(i => i.Case).ToList();
            TestContext.WriteLine($"{disposta.Isolati.Count} isolati, {disposta.Scartati.Count} scartati, {case_.Count} case, " +
                                  $"zone: {string.Join(", ", case_.GroupBy(c => c.Zona).Select(g => $"{g.Key} {g.Count()}"))}; " +
                                  $"{scarti.Count} confronti; torri fuori: {string.Join(", ", disposta.TorriFuori)}");

            Assert.Greater(case_.Count, 1000);
            foreach (var zona in new[] { ZonaAltezza.Centro, ZonaAltezza.StradeMaggiori, ZonaAltezza.Mura, ZonaAltezza.Canali })
                Assert.IsTrue(case_.Any(c => c.Zona == zona), $"nessuna casa nella zona {zona}");
            Assert.AreEqual(case_.Count + disposta.Isolati.Sum(i => i.Angoli.Count) + disposta.Isolati.Sum(i => i.Torri.Count), scarti.Count);
            CollectionAssert.IsEmpty(scarti.Where(s => !s.Dentro).Take(20).Select(s => s.ToString()));
            foreach (var o in new Object[] { configPianta, citta, isolati, configAltezze }) Object.DestroyImmediate(o);
        }
    }
}
