using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Distrazioni: la guardia che sente un sasso, delle monete o dei panni caduti diventa sospettosa e va a controllare, ma in caccia
    /// non abbocca; il volo dei lanci, la scorta di sassi e monete, i popolani che accorrono alle monete e le corde dei panni stesi.
    /// </summary>
    public class DistrazioniTest
    {
        const float Tolleranza = 1e-3f;
        const float Dt = 0.05f;
        static readonly Vector3 Lucio = new(3f, 0f, 8f);
        static readonly Vector3 Sasso = new(-6f, 0f, 2f);

        ConfigGuardie guardie;
        ConfigDistrazioni config;
        MacchinaGuardia guardia;

        [SetUp]
        public void Prepara()
        {
            guardie = ScriptableObject.CreateInstance<ConfigGuardie>();
            config = ScriptableObject.CreateInstance<ConfigDistrazioni>();
            guardia = new MacchinaGuardia(guardie, 5);
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(guardie);
            Object.DestroyImmediate(config);
        }

        static void Vicino(Vector3 atteso, Vector3 reale, string messaggio = "") =>
            Assert.That(Vector3.Distance(atteso, reale), Is.LessThan(Tolleranza), $"{messaggio}: atteso {atteso}, reale {reale}");

        static PercezioneGuardia Distrazione(Vector3 dove) => new() { Sentito = true, PuntoRumore = dove, Distrazione = true };
        static PercezioneGuardia Niente(bool alPunto = false) => new() { AlPunto = alPunto };

        void Per(float secondi, PercezioneGuardia percezione)
        {
            for (var t = 0f; t < secondi - Dt * 0.5f; t += Dt) guardia.Aggiorna(percezione, Dt);
        }

        // --- Guardie ---

        [Test]
        public void Guardia_LaDistrazioneLaFaSospettosaEPoiVaAControllare()
        {
            guardia.Aggiorna(Distrazione(Sasso), Dt);
            Assert.AreEqual(StatoGuardia.Sospettosa, guardia.Stato);
            Assert.AreEqual(AzioneGuardia.Guarda, guardia.Azione, "prima si ferma a guardare");
            Vicino(Sasso, guardia.Punto, "guarda verso il sasso");
            Per(guardie.PausaSospetto + Dt, Niente());
            Assert.AreEqual(AzioneGuardia.Controlla, guardia.Azione);
            Vicino(Sasso, guardia.Punto, "va dove è caduto il sasso");
        }

        [Test]
        public void Guardia_TanteDistrazioniNonLaMettonoInAllerta()
        {
            Per(3f, Distrazione(Sasso));
            Assert.AreEqual(StatoGuardia.Sospettosa, guardia.Stato);
            Assert.Less(guardia.Sospetto, guardie.SogliaAllerta);
        }

        [Test]
        public void Guardia_ControllatoIlPuntoTornaTranquilla()
        {
            guardia.Aggiorna(Distrazione(Sasso), Dt);
            Per(guardie.SospettoDaDistrazione / guardie.CaloSospetto + 1f, Niente(alPunto: true));
            Assert.AreEqual(StatoGuardia.Tranquilla, guardia.Stato);
            Assert.AreEqual(AzioneGuardia.Ronda, guardia.Azione);
        }

        [Test]
        public void Guardia_InCacciaNonAbbocca()
        {
            Per(1f, new PercezioneGuardia { Visibilita = 1f, PosizioneBersaglio = Lucio });
            Assert.AreEqual(StatoGuardia.InCaccia, guardia.Stato);
            guardia.Aggiorna(Distrazione(Sasso), Dt);
            Vicino(Lucio, guardia.Punto, "insegue ancora l'ultimo punto dove l'ha visto");
        }

        [Test]
        public void Guardia_InRicercaVaAControllareLaDistrazione()
        {
            Per(1f, new PercezioneGuardia { Visibilita = 1f, PosizioneBersaglio = Lucio });
            Per(guardie.TempoPerditaVista + 0.1f, Niente());
            Assert.AreEqual(StatoGuardia.Ricerca, guardia.Stato);
            guardia.Aggiorna(Distrazione(Sasso), Dt);
            Vicino(Sasso, guardia.Punto);
        }

        [Test]
        public void Config_LaDistrazioneStaTraSospettosaEAllerta()
        {
            Assert.GreaterOrEqual(guardie.SospettoDaDistrazione, guardie.SogliaSospettosa);
            Assert.Less(guardie.SospettoDaDistrazione, guardie.SogliaAllerta);
        }

        // --- Lanci ---

        [Test]
        public void Lancio_PartVersoDoveGuardaLaTelecameraConLAlzo()
        {
            var velocita = VoloLancio.VelocitaIniziale(90f, config.BeccheggioNeutro, config.Sasso, config);
            Assert.AreEqual(config.Sasso.Velocita, velocita.magnitude, Tolleranza);
            var alzo = Mathf.Asin(velocita.y / velocita.magnitude) * Mathf.Rad2Deg;
            Assert.AreEqual(config.Sasso.Alzo, alzo, Tolleranza);
            Assert.Greater(velocita.x, 0f, "imbardata 90 è verso +X");
            Assert.AreEqual(0f, velocita.z, Tolleranza);
        }

        [Test]
        public void Lancio_TelecameraBassaAlzaIlTiroMaNelLimite()
        {
            var basso = VoloLancio.VelocitaIniziale(0f, config.BeccheggioNeutro - 10f, config.Sasso, config);
            var alzo = Mathf.Asin(basso.y / basso.magnitude) * Mathf.Rad2Deg;
            Assert.AreEqual(config.Sasso.Alzo + 10f, alzo, Tolleranza);
            var bassissimo = VoloLancio.VelocitaIniziale(0f, -90f, config.Sasso, config);
            Assert.AreEqual(config.AlzoMassimo, Mathf.Asin(bassissimo.y / bassissimo.magnitude) * Mathf.Rad2Deg, Tolleranza);
            var altissimo = VoloLancio.VelocitaIniziale(0f, 90f, config.Sasso, config);
            Assert.AreEqual(config.AlzoMinimo, Mathf.Asin(altissimo.y / altissimo.magnitude) * Mathf.Rad2Deg, Tolleranza);
        }

        [Test]
        public void Lancio_VolaInParabola()
        {
            var partenza = new Vector3(1f, 1.5f, 2f);
            var velocita = new Vector3(0f, 5f, 8f);
            var volo = new VoloLancio(partenza, velocita, config.Gravita);
            for (var i = 0; i < 30; i++) volo.Avanza(0.02f);
            var t = 0.6f;
            Vicino(partenza + velocita * t + Vector3.down * (0.5f * config.Gravita * t * t), volo.Posizione, "posizione dopo 0,6 s");
            Assert.AreEqual(velocita.y - config.Gravita * t, volo.Velocita.y, Tolleranza);
        }

        [Test]
        public void Lancio_ControUnMuroRimbalzaSmorzatoEStaccato()
        {
            var volo = new VoloLancio(Vector3.zero, new Vector3(8f, 2f, 0f), config.Gravita);
            var punto = new Vector3(3f, 1f, 0f);
            volo.Rimbalza(punto, Vector3.left, config.SmorzamentoRimbalzo);
            Vicino(new Vector3(-8f, 2f, 0f) * config.SmorzamentoRimbalzo, volo.Velocita, "velocità riflessa e smorzata");
            Assert.Less(volo.Posizione.x, punto.x, "staccato dal muro, dalla parte da cui arrivava");
        }

        [Test]
        public void Lancio_SAppoggiaSoloSuUnPianoPocoInclinato()
        {
            Assert.IsTrue(VoloLancio.Appoggia(Vector3.up, config));
            Assert.IsTrue(VoloLancio.Appoggia(Quaternion.Euler(30f, 0f, 0f) * Vector3.up, config), "una falda di tetto");
            Assert.IsFalse(VoloLancio.Appoggia(Vector3.left, config), "un muro");
        }

        [Test]
        public void Lancio_LaGittataDelSassoBastaPerUnaPiazza()
        {
            // A terra pari: v² sin(2θ) / g.
            var gittata = config.Sasso.Velocita * config.Sasso.Velocita * Mathf.Sin(2f * config.Sasso.Alzo * Mathf.Deg2Rad) / config.Gravita;
            Assert.That(gittata, Is.InRange(12f, 25f));
            var monete = config.Monete.Velocita * config.Monete.Velocita * Mathf.Sin(2f * config.Monete.Alzo * Mathf.Deg2Rad) / config.Gravita;
            Assert.Less(monete, gittata, "le monete si gettano più vicino");
        }

        // --- Scorta ---

        [Test]
        public void Scorta_PartePienaECalaAOgniLancio()
        {
            var scorta = new ScortaDistrazioni(config);
            Assert.AreEqual(config.SassiIniziali, scorta.Sassi);
            Assert.AreEqual(config.ManciateIniziali, scorta.Manciate);
            Assert.IsTrue(scorta.Usa(TipoLancio.Sasso, 0f));
            Assert.AreEqual(config.SassiIniziali - 1, scorta.Sassi);
            Assert.AreEqual(config.ManciateIniziali, scorta.Manciate);
        }

        [Test]
        public void Scorta_TraDueLanciCiVuoleUnPo()
        {
            var scorta = new ScortaDistrazioni(config);
            Assert.IsTrue(scorta.Usa(TipoLancio.Sasso, 10f));
            Assert.IsFalse(scorta.Usa(TipoLancio.Monete, 10f + config.IntervalloLanci * 0.5f));
            Assert.IsTrue(scorta.Usa(TipoLancio.Monete, 10f + config.IntervalloLanci));
        }

        [Test]
        public void Scorta_FinitiISassiNonSiLancia()
        {
            var scorta = new ScortaDistrazioni(config);
            var ora = 0f;
            for (var i = 0; i < config.SassiIniziali; i++, ora += config.IntervalloLanci) Assert.IsTrue(scorta.Usa(TipoLancio.Sasso, ora));
            Assert.IsFalse(scorta.Usa(TipoLancio.Sasso, ora));
            Assert.AreEqual(0, scorta.Sassi);
        }

        // --- Monete ---

        [Test]
        public void Monete_AccorronoIPiuViciniEntroIlRaggio()
        {
            var monete = Vector3.zero;
            var posizioni = new[]
            {
                new Vector3(config.RaggioRichiamo + 1f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(0f, 0f, -5f), new Vector3(1f, 0f, 1f),
            };
            var scelti = RichiamoMonete.Scegli(posizioni, monete, config);
            CollectionAssert.AreEqual(new[] { 3, 1, 2 }, scelti, "dal più vicino, senza chi è troppo lontano");
        }

        [Test]
        public void Monete_NonAccorronoPiuDelMassimo()
        {
            var posizioni = Enumerable.Range(0, config.MassimoRichiamati + 4).Select(i => new Vector3(i * 0.5f, 0f, 0f)).ToArray();
            Assert.AreEqual(config.MassimoRichiamati, RichiamoMonete.Scegli(posizioni, Vector3.zero, config).Length);
        }

        [Test]
        public void Monete_NonContaChiStaAUnAltraQuota()
        {
            var posizioni = new[] { new Vector3(1f, config.DislivelloRichiamo + 1f, 0f) };
            Assert.IsEmpty(RichiamoMonete.Scegli(posizioni, Vector3.zero, config));
        }

        [Test]
        public void Monete_ChiAccorreStaInCerchioAttornoAlleMonete()
        {
            var monete = new Vector3(4f, 0f, -2f);
            var posti = Enumerable.Range(0, 4).Select(i => RichiamoMonete.Posto(i, 4, monete, config)).ToArray();
            foreach (var posto in posti)
                Assert.AreEqual(config.RaggioRaccolta, Vector3.Distance(monete, posto), Tolleranza);
            Assert.AreEqual(4, posti.Distinct().Count());
        }

        [Test]
        public void Raccolta_ArrivaRaccoglieEPoiTorna()
        {
            var raccolta = new RaccoltaMonete(config);
            raccolta.Aggiorna(3f, 0.5f);
            Assert.AreEqual(FaseRaccolta.Accorre, raccolta.Fase);
            raccolta.Aggiorna(config.DistanzaArrivo * 0.5f, Dt);
            Assert.AreEqual(FaseRaccolta.Raccoglie, raccolta.Fase);
            for (var t = 0f; t < config.DurataRaccolta - Dt; t += Dt) raccolta.Aggiorna(0f, Dt);
            Assert.AreEqual(FaseRaccolta.Raccoglie, raccolta.Fase);
            raccolta.Aggiorna(0f, Dt * 2f);
            Assert.AreEqual(FaseRaccolta.Finita, raccolta.Fase);
        }

        [Test]
        public void Raccolta_ChiNonArrivaPerdeLeMonete()
        {
            var raccolta = new RaccoltaMonete(config);
            for (var t = 0f; t <= config.TempoMassimoArrivo; t += Dt) raccolta.Aggiorna(5f, Dt);
            raccolta.Aggiorna(5f, Dt);
            Assert.AreEqual(FaseRaccolta.Finita, raccolta.Fase);
        }

        // --- Panni stesi ---

        static readonly Vector3 Gancio = new(-1.9f, 1.3f, 28.2f);

        [Test]
        public void Panni_SiTaglianoSoloDaVicinoAlGancio()
        {
            var corda = new CordaPanni(config);
            Assert.IsTrue(corda.PuoTagliare(Gancio + new Vector3(0.8f, -1.3f, 0.3f), Gancio));
            Assert.IsFalse(corda.PuoTagliare(Gancio + new Vector3(config.DistanzaTaglio + 0.5f, -1.3f, 0f), Gancio));
            Assert.IsFalse(corda.PuoTagliare(Gancio + new Vector3(0.5f, 3f, 0f), Gancio), "dal tetto non arriva al gancio");
        }

        [Test]
        public void Panni_CadonoUnaVoltaSola()
        {
            var corda = new CordaPanni(config);
            Assert.IsTrue(corda.Taglia());
            Assert.AreEqual(StatoPanni.InCaduta, corda.Stato);
            Assert.IsFalse(corda.Taglia(), "già tagliata");
            Assert.IsFalse(corda.PuoTagliare(Gancio, Gancio));
        }

        [Test]
        public void Panni_LaCadutaAcceleraEFinisceAterra()
        {
            var corda = new CordaPanni(config);
            Assert.IsFalse(corda.Aggiorna(Dt), "tesa non cade");
            corda.Taglia();
            corda.Aggiorna(config.DurataCaduta * 0.5f);
            Assert.Less(corda.Caduta, 0.5f, "a metà del tempo è caduta meno di metà: accelera");
            Assert.Greater(corda.Caduta, 0f);
            Assert.IsTrue(corda.Aggiorna(config.DurataCaduta * 0.5f + Dt), "tocca terra in questo fotogramma");
            Assert.AreEqual(StatoPanni.ATerra, corda.Stato);
            Assert.AreEqual(1f, corda.Caduta);
            Assert.IsFalse(corda.Aggiorna(Dt), "tocca terra una volta sola");
        }

        [Test]
        public void Panni_IlMucchioChiudeIlVicoloDaMuroAMuro()
        {
            var capoA = new Vector3(-2f, 5f, 26.5f);
            var capoB = new Vector3(2f, 5.4f, 26.5f);
            var mucchio = CordaPanni.Mucchio(capoA, capoB, 0f, config);
            Vicino(new Vector3(0f, config.AltezzaMucchio * 0.5f, 26.5f), mucchio.Centro, "centro");
            Assert.AreEqual(4f, mucchio.Dimensioni.x, Tolleranza, "lungo quanto la corda");
            Assert.AreEqual(config.AltezzaMucchio, mucchio.Dimensioni.y, Tolleranza);
            Assert.AreEqual(config.ProfonditaMucchio, mucchio.Dimensioni.z, Tolleranza);
            var asse = Quaternion.Euler(0f, mucchio.Imbardata, 0f) * Vector3.right;
            Assert.AreEqual(1f, Mathf.Abs(asse.x), Tolleranza, "la X del mucchio va lungo la corda");
        }

        [Test]
        public void Distrazioni_TempoDaUltimoLancio_InfinitaFincheNonSiLancia()
        {
            var oggetto = new GameObject("Lucio");
            try
            {
                var distrazioni = oggetto.AddComponent<DistrazioniLucio>();
                Assert.IsTrue(float.IsPositiveInfinity(distrazioni.TempoDaUltimoLancio));
            }
            finally
            {
                Object.DestroyImmediate(oggetto);
            }
        }
    }
}
