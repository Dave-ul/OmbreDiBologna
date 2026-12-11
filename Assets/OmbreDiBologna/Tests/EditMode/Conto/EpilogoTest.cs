using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// L'epilogo: l'ottava missione dell'ordine, il suo giorno e i suoi obiettivi, le regole che scelgono il dialogo dal
    /// giudizio del conto, i due esiti parti/resta e i testi finali.
    /// </summary>
    public class EpilogoTest
    {
        ContoDiProva prova;

        [SetUp]
        public void Prepara() => prova = new ContoDiProva();

        [TearDown]
        public void Pulisci() => prova.Dispose();

        Missione Epilogo()
        {
            var missione = MissioniDelGioco.PerId(MissioniDelGioco.IdEpilogo);
            Assert.IsNotNull(missione, "manca la missione l-epilogo");
            return missione;
        }

        [Test]
        public void LEpilogo_ChiudeLOrdine()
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
            Assert.AreEqual(MissioniDelGioco.IdEpilogo,
                MissioniDelGioco.Successiva(MissioniDelGioco.IdIlRitornoStatua));
            Assert.IsNull(MissioniDelGioco.Successiva(MissioniDelGioco.IdEpilogo), "dopo l'epilogo non c'è nulla");
        }

        [Test]
        public void LEpilogo_EIl13Giugno1512_ASera()
        {
            var missione = Epilogo();

            Assert.AreEqual(new DataStorica(1512, 6, 13), missione.Giorno);
            Assert.AreEqual(20f, missione.OraDelGiorno, 0.001f);
            Assert.AreEqual("L'epilogo", missione.Titolo);
        }

        [Test]
        public void LEpilogo_HaGliObiettiviInOrdine()
        {
            var missione = Epilogo();

            CollectionAssert.IsEmpty(missione.Valida());
            CollectionAssert.AreEqual(
                new[] { TipoObiettivo.Raggiungi, TipoObiettivo.Parla, TipoObiettivo.Raggiungi },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());
            Assert.AreEqual(MissioniDelGioco.VascheTintori, missione.Obiettivi[0].IdBersaglio);
            Assert.AreEqual(MissioniDelGioco.Nerina, missione.Obiettivi[1].IdBersaglio);
            Assert.AreEqual(MissioniDelGioco.Destino, missione.Obiettivi[2].IdBersaglio);
            Assert.That(missione.Obiettivi[1].IdDialogo,
                Is.EqualTo(RegoleEpilogo.DialogoAlto).Or.EqualTo(RegoleEpilogo.DialogoBasso),
                "il dialogo lo sceglie il giudizio: qui vale uno dei due");
        }

        [Test]
        public void IdDialogo_SceglieAltoBasso_EPariVAConAlto()
        {
            Assert.AreEqual(RegoleEpilogo.DialogoAlto, RegoleEpilogo.IdDialogo(Giudizio.Alto));
            Assert.AreEqual(RegoleEpilogo.DialogoBasso, RegoleEpilogo.IdDialogo(Giudizio.Basso));
            Assert.AreEqual(RegoleEpilogo.DialogoAlto, RegoleEpilogo.IdDialogo(Giudizio.Pari),
                "un conto pari non è un rimprovero: chiude con il dialogo alto");
        }

        [Test]
        public void Esito_PartiEResta_AltroErrore()
        {
            Assert.AreEqual(EsitoEpilogo.Parte, RegoleEpilogo.Esito(RegoleEpilogo.NodoParti));
            Assert.AreEqual(EsitoEpilogo.Resta, RegoleEpilogo.Esito(RegoleEpilogo.NodoResta));
            Assert.Throws<ArgumentException>(() => RegoleEpilogo.Esito("nodo-inventato"));
            Assert.Throws<ArgumentException>(() => RegoleEpilogo.Esito(""));
        }

        [Test]
        public void IDueDialoghi_SiLeggonoEHannoPartiEResta()
        {
            foreach (var id in new[] { RegoleEpilogo.DialogoAlto, RegoleEpilogo.DialogoBasso })
            {
                var dialogo = prova.Dialogo(id);
                Assert.IsNotNull(dialogo, $"manca {id}.json");
                Assert.IsNotNull(dialogo.Nodo(RegoleEpilogo.NodoParti), $"{id}: manca il nodo parti");
                Assert.IsNotNull(dialogo.Nodo(RegoleEpilogo.NodoResta), $"{id}: manca il nodo resta");
                Assert.IsNull(dialogo.Nodo(RegoleEpilogo.NodoParti).Prossimo,
                    $"{id}: parti chiude il dialogo");
                Assert.IsNull(dialogo.Nodo(RegoleEpilogo.NodoResta).Prossimo,
                    $"{id}: resta chiude il dialogo");

                var conScelte = dialogo.Nodi.Where(n => n.Scelte.Count > 0).ToList();
                Assert.AreEqual(1, conScelte.Count, $"{id}: una sola scelta finale");
                CollectionAssert.AreEquivalent(
                    new[] { RegoleEpilogo.NodoParti, RegoleEpilogo.NodoResta },
                    conScelte[0].Scelte.Select(s => s.Prossimo).ToArray());
            }
        }

        [Test]
        public void IDueDialoghi_SonoDiversi()
        {
            var alto = prova.Dialogo(RegoleEpilogo.DialogoAlto);
            var basso = prova.Dialogo(RegoleEpilogo.DialogoBasso);

            CollectionAssert.AreNotEquivalent(
                alto.Nodi.Select(n => n.Testo).ToArray(),
                basso.Nodi.Select(n => n.Testo).ToArray(),
                "il conto cambia le battute, non solo l'ultima");
        }

        [Test]
        public void IFinali_SiLeggonoEQuattroTestiSonoDiversi()
        {
            var finali = LettoreFinali.Leggi(ContoDiProva.Testo(ContoDiProva.FileFinali));

            var testi = new[]
            {
                finali.TestoFinale(EsitoEpilogo.Parte, Giudizio.Alto),
                finali.TestoFinale(EsitoEpilogo.Parte, Giudizio.Basso),
                finali.TestoFinale(EsitoEpilogo.Resta, Giudizio.Alto),
                finali.TestoFinale(EsitoEpilogo.Resta, Giudizio.Basso),
            };
            Assert.AreEqual(4, testi.Distinct().Count(), "ogni esito e giudizio ha il suo testo");
            foreach (var testo in testi)
                Assert.IsFalse(string.IsNullOrWhiteSpace(testo));
            Assert.AreEqual(testi[0], finali.TestoFinale(EsitoEpilogo.Parte, Giudizio.Pari),
                "il pari usa il testo alto, come il dialogo");
        }

        [Test]
        public void IFinali_Vuoti_FormatException()
        {
            Assert.Throws<FormatException>(() => LettoreFinali.Leggi(""));
            Assert.Throws<FormatException>(() => LettoreFinali.Leggi(
                "{ \"AltoParte\": \"a\", \"AltoResta\": \" \", \"BassoParte\": \"b\", \"BassoResta\": \"d\" }"));
        }

        [Test]
        public void LaBattutaDelConto_RestaAlmenoQuantoIlMessaggioDiRiuscita()
        {
            var config = ScriptableObject.CreateInstance<ConfigConto>();
            try
            {
                config.DurataBattutaConto = 9f;
                Assert.AreEqual(9f, ContoNerina.DurataDopoRiuscita(config, 4f), 0.001f,
                    "la battuta di Nerina non si taglia col ricaricamento");

                config.DurataBattutaConto = 2f;
                Assert.AreEqual(4f, ContoNerina.DurataDopoRiuscita(config, 4f), 0.001f,
                    "almeno il messaggio di riuscita");
                Assert.AreEqual(2f, ContoNerina.DurataDopoRiuscita(config, 0f), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void LaCompagnia_EIPrimoPianoCavalli_SegupnoIlGiudizio()
        {
            Assert.IsTrue(RegoleEpilogo.MostraLaCompagnia(Giudizio.Alto));
            Assert.IsFalse(RegoleEpilogo.MostraLaCompagnia(Giudizio.Pari));
            Assert.IsFalse(RegoleEpilogo.MostraLaCompagnia(Giudizio.Basso));

            Assert.AreEqual(2, RegoleEpilogo.CavalliAllaPorta(Giudizio.Alto));
            Assert.AreEqual(1, RegoleEpilogo.CavalliAllaPorta(Giudizio.Pari));
            Assert.AreEqual(1, RegoleEpilogo.CavalliAllaPorta(Giudizio.Basso));
        }

        [Test]
        public void IlDestino_SegueLaSceltaDelDialogo()
        {
            var allaPorta = new Vector3(3f, 0f, 4f);
            var suiTetti = new Vector3(7f, 9f, 11f);

            Assert.AreEqual(allaPorta, RegoleEpilogo.Destino(EsitoEpilogo.Parte, allaPorta, suiTetti));
            Assert.AreEqual(suiTetti, RegoleEpilogo.Destino(EsitoEpilogo.Resta, allaPorta, suiTetti));
        }
    }
}
