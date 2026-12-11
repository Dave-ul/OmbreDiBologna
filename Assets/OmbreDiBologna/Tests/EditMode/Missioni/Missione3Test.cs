using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La missione 3 del design, l'ingresso del papa: l'ordine delle missioni, gli obiettivi del pedinamento di Sassoferri e il
    /// fallimento nuovo del corteo disturbato, che vale solo con una guardia che insegue vicino al papa.
    /// </summary>
    public class Missione3Test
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

        Missione Ingresso()
        {
            var missione = MissioniDelGioco.LIngressoDelPapa();
            create.Add(missione);
            return missione;
        }

        static StatoMondoMissione Mondo(Vector3 bersaglio, bool arrivato = false) => new()
        {
            PosizioneLucio = Vector3.zero,
            PosizioneBersaglio = bersaglio,
            BersaglioVivo = true,
            BersaglioArrivato = arrivato,
        };

        // --- La missione 3 ---

        [Test]
        public void LIngressoDelPapa_Valida()
        {
            CollectionAssert.IsEmpty(Ingresso().Valida());
        }

        [Test]
        public void LIngressoDelPapa_SegueLaFuga()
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
            Assert.AreEqual(MissioniDelGioco.IdLIngressoDelPapa,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdLaNotteDellaFuga));
            Assert.AreEqual(MissioniDelGioco.IdIlLumeDellAsinelli,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdLIngressoDelPapa), "si passa al lume dell'Asinelli");
            Assert.AreEqual(MissioniDelGioco.IdIlGuasto,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlLumeDellAsinelli), "dopo il lume c'è il guasto");
            Assert.AreEqual(MissioniDelGioco.IdIlBancoDiTorrani,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlGuasto), "dopo il guasto c'è il banco di Torrani");

            var missione = MissioniDelGioco.PerId(MissioniDelGioco.IdLIngressoDelPapa);
            try
            {
                Assert.IsNotNull(missione);
                Assert.AreEqual("l-ingresso-del-papa", missione.Id);
            }
            finally
            {
                if (missione != null) Object.DestroyImmediate(missione);
            }
        }

        [Test]
        public void LIngressoDelPapa_HaGliObiettiviInOrdine()
        {
            var missione = Ingresso();

            CollectionAssert.AreEqual(
                new[]
                {
                    TipoObiettivo.Raggiungi, TipoObiettivo.Ascolta, TipoObiettivo.Segui, TipoObiettivo.Elimina,
                    TipoObiettivo.Fuggi, TipoObiettivo.Parla,
                },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());

            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.FollaAllaPorta, MissioniDelGioco.Sassoferri, MissioniDelGioco.Sassoferri,
                    MissioniDelGioco.Sassoferri, MissioniDelGioco.VicoloDellaFuga, MissioniDelGioco.Nerina,
                },
                missione.Obiettivi.Select(o => o.IdBersaglio).ToArray());
        }

        [Test]
        public void LIngressoDelPapa_HaIIDialoghiDellaStoria()
        {
            var missione = Ingresso();

            Assert.AreEqual(MissioniDelGioco.DialogoAccoglienza, missione.Obiettivi[1].IdDialogo, "l'accoglienza alla porta");
            Assert.AreEqual(MissioniDelGioco.DialogoNerinaPapa, missione.Obiettivi[5].IdDialogo, "Nerina dopo");
        }

        [Test]
        public void LIngressoDelPapa_HaLaDataELOraDellaStoria()
        {
            var missione = Ingresso();

            Assert.AreEqual("1506", missione.Anno);
            Assert.AreEqual("11 novembre 1506", missione.Data);
            Assert.AreEqual(10f, missione.OraDelGiorno);
        }

        [Test]
        public void LIngressoDelPapa_NonFalliscePerAllarmeLontano()
        {
            var missione = Ingresso();

            CollectionAssert.Contains(missione.Fallimenti, CondizioneFallimento.LucioSconfitto);
            CollectionAssert.DoesNotContain(missione.Fallimenti, CondizioneFallimento.Allarme,
                "la fuga dal vicolo resta possibile");
            Assert.IsFalse(missione.InseguimentoAlFuggi, "chi si è nascosto nella folla non si porta dietro tutta la città");
        }

        [Test]
        public void CorteoDisturbato_StaSoloSulPedinamentoEDellEliminazione()
        {
            var missione = Ingresso();

            for (var i = 0; i < missione.Obiettivi.Count; i++)
            {
                var obiettivo = missione.Obiettivi[i];
                if (i is 2 or 3)
                {
                    CollectionAssert.Contains(obiettivo.Fallimenti, CondizioneFallimento.CorteoDisturbato);
                    Assert.That(obiettivo.RaggioCorteo, Is.GreaterThan(0f), "il raggio dal papa vuole una misura");
                }
                else CollectionAssert.DoesNotContain(obiettivo.Fallimenti, CondizioneFallimento.CorteoDisturbato);
            }
        }

        // --- Il corteo disturbato ---

        [Test]
        public void AllarmeVicinoAlPapa_FalliscePerCorteoDisturbato()
        {
            var av = new AvanzamentoMissione(Ingresso());
            Assert.IsTrue(av.Riprendi(2), "il pedinamento di Sassoferri");

            var mondo = Mondo(new Vector3(5f, 0f, 0f));
            mondo.GuardieInseguono = 1;
            mondo.DistanzaInseguitoriDalPapa = 5f;
            av.Aggiorna(Dt, mondo);

            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.CorteoDisturbato, av.Motivo);
        }

        [Test]
        public void AllarmeLontanoDalPapa_NonFallisce()
        {
            var av = new AvanzamentoMissione(Ingresso());
            Assert.IsTrue(av.Riprendi(2));

            var mondo = Mondo(new Vector3(5f, 0f, 0f));
            mondo.GuardieInseguono = 1;
            mondo.DistanzaInseguitoriDalPapa = av.ObiettivoCorrente.RaggioCorteo + 10f;
            av.Aggiorna(Dt, mondo);

            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "lontano dal papa ci si può far inseguire e scappare nei vicoli");
        }

        [Test]
        public void AllarmeSenzaInseguitori_NonFallisce()
        {
            var av = new AvanzamentoMissione(Ingresso());
            Assert.IsTrue(av.Riprendi(2));

            var mondo = Mondo(new Vector3(5f, 0f, 0f));
            mondo.GuardieInseguono = 0;
            mondo.DistanzaInseguitoriDalPapa = 0f;
            av.Aggiorna(Dt, mondo);

            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
        }

        [Test]
        public void Segui_FallisceSeSassoferriEsceDalRaggio()
        {
            var av = new AvanzamentoMissione(Ingresso());
            Assert.IsTrue(av.Riprendi(2));

            av.Aggiorna(Dt, Mondo(new Vector3(av.ObiettivoCorrente.Raggio + 5f, 0f, 0f)));

            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.BersaglioPerso, av.Motivo);
        }

        // --- I dialoghi nuovi ---

        static string Cartella => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Dialoghi");

        static Dialogo Leggi(string id) => LettoreDialoghi.Leggi(File.ReadAllText(Path.Combine(Cartella, id + ".json")));

        [Test]
        public void IDialoghiDellaMissione3_SiCaricano()
        {
            foreach (var id in new[] { MissioniDelGioco.DialogoAccoglienza, MissioniDelGioco.DialogoNerinaPapa })
            {
                Assert.IsTrue(File.Exists(Path.Combine(Cartella, id + ".json")), $"manca {id}.json");
                var dialogo = Leggi(id);
                Assert.AreEqual(id, dialogo.Id);
                Assert.IsNotEmpty(dialogo.Personaggi);
                Assert.IsNotEmpty(dialogo.Nodi);
            }
        }

        [Test]
        public void IDialoghiDellaMissione3_HannoLePersoneGiuste()
        {
            var accoglienza = Leggi(MissioniDelGioco.DialogoAccoglienza);
            CollectionAssert.Contains(accoglienza.Personaggi.Keys, "sassoferri");
            Assert.GreaterOrEqual(accoglienza.Personaggi.Count, 2, "alla porta c'è anche un altro gentiluomo");

            var nerina = Leggi(MissioniDelGioco.DialogoNerinaPapa);
            CollectionAssert.Contains(nerina.Personaggi.Keys, "nerina");
            CollectionAssert.Contains(nerina.Personaggi.Keys, "lucio");
        }

        [Test]
        public void IlDialogoDiNerina_HaDueOScelteCheRiconvergono()
        {
            var nerina = Leggi(MissioniDelGioco.DialogoNerinaPapa);

            var conScelte = nerina.Nodi.Where(nodo => nodo.Scelte.Count > 0).ToList();
            Assert.AreEqual(1, conScelte.Count, "una sola battuta con le scelte di Lucio");
            Assert.That(conScelte[0].Scelte.Count, Is.InRange(2, 3));
            var uscite = conScelte[0].Scelte.Select(s => s.Prossimo).Distinct().ToList();
            Assert.GreaterOrEqual(uscite.Count, 2);
            foreach (var uscita in uscite)
            {
                var nodo = nerina.Nodo(uscita);
                Assert.IsNotNull(nodo);
                Assert.AreEqual("chiusa", nodo.Prossimo, "le scelte riconvergono sulla stessa battuta");
            }
        }

        [Test]
        public void OgniDialogoDellaMissione3_HaIlSuoFile()
        {
            var missione = Ingresso();

            var id = missione.Obiettivi
                .Where(o => !string.IsNullOrWhiteSpace(o.IdDialogo))
                .Select(o => o.IdDialogo)
                .Distinct()
                .ToList();
            CollectionAssert.AreEquivalent(
                new[] { MissioniDelGioco.DialogoAccoglienza, MissioniDelGioco.DialogoNerinaPapa }, id);
            foreach (var dialogo in id)
                Assert.IsTrue(File.Exists(Path.Combine(Cartella, dialogo + ".json")), $"manca {dialogo}.json");
        }
    }
}
