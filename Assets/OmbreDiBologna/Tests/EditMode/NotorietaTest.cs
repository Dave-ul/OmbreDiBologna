using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Fuga e notorietà: i reati visti alzano la notorietà a livelli, il livello dice quante guardie lo cercano, bandi strappati e
    /// cantastorie pagati la abbassano; la caccia comune si chiude dopo tanti secondi fuori vista e le guardie tornano tranquille.
    /// </summary>
    public class NotorietaTest
    {
        const float Tolleranza = 1e-3f;
        const float Dt = 0.05f;
        static readonly Vector3 Lucio = new(4f, 0f, 6f);

        ConfigNotorieta config;
        ConfigGuardie guardie;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigNotorieta>();
            guardie = ScriptableObject.CreateInstance<ConfigGuardie>();
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(guardie);
        }

        static void Vicino(Vector3 atteso, Vector3 reale, string messaggio = "") =>
            Assert.That(Vector3.Distance(atteso, reale), Is.LessThan(Tolleranza), $"{messaggio}: atteso {atteso}, reale {reale}");

        // --- Notorietà ---

        [Test]
        public void Notorieta_ImpostaPunti_RestaDentroILimiti()
        {
            var notorieta = new Notorieta(config);
            notorieta.ImpostaPunti(60f);
            Assert.AreEqual(60f, notorieta.Punti, Tolleranza);
            notorieta.ImpostaPunti(-10f);
            Assert.AreEqual(0f, notorieta.Punti, Tolleranza);
            notorieta.ImpostaPunti(config.Massimo + 100f);
            Assert.AreEqual(config.Massimo, notorieta.Punti, Tolleranza);
        }

        [Test]
        public void Notorieta_ParteSconosciuto()
        {
            var notorieta = new Notorieta(config);
            Assert.AreEqual(0f, notorieta.Punti);
            Assert.AreEqual(0, notorieta.Livello);
            Assert.AreEqual(0, notorieta.BandiDaAffiggere);
        }

        [Test]
        public void Notorieta_OgniReatoAggiungeISuoiPunti()
        {
            var notorieta = new Notorieta(config);
            notorieta.Commetti(Reato.Avvistato);
            Assert.AreEqual(config.Punti(Reato.Avvistato), notorieta.Punti, Tolleranza);
            notorieta.Commetti(Reato.Lancio);
            Assert.AreEqual(config.Punti(Reato.Avvistato) + config.Punti(Reato.Lancio), notorieta.Punti, Tolleranza);
            Assert.That(config.Punti(Reato.Uccisione), Is.GreaterThan(config.Punti(Reato.Aggressione)), "uccidere conta più che aggredire");
        }

        [Test]
        public void Notorieta_IlLivelloSaleAlleSoglie()
        {
            Assert.AreEqual(0, new Notorieta(config, config.Soglie[0] - 0.1f).Livello);
            Assert.AreEqual(1, new Notorieta(config, config.Soglie[0]).Livello);
            Assert.AreEqual(2, new Notorieta(config, config.Soglie[1]).Livello);
            Assert.AreEqual(3, new Notorieta(config, config.Soglie[2]).Livello);
            Assert.AreEqual(config.Soglie.Length, Notorieta.LivelloMassimo(config));
        }

        [Test]
        public void Notorieta_NonSuperaIlMassimo()
        {
            var notorieta = new Notorieta(config, config.Massimo - 1f);
            notorieta.Commetti(Reato.Uccisione);
            Assert.AreEqual(config.Massimo, notorieta.Punti, Tolleranza);
            Assert.AreEqual(config.Massimo, new Notorieta(config, config.Massimo * 2f).Punti, Tolleranza);
        }

        [Test]
        public void Bando_StrappatoSenzaTestimoniAbbassaLaNotorieta()
        {
            var notorieta = new Notorieta(config, 30f);
            Assert.IsTrue(notorieta.StrappaBando(false));
            Assert.AreEqual(30f - config.RiduzioneBando, notorieta.Punti, Tolleranza);
            var poca = new Notorieta(config, 4f);
            poca.StrappaBando(false);
            Assert.AreEqual(0f, poca.Punti, "non va sotto zero");
        }

        [Test]
        public void Bando_StrappatoDavantiAUnaGuardiaEUnReato()
        {
            var notorieta = new Notorieta(config, 30f);
            Assert.IsFalse(notorieta.StrappaBando(true));
            Assert.AreEqual(30f + config.Punti(Reato.StrappoBando), notorieta.Punti, Tolleranza);
        }

        [Test]
        public void Bando_SeNeAffiggeUnoPerOgniStrappoCheServe()
        {
            Assert.AreEqual(1, new Notorieta(config, config.RiduzioneBando).BandiDaAffiggere);
            Assert.AreEqual(2, new Notorieta(config, config.RiduzioneBando + 1f).BandiDaAffiggere);
            var notorieta = new Notorieta(config, config.RiduzioneBando * 3f - 2f);
            Assert.AreEqual(3, notorieta.BandiDaAffiggere);
            for (var i = 0; i < 3; i++) notorieta.StrappaBando(false);
            Assert.AreEqual(0f, notorieta.Punti, "strappati tutti i bandi la notorietà torna a zero");
            Assert.AreEqual(0, notorieta.BandiDaAffiggere);
        }

        [Test]
        public void Cantastorie_PagatoAbbassaLaNotorietaESpendeISoldi()
        {
            var notorieta = new Notorieta(config, 60f);
            var borsa = new Borsa(config.SoldiIniziali);
            Assert.IsTrue(notorieta.PagaCantastorie(borsa));
            Assert.AreEqual(60f - config.RiduzioneCantastorie, notorieta.Punti, Tolleranza);
            Assert.AreEqual(config.SoldiIniziali - config.CostoCantastorie, borsa.Soldi);
        }

        [Test]
        public void Cantastorie_SenzaSoldiNonCanta()
        {
            var notorieta = new Notorieta(config, 60f);
            var borsa = new Borsa(config.CostoCantastorie - 1);
            Assert.IsFalse(notorieta.PagaCantastorie(borsa));
            Assert.AreEqual(60f, notorieta.Punti, Tolleranza);
            Assert.AreEqual(config.CostoCantastorie - 1, borsa.Soldi);
        }

        [Test]
        public void Cantastorie_ChiNonENotoNonPaga()
        {
            var borsa = new Borsa(config.SoldiIniziali);
            Assert.IsFalse(new Notorieta(config).PagaCantastorie(borsa));
            Assert.AreEqual(config.SoldiIniziali, borsa.Soldi);
        }

        [Test]
        public void Cantastorie_IlCantoDiBiceAbbassaLaNotorietaSenzaSoldi()
        {
            // Bice canta le lettere in piazza: come un cantastorie pagato, ma la borsa non si tocca.
            var notorieta = new Notorieta(config, 60f);

            Assert.IsTrue(notorieta.CantoDiBice());
            Assert.AreEqual(60f - config.RiduzioneCantastorie, notorieta.Punti, Tolleranza);
        }

        [Test]
        public void Cantastorie_IlCantoDiBiceNonVaSottoZero()
        {
            Assert.IsFalse(new Notorieta(config).CantoDiBice(), "chi non è noto non canta");

            var notorieta = new Notorieta(config, 4f);
            Assert.IsTrue(notorieta.CantoDiBice());
            Assert.AreEqual(0f, notorieta.Punti, Tolleranza, "non va sotto zero");
            Assert.IsFalse(notorieta.CantoDiBice(), "a zero non fa più nulla");
        }

        [Test]
        public void Testimoni_VistoSoloDaUnaGuardiaCheLoVedeAbbastanza()
        {
            Assert.IsFalse(Notorieta.Visto(new float[0], config.VisibilitaTestimone));
            Assert.IsFalse(Notorieta.Visto(new[] { 0f, config.VisibilitaTestimone * 0.5f }, config.VisibilitaTestimone));
            Assert.IsTrue(Notorieta.Visto(new[] { 0f, config.VisibilitaTestimone }, config.VisibilitaTestimone));
        }

        // --- Borsa ---

        [Test]
        public void Borsa_SpendeSoloQuelloCheHa()
        {
            var borsa = new Borsa(10);
            Assert.IsFalse(borsa.Spendi(11));
            Assert.AreEqual(10, borsa.Soldi);
            Assert.IsTrue(borsa.Spendi(4));
            Assert.AreEqual(6, borsa.Soldi);
            borsa.Aggiungi(5);
            Assert.AreEqual(11, borsa.Soldi);
            Assert.IsFalse(borsa.Spendi(-1), "una spesa negativa non regala soldi");
            Assert.AreEqual(11, borsa.Soldi);
        }

        // --- Caccia comune ---

        static SituazioneCaccia Situazione(bool inCaccia, bool vede, bool coinvolta = true) => new()
        {
            QualcunaInCaccia = inCaccia, QualcunaCoinvolta = coinvolta || inCaccia, QualcunaLoVede = vede, PosizioneLucio = Lucio,
        };

        static EsitoCaccia Per(CacciaComune caccia, float secondi, SituazioneCaccia situazione)
        {
            var ultimo = EsitoCaccia.Niente;
            for (var t = 0f; t < secondi - Dt * 0.5f; t += Dt)
            {
                var esito = caccia.Aggiorna(situazione, Dt);
                if (esito != EsitoCaccia.Niente) ultimo = esito;
            }
            return ultimo;
        }

        [Test]
        public void Caccia_CominciaQuandoUnaGuardiaEInCaccia()
        {
            var caccia = new CacciaComune(config);
            Assert.AreEqual(EsitoCaccia.Niente, caccia.Aggiorna(Situazione(false, false, false), Dt));
            Assert.IsFalse(caccia.InCorso);
            Assert.AreEqual(EsitoCaccia.Iniziata, caccia.Aggiorna(Situazione(true, true), Dt));
            Assert.IsTrue(caccia.InCorso);
            Vicino(Lucio, caccia.UltimoAvvistamento, "segna dove l'hanno visto");
            Assert.AreEqual(EsitoCaccia.Niente, caccia.Aggiorna(Situazione(true, true), Dt), "una caccia comincia una volta sola");
            Assert.AreEqual(1, caccia.Cacce);
        }

        [Test]
        public void Caccia_FuoriVistaPerIlTempoDiFugaSiChiude()
        {
            var caccia = new CacciaComune(config);
            caccia.Aggiorna(Situazione(true, true), Dt);
            // Senza vederlo le guardie passano alla ricerca: coinvolte, non più in caccia.
            Assert.AreEqual(EsitoCaccia.Niente, Per(caccia, config.TempoFuga - 0.5f, Situazione(false, false)));
            Assert.IsTrue(caccia.InCorso, "poco prima del tempo di fuga lo cercano ancora");
            Assert.AreEqual(EsitoCaccia.Chiusa, Per(caccia, 1f, Situazione(false, false)));
            Assert.IsFalse(caccia.InCorso);
            Assert.AreEqual(1, caccia.FugheRiuscite);
        }

        [Test]
        public void Caccia_VederloDiNuovoRifaIlConto()
        {
            var caccia = new CacciaComune(config);
            caccia.Aggiorna(Situazione(true, true), Dt);
            Per(caccia, config.TempoFuga - 1f, Situazione(true, false));
            caccia.Aggiorna(Situazione(true, true), Dt);
            Assert.AreEqual(0f, caccia.FuoriVista, Tolleranza);
            Assert.AreEqual(EsitoCaccia.Niente, Per(caccia, config.TempoFuga - 1f, Situazione(true, false)));
            Assert.IsTrue(caccia.InCorso);
        }

        [Test]
        public void Caccia_SiChiudeSeNessunaGuardiaLoCercaPiu()
        {
            var caccia = new CacciaComune(config);
            caccia.Aggiorna(Situazione(true, true), Dt);
            Assert.AreEqual(EsitoCaccia.Chiusa, caccia.Aggiorna(Situazione(false, false, false), Dt));
            Assert.IsFalse(caccia.InCorso);
        }

        [Test]
        public void Caccia_UnaNuovaCacciaDopoLaFuga()
        {
            var caccia = new CacciaComune(config);
            caccia.Aggiorna(Situazione(true, true), Dt);
            Per(caccia, config.TempoFuga + Dt, Situazione(false, false));
            Assert.AreEqual(EsitoCaccia.Iniziata, caccia.Aggiorna(Situazione(true, true), Dt));
            Assert.AreEqual(2, caccia.Cacce);
        }

        // --- Rinforzi ---

        [Test]
        public void Rinforzi_PiuNotoPiuGuardieLoCercano()
        {
            for (var livello = 0; livello <= Notorieta.LivelloMassimo(config); livello++)
                Assert.AreEqual(1 + config.RinforziPerLivello[livello], Rinforzi.Volute(config, livello));
            Assert.That(Rinforzi.Volute(config, 3), Is.GreaterThan(Rinforzi.Volute(config, 0)));
            Assert.AreEqual(Rinforzi.Volute(config, config.RinforziPerLivello.Length - 1), Rinforzi.Volute(config, 99), "oltre l'ultimo vale l'ultimo");
        }

        [Test]
        public void Rinforzi_ChiamaLePiuViciniTraQuelleLibere()
        {
            var posizioni = new[] { new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(3f, 0f, 0f), new Vector3(6f, 0f, 0f) };
            var coinvolte = new[] { true, false, false, false };
            var chiamate = Rinforzi.Scegli(posizioni, coinvolte, Vector3.zero, 3, 60f);
            CollectionAssert.AreEqual(new[] { 2, 3 }, chiamate, "una cerca già: ne mancano due, le più vicine");
        }

        [Test]
        public void Rinforzi_NonChiamaChiEFuoriDalRaggio()
        {
            var posizioni = new[] { Vector3.zero, new Vector3(0f, 0f, 70f), new Vector3(0f, 30f, 5f) };
            var chiamate = Rinforzi.Scegli(posizioni, new[] { true, false, false }, Vector3.zero, 3, 60f);
            CollectionAssert.AreEqual(new[] { 2 }, chiamate, "la distanza si misura in pianta");
        }

        [Test]
        public void Rinforzi_NessunoSeSonoGiaAbbastanza()
        {
            var posizioni = new[] { Vector3.zero, Vector3.one };
            Assert.IsEmpty(Rinforzi.Scegli(posizioni, new[] { true, true }, Vector3.zero, 2, 60f));
            Assert.IsEmpty(Rinforzi.Scegli(posizioni, new[] { true, false }, Vector3.zero, 1, 60f));
        }

        // --- Bandi affissi ---

        [Test]
        public void Affissione_AggiungeIBandiStrappatiDaPiuTempo()
        {
            var affissi = new[] { false, false, false, false };
            var strappati = new[] { 5f, float.NegativeInfinity, 2f, float.NegativeInfinity };
            CollectionAssert.AreEqual(new[] { false, true, true, true }, AffissioneBandi.Scegli(affissi, strappati, 3),
                "prima quelli mai strappati, poi il più vecchio");
        }

        [Test]
        public void Affissione_TogliePrimaGliUltimi()
        {
            var affissi = new[] { true, true, false, true };
            var strappati = new[] { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
            CollectionAssert.AreEqual(new[] { true, true, false, false }, AffissioneBandi.Scegli(affissi, strappati, 2));
            CollectionAssert.AreEqual(affissi, AffissioneBandi.Scegli(affissi, strappati, 3), "se sono già giusti non cambia niente");
            CollectionAssert.AreEqual(new[] { true, true, true, true }, AffissioneBandi.Scegli(affissi, strappati, 9), "non più di quanti ce ne sono");
        }

        // --- Interazioni ---

        [Test]
        public void Interazione_SceglieLaPiuVicinaTraLeRaggiungibili()
        {
            Assert.AreEqual(2, SceltaInterazione.PiuVicina(new List<float> { 1.2f, -1f, 0.4f, 0.9f }));
            Assert.AreEqual(-1, SceltaInterazione.PiuVicina(new List<float> { -1f, float.NaN }));
            Assert.AreEqual(-1, SceltaInterazione.PiuVicina(new List<float>()));
        }

        // --- Guardie richiamate e calmate ---

        [Test]
        public void Guardia_RichiamataVaACacciarlo()
        {
            var guardia = new MacchinaGuardia(guardie, 3);
            guardia.Richiama(Lucio);
            Assert.AreEqual(StatoGuardia.InCaccia, guardia.Stato);
            Vicino(Lucio, guardia.Punto, "corre dove l'hanno visto");
            guardia.Aggiorna(new PercezioneGuardia(), Dt);
            Assert.AreEqual(AzioneGuardia.Insegui, guardia.Azione);
        }

        [Test]
        public void Guardia_FinCheICompagniLoVedonoNonPerdeLaCaccia()
        {
            var guardia = new MacchinaGuardia(guardie, 3);
            guardia.Richiama(Lucio);
            for (var t = 0f; t < guardie.TempoPerditaVista * 2f; t += Dt)
            {
                guardia.Aggiorna(new PercezioneGuardia(), Dt);
                guardia.Richiama(Lucio + Vector3.right * t);
            }
            Assert.AreEqual(StatoGuardia.InCaccia, guardia.Stato);
            for (var t = 0f; t < guardie.TempoPerditaVista + Dt; t += Dt) guardia.Aggiorna(new PercezioneGuardia(), Dt);
            Assert.AreEqual(StatoGuardia.Ricerca, guardia.Stato, "senza più notizie comincia a cercarlo");
        }

        [Test]
        public void Guardia_CalmataTornaInRonda()
        {
            var guardia = new MacchinaGuardia(guardie, 3);
            guardia.Richiama(Lucio);
            guardia.Calma();
            Assert.AreEqual(StatoGuardia.Tranquilla, guardia.Stato);
            Assert.AreEqual(0f, guardia.Sospetto);
            Assert.IsFalse(guardia.HaPunto);
            guardia.Aggiorna(new PercezioneGuardia(), Dt);
            Assert.AreEqual(AzioneGuardia.Ronda, guardia.Azione);
        }
    }
}
