using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Attacchi silenziosi: quando valgono da dietro, da un nascondiglio o dall'alto, chi li vede, come scorrono nel tempo
    /// e che pose fanno Lucio e la vittima.
    /// </summary>
    public class AttacchiFurtiviTest
    {
        const float Dt = 0.05f;
        const float Tolleranza = 1e-3f;

        ConfigCombattimento config;
        ConfigGuardie guardie;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigCombattimento>();
            guardie = ScriptableObject.CreateInstance<ConfigGuardie>();
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(guardie);
        }

        // --- Aiuti ---

        static LucioFurtivo Lucio(Vector3 piedi, bool aTerra = true, bool inVolo = false, bool nascosto = false) => new()
        {
            Piedi = piedi, ATerra = aTerra, InVolo = inVolo, Nascosto = nascosto,
        };

        static VittimaFurtiva Vittima(Vector3 piedi, float imbardata = 0f, bool ignara = true) => new()
        {
            Piedi = piedi, Imbardata = imbardata, Ignara = ignara,
        };

        TipoAttaccoFurtivo Tipo(in LucioFurtivo lucio, params VittimaFurtiva[] vittime) =>
            SceltaAttaccoFurtivo.Scegli(lucio, vittime, config, out _);

        static Osservatore Osservatore(Vector3 occhi, Vector3 avanti, float scopertaLucio = 1f, float scopertaVittima = 1f) => new()
        {
            Occhi = occhi, Avanti = avanti, ScopertaLucio = scopertaLucio, ScopertaVittima = scopertaVittima,
        };

        /// <summary>La direzione in pianta verso cui guarda una vittima con quell'imbardata.</summary>
        static Vector3 Avanti(float imbardata) => Quaternion.Euler(0f, imbardata, 0f) * Vector3.forward;

        // --- Configurazione ---

        [Test]
        public void Config_IlColpoCadePrimaDellaFineDellAnimazione()
        {
            Assert.That(config.MomentoColpoFurtivo, Is.LessThan(config.DurataFurtivo));
        }

        [Test]
        public void Config_DallAltoLAltezzaHaUnMinimoEUnMassimo()
        {
            Assert.That(config.AltezzaMinimaDallAlto, Is.LessThan(config.AltezzaMassimaDallAlto));
            Assert.That(config.AltezzaMinimaDallAlto, Is.GreaterThan(0f));
        }

        // --- Alle spalle ---

        [Test]
        public void Scelta_AlleSpalleVale()
        {
            var vittima = Vittima(Vector3.zero);
            var indice = -1;
            var tipo = SceltaAttaccoFurtivo.Scegli(Lucio(new Vector3(0f, 0f, -1.2f)), new[] { vittima }, config, out indice);
            Assert.AreEqual(TipoAttaccoFurtivo.DaDietro, tipo);
            Assert.AreEqual(0, indice);
        }

        [Test]
        public void Scelta_DavantiNonVale()
        {
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno, Tipo(Lucio(new Vector3(0f, 0f, 1.2f)), Vittima(Vector3.zero)));
        }

        [Test]
        public void Scelta_SulBordoDellArcoAlleSpalleValeAncora()
        {
            var limite = Avanti(180f - config.AngoloAlleSpalle * 0.5f) * 1.2f;
            Assert.AreEqual(TipoAttaccoFurtivo.DaDietro, Tipo(Lucio(limite), Vittima(Vector3.zero)), "sul bordo");
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno, Tipo(Lucio(Avanti(109f) * 1.2f), Vittima(Vector3.zero)), "appena fuori");
        }

        [Test]
        public void Scelta_TroppoLontanoNonVale()
        {
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno,
                Tipo(Lucio(new Vector3(0f, 0f, -(config.PortataFurtiva + 0.2f))), Vittima(Vector3.zero)));
        }

        [Test]
        public void Scelta_LaVittimaInCacciaNonSiPrende()
        {
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno,
                Tipo(Lucio(new Vector3(0f, 0f, -1.2f)), Vittima(Vector3.zero, ignara: false)));
        }

        [Test]
        public void Scelta_UNascondiglioValeDaQualunqueLato()
        {
            var davanti = Lucio(new Vector3(0f, 0f, 1.5f), nascosto: true);
            Assert.AreEqual(TipoAttaccoFurtivo.DaNascondiglio, Tipo(davanti, Vittima(Vector3.zero)));
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno, Tipo(Lucio(new Vector3(0f, 0f, 1.5f)), Vittima(Vector3.zero)),
                "in vista da davanti non è un attacco silenzioso");
        }

        [Test]
        public void Scelta_UNascondiglioTroppoLontanoNonVale()
        {
            var lontano = new Vector3(0f, 0f, config.RaggioDaNascondiglio + 0.3f);
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno, Tipo(Lucio(lontano, nascosto: true), Vittima(Vector3.zero)));
        }

        // --- Dall'alto ---

        [Test]
        public void Scelta_DallAltoInVoloSopraLaVittima()
        {
            var lucio = Lucio(new Vector3(0.5f, config.AltezzaMinimaDallAlto + 0.5f, 0.5f), aTerra: false, inVolo: true);
            Assert.AreEqual(TipoAttaccoFurtivo.DallAlto, Tipo(lucio, Vittima(Vector3.zero)));
        }

        [Test]
        public void Scelta_DallAltoNoSeTroppoBassoOTroppoAlto()
        {
            var basso = config.AltezzaMinimaDallAlto - 0.3f;
            var alto = config.AltezzaMassimaDallAlto + 0.5f;
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno,
                Tipo(Lucio(new Vector3(0f, basso, 0f), aTerra: false, inVolo: true), Vittima(Vector3.zero)), "troppo basso");
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno,
                Tipo(Lucio(new Vector3(0f, alto, 0f), aTerra: false, inVolo: true), Vittima(Vector3.zero)), "troppo alto");
        }

        [Test]
        public void Scelta_DallAltoNoSeATerra()
        {
            var lucio = Lucio(new Vector3(0.5f, config.AltezzaMinimaDallAlto + 0.5f, 0.5f));
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno, Tipo(lucio, Vittima(Vector3.zero)));
        }

        [Test]
        public void Scelta_DallAltoNoFuoriRaggio()
        {
            var fuori = new Vector3(config.RaggioDallAlto + 0.5f, config.AltezzaMinimaDallAlto + 0.5f, 0f);
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno, Tipo(Lucio(fuori, aTerra: false, inVolo: true), Vittima(Vector3.zero)));
        }

        // --- Priorità e la più vicina ---

        [Test]
        public void Scelta_PrimaDallAltoPoiIlNascondiglioPoiLeSpalle()
        {
            var vittima = Vittima(Vector3.zero);
            var dallAlto = Lucio(new Vector3(0f, config.AltezzaMinimaDallAlto + 0.5f, -1.2f), inVolo: true, nascosto: true);
            Assert.AreEqual(TipoAttaccoFurtivo.DallAlto, Tipo(dallAlto, vittima), "dall'alto batte il nascondiglio");
            Assert.AreEqual(TipoAttaccoFurtivo.DaNascondiglio,
                Tipo(Lucio(new Vector3(0f, 0f, -1.2f), nascosto: true), vittima), "il nascondiglio batte le spalle");
        }

        [Test]
        public void Scelta_LaPiuVicinaInPianta()
        {
            var lontana = Vittima(new Vector3(0f, 0f, 1.5f));
            var vicina = Vittima(new Vector3(0.2f, 0f, 1f));
            var tipo = SceltaAttaccoFurtivo.Scegli(Lucio(Vector3.zero), new[] { lontana, vicina }, config, out var indice);
            Assert.AreEqual(TipoAttaccoFurtivo.DaDietro, tipo);
            Assert.AreEqual(1, indice);
        }

        [Test]
        public void Scelta_NessunaVittimaNessunAttacco()
        {
            Assert.AreEqual(SceltaAttaccoFurtivo.Nessuna, -1);
            Assert.AreEqual(TipoAttaccoFurtivo.Nessuno,
                SceltaAttaccoFurtivo.Scegli(Lucio(Vector3.zero), new VittimaFurtiva[0], config, out var indice));
            Assert.AreEqual(SceltaAttaccoFurtivo.Nessuna, indice);
        }

        // --- Dove si mette Lucio ---

        static void Vicino(Vector3 atteso, Vector3 reale, string messaggio = "") =>
            Assert.That(Vector3.Distance(atteso, reale), Is.LessThan(Tolleranza), $"{messaggio}: atteso {atteso}, reale {reale}");

        [Test]
        public void Posto_DietroLaVittimaAllaSuaQuota()
        {
            var posto = SceltaAttaccoFurtivo.PostoDiLucio(Vittima(new Vector3(2f, 3f, 2f)), config);
            Vicino(new Vector3(2f, 3f, 2f - config.DistanzaDallaVittima), posto, "la vittima guarda verso +Z: Lucio le sta dietro");

            var girata = SceltaAttaccoFurtivo.PostoDiLucio(Vittima(new Vector3(2f, 0f, 2f), 90f), config);
            Vicino(new Vector3(2f - config.DistanzaDallaVittima, 0f, 2f), girata, "girata verso +X");
        }

        // --- Chi ha visto ---

        /// <summary>La guardia in piedi nell'origine che guarda verso +Z.</summary>
        static Osservatore Guardia(float scopertaLucio = 1f, float scopertaVittima = 1f, bool girata = false) =>
            Osservatore(new Vector3(0f, 1.6f, 0f), girata ? Vector3.back : Vector3.forward, scopertaLucio, scopertaVittima);

        static readonly Vector3 LucioInVista = new(0f, 1.6f, 4f);
        static readonly Vector3 VittimaDietroLaGuardia = new(0f, 1.6f, -6f);
        static readonly Vector3 VittimaInVista = new(0.5f, 1.6f, 3f);

        [Test]
        public void Visto_LaGuardiaCheGuardaLucioETestimone()
        {
            var guardia = Guardia();
            var visibilita = ChiHaVisto.Visibilita(guardia, LucioInVista, false, false, VittimaDietroLaGuardia, guardie);
            Assert.That(visibilita, Is.GreaterThanOrEqualTo(config.VisibilitaTestimoneFurtivo));
            Assert.AreEqual(1, ChiHaVisto.Testimoni(new[] { guardia }, LucioInVista, false, false, VittimaDietroLaGuardia,
                config.VisibilitaTestimoneFurtivo, new List<int>(), guardie));
        }

        [Test]
        public void Visto_LaGuardiaGirataNonETestimone()
        {
            var girata = Guardia(girata: true);
            Assert.AreEqual(0f, ChiHaVisto.Visibilita(girata, LucioInVista, false, false, VittimaInVista, guardie), Tolleranza);
            Assert.AreEqual(0, ChiHaVisto.Testimoni(new[] { girata }, LucioInVista, false, false, VittimaInVista,
                config.VisibilitaTestimoneFurtivo, new List<int>(), guardie));
        }

        [Test]
        public void Visto_LucioNascostoMaLaVittimaInVistaETestimone()
        {
            var guardia = Guardia();
            Assert.AreEqual(0f, ChiHaVisto.Visibilita(guardia, LucioInVista, false, true, VittimaDietroLaGuardia, guardie), Tolleranza,
                "nascosto non si vede");
            Assert.That(ChiHaVisto.Visibilita(guardia, LucioInVista, false, true, VittimaInVista, guardie),
                Is.GreaterThanOrEqualTo(config.VisibilitaTestimoneFurtivo), "ma la vittima sì");
        }

        [Test]
        public void Visto_ChiHaUnMuroDavantiNonVede()
        {
            var coperta = Guardia(scopertaLucio: 0f, scopertaVittima: 0f);
            Assert.AreEqual(0f, ChiHaVisto.Visibilita(coperta, LucioInVista, false, false, VittimaInVista, guardie), Tolleranza);
            Assert.AreEqual(0, ChiHaVisto.Testimoni(new[] { coperta }, LucioInVista, false, false, VittimaInVista,
                config.VisibilitaTestimoneFurtivo, new List<int>(), guardie));
        }

        [Test]
        public void Visto_GliIndiciDeiTestimoni()
        {
            var osservatori = new[] { Guardia(scopertaLucio: 0f, scopertaVittima: 0f), Guardia(), Guardia() };
            var testimoni = new List<int> { 99, 99 };
            var quanti = ChiHaVisto.Testimoni(osservatori, LucioInVista, false, false, VittimaDietroLaGuardia,
                config.VisibilitaTestimoneFurtivo, testimoni, guardie);
            Assert.AreEqual(2, quanti);
            CollectionAssert.AreEqual(new[] { 1, 2 }, testimoni, "la lista si svuota prima di riempirla");
        }

        // --- La sequenza ---

        [Test]
        public void Sequenza_IlColpoCadeUnaVoltaSola()
        {
            var sequenza = new SequenzaFurtiva(TipoAttaccoFurtivo.DaDietro, config);
            Assert.AreEqual(config.DurataFurtivo, sequenza.Durata, Tolleranza);
            Assert.AreEqual(0f, sequenza.Tempo, Tolleranza);
            var colpi = 0;
            var quando = -1f;
            for (var i = 0; i < 200 && !sequenza.Finita; i++)
            {
                if (sequenza.Aggiorna(Dt) != EventoFurtivo.Colpisce) continue;
                colpi++;
                quando = sequenza.Tempo;
                Assert.IsTrue(sequenza.Colpito);
            }
            Assert.AreEqual(1, colpi);
            Assert.That(quando, Is.InRange(config.MomentoColpoFurtivo, config.MomentoColpoFurtivo + Dt + Tolleranza));
            Assert.IsTrue(sequenza.Finita);
            Assert.AreEqual(config.DurataFurtivo, sequenza.Tempo, Tolleranza);
        }

        [Test]
        public void Sequenza_LaFineArrivaUnaVoltaSola()
        {
            var sequenza = new SequenzaFurtiva(TipoAttaccoFurtivo.DaNascondiglio, config);
            var fini = 0;
            for (var i = 0; i < 200; i++)
            {
                if (sequenza.Aggiorna(Dt) == EventoFurtivo.Finito) fini++;
            }
            Assert.AreEqual(1, fini);
            Assert.AreEqual(EventoFurtivo.Nessuno, sequenza.Aggiorna(Dt), "finita non fa più niente");
            Assert.AreEqual(1f, sequenza.ProgressoColpo, Tolleranza);
        }

        [Test]
        public void Sequenza_DallAltoPrimaLaPiombataPoiLAnimazione()
        {
            var sequenza = new SequenzaFurtiva(TipoAttaccoFurtivo.DallAlto, config);
            Assert.AreEqual(config.DurataPiombata + config.DurataFurtivo, sequenza.Durata, Tolleranza);
            Assert.IsTrue(sequenza.InPiombata);
            sequenza.Aggiorna(config.DurataPiombata * 0.5f);
            Assert.AreEqual(0.5f, sequenza.ProgressoPiombata, Tolleranza);
            var colpi = 0;
            var quando = -1f;
            for (var i = 0; i < 200 && !sequenza.Finita; i++)
            {
                if (sequenza.Aggiorna(Dt) != EventoFurtivo.Colpisce) continue;
                colpi++;
                quando = sequenza.Tempo;
                Assert.IsFalse(sequenza.InPiombata);
            }
            Assert.AreEqual(1, colpi);
            Assert.That(quando, Is.InRange(config.DurataPiombata + config.MomentoColpoFurtivo,
                config.DurataPiombata + config.MomentoColpoFurtivo + Dt + Tolleranza));
        }

        [Test]
        public void Sequenza_UnFotogrammaEnormeColpiscePoiFinisce()
        {
            var sequenza = new SequenzaFurtiva(TipoAttaccoFurtivo.DallAlto, config);
            Assert.AreEqual(EventoFurtivo.Colpisce, sequenza.Aggiorna(100f));
            Assert.IsTrue(sequenza.Colpito);
            Assert.IsFalse(sequenza.Finita, "colpisce prima, finisce dopo");
            Assert.AreEqual(EventoFurtivo.Finito, sequenza.Aggiorna(0f));
            Assert.IsTrue(sequenza.Finita);
            Assert.AreEqual(EventoFurtivo.Nessuno, sequenza.Aggiorna(0f));
        }

        [Test]
        public void Sequenza_SenzaTipoNonEsiste()
        {
            Assert.Throws<ArgumentException>(() => new SequenzaFurtiva(TipoAttaccoFurtivo.Nessuno, config));
        }

        // --- Pose ---

        [Test]
        public void Pose_LaVittimaFinisceProna()
        {
            Assert.IsFalse(PoseCombattimento.DellaVittimaFurtiva(0f, 0.4f).Prono);
            Assert.AreEqual(0f, PoseCombattimento.DellaVittimaFurtiva(0f, 0.4f).Inclinazione, Tolleranza, "dritta prima del colpo");
            Assert.That(PoseCombattimento.DellaVittimaFurtiva(0.7f, 0.4f).Inclinazione, Is.LessThan(0f), "si piega in avanti");
            Assert.IsTrue(PoseCombattimento.DellaVittimaFurtiva(1f, 0.4f).Prono);
            Assert.AreEqual(PoseCombattimento.PiegataFurtiva, PoseCombattimento.DellaVittimaFurtiva(1f, 0.4f).Inclinazione, Tolleranza);
        }

        [Test]
        public void Pose_LucioCaricaIlBraccioPrimaDelColpo()
        {
            const float colpo = 0.4f;
            var quasi = PoseCombattimento.DiLucioFurtivo(colpo * 0.95f, colpo);
            Assert.That(Vector3.Distance(quasi.Braccio, PoseCombattimento.Caricato),
                Is.LessThan(Vector3.Distance(quasi.Braccio, PoseCombattimento.InGuardia)), "il braccio è su");
            Assert.AreEqual(PoseCombattimento.ChinoFurtivo, quasi.Inclinazione, Tolleranza);

            var calato = PoseCombattimento.DiLucioFurtivo(colpo + 0.15f, colpo);
            Assert.That(Vector3.Distance(calato.Braccio, PoseCombattimento.Calato), Is.LessThan(0.5f), "cala di colpo");
            Vicino(PoseCombattimento.InGuardia, PoseCombattimento.DiLucioFurtivo(1f, colpo).Braccio, "e torna piano in guardia");
        }

        // --- Abbattuta sul colpo ---

        [Test]
        public void AbbattutaSubito_QualunqueSiaLaSalute()
        {
            var guardia = new CombattenteGuardia(config);
            Assert.IsTrue(guardia.AbbattiSubito());
            Assert.IsTrue(guardia.Abbattuta);
            Assert.AreEqual(0f, guardia.Salute, Tolleranza);
            Assert.IsFalse(guardia.AbbattiSubito(), "già abbattuta non fa niente");
        }

        [Test]
        public void AbbattutaSubito_AncheMentreCarica()
        {
            var guardia = new CombattenteGuardia(config);
            Assert.IsTrue(guardia.IniziaAttacco());
            Assert.IsTrue(guardia.AbbattiSubito());
            Assert.AreEqual(FaseCombattimento.Abbattuta, guardia.Fase);
            Assert.AreEqual(0f, guardia.Salute, Tolleranza);
        }

        [Test]
        public void AbbattutaSubito_AncheBarcollando()
        {
            var guardia = new CombattenteGuardia(config);
            guardia.RiceviColpo(1f, false, false);
            Assert.AreEqual(FaseCombattimento.Barcollo, guardia.Fase);
            Assert.IsTrue(guardia.AbbattiSubito());
            Assert.IsTrue(guardia.Abbattuta);
        }

        // --- Il corpo trovato da una compagna ---

        [Test]
        public void TrovaCorpo_CominciaLaRicercaAttornoAlCorpo()
        {
            var macchina = new MacchinaGuardia(guardie);
            var corpo = new Vector3(4f, 0f, 2f);
            Assert.IsTrue(macchina.TrovaCorpo(corpo));
            Assert.AreEqual(StatoGuardia.Ricerca, macchina.Stato);
            Assert.AreEqual(guardie.SogliaAllerta, macchina.Sospetto, Tolleranza);
            Assert.AreEqual(corpo, macchina.Punto);
            Assert.That(macchina.PuntiDiRicerca.Count, Is.GreaterThan(0), "i punti di ricerca stanno attorno al corpo");
        }

        [Test]
        public void TrovaCorpo_InCacciaLoIgnora()
        {
            var macchina = new MacchinaGuardia(guardie);
            macchina.Richiama(new Vector3(1f, 0f, 1f));
            Assert.IsFalse(macchina.TrovaCorpo(new Vector3(4f, 0f, 2f)));
            Assert.AreEqual(StatoGuardia.InCaccia, macchina.Stato);
        }

        // --- Le misure nuove ---

        [Test]
        public void Config_DallAltoArrivaAiTettiDellaPiazza()
        {
            Assert.AreEqual(3f, config.RaggioDallAlto, Tolleranza);
            Assert.AreEqual(10f, config.AltezzaMassimaDallAlto, Tolleranza);
            Assert.That(config.AltezzaMassimaDallAlto, Is.GreaterThan(9f), "le case della piazza sono alte 9 m");
        }

        [Test]
        public void Config_IlCorpoSiTrovaGuardandoBasso()
        {
            Assert.That(config.VisibilitaCorpo, Is.InRange(0f, 1f));
            Assert.That(config.AltezzaCorpoATerra, Is.GreaterThan(0f));
            Assert.That(config.AltezzaCorpoATerra, Is.LessThan(guardie.AltezzaOcchi), "il corpo sta a terra");
        }
    }
}
