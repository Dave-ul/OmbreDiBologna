using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La missione 6 del design, il banco di Torrani: 15 giugno 1510, mattina, Mercato di Mezzo e Piazza Maggiore.
    /// Sulla facciata di San Petronio c'è la statua di Giulio II; Lucio ruba le lettere dal banco di Torrani nella folla
    /// del mercato, le porta a Bice che le canta in piazza (la notorietà cala come pagando un cantastorie, ma senza soldi)
    /// e chiude con Nerina. Ser Anselmo Guarnaschi, scoperto al mercato, è il bersaglio secondario.
    /// </summary>
    public class Missione6Test
    {
        const float Dt = 0.05f;
        const float Tolleranza = 1e-3f;

        readonly List<Object> daDistruggere = new();

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        Missione Banco()
        {
            var missione = MissioniDelGioco.IlBancoDiTorrani();
            daDistruggere.Add(missione);
            return missione;
        }

        static string Cartella => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Dialoghi");

        static string Dati(string nome) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", nome);

        static Dialogo Leggi(string id) => LettoreDialoghi.Leggi(File.ReadAllText(Path.Combine(Cartella, id + ".json")));

        static StatoMondoMissione Mondo() => new()
        {
            PosizioneLucio = Vector3.zero,
            PosizioneBersaglio = Vector3.zero,
            BersaglioVivo = true,
        };

        // --- I dati ---

        [Test]
        public void IlBancoDiTorrani_Valida()
        {
            CollectionAssert.IsEmpty(Banco().Valida());
        }

        [Test]
        public void IlBancoDiTorrani_VieneDopoIlGuasto()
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
            Assert.AreEqual(MissioniDelGioco.IdIlBancoDiTorrani,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlGuasto),
                "dal guasto si passa al banco di Torrani");
            Assert.AreEqual(MissioniDelGioco.IdIlRitornoRocca,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlBancoDiTorrani),
                "dal banco di Torrani si passa al ritorno: la rocca");
            Assert.AreEqual(MissioniDelGioco.IdIlRitornoStatua,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlRitornoRocca),
                "poi la statua");
            Assert.AreEqual(MissioniDelGioco.IdEpilogo,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlRitornoStatua),
                "la seconda parte lascia all'epilogo");

            var missione = MissioniDelGioco.PerId(MissioniDelGioco.IdIlBancoDiTorrani);
            try
            {
                Assert.IsNotNull(missione);
                Assert.AreEqual("il-banco-di-torrani", missione.Id);
                Assert.AreEqual("Il banco di Torrani", missione.Titolo);
            }
            finally
            {
                if (missione != null) Object.DestroyImmediate(missione);
            }
        }

        [Test]
        public void IlBancoDiTorrani_HaGliObiettiviInOrdine()
        {
            var missione = Banco();

            CollectionAssert.AreEqual(
                new[]
                {
                    TipoObiettivo.Parla, TipoObiettivo.Raggiungi, TipoObiettivo.Ruba,
                    TipoObiettivo.Raggiungi, TipoObiettivo.Ascolta, TipoObiettivo.Parla,
                },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());
            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.Bice, MissioniDelGioco.MercatoDiMezzo, MissioniDelGioco.LettereTorrani,
                    MissioniDelGioco.Bice, MissioniDelGioco.CantoDiBice, MissioniDelGioco.Nerina,
                },
                missione.Obiettivi.Select(o => o.IdBersaglio).ToArray());
            Assert.That(missione.Obiettivi[1].Raggio, Is.InRange(6f, 10f), "la folla del mercato si raggiunge da vicino");
            Assert.That(missione.Obiettivi[3].Raggio, Is.InRange(2f, 6f), "le lettere si consegnano a Bice da vicino");
            Assert.AreEqual(MissioniDelGioco.DialogoBiceLettere, missione.Obiettivi[0].IdDialogo);
            Assert.AreEqual(MissioniDelGioco.DialogoBiceCanto, missione.Obiettivi[4].IdDialogo);
            Assert.AreEqual(MissioniDelGioco.DialogoNerinaTorrani, missione.Obiettivi[5].IdDialogo);
        }

        [Test]
        public void IlBancoDiTorrani_HaLaDataELOraDellaStoria()
        {
            var missione = Banco();

            Assert.AreEqual("1510", missione.Anno);
            Assert.AreEqual("15 giugno 1510", missione.Data);
            Assert.AreEqual(new DataStorica(1510, 6, 15), missione.Giorno);
            Assert.AreEqual("mattina", missione.Ora);
            Assert.AreEqual(10f, missione.OraDelGiorno);
        }

        [Test]
        public void IlGiorno_MostraLaStatuaDiGiulioII()
        {
            var varianti = LettoreLuoghi.Varianti(File.ReadAllText(Dati("varianti-1506.tsv")));
            var statua = varianti.SingleOrDefault(v => v.Luogo == "San Petronio" && v.Variante == "Statua di Giulio II");

            Assert.IsNotNull(statua, "la statua di Giulio II è una variante di San Petronio");
            Assert.IsTrue(statua.Periodo.Comprende(Banco().Giorno),
                "il 15 giugno 1510 la statua è sopra la Porta Magna");
        }

        // --- Il facoltativo Guarnaschi ---

        [Test]
        public void IlFacoltativoGuarnaschi_EEliminareSerAnselmo()
        {
            var missione = Banco();

            Assert.AreEqual(1, missione.Facoltativi.Count);
            var guarnaschi = missione.Facoltativi[0];
            Assert.AreEqual("guarnaschi", guarnaschi.Id);
            Assert.AreEqual(TipoObiettivo.Elimina, guarnaschi.Tipo);
            Assert.AreEqual(MissioniDelGioco.SerAnselmo, guarnaschi.IdBersaglio);
            Assert.AreEqual(1, guarnaschi.DaObiettivo, "dal secondo obiettivo (indice 1)");
            Assert.AreEqual(3, guarnaschi.AObiettivo, "fino al quarto obiettivo (indice 3)");
        }

        [Test]
        public void IlFacoltativo_ContaSoloDalMercatoAllaConsegna()
        {
            var missione = Banco();
            var guarnaschi = missione.Facoltativi[0];

            for (var indice = 0; indice < missione.Obiettivi.Count; indice++)
                Assert.AreEqual(indice is >= 1 and <= 3, FacoltativiMissione.Attivo(guarnaschi, indice),
                    $"obiettivo {indice + 1}");
        }

        [Test]
        public void IlFacoltativo_FinisceNeiCompiutiDelSalvataggio()
        {
            var missione = Banco();
            var facoltativi = new FacoltativiMissione(missione);
            var mondo = new StatoMondoMissione
            {
                PosizioneLucio = Vector3.zero,
                PosizioneBersaglio = Vector3.zero,
                BersaglioVivo = true,
                BersagliAbbattuti = new[] { MissioniDelGioco.SerAnselmo },
            };

            facoltativi.Aggiorna(0, mondo);
            Assert.IsFalse(facoltativi.Fatto("guarnaschi"), "prima del mercato non vale");
            facoltativi.Aggiorna(1, mondo);
            Assert.IsTrue(facoltativi.Fatto("guarnaschi"), "al mercato Guarnaschi scoperto vale");
            CollectionAssert.AreEqual(new[] { "guarnaschi" }, facoltativi.Compiuti,
                "è l'id che GestoreMissione salva in DatiSalvataggio.Facoltativi");
        }

        [Test]
        public void IlFacoltativoNonPreso_NonBloccaLaMissione()
        {
            var missione = Banco();
            var avanzamento = new AvanzamentoMissione(missione);
            var mondo = Mondo();

            mondo.DialoghiConclusi = new HashSet<string> { MissioniDelGioco.DialogoBiceLettere };
            avanzamento.Aggiorna(Dt, mondo);
            mondo.DialoghiConclusi = null;
            avanzamento.Aggiorna(Dt, mondo);
            mondo.OggettoRubato = MissioniDelGioco.LettereTorrani;
            avanzamento.Aggiorna(Dt, mondo);
            mondo.OggettoRubato = "";
            avanzamento.Aggiorna(Dt, mondo);
            mondo.DialoghiConclusi = new HashSet<string> { MissioniDelGioco.DialogoBiceCanto };
            avanzamento.Aggiorna(Dt, mondo);
            mondo.DialoghiConclusi = new HashSet<string> { MissioniDelGioco.DialogoNerinaTorrani };
            avanzamento.Aggiorna(Dt, mondo);

            Assert.AreEqual(StatoMissione.Riuscita, avanzamento.Stato);
        }

        // --- Il canto di Bice ---

        [Test]
        public void IlCantoDiBice_RiduceLaNotorietaUnaVoltaSola()
        {
            var missione = Banco();
            var config = ScriptableObject.CreateInstance<ConfigNotorieta>();
            daDistruggere.Add(config);
            var notorieta = new Notorieta(config, 60f);
            var avanzamento = new AvanzamentoMissione(missione);
            var canto = new CantoDiBice(avanzamento, notorieta);
            var mondo = Mondo();

            mondo.DialoghiConclusi = new HashSet<string> { MissioniDelGioco.DialogoBiceLettere };
            avanzamento.Aggiorna(Dt, mondo);
            mondo.DialoghiConclusi = null;
            avanzamento.Aggiorna(Dt, mondo);
            mondo.OggettoRubato = MissioniDelGioco.LettereTorrani;
            avanzamento.Aggiorna(Dt, mondo);
            mondo.OggettoRubato = "";
            avanzamento.Aggiorna(Dt, mondo);
            Assert.AreEqual(4, avanzamento.IndiceObiettivo);
            Assert.AreEqual(60f, notorieta.Punti, Tolleranza, "il canto non è ancora cominciato");

            mondo.DialoghiConclusi = new HashSet<string> { MissioniDelGioco.DialogoBiceCanto };
            avanzamento.Aggiorna(Dt, mondo);
            Assert.AreEqual(5, avanzamento.IndiceObiettivo);
            Assert.AreEqual(60f - config.RiduzioneCantastorie, notorieta.Punti, Tolleranza);
            Assert.AreEqual(1, canto.Cantati);

            // Il fallimento e la ripresa dallo stesso obiettivo non lo fanno cantare due volte.
            mondo.DialoghiConclusi = null;
            mondo.LucioSconfitto = true;
            avanzamento.Aggiorna(Dt, mondo);
            Assert.AreEqual(StatoMissione.Fallita, avanzamento.Stato);
            Assert.IsTrue(avanzamento.Riprendi(4));
            mondo.LucioSconfitto = false;
            mondo.DialoghiConclusi = new HashSet<string> { MissioniDelGioco.DialogoBiceCanto };
            avanzamento.Aggiorna(Dt, mondo);

            Assert.AreEqual(5, avanzamento.IndiceObiettivo);
            Assert.AreEqual(60f - config.RiduzioneCantastorie, notorieta.Punti, Tolleranza,
                "l'obiettivo 5 ha già cantato: la ripresa non riduce di nuovo");
            Assert.AreEqual(1, canto.Cantati);
        }

        // --- I dialoghi ---

        [Test]
        public void IDialoghiDellaMissione6_SiCaricano()
        {
            foreach (var id in new[]
                     {
                         MissioniDelGioco.DialogoBiceLettere, MissioniDelGioco.DialogoBiceCanto,
                         MissioniDelGioco.DialogoNerinaTorrani,
                     })
            {
                var dialogo = Leggi(id);
                Assert.AreEqual(id, dialogo.Id);
                Assert.That(dialogo.Nodi.Count, Is.GreaterThan(2));
                Assert.That(dialogo.Nodi.Count(n => n.Scelte.Count > 0), Is.LessThanOrEqualTo(1),
                    "al massimo un nodo con le scelte");
            }
        }

        [Test]
        public void IlDialogoDiBice_ParlaDelleLettereEDiTorrani()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoBiceLettere);
            var testi = string.Join(" ", dialogo.Nodi.Select(n => n.Testo));

            CollectionAssert.Contains(dialogo.Personaggi.Values, "Bice");
            StringAssert.Contains("lettere", testi);
            StringAssert.Contains("Torrani", testi);
            StringAssert.Contains("venduto", testi);
        }

        [Test]
        public void IlDialogoDelCanto_BiceCantaInPiazza()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoBiceCanto);
            var testi = string.Join(" ", dialogo.Nodi.Select(n => n.Testo));

            CollectionAssert.Contains(dialogo.Personaggi.Values, "Bice");
            StringAssert.Contains("Bologna", testi);
            StringAssert.Contains("piazza", testi);
            Assert.That(dialogo.Nodi.Count, Is.InRange(3, 8), "poche battute");
        }

        [Test]
        public void IlDialogoDiNerina_TorraniPerdeIProtettoriFerracaneNo()
        {
            var dialogo = Leggi(MissioniDelGioco.DialogoNerinaTorrani);
            var testi = string.Join(" ", dialogo.Nodi.Select(n => n.Testo));

            CollectionAssert.Contains(dialogo.Personaggi.Values, "Nerina");
            StringAssert.Contains("Torrani", testi);
            StringAssert.Contains("Ferracane", testi);
            StringAssert.Contains("protettori", testi);
        }

        [Test]
        public void IDialoghiDellaMissione6_HannoTuttiIlFile()
        {
            var chiesti = Banco().Obiettivi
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
