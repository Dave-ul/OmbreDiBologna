using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Combattimento ravvicinato: le due armi di Lucio, la geometria dei colpi (in pianta, davanti e a portata) e i turni
    /// con cui le guardie attaccano una alla volta.
    /// </summary>
    public class CombattimentoTest
    {
        const float Dt = 0.05f;
        const float Tolleranza = 1e-3f;

        ConfigCombattimento config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigCombattimento>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        // --- Configurazione ---

        [Test]
        public void Config_OgniArmaSiRicaricaDopoIlRecupero()
        {
            foreach (var arma in new[] { Arma.Pugnale, Arma.Spada })
            {
                var parametri = config.Parametri(arma);
                Assert.That(parametri.Ricarica, Is.GreaterThanOrEqualTo(parametri.Anticipo + parametri.Recupero), $"{arma}");
            }
        }

        [Test]
        public void Config_LaSchivataNonEInvulnerabilePiuADiQuantoDura()
        {
            Assert.That(config.InvulnerabilitaSchivata, Is.LessThanOrEqualTo(config.DurataSchivata));
        }

        [Test]
        public void Config_LaSpadaFreddaDiPiuMaCaricaDiPiu()
        {
            Assert.That(config.Spada.Danno, Is.GreaterThan(config.Pugnale.Danno));
            Assert.That(config.Spada.Portata, Is.GreaterThan(config.Pugnale.Portata));
            Assert.That(config.Spada.Anticipo, Is.GreaterThan(config.Pugnale.Anticipo));
            Assert.That(config.Spada.FinestraParata, Is.GreaterThan(config.Pugnale.FinestraParata), "la spada para meglio");
        }

        [Test]
        public void Config_SoloIlContrattaccoDelPugnaleAbbatteUnaGuardiaSana()
        {
            Assert.That(config.Pugnale.Danno * config.Pugnale.MoltiplicatoreContrattacco, Is.GreaterThanOrEqualTo(config.SaluteGuardia));
            Assert.That(config.Spada.Danno * config.Spada.MoltiplicatoreContrattacco, Is.LessThan(config.SaluteGuardia));
        }

        [Test]
        public void Config_ParametriDellArma()
        {
            Assert.AreSame(config.Spada, config.Parametri(Arma.Spada));
            Assert.AreSame(config.Pugnale, config.Parametri(Arma.Pugnale));
        }

        // --- Imbardata ---

        [Test]
        public void Imbardata_VersoUnPuntoInDiagonale()
        {
            Assert.AreEqual(45f, Colpo.ImbardataVerso(Vector3.zero, new Vector3(1f, 0f, 1f)), Tolleranza);
            Assert.AreEqual(90f, Colpo.ImbardataVerso(Vector3.zero, new Vector3(1f, 5f, 0f)), Tolleranza, "la y non conta");
            Assert.AreEqual(0f, Colpo.ImbardataVerso(Vector3.zero, Vector3.zero), Tolleranza, "coincidono: nessuna direzione");
        }

        [Test]
        public void Imbardata_VersoSudESudEst()
        {
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, Colpo.ImbardataVerso(Vector3.zero, new Vector3(0f, 0f, -1f)))),
                Is.EqualTo(180f).Within(Tolleranza));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(45f, Colpo.ImbardataVerso(new Vector3(2f, 0f, 2f), new Vector3(3f, 0f, 3f)))),
                Is.LessThan(Tolleranza), "conta solo lo spostamento, non la posizione");
        }

        // --- Di fronte ---

        [Test]
        public void DiFronte_ArcoDavantiConBordiCompresi()
        {
            Assert.IsTrue(Colpo.DiFronte(Vector3.zero, 0f, new Vector3(0f, 0f, 1f), 90f));
            Assert.IsTrue(Colpo.DiFronte(Vector3.zero, 0f, new Vector3(1f, 0f, 1f), 90f), "sul bordo dell'arco");
            Assert.IsFalse(Colpo.DiFronte(Vector3.zero, 0f, new Vector3(1f, 0f, 0.9f), 90f));
            Assert.IsFalse(Colpo.DiFronte(Vector3.zero, 0f, new Vector3(0f, 0f, -1f), 90f));
            Assert.IsTrue(Colpo.DiFronte(Vector3.zero, 0f, Vector3.zero, 90f), "chi è addosso è davanti");
        }

        [Test]
        public void DiFronte_ConArcoGiroTondoValeTutto()
        {
            Assert.IsTrue(Colpo.DiFronte(Vector3.zero, 0f, new Vector3(0f, 0f, -1f), 360f));
        }

        [Test]
        public void DiFronte_GuardaVersoDoveEImbardata()
        {
            Assert.IsTrue(Colpo.DiFronte(Vector3.zero, 90f, new Vector3(2f, 0f, 0f), 90f));
            Assert.IsFalse(Colpo.DiFronte(Vector3.zero, 90f, new Vector3(0f, 0f, 2f), 90f));
        }

        // --- Raggiunge ---

        [Test]
        public void Raggiunge_PortataArcoEDislivello()
        {
            Assert.IsTrue(Colpo.Raggiunge(Vector3.zero, 90f, new Vector3(1.9f, 0f, 0f), 2f, 90f, 1f));
            Assert.IsFalse(Colpo.Raggiunge(Vector3.zero, 90f, new Vector3(2.1f, 0f, 0f), 2f, 90f, 1f), "fuori portata");
            Assert.IsFalse(Colpo.Raggiunge(Vector3.zero, 90f, new Vector3(-1f, 0f, 0f), 2f, 90f, 1f), "alle spalle");
            Assert.IsFalse(Colpo.Raggiunge(Vector3.zero, 90f, new Vector3(1.5f, 1.2f, 0f), 2f, 90f, 1f), "troppo sopra");
            Assert.IsTrue(Colpo.Raggiunge(Vector3.zero, 90f, new Vector3(1.5f, 0.9f, 0f), 2f, 90f, 1f));
        }

        // --- Scelta del bersaglio ---

        [Test]
        public void Bersaglio_IlPiuVicinoDentroLArco()
        {
            var bersagli = new[] { new Vector3(0f, 0f, 3f), new Vector3(1f, 0f, 1f), new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, 5f) };
            Assert.AreEqual(1, SceltaBersaglio.Scegli(Vector3.zero, 0f, bersagli, 3.5f, 120f, 1f));
        }

        [Test]
        public void Bersaglio_NessunoSeNonCiSono()
        {
            Assert.AreEqual(SceltaBersaglio.Nessuno, SceltaBersaglio.Scegli(Vector3.zero, 0f, new Vector3[0], 3.5f, 120f, 1f));
            var lontani = new[] { new Vector3(0f, 0f, 4f), new Vector3(0f, 0f, 9f) };
            Assert.AreEqual(SceltaBersaglio.Nessuno, SceltaBersaglio.Scegli(Vector3.zero, 0f, lontani, 3.5f, 120f, 1f));
        }

        [Test]
        public void Bersaglio_NessunoSeEDiUnAltraQuota()
        {
            var inAlto = new[] { new Vector3(0f, 2f, 1f) };
            Assert.AreEqual(SceltaBersaglio.Nessuno, SceltaBersaglio.Scegli(Vector3.zero, 0f, inAlto, 3.5f, 120f, 1f));
        }

        [Test]
        public void Bersaglio_AParitaDiDistanzaVinceLaMira()
        {
            var bersagli = new[] { new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f) };
            Assert.AreEqual(0, SceltaBersaglio.Scegli(Vector3.zero, 30f, bersagli, 3.5f, 240f, 1f));
        }

        // --- Pose ---

        static void Vicino(Vector3 atteso, Vector3 reale, string messaggio = "") =>
            Assert.That(Vector3.Distance(atteso, reale), Is.LessThan(Tolleranza), $"{messaggio}: atteso {atteso}, reale {reale}");

        [Test]
        public void Pose_LAnticipoVaDaInGuardiaACaricato()
        {
            Vicino(PoseCombattimento.InGuardia, PoseCombattimento.DiLucio(FaseLucio.Anticipo, 0f).Braccio, "Lucio all'inizio");
            Vicino(PoseCombattimento.Caricato, PoseCombattimento.DiLucio(FaseLucio.Anticipo, 1f).Braccio, "Lucio alla fine");
            Vicino(PoseCombattimento.InGuardia, PoseCombattimento.DellaGuardia(FaseCombattimento.Anticipo, 0f).Braccio, "guardia all'inizio");
            Vicino(PoseCombattimento.Caricato, PoseCombattimento.DellaGuardia(FaseCombattimento.Anticipo, 1f).Braccio, "guardia alla fine");
        }

        [Test]
        public void Pose_IlRecuperoRiparteDaCalato()
        {
            Vicino(PoseCombattimento.Calato, PoseCombattimento.DiLucio(FaseLucio.Recupero, 0f).Braccio);
            Vicino(PoseCombattimento.Calato, PoseCombattimento.DellaGuardia(FaseCombattimento.Recupero, 0f).Braccio);
            Vicino(PoseCombattimento.InGuardia, PoseCombattimento.DiLucio(FaseLucio.Recupero, 1f).Braccio);
        }

        [Test]
        public void Pose_ParandoIlBraccioVaVersoSinistra()
        {
            var posa = PoseCombattimento.DiLucio(FaseLucio.Parata, 0.5f);
            Assert.That(posa.Braccio.y, Is.LessThan(0f), "la parata porta il braccio a sinistra");
            Vicino(PoseCombattimento.Parando, posa.Braccio);
            Vicino(PoseCombattimento.InGuardia, PoseCombattimento.DiLucio(FaseLucio.RecuperoParata, 1f).Braccio);
        }

        [Test]
        public void Pose_IlBarcolloSiRaddrizza()
        {
            Assert.AreEqual(PoseCombattimento.InclinazioneBarcollo, PoseCombattimento.DiLucio(FaseLucio.Barcollo, 0f).Inclinazione, Tolleranza);
            Assert.AreEqual(0f, PoseCombattimento.DiLucio(FaseLucio.Barcollo, 1f).Inclinazione, Tolleranza);
            Assert.AreEqual(PoseCombattimento.InclinazioneBarcollo,
                PoseCombattimento.DellaGuardia(FaseCombattimento.Barcollo, 0f).Inclinazione, Tolleranza);
        }

        [Test]
        public void Pose_LaGuardiaSbilanciataSiPiega()
        {
            var posa = PoseCombattimento.DellaGuardia(FaseCombattimento.Sbilanciata, 0f);
            Assert.AreEqual(PoseCombattimento.InclinazioneSbilanciata, posa.Inclinazione, Tolleranza);
            Vicino(PoseCombattimento.Sbilanciato, posa.Braccio);
            Assert.AreEqual(0f, PoseCombattimento.DellaGuardia(FaseCombattimento.Sbilanciata, 1f).Inclinazione, Tolleranza);
        }

        [Test]
        public void Pose_LAbbattutaStaSdraiata()
        {
            Assert.IsTrue(PoseCombattimento.DellaGuardia(FaseCombattimento.Abbattuta, 0.5f).Sdraiato);
            Assert.IsFalse(PoseCombattimento.DellaGuardia(FaseCombattimento.Attesa, 0.5f).Sdraiato);
            Assert.IsFalse(PoseCombattimento.DiLucio(FaseLucio.Pronto, 0.5f).Sdraiato);
        }

        [Test]
        public void Pose_IlProgressoFuoriDalPercorsoVieneLimitato()
        {
            Vicino(PoseCombattimento.Caricato, PoseCombattimento.DiLucio(FaseLucio.Anticipo, 5f).Braccio, "oltre 1");
            Vicino(PoseCombattimento.InGuardia, PoseCombattimento.DiLucio(FaseLucio.Anticipo, -3f).Braccio, "sotto 0");
            Assert.AreEqual(0f, PoseCombattimento.DellaGuardia(FaseCombattimento.Sbilanciata, 7f).Inclinazione, Tolleranza);
        }

        // --- Turni ---

        static CandidatoTurno Candidato(int id, float distanza, bool pronta = true, bool attacca = false) => new()
        {
            Id = id, Distanza = distanza, Pronta = pronta, Attacca = attacca,
        };

        /// <summary>Le tre guardie di prova: a distanza 3, 2 e 4.</summary>
        static CandidatoTurno[] Tre(bool pronta = true, bool attacca = false) => new[]
        {
            Candidato(1, 3f, pronta, attacca), Candidato(2, 2f, pronta, attacca), Candidato(3, 4f, pronta, attacca),
        };

        void Avanza(TurniAttacco turni, CandidatoTurno[] candidati, float secondi)
        {
            var passi = Mathf.CeilToInt(secondi / Dt);
            for (var i = 0; i < passi; i++) turni.Aggiorna(candidati, Dt);
        }

        /// <summary>Aspetta la pausa tra un turno e l'altro, con un fotogramma di margine.</summary>
        void AspettaLaPausa(TurniAttacco turni, CandidatoTurno[] candidati) =>
            Avanza(turni, candidati, config.PausaTraTurni + 2f * Dt);

        [Test]
        public void Turni_IlPrimoTurnoVaAllaGuardiaPiuVicina()
        {
            var turni = new TurniAttacco(config);
            Assert.AreEqual(TurniAttacco.Nessuno, turni.DiTurno);
            Assert.AreEqual(2, turni.Aggiorna(Tre(), Dt));
            Assert.AreEqual(1, turni.TurniDati);
        }

        [Test]
        public void Turni_ChiAttaccaTieneIlTurnoOltreLaDurataMassima()
        {
            var turni = new TurniAttacco(config);
            turni.Aggiorna(Tre(), Dt);
            Assert.AreEqual(2, turni.DiTurno);
            Avanza(turni, Tre(attacca: true), config.DurataMassimaTurno + 1f);
            Assert.AreEqual(2, turni.DiTurno, "finché carica e recupera il turno è suo");
            turni.Aggiorna(Tre(), Dt);
            Assert.AreEqual(TurniAttacco.Nessuno, turni.DiTurno, "finito l'attacco lo lascia");
            Assert.AreEqual(config.PausaTraTurni, turni.Pausa, Tolleranza);
            Assert.AreEqual(0f, turni.TempoNelTurno, Tolleranza);
        }

        [Test]
        public void Turni_DuranteLaPausaNessunoPrendeIlTurno()
        {
            var turni = new TurniAttacco(config);
            turni.Aggiorna(Tre(), Dt);
            turni.Fine(2);
            Avanza(turni, Tre(), config.PausaTraTurni * 0.5f);
            Assert.AreEqual(TurniAttacco.Nessuno, turni.DiTurno);
            Assert.AreEqual(1, turni.TurniDati);
        }

        [Test]
        public void Turni_SenzaAttaccareIlTurnoPassaDopoLaDurataMassima()
        {
            var turni = new TurniAttacco(config);
            turni.Aggiorna(Tre(), Dt);
            Assert.AreEqual(2, turni.DiTurno);
            Avanza(turni, Tre(), config.DurataMassimaTurno + Dt);
            Assert.AreEqual(TurniAttacco.Nessuno, turni.DiTurno, "chi aspetta troppo lascia il turno");
            AspettaLaPausa(turni, Tre());
            Assert.AreEqual(1, turni.DiTurno, "tocca a chi non l'ha mai avuto, la più vicina");
        }

        [Test]
        public void Turni_GiraTraChiNonHaLAvutoDaPiuTempo()
        {
            var turni = new TurniAttacco(config);
            Assert.AreEqual(2, turni.Aggiorna(Tre(), Dt));
            turni.Fine(2);
            AspettaLaPausa(turni, Tre());
            Assert.AreEqual(1, turni.DiTurno, "mai avuto, e più vicina di 3");
            turni.Fine(1);
            AspettaLaPausa(turni, Tre());
            Assert.AreEqual(3, turni.DiTurno, "l'unica che non l'ha mai avuto, anche se 2 è più vicina");
            turni.Fine(3);
            AspettaLaPausa(turni, Tre());
            Assert.AreEqual(2, turni.DiTurno, "torna a 2, ferma da più tempo");
            Assert.AreEqual(4, turni.TurniDati);
        }

        [Test]
        public void Turni_LasciaSeLaGuardiaSparisce()
        {
            var turni = new TurniAttacco(config);
            turni.Aggiorna(Tre(), Dt);
            var restano = new[] { Candidato(1, 3f), Candidato(3, 4f) };
            Assert.AreEqual(TurniAttacco.Nessuno, turni.Aggiorna(restano, Dt));
            Assert.AreEqual(config.PausaTraTurni, turni.Pausa, Tolleranza);
        }

        [Test]
        public void Turni_LasciaSeNonEPiuPronta()
        {
            var turni = new TurniAttacco(config);
            turni.Aggiorna(Tre(), Dt);
            Assert.AreEqual(TurniAttacco.Nessuno, turni.Aggiorna(Tre(pronta: false), Dt));
        }

        [Test]
        public void Turni_LasciaSeDopoAverAttaccatoVieneSbilanciata()
        {
            var turni = new TurniAttacco(config);
            turni.Aggiorna(Tre(attacca: true), Dt);
            Assert.AreEqual(2, turni.DiTurno);
            Avanza(turni, Tre(attacca: true), 1f);
            Assert.AreEqual(TurniAttacco.Nessuno, turni.Aggiorna(Tre(pronta: false), Dt),
                "parata riuscita: il suo attacco è finito comunque sia finito");
        }

        [Test]
        public void Turni_NessunTurnoSeNessunaEPronta()
        {
            var turni = new TurniAttacco(config);
            Assert.AreEqual(TurniAttacco.Nessuno, turni.Aggiorna(Tre(pronta: false), Dt));
            Assert.AreEqual(0, turni.TurniDati);
        }

        [Test]
        public void Turni_FineToglieIlTurnoSoloAChiLoHa()
        {
            var turni = new TurniAttacco(config);
            turni.Aggiorna(Tre(), Dt);
            turni.Fine(1);
            Assert.AreEqual(2, turni.DiTurno, "Fine di un'altra guardia non cambia niente");
            turni.Fine(2);
            Assert.AreEqual(TurniAttacco.Nessuno, turni.DiTurno);
        }
    }
}
