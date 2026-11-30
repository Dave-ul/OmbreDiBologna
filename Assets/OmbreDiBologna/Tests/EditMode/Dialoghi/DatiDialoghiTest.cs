using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I testi veri in Dati/Dialoghi: ogni file si legge, si valida e si chiama come il suo id, e ogni dialogo chiesto dalla
    /// missione 1 ha il suo file. I testi sono in italiano del Cinquecento leggibile, con qualche parola bolognese ai popolani.
    /// </summary>
    public class DatiDialoghiTest
    {
        static string Cartella => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Dialoghi");

        static string[] FileDeiDialoghi() => Directory.GetFiles(Cartella, "*.json", SearchOption.TopDirectoryOnly);

        static Dialogo Leggi(string percorso) => LettoreDialoghi.Leggi(File.ReadAllText(percorso));

        [Test]
        public void OgniFile_SiLeggeESiChiamaComeIlSuoId()
        {
            var file = FileDeiDialoghi();
            Assert.That(file.Length, Is.GreaterThanOrEqualTo(2), $"servono i dialoghi della missione 1 in {Cartella}");

            foreach (var percorso in file)
            {
                var dialogo = Leggi(percorso);
                Assert.AreEqual(Path.GetFileNameWithoutExtension(percorso), dialogo.Id, $"file {percorso}");
            }
        }

        [Test]
        public void OgniDialogoDellaMissione1_HaIlSuoFile()
        {
            var missione = MissioniDelGioco.IlBando();
            try
            {
                var id = missione.Obiettivi
                    .Where(o => !string.IsNullOrWhiteSpace(o.IdDialogo))
                    .Select(o => o.IdDialogo)
                    .Distinct()
                    .ToList();
                CollectionAssert.IsNotEmpty(id, "la missione 1 deve avere almeno un dialogo");
                foreach (var dialogo in id)
                    Assert.IsTrue(System.IO.File.Exists(Path.Combine(Cartella, dialogo + ".json")),
                        $"manca {dialogo}.json in Dati/Dialoghi");
            }
            finally
            {
                Object.DestroyImmediate(missione);
            }
        }

        [Test]
        public void IlDialogoDelBando_HaLeVociDelNotaioEDeiPopolani()
        {
            var dialogo = Leggi(Path.Combine(Cartella, "bando.json"));

            var personaggi = new HashSet<string>(dialogo.Nodi.Select(nodo => nodo.Chi));
            Assert.That(personaggi.Count, Is.GreaterThanOrEqualTo(3), "banditore, notaio e popolani");
            Assert.That(dialogo.Nodi.Count, Is.InRange(6, 10));
            Assert.IsTrue(dialogo.Nodi.All(nodo => nodo.Scelte.Count == 0), "il bando si ascolta e basta");
            StringAssert.Contains("ducati", string.Join(" ", dialogo.Nodi.Select(n => n.Testo)).ToLowerInvariant());
        }

        [Test]
        public void IlDialogoDiNerina_HaLeScelteDiLucio()
        {
            var dialogo = Leggi(Path.Combine(Cartella, "nerina.json"));

            Assert.That(dialogo.Nodi.Count, Is.InRange(8, 14));
            var conScelte = dialogo.Nodi.Where(nodo => nodo.Scelte.Count > 0).ToList();
            Assert.That(conScelte.Count, Is.InRange(2, 3), "due o tre scelte di Lucio");
            foreach (var nodo in conScelte)
            {
                Assert.That(nodo.Scelte.Count, Is.InRange(2, 3));
                Assert.IsTrue(nodo.Scelte.Any(s => s.Testo.Contains("Voglio") || s.Testo.Contains("Volevo")),
                    "le scelte sono battute di Lucio");
            }
        }
    }
}
