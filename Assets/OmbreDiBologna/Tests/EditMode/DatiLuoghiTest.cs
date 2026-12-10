using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I file veri dei luoghi principali e delle loro varianti: fonti note, ricette con le varianti giuste, luoghi dentro le
    /// mura e lo stato della città nelle missioni come nella tabella dei luoghi di Docs/design.md.
    /// </summary>
    public class DatiLuoghiTest
    {
        static string Dati(string file) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", file);
        static string Storia() => File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "storia-1506.md"));

        static readonly System.Collections.Generic.List<LuogoDati> luoghi =
            LettoreLuoghi.Principali(File.ReadAllText(Dati("luoghi-1506.tsv")));
        static readonly System.Collections.Generic.List<VarianteDati> varianti =
            LettoreLuoghi.Varianti(File.ReadAllText(Dati("varianti-1506.tsv")));

        [Test]
        public void LettorePrincipali_LeggeMisureScalaERicetta()
        {
            var righe = LettoreLuoghi.Principali(LettoreLuoghi.IntestazionePrincipali +
                "\n# commento\nTorre A\tDue Torri\tasinelli\t44.49\t11.34\t201\t8,15\t8.15\t97.2\tvera\tSM-DueTorri\t\n");
            var torre = righe.Single();
            Assert.AreEqual(RicettaLuogo.Asinelli, torre.Ricetta);
            Assert.AreEqual("Due Torri", torre.Gruppo);
            Assert.AreEqual(8.15f, torre.Larghezza, 1e-4f);
            Assert.AreEqual(97.2f, torre.Altezza, 1e-4f);
            Assert.IsFalse(torre.InScalaPianta);
            CollectionAssert.AreEqual(new[] { "SM-DueTorri" }, torre.Fonti);
        }

        [Test]
        public void LettorePrincipali_RicettaOScalaSconosciuta_DiceDove()
        {
            var ricetta = Assert.Throws<FormatException>(() => LettoreLuoghi.Principali(LettoreLuoghi.IntestazionePrincipali +
                "\nTorre A\tG\tpiramide\t44.49\t11.34\t0\t8\t8\t9\tvera\tX\t\n"));
            StringAssert.Contains("riga 2", ricetta.Message);
            Assert.Throws<FormatException>(() => LettoreLuoghi.Principali(LettoreLuoghi.IntestazionePrincipali +
                "\nTorre A\tG\tasinelli\t44.49\t11.34\t0\t8\t8\t9\tmetà\tX\t\n"));
        }

        [Test]
        public void LettoreVarianti_DateParzialiAgliEstremi()
        {
            var righe = LettoreLuoghi.Varianti(LettoreLuoghi.IntestazioneVarianti + "\nRocca\tRocca\t1507\t1511-05-26\tSB-Galliera\t\nRocca\tRovine\t1511-05-27\t\tSB-Galliera\t\n");
            Assert.AreEqual(new DataStorica(1507, 1, 1), righe[0].Periodo.Dal);
            Assert.AreEqual(new DataStorica(1511, 5, 26), righe[0].Periodo.Al);
            Assert.AreEqual(DataStorica.Nessuna, righe[1].Periodo.Al);
        }

        [Test]
        public void OgniFonte_EInStoria1506()
        {
            var storia = Storia();
            var sigle = luoghi.SelectMany(l => l.Fonti).Concat(varianti.SelectMany(v => v.Fonti)).Distinct();
            CollectionAssert.IsEmpty(sigle.Where(s => !storia.Contains($"**{s}**")));
        }

        [Test]
        public void OgniVariante_EDiUnLuogoCheLaSaFare()
        {
            foreach (var variante in varianti)
            {
                var luogo = luoghi.SingleOrDefault(l => l.Nome == variante.Luogo);
                Assert.IsNotNull(luogo, $"{variante.Luogo} non è in luoghi-1506.tsv");
                CollectionAssert.Contains(RicetteLuoghi.Varianti(luogo.Ricetta), variante.Variante, variante.Luogo);
            }
            foreach (var luogo in luoghi)
            foreach (var nome in RicetteLuoghi.Varianti(luogo.Ricetta))
                Assert.IsTrue(varianti.Any(v => v.Luogo == luogo.Nome && v.Variante == nome), $"{luogo.Nome}: manca la data di {nome}");
        }

        [Test]
        public void NomiDeiLuoghi_TuttiDiversi() =>
            Assert.AreEqual(luoghi.Count, luoghi.Select(l => l.Nome).Distinct().Count());

        [Test]
        public void ILuoghiDelPrompt_CiSonoTutti()
        {
            var ricette = luoghi.Select(l => l.Ricetta).ToList();
            foreach (var r in new[]
                     {
                         RicettaLuogo.SanPetronio, RicettaLuogo.PalazzoComunale, RicettaLuogo.Podesta, RicettaLuogo.ReEnzo, RicettaLuogo.Asinelli,
                         RicettaLuogo.Garisenda, RicettaLuogo.PalazzoBentivoglio, RicettaLuogo.Scuderie, RicettaLuogo.SanGiacomo,
                         RicettaLuogo.Sepolcro, RicettaLuogo.Rocca, RicettaLuogo.Arengo, RicettaLuogo.TorreOrologio,
                     })
                CollectionAssert.Contains(ricette, r);
        }

        [Test]
        public void ILuoghi_StannoDentroLaCerchia_EIlMercatoSullaSuaVia()
        {
            var config = ScriptableObject.CreateInstance<ConfigPianta>();
            var luoghiConfig = ScriptableObject.CreateInstance<ConfigLuoghi>();
            try
            {
                var osm = LettoreGeoJson.Leggi(File.ReadAllText(Dati("pianta-osm.geojson")));
                var correzioni = LettoreCorrezioni.Leggi(File.ReadAllText(Dati("correzioni-1506.tsv")));
                var pianta = PiantaStorica.Costruisci(osm, correzioni, config);
                var proiezione = new ProiezioneLocale(config.Origine, config.Scala);
                var fuori = luoghi.Where(l => !ImprontaLuogo.Da(l, proiezione).Contorno().All(p => Geometria2D.Contiene(pianta.Confine, p)))
                    .Select(l => l.Nome);
                CollectionAssert.IsEmpty(fuori);
                Assert.IsTrue(pianta.Strade.Any(s => s.Nome == luoghiConfig.ViaMercato), $"{luoghiConfig.ViaMercato} non è nella pianta");
                StringAssert.Contains($"**{luoghiConfig.FonteMercato}**", Storia());
            }
            finally
            {
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(luoghiConfig);
            }
        }

        static bool Attiva(string luogo, string variante, int missione)
        {
            var riga = varianti.Single(v => v.Luogo == luogo && v.Variante == variante);
            var data = missione == 0 ? Missioni.Epilogo.Data : Missioni.Di(missione).Data;
            return riga.Periodo.Comprende(data);
        }

        [Test]
        public void IlPalazzo_InPiediFinoAlGuasto_PoiMacerie()
        {
            for (var m = 1; m <= 5; m++) Assert.IsTrue(Attiva("Palazzo Bentivoglio", "Palazzo", m), $"missione {m}");
            for (var m = 1; m <= 5; m++) Assert.IsFalse(Attiva("Palazzo Bentivoglio", "Guasto", m), $"missione {m}");
            foreach (var m in new[] { 6, 7, 0 })
            {
                Assert.IsFalse(Attiva("Palazzo Bentivoglio", "Palazzo", m), $"missione {m}");
                Assert.IsTrue(Attiva("Palazzo Bentivoglio", "Guasto", m), $"missione {m}");
            }
        }

        [Test]
        public void LaStatua_SoloNelBancoDiTorraniENelRitorno()
        {
            for (var m = 1; m <= 5; m++) Assert.IsFalse(Attiva("San Petronio", "Statua di Giulio II", m), $"missione {m}");
            Assert.IsTrue(Attiva("San Petronio", "Statua di Giulio II", 6));
            Assert.IsTrue(Attiva("San Petronio", "Statua di Giulio II", 7), "il 27 maggio 1511 la statua è ancora su: la tireranno giù a dicembre");
            Assert.IsFalse(Attiva("San Petronio", "Statua di Giulio II", 0));
            Assert.IsFalse(Attiva("San Petronio", "Sant'Ambrogio", 5));
            Assert.IsTrue(Attiva("San Petronio", "Sant'Ambrogio", 6));
        }

        [Test]
        public void LaRocca_DalLumeDellAsinelli_DistruttaNelRitorno()
        {
            for (var m = 1; m <= 3; m++) Assert.IsFalse(Attiva("Rocca di Galliera", "Rocca", m), $"missione {m}");
            for (var m = 4; m <= 6; m++) Assert.IsTrue(Attiva("Rocca di Galliera", "Rocca", m), $"missione {m}");
            Assert.IsFalse(Attiva("Rocca di Galliera", "Rocca", 7), "il 27 maggio 1511 la folla l'ha già abbattuta");
            Assert.IsTrue(Attiva("Rocca di Galliera", "Rovine", 7), "la prima parte del ritorno si gioca tra le rovine");
            Assert.IsTrue(Attiva("Rocca di Galliera", "Rovine", 0));
        }
    }
}
