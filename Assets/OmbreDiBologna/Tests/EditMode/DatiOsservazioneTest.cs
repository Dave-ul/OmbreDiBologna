using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I file veri delle torri di osservazione e dei campanili: ogni torre marcata esiste tra i luoghi, le torri gentilizie o i
    /// campanili, i campanili hanno una fonte, e da qualche torre si vedono tutte le torri e i conventi; la rocca e le porte di
    /// confine restano fuori dai raggi e si scoprono arrivandoci a piedi.
    /// </summary>
    public class DatiOsservazioneTest
    {
        static string Dati(string file) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", file);
        static string Storia() => File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "storia-1506.md"));

        static readonly List<OsservatorioDati> osservatori = LettoreLuoghi.Osservatori(File.ReadAllText(Dati("osservazione-1506.tsv")));
        static readonly List<TorreDati> campanili = LettoreLuoghi.Torri(File.ReadAllText(Dati("campanili-1506.tsv")));
        static readonly List<TorreDati> torri = LettoreLuoghi.Torri(File.ReadAllText(Dati("torri-1506.tsv")));
        static readonly List<LuogoDati> luoghi = LettoreLuoghi.Principali(File.ReadAllText(Dati("luoghi-1506.tsv")));
        static readonly List<ConventoDati> conventi = LettoreLuoghi.Conventi(File.ReadAllText(Dati("conventi-1506.tsv")));

        [Test]
        public void LettoreOsservatori_LeggeINomi()
        {
            var righe = LettoreLuoghi.Osservatori(LettoreLuoghi.IntestazioneOsservatori + "\n# commento\nTorre A\tnota\nTorre B\t\n");
            CollectionAssert.AreEqual(new[] { "Torre A", "Torre B" }, righe.Select(r => r.Nome));
            Assert.Throws<FormatException>(() => LettoreLuoghi.Osservatori("nome\n Torre A\n"), "intestazione sbagliata");
        }

        [Test]
        public void OgniTorreMarcata_EsisteEdEUnaTorre()
        {
            var alte = luoghi.Where(l => l.Ricetta is RicettaLuogo.Asinelli or RicettaLuogo.Arengo or RicettaLuogo.TorreOrologio).Select(l => l.Nome)
                .Concat(torri.Select(t => t.Nome)).Concat(campanili.Select(c => c.Nome)).ToList();
            CollectionAssert.IsEmpty(osservatori.Select(o => o.Nome).Where(n => !alte.Contains(n)));
            Assert.AreEqual(osservatori.Count, osservatori.Select(o => o.Nome).Distinct().Count());
        }

        [Test]
        public void ITorriMarcate_SonoTorriECampanili()
        {
            Assert.IsTrue(osservatori.Any(o => campanili.Any(c => c.Nome == o.Nome)), "almeno un campanile");
            Assert.IsTrue(osservatori.Any(o => torri.Any(t => t.Nome == o.Nome) || luoghi.Any(l => l.Nome == o.Nome)), "almeno una torre");
            CollectionAssert.Contains(osservatori.Select(o => o.Nome), "Torre degli Asinelli", "Docs/design.md: l'Asinelli è una torre di osservazione");
        }

        [Test]
        public void Campanili_FontiInStoria_NomiNuovi()
        {
            var storia = Storia();
            CollectionAssert.IsEmpty(campanili.Select(c => c.Fonte).Where(s => !storia.Contains($"**{s}**")));
            var altri = torri.Select(t => t.Nome).Concat(luoghi.Select(l => l.Nome)).Concat(conventi.Select(c => c.Nome));
            CollectionAssert.IsEmpty(campanili.Select(c => c.Nome).Intersect(altri), "i punti d'interesse si chiamano per nome");
        }

        [Test]
        public void DaQualcheTorre_SiVedonoTorriEConventi()
        {
            var pianta = ScriptableObject.CreateInstance<ConfigPianta>();
            var config = ScriptableObject.CreateInstance<ConfigOsservazione>();
            try
            {
                var proiezione = new ProiezioneLocale(pianta.Origine, pianta.Scala);
                var alte = luoghi.Select(l => (l.Nome, l.Punto, l.Altezza)).Concat(torri.Concat(campanili).Select(t => (t.Nome, t.Punto, t.Altezza))).ToList();
                var cime = osservatori.Select(o => alte.First(a => a.Nome == o.Nome))
                    .Select(a => (Centro: proiezione.InMetri(a.Punto), Raggio: CimaTorre.RaggioDa(a.Altezza, config))).ToList();
                var punti = luoghi.Select(l => (l.Nome, l.Punto)).Concat(torri.Concat(campanili).Select(t => (t.Nome, t.Punto)))
                    .Concat(conventi.Select(c => (c.Nome, c.Punto)));
                var torriEConventi = torri.Concat(campanili).Select(t => t.Nome).Concat(conventi.Select(c => c.Nome)).ToHashSet();
                var nascosti = punti.Where(p => !cime.Any(c => Vector2.Distance(c.Centro, proiezione.InMetri(p.Punto)) <= c.Raggio))
                    .Select(p => p.Nome).Where(torriEConventi.Contains);
                CollectionAssert.IsEmpty(nascosti, "torri e conventi si vedono da almeno una torre");
            }
            finally
            {
                Object.DestroyImmediate(pianta);
                Object.DestroyImmediate(config);
            }
        }
    }
}
