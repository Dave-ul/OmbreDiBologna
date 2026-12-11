using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La missione 2 del design, l'elenco delle missioni e il limite di tempo per obiettivo: il contatore proprio
    /// dell'obiettivo parte da zero a ogni cambio e a ogni ripresa, mentre il limite di tutta la missione resta com'era.
    /// </summary>
    public class Missione2Test
    {
        const float Dt = 0.05f;

        readonly List<Missione> create = new();

        [TearDown]
        public void Pulisci()
        {
            foreach (var missione in create)
                if (missione != null)
                    Object.DestroyImmediate(missione);
            create.Clear();
        }

        Missione Nuova(params ObiettivoMissione[] obiettivi)
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            create.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.AddRange(obiettivi);
            return missione;
        }

        Missione DelGioco(Missione missione)
        {
            create.Add(missione);
            return missione;
        }

        static ObiettivoMissione Raggiungi(string bersaglio = "luogo", float raggio = 3f, float tempoLimite = 0f) => new()
        {
            Tipo = TipoObiettivo.Raggiungi,
            Descrizione = "Raggiungi il luogo",
            IdBersaglio = bersaglio,
            Raggio = raggio,
            TempoLimite = tempoLimite,
        };

        static StatoMondoMissione Mondo(float x)
        {
            return new StatoMondoMissione
            {
                PosizioneLucio = new Vector3(x, 0f, 0f),
                PosizioneBersaglio = Vector3.zero,
            };
        }

        static void Per(AvanzamentoMissione av, float secondi, StatoMondoMissione stato)
        {
            for (var t = 0f; t < secondi - Dt * 0.5f; t += Dt) av.Aggiorna(Dt, stato);
        }

        // --- La missione 2 ---

        [Test]
        public void LaNotteDellaFuga_Valida()
        {
            CollectionAssert.IsEmpty(DelGioco(MissioniDelGioco.LaNotteDellaFuga()).Valida());
        }

        [Test]
        public void LaNotteDellaFuga_HaGliObiettiviInOrdine()
        {
            var missione = DelGioco(MissioniDelGioco.LaNotteDellaFuga());

            CollectionAssert.AreEqual(
                new[]
                {
                    TipoObiettivo.Raggiungi, TipoObiettivo.Parla, TipoObiettivo.Ruba, TipoObiettivo.Ascolta,
                    TipoObiettivo.Fuggi, TipoObiettivo.Raggiungi, TipoObiettivo.Parla,
                },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());

            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.CortileBentivoglio, MissioniDelGioco.Ermes, MissioniDelGioco.RegistroDebiti,
                    MissioniDelGioco.RegistroDebiti, MissioniDelGioco.CanaleMoline, MissioniDelGioco.VascheTintori,
                    MissioniDelGioco.Nerina,
                },
                missione.Obiettivi.Select(o => o.IdBersaglio).ToArray());
        }

        [Test]
        public void LaNotteDellaFuga_HaIDialoghiDellaStoria()
        {
            var missione = DelGioco(MissioniDelGioco.LaNotteDellaFuga());

            Assert.AreEqual(MissioniDelGioco.DialogoCongedo, missione.Obiettivi[1].IdDialogo, "congedo con Ermes");
            Assert.AreEqual(MissioniDelGioco.DialogoRegistro, missione.Obiettivi[3].IdDialogo, "lettura del registro");
            Assert.AreEqual(MissioniDelGioco.DialogoTuffo, missione.Obiettivi[6].IdDialogo, "lezione del tuffo");
        }

        [Test]
        public void LaNotteDellaFuga_NonFalliscePerAllarme()
        {
            var missione = DelGioco(MissioniDelGioco.LaNotteDellaFuga());

            CollectionAssert.Contains(missione.Fallimenti, CondizioneFallimento.LucioSconfitto);
            CollectionAssert.DoesNotContain(missione.Fallimenti, CondizioneFallimento.Allarme,
                "la via furtiva e quella rumorosa portano entrambe avanti");
            foreach (var obiettivo in missione.Obiettivi)
                CollectionAssert.DoesNotContain(obiettivo.Fallimenti, CondizioneFallimento.Allarme);
        }

        [Test]
        public void LaNotteDellaFuga_HaIlLimiteSoloSulRegistro()
        {
            var missione = DelGioco(MissioniDelGioco.LaNotteDellaFuga());

            Assert.AreEqual(0f, missione.Obiettivi[0].TempoLimite, "il cortile si raggiunge senza fretta");
            Assert.That(missione.Obiettivi[2].TempoLimite, Is.GreaterThan(0f),
                "gli uomini dell'Ordine arrivano allo studio");
            Assert.AreEqual(0f, missione.Obiettivi[5].TempoLimite, "il tuffo finale non ha limite");
        }

        [Test]
        public void OraDelGiorno_DelBandoEDellaFuga()
        {
            Assert.AreEqual(10f, DelGioco(MissioniDelGioco.IlBando()).OraDelGiorno);
            Assert.AreEqual(23f, DelGioco(MissioniDelGioco.LaNotteDellaFuga()).OraDelGiorno);
        }

        [Test]
        public void IlBando_RestaComePrima()
        {
            var missione = DelGioco(MissioniDelGioco.IlBando());

            Assert.AreEqual("il-bando", missione.Id);
            Assert.AreEqual(6, missione.Obiettivi.Count);
            Assert.AreEqual(TipoObiettivo.Raggiungi, missione.Obiettivi[0].Tipo);
            Assert.AreEqual(TipoObiettivo.Parla, missione.Obiettivi.Last().Tipo);
            CollectionAssert.IsEmpty(missione.Valida());
        }

        // --- Limite di tempo per obiettivo ---

        [Test]
        public void TempoLimite_DellObiettivo_ScadeEAzzeraAlCambio()
        {
            var missione = Nuova(Raggiungi("cortile"), Raggiungi("studio", tempoLimite: 1f));
            var av = new AvanzamentoMissione(missione);
            var lontano = Mondo(50f);

            Per(av, 0.6f, lontano);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "il primo obiettivo non ha limite");

            av.Aggiorna(Dt, Mondo(0f));
            Assert.AreEqual(1, av.IndiceObiettivo);
            Assert.Less(av.SecondiObiettivo, 0.11f, "il contatore del nuovo obiettivo riparte da zero");

            Per(av, 0.9f, lontano);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato,
                "il tempo passato sul primo obiettivo non conta per il limite del secondo");
            Per(av, 0.3f, lontano);
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.TempoScaduto, av.Motivo);
        }

        [Test]
        public void TempoLimite_DellObiettivo_RipartiAncheDopoRiprendi()
        {
            var missione = Nuova(Raggiungi(tempoLimite: 1f));
            var av = new AvanzamentoMissione(missione);

            Per(av, 0.6f, Mondo(50f));
            Assert.IsTrue(av.Riprendi(0));
            Assert.AreEqual(0f, av.SecondiObiettivo);

            Per(av, 0.9f, Mondo(50f));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
            Per(av, 0.3f, Mondo(50f));
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
        }

        [Test]
        public void TempoLimite_DellaMissione_RestaQuelloDiPrima()
        {
            var missione = Nuova(Raggiungi());
            missione.TempoLimite = 0.5f;
            missione.Fallimenti.Add(CondizioneFallimento.TempoScaduto);
            var av = new AvanzamentoMissione(missione);
            var lontano = Mondo(50f);

            Per(av, 0.4f, lontano);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
            Per(av, 0.3f, lontano);
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.TempoScaduto, av.Motivo);
        }

        [Test]
        public void Valida_ObiettivoTempoScadutoSenzaLimite_Errore()
        {
            var obiettivo = Raggiungi();
            obiettivo.Fallimenti.Add(CondizioneFallimento.TempoScaduto);
            var errori = Nuova(obiettivo).Valida();
            Assert.That(errori, Has.Some.Contains("tempo"));
        }

        // --- Elenco delle missioni ---

        [Test]
        public void Elenco_DaUnIdRestituisceLaMissione()
        {
            var bando = MissioniDelGioco.PerId(MissioniDelGioco.IdIlBando);
            var fuga = MissioniDelGioco.PerId(MissioniDelGioco.IdLaNotteDellaFuga);
            try
            {
                Assert.IsNotNull(bando);
                Assert.AreEqual("il-bando", bando.Id);
                Assert.IsNotNull(fuga);
                Assert.AreEqual("la-notte-della-fuga", fuga.Id);
            }
            finally
            {
                if (bando != null) Object.DestroyImmediate(bando);
                if (fuga != null) Object.DestroyImmediate(fuga);
            }
        }

        [Test]
        public void Elenco_IdSconosciuto_NonDaMissione()
        {
            Assert.IsNull(MissioniDelGioco.PerId("missione-inventata"));
            Assert.IsNull(MissioniDelGioco.PerId(""));
            Assert.IsNull(MissioniDelGioco.PerId(null));
        }

        [Test]
        public void Elenco_OrdineESuccessiva()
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

            Assert.AreEqual(MissioniDelGioco.IdLaNotteDellaFuga, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlBando));
            Assert.AreEqual(MissioniDelGioco.IdLIngressoDelPapa, MissioniDelGioco.Successiva(MissioniDelGioco.IdLaNotteDellaFuga));
            Assert.AreEqual(MissioniDelGioco.IdIlLumeDellAsinelli, MissioniDelGioco.Successiva(MissioniDelGioco.IdLIngressoDelPapa));
            Assert.AreEqual(MissioniDelGioco.IdIlGuasto, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlLumeDellAsinelli));
            Assert.AreEqual(MissioniDelGioco.IdIlBancoDiTorrani, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlGuasto));
            Assert.AreEqual(MissioniDelGioco.IdIlRitornoRocca, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlBancoDiTorrani));
            Assert.AreEqual(MissioniDelGioco.IdIlRitornoStatua, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlRitornoRocca));
            Assert.AreEqual(MissioniDelGioco.IdEpilogo, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlRitornoStatua));
            Assert.IsNull(MissioniDelGioco.Successiva(MissioniDelGioco.IdEpilogo), "dopo l'epilogo non c'è nulla");
            Assert.IsNull(MissioniDelGioco.Successiva("missione-inventata"));
        }

        // --- I dialoghi nuovi ---

        static string Cartella => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Dialoghi");

        static Dialogo Leggi(string id) => LettoreDialoghi.Leggi(File.ReadAllText(Path.Combine(Cartella, id + ".json")));

        [Test]
        public void IDialoghiDellaMissione2_SiCaricano()
        {
            foreach (var id in new[]
                     {
                         MissioniDelGioco.DialogoCongedo, MissioniDelGioco.DialogoRegistro, MissioniDelGioco.DialogoTuffo,
                     })
            {
                Assert.IsTrue(File.Exists(Path.Combine(Cartella, id + ".json")), $"manca {id}.json");
                var dialogo = Leggi(id);
                Assert.AreEqual(id, dialogo.Id);
                Assert.IsNotEmpty(dialogo.Personaggi);
                Assert.IsNotEmpty(dialogo.Nodi);
            }
        }

        [Test]
        public void IDialoghiDellaMissione2_HannoLePersoneGiuste()
        {
            var congedo = Leggi(MissioniDelGioco.DialogoCongedo);
            CollectionAssert.Contains(congedo.Personaggi.Keys, "ermes");
            CollectionAssert.Contains(congedo.Personaggi.Keys, "lucio");

            var tuffo = Leggi(MissioniDelGioco.DialogoTuffo);
            CollectionAssert.Contains(tuffo.Personaggi.Keys, "nerina");
            CollectionAssert.Contains(tuffo.Personaggi.Keys, "lucio");
            CollectionAssert.IsNotEmpty(Leggi(MissioniDelGioco.DialogoRegistro).Personaggi);
        }

        [Test]
        public void IlDialogoDelCongedo_HaDueScelteCheRiconvergono()
        {
            var congedo = Leggi(MissioniDelGioco.DialogoCongedo);

            var conScelte = congedo.Nodi.Where(nodo => nodo.Scelte.Count > 0).ToList();
            Assert.AreEqual(1, conScelte.Count, "una sola battuta con le scelte di Lucio");
            Assert.AreEqual(2, conScelte[0].Scelte.Count);
            var uscite = conScelte[0].Scelte.Select(s => s.Prossimo).Distinct().ToList();
            Assert.AreEqual(2, uscite.Count);
            foreach (var uscita in uscite)
            {
                var nodo = congedo.Nodo(uscita);
                Assert.IsNotNull(nodo);
                Assert.AreEqual("chiusa", nodo.Prossimo, "le due scelte riconvergono sulla stessa battuta");
            }
        }

        [Test]
        public void OgniDialogoDellaMissione2_HaIlSuoFile()
        {
            var missione = DelGioco(MissioniDelGioco.LaNotteDellaFuga());

            var id = missione.Obiettivi
                .Where(o => !string.IsNullOrWhiteSpace(o.IdDialogo))
                .Select(o => o.IdDialogo)
                .Distinct()
                .ToList();
            CollectionAssert.AreEquivalent(
                new[]
                {
                    MissioniDelGioco.DialogoCongedo, MissioniDelGioco.DialogoRegistro, MissioniDelGioco.DialogoTuffo,
                },
                id);
            foreach (var dialogo in id)
                Assert.IsTrue(File.Exists(Path.Combine(Cartella, dialogo + ".json")), $"manca {dialogo}.json");
        }
    }
}
