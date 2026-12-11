using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le schede vere in Dati/Luoghi: ogni file si legge e si chiama come il suo id, le fonti citate esistono in
    /// Docs/storia-1506.md, i tredici luoghi di Docs/design.md ci sono e ogni missione ha il suo luogo principale.
    /// </summary>
    public class DatiTaccuinoTest
    {
        static readonly string[] LuoghiDellaTabella =
        {
            "piazza-maggiore", "san-petronio", "palazzo-comunale", "palazzo-del-podesta", "due-torri",
            "strada-maggiore", "palazzo-bentivoglio", "san-giacomo-maggiore", "canale-delle-moline",
            "santo-stefano", "mercato-di-mezzo", "rocca-di-galliera", "mura-e-porte",
        };

        static string Cartella => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Luoghi");

        static string TestoStoria =>
            File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "storia-1506.md"));

        static List<SchedaLuogo> Tutte()
        {
            var file = Directory.GetFiles(Cartella, "*.json", SearchOption.TopDirectoryOnly);
            var schede = new List<SchedaLuogo>();
            foreach (var percorso in file)
            {
                var scheda = LettoreTaccuino.Leggi(File.ReadAllText(percorso));
                Assert.AreEqual(Path.GetFileNameWithoutExtension(percorso), scheda.Id, $"file {percorso}");
                schede.Add(scheda);
            }
            return schede;
        }

        [Test]
        public void OgniFile_SiLeggeESiChiamaComeIlSuoId()
        {
            var schede = Tutte();

            Assert.AreEqual(LuoghiDellaTabella.Length, schede.Count, $"i luoghi della tabella di design.md in {Cartella}");
            CollectionAssert.AreEquivalent(LuoghiDellaTabella, schede.Select(s => s.Id).ToList());
            CollectionAssert.AllItemsAreUnique(schede.Select(s => s.Id).ToList(), "nessun id doppio");
        }

        [Test]
        public void OgniFonte_EsisteInStoria1506()
        {
            Assert.DoesNotThrow(() => LettoreTaccuino.ControllaFonti(Tutte(), TestoStoria));
        }

        [Test]
        public void OgniMissione_HaUnLuogoPrincipale()
        {
            var schede = Tutte();
            foreach (var missione in MissioniDelGioco.Ordine)
            {
                var principali = schede.Where(s => s.PrincipaleDiMissione(missione)).ToList();
                Assert.AreEqual(1, principali.Count,
                    $"la missione \"{missione}\" deve essere principale di un solo luogo, non di " +
                    string.Join(", ", principali.Select(s => s.Id)));
            }
        }

        [Test]
        public void NessunPrincipaleDiSconosciuto()
        {
            foreach (var scheda in Tutte())
                foreach (var missione in scheda.PrincipaleDi)
                    Assert.AreNotEqual(-1, MissioniDelGioco.IndiceDi(missione),
                        $"la scheda \"{scheda.Id}\" cita la missione \"{missione}\", che non è nell'ordine del gioco");
        }

        [Test]
        public void OgniScheda_HaUnaSolaEpocaAllAnnoDelleMissioni()
        {
            foreach (var scheda in Tutte())
            {
                var testo = scheda.EpocaAl(new DataStorica(1506, 10, 20));
                Assert.IsFalse(string.IsNullOrWhiteSpace(testo), $"la scheda \"{scheda.Id}\" non dice com'era nel 1506");
            }
        }
    }
}
