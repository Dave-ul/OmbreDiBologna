using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La missione 4 del design, il lume dell'Asinelli: inverno 1506-1507, notte, Due Torri. Michelangelo lavora alla
    /// statua nel cortile dietro San Petronio e si ascolta senza toccarlo, Nerina insegna gli attrezzi alle Due Torri,
    /// Lucio sale in cima e elimina mastro Gherardo, poi fugge e chiude con Nerina.
    /// </summary>
    public class Missione4Test
    {
        readonly List<Missione> create = new();

        [TearDown]
        public void Pulisci()
        {
            foreach (var missione in create)
                if (missione != null)
                    Object.DestroyImmediate(missione);
            create.Clear();
        }

        Missione Lume()
        {
            var missione = MissioniDelGioco.IlLumeDellAsinelli();
            create.Add(missione);
            return missione;
        }

        [Test]
        public void IlLumeDellAsinelli_Valida()
        {
            CollectionAssert.IsEmpty(Lume().Valida());
        }

        [Test]
        public void IlLumeDellAsinelli_SegueLIngressoDelPapa()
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
            Assert.AreEqual(MissioniDelGioco.IdIlLumeDellAsinelli,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdLIngressoDelPapa));
            Assert.AreEqual(MissioniDelGioco.IdIlGuasto, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlLumeDellAsinelli),
                "dopo il lume c'è il guasto");
            Assert.AreEqual(MissioniDelGioco.IdIlBancoDiTorrani, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlGuasto),
                "dopo il guasto c'è il banco di Torrani");

            var missione = MissioniDelGioco.PerId(MissioniDelGioco.IdIlLumeDellAsinelli);
            try
            {
                Assert.IsNotNull(missione);
                Assert.AreEqual("il-lume-dell-asinelli", missione.Id);
            }
            finally
            {
                if (missione != null) Object.DestroyImmediate(missione);
            }
        }

        [Test]
        public void IlLumeDellAsinelli_HaGliObiettiviInOrdine()
        {
            var missione = Lume();

            CollectionAssert.AreEqual(
                new[]
                {
                    TipoObiettivo.Raggiungi, TipoObiettivo.Ascolta, TipoObiettivo.Raggiungi, TipoObiettivo.Parla,
                    TipoObiettivo.Raggiungi, TipoObiettivo.Elimina, TipoObiettivo.Fuggi, TipoObiettivo.Parla,
                },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());
            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.CortileSanPetronio, MissioniDelGioco.Michelangelo, MissioniDelGioco.Nerina,
                    MissioniDelGioco.Nerina, MissioniDelGioco.CimaAsinelli, MissioniDelGioco.Gherardo,
                    MissioniDelGioco.PuntoDiFugaAsinelli, MissioniDelGioco.Nerina,
                },
                missione.Obiettivi.Select(o => o.IdBersaglio).ToArray());
        }

        [Test]
        public void Michelangelo_SiAscoltaMaNonSiTocca()
        {
            var missione = Lume();
            var ascolto = missione.Obiettivi[1];

            Assert.AreEqual(TipoObiettivo.Ascolta, ascolto.Tipo);
            Assert.AreEqual(MissioniDelGioco.Michelangelo, ascolto.IdBersaglio);
            Assert.AreEqual(MissioniDelGioco.DialogoMichelangelo, ascolto.IdDialogo);
            Assert.That(ascolto.Raggio, Is.GreaterThan(0f), "si ascolta da vicino");
            foreach (var obiettivo in missione.Obiettivi)
                if (obiettivo.Tipo == TipoObiettivo.Elimina)
                    Assert.AreNotEqual(MissioniDelGioco.Michelangelo, obiettivo.IdBersaglio,
                        "Michelangelo si vede e si ascolta, non si tocca: non è mai un bersaglio da eliminare");
        }

        [Test]
        public void IlLumeDellAsinelli_HaIIDialoghiDellaStoria()
        {
            var missione = Lume();

            Assert.AreEqual(MissioniDelGioco.DialogoMichelangelo, missione.Obiettivi[1].IdDialogo, "Michelangelo al lavoro");
            Assert.AreEqual(MissioniDelGioco.DialogoAttrezzi, missione.Obiettivi[3].IdDialogo, "la lezione degli attrezzi");
            Assert.AreEqual(MissioniDelGioco.DialogoAsinelli, missione.Obiettivi[7].IdDialogo, "Nerina dopo la fuga");
        }

        [Test]
        public void IlLumeDellAsinelli_HaLaDataELOraDellaStoria()
        {
            var missione = Lume();

            Assert.AreEqual("1507", missione.Anno);
            Assert.AreEqual("7 gennaio 1507", missione.Data);
            Assert.AreEqual("notte", missione.Ora);
            Assert.AreEqual(22f, missione.OraDelGiorno);
        }

        [Test]
        public void IlLumeDellAsinelli_NonFalliscePerAllarmeLontano()
        {
            var missione = Lume();

            CollectionAssert.Contains(missione.Fallimenti, CondizioneFallimento.LucioSconfitto);
            CollectionAssert.DoesNotContain(missione.Fallimenti, CondizioneFallimento.Allarme);
            Assert.IsFalse(missione.InseguimentoAlFuggi, "la discesa nella notte resta silenziosa");
        }

        [Test]
        public void Allarme_DuranteLaSalitaEDallEliminazione_NonFaFallire()
        {
            var missione = Lume();

            for (var i = 0; i < missione.Obiettivi.Count; i++)
            {
                var obiettivo = missione.Obiettivi[i];
                CollectionAssert.DoesNotContain(obiettivo.Fallimenti, CondizioneFallimento.Avvistato);
                CollectionAssert.DoesNotContain(obiettivo.Fallimenti, CondizioneFallimento.Allarme);
            }
        }

        // --- I dialoghi nuovi ---

        static string Cartella => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Dialoghi");

        static Dialogo Leggi(string id) => LettoreDialoghi.Leggi(File.ReadAllText(Path.Combine(Cartella, id + ".json")));

        [Test]
        public void IDialoghiDellaMissione4_SiCaricano()
        {
            foreach (var id in new[]
                     {
                         MissioniDelGioco.DialogoMichelangelo, MissioniDelGioco.DialogoAttrezzi,
                         MissioniDelGioco.DialogoAsinelli,
                     })
            {
                var dialogo = Leggi(id);
                Assert.AreEqual(id, dialogo.Id);
                Assert.That(dialogo.Nodi.Count, Is.GreaterThan(1));
            }
        }

        [Test]
        public void IDialoghiDellaMissione4_HannoLePersoneGiuste()
        {
            var michelangelo = Leggi(MissioniDelGioco.DialogoMichelangelo);
            CollectionAssert.Contains(michelangelo.Personaggi.Values, "Michelangelo");
            CollectionAssert.DoesNotContain(michelangelo.Personaggi.Keys, "nerina");

            var attrezzi = Leggi(MissioniDelGioco.DialogoAttrezzi);
            CollectionAssert.Contains(attrezzi.Personaggi.Values, "Nerina");
            var testi = attrezzi.Nodi.SelectMany(n => new[] { n.Testo }.Concat(n.Scelte.Select(s => s.Testo))).ToArray();
            Assert.That(testi, Has.Some.Contains("coltelli"), "la lezione insegna i coltelli");
            Assert.That(testi, Has.Some.Contains("fumo"), "la lezione insegna il fumo");
            Assert.That(testi, Has.Some.Contains("rampino"), "la lezione insegna il rampino");

            var asinelli = Leggi(MissioniDelGioco.DialogoAsinelli);
            CollectionAssert.Contains(asinelli.Personaggi.Values, "Nerina");
        }

        [Test]
        public void IDialoghiDellaMissione4_HannoTuttiIlFile()
        {
            var chiesti = Lume().Obiettivi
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
