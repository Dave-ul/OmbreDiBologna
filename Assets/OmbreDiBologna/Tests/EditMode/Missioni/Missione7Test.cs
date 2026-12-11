using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La missione 7 del design, il ritorno dei Bentivoglio in due parti salvate a parte. Parte A, 27 maggio 1511: la folla
    /// abbatte la rocca di Galliera e Lucio affronta Ferracane in duello aperto tra le rovine. Parte B, 30 dicembre 1511: la
    /// statua di Giulio II viene tirata giù davanti alla piazza piena e Lucio chiude i conti con Torrani sui ponteggi.
    /// </summary>
    public class Missione7Test
    {
        readonly List<Object> daDistruggere = new();

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        Missione Rocca()
        {
            var missione = MissioniDelGioco.IlRitornoRocca();
            daDistruggere.Add(missione);
            return missione;
        }

        Missione Statua()
        {
            var missione = MissioniDelGioco.IlRitornoStatua();
            daDistruggere.Add(missione);
            return missione;
        }

        static string Cartella => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Dialoghi");

        static string Dati(string nome) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", nome);

        static Dialogo Leggi(string id) => LettoreDialoghi.Leggi(File.ReadAllText(Path.Combine(Cartella, id + ".json")));

        static string Testi(Dialogo dialogo) => string.Join(" ", dialogo.Nodi.Select(nodo => nodo.Testo));

        // --- I dati e l'ordine ---

        [Test]
        public void LeDueParti_Validano()
        {
            CollectionAssert.IsEmpty(Rocca().Valida());
            CollectionAssert.IsEmpty(Statua().Valida());
        }

        [Test]
        public void IlRitorno_VieneDopoIlBancoDiTorrani()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.IdIlBando, MissioniDelGioco.IdLaNotteDellaFuga,
                    MissioniDelGioco.IdLIngressoDelPapa, MissioniDelGioco.IdIlLumeDellAsinelli,
                    MissioniDelGioco.IdIlGuasto, MissioniDelGioco.IdIlBancoDiTorrani,
                    MissioniDelGioco.IdIlRitornoRocca, MissioniDelGioco.IdIlRitornoStatua,
                    MissioniDelGioco.IdEpilogo,
                },
                MissioniDelGioco.Ordine.ToArray());
            Assert.AreEqual(MissioniDelGioco.IdIlRitornoRocca,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlBancoDiTorrani),
                "dal banco di Torrani si passa alla rocca");
            Assert.AreEqual(MissioniDelGioco.IdIlRitornoStatua,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlRitornoRocca),
                "poi alla statua");
            Assert.AreEqual(MissioniDelGioco.IdEpilogo,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlRitornoStatua),
                "la seconda parte lascia all'epilogo");

            Assert.AreEqual("Il ritorno: la rocca", Rocca().Titolo);
            Assert.AreEqual("Il ritorno: la statua", Statua().Titolo);
        }

        [Test]
        public void LaRocca_HaGliObiettiviInOrdine()
        {
            var missione = Rocca();

            CollectionAssert.AreEqual(
                new[]
                {
                    TipoObiettivo.Raggiungi, TipoObiettivo.Ascolta, TipoObiettivo.Elimina,
                    TipoObiettivo.Fuggi, TipoObiettivo.Parla,
                },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());
            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.FollaAllaRocca, MissioniDelGioco.CapopopoloRocca, MissioniDelGioco.Ferracane,
                    MissioniDelGioco.PuntoFugaRocca, MissioniDelGioco.Nerina,
                },
                missione.Obiettivi.Select(o => o.IdBersaglio).ToArray());
            Assert.AreEqual(MissioniDelGioco.DialogoRitornoRocca, missione.Obiettivi[1].IdDialogo);
            Assert.AreEqual(MissioniDelGioco.DialogoNerinaRitornoRocca, missione.Obiettivi[4].IdDialogo);
            StringAssert.Contains("duello", missione.Obiettivi[2].Descrizione.ToLowerInvariant(),
                "Ferracane si affronta in duello aperto, non di sorpresa");
        }

        [Test]
        public void LaStatua_HaGliObiettiviInOrdine()
        {
            var missione = Statua();

            CollectionAssert.AreEqual(
                new[]
                {
                    TipoObiettivo.Raggiungi, TipoObiettivo.Ascolta, TipoObiettivo.Raggiungi,
                    TipoObiettivo.Elimina, TipoObiettivo.Fuggi, TipoObiettivo.Parla,
                },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());
            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.PiazzaPiena, MissioniDelGioco.CadutaDellaStatua,
                    MissioniDelGioco.CimaDeiPonteggi, MissioniDelGioco.TorraniDeiPonteggi,
                    MissioniDelGioco.PuntoFugaStatua, MissioniDelGioco.Nerina,
                },
                missione.Obiettivi.Select(o => o.IdBersaglio).ToArray());
            Assert.AreEqual("torrani", missione.Obiettivi[3].IdBersaglio, "l'id chiesto dal prompt");
            Assert.AreEqual(MissioniDelGioco.DialogoCadutaStatua, missione.Obiettivi[1].IdDialogo);
            Assert.AreEqual(MissioniDelGioco.DialogoNerinaRitornoStatua, missione.Obiettivi[5].IdDialogo);
            StringAssert.Contains("ponteggi", missione.Obiettivi[2].Descrizione.ToLowerInvariant());
        }

        [Test]
        public void LeDate_SonoQuelleDellaStoria()
        {
            var rocca = Rocca();
            Assert.AreEqual("1511", rocca.Anno);
            Assert.AreEqual("27 maggio 1511", rocca.Data);
            Assert.AreEqual(new DataStorica(1511, 5, 27), rocca.Giorno);
            Assert.AreEqual("pomeriggio", rocca.Ora);
            Assert.That(rocca.OraDelGiorno, Is.InRange(12f, 18f));

            var statua = Statua();
            Assert.AreEqual("1511", statua.Anno);
            Assert.AreEqual("30 dicembre 1511", statua.Data);
            Assert.AreEqual(new DataStorica(1511, 12, 30), statua.Giorno);
            Assert.AreEqual("primo pomeriggio", statua.Ora);
            Assert.That(statua.OraDelGiorno, Is.InRange(12f, 15f));
        }

        [Test]
        public void QuelGiorno_LaRoccaERovineELaStatuaNonCePiu()
        {
            var varianti = LettoreLuoghi.Varianti(File.ReadAllText(Dati("varianti-1506.tsv")));
            var rovine = varianti.Single(v => v.Luogo == "Rocca di Galliera" && v.Variante == "Rovine");
            var statua = varianti.Single(v => v.Luogo == "San Petronio" && v.Variante == "Statua di Giulio II");

            Assert.IsTrue(rovine.Periodo.Comprende(Rocca().Giorno), "il 27 maggio 1511 la rocca è già rovine");
            Assert.IsFalse(statua.Periodo.Comprende(Statua().Giorno),
                "il 30 dicembre 1511 la statua non è più sulla facciata: la tirano giù quel giorno");
        }

        // --- I dialoghi ---

        [Test]
        public void IDialoghiDellaMissione7_SiCaricano()
        {
            foreach (var id in new[]
                     {
                         MissioniDelGioco.DialogoRitornoRocca, MissioniDelGioco.DialogoNerinaRitornoRocca,
                         MissioniDelGioco.DialogoCadutaStatua, MissioniDelGioco.DialogoNerinaRitornoStatua,
                     })
            {
                var dialogo = Leggi(id);
                Assert.AreEqual(id, dialogo.Id);
                Assert.That(dialogo.Nodi.Count, Is.InRange(3, 12));
                Assert.That(dialogo.Nodi.Count(nodo => nodo.Scelte.Count > 0), Is.LessThanOrEqualTo(1),
                    "al massimo un nodo con le scelte");
            }
        }

        [Test]
        public void IlDialogoDellaRocca_ParlaDellaRoccaEDiFerracane()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoRitornoRocca);
            var testi = Testi(dialogo);

            StringAssert.Contains("rocca", testi.ToLowerInvariant());
            StringAssert.Contains("Ferracane", testi);
            StringAssert.Contains("Bentivoglio", testi);
        }

        [Test]
        public void IlDialogoDellaStatua_ParlaDelPapaEDellaStatua()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoCadutaStatua);
            var testi = Testi(dialogo).ToLowerInvariant();

            StringAssert.Contains("statua", testi);
            StringAssert.Contains("papa", testi);
            StringAssert.Contains("piazza", testi);
        }

        [Test]
        public void Nerina_RaccontaCheTorraniHaCambiatoBandiera()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoNerinaRitornoStatua);
            var testi = Testi(dialogo);

            StringAssert.Contains("Torrani", testi);
            Assert.That(testi.ToLowerInvariant(), Does.Contain("bandiera").Or.Contain("bandiere"),
                "Torrani ha già cambiato bandiera: lo dice Nerina");
        }

        [Test]
        public void Nerina_ChiudeLaRoccaConFerracaneMorto()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoNerinaRitornoRocca);
            var testi = Testi(dialogo);

            StringAssert.Contains("Ferracane", testi);
            StringAssert.Contains("rocca", testi.ToLowerInvariant());
        }

        [Test]
        public void IDialoghiDellaMissione7_HannoTuttiIlFile()
        {
            var chiesti = Rocca().Obiettivi.Concat(Statua().Obiettivi)
                .Where(o => !string.IsNullOrWhiteSpace(o.IdDialogo))
                .Select(o => o.IdDialogo)
                .Distinct()
                .ToArray();
            var file = Directory.GetFiles(Cartella, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .ToArray();

            CollectionAssert.IsSubsetOf(chiesti, file);
        }
    }
}
