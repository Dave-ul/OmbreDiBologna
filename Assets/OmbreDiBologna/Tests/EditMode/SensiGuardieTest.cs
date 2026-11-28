using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Sensi e ronda delle guardie: campo visivo, udito, rumori dei passi di Lucio, tappe della ronda e punti di ricerca.</summary>
    public class SensiGuardieTest
    {
        const float Tolleranza = 1e-3f;
        static readonly Vector3 Occhi = new(0f, 1.65f, 0f);

        ConfigGuardie config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigGuardie>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        float Vede(Vector3 bersaglio, float scoperta = 1f, bool accovacciato = false, bool attenta = false) =>
            CampoVisivo.Visibilita(Occhi, Vector3.forward, bersaglio, scoperta, accovacciato, attenta, config);

        static Vector3 AdAngolo(float gradi, float distanza, float quota = 1.65f)
        {
            var r = gradi * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r) * distanza, quota, Mathf.Cos(r) * distanza);
        }

        [Test]
        public void Vista_PienaDaVicinoECalaFinoAlLimite()
        {
            Assert.AreEqual(1f, Vede(AdAngolo(0f, 4f)), Tolleranza, "da vicino si vede tutto");
            var aMeta = (config.DistanzaPiena + config.DistanzaVista) * 0.5f;
            Assert.AreEqual((1f + config.VisibilitaAlLimite) * 0.5f, Vede(AdAngolo(0f, aMeta)), Tolleranza, "a metà strada");
            Assert.AreEqual(config.VisibilitaAlLimite, Vede(AdAngolo(0f, config.DistanzaVista - 0.001f)), 0.01f, "al limite");
            Assert.AreEqual(0f, Vede(AdAngolo(0f, config.DistanzaVista + 0.5f)), "oltre il limite");
        }

        [Test]
        public void Vista_InAttenzioneArrivaPiuLontano()
        {
            var oltre = config.DistanzaVista + 3f;
            Assert.AreEqual(0f, Vede(AdAngolo(0f, oltre)));
            Assert.Greater(Vede(AdAngolo(0f, oltre), attenta: true), 0f);
        }

        [Test]
        public void Vista_FuoriDalConoSoloLaCodaDellOcchio()
        {
            var fuoriCono = config.AngoloVista * 0.5f + 5f;
            Assert.AreEqual(config.FattorePeriferico, Vede(AdAngolo(fuoriCono, 5f)), Tolleranza, "di lato e vicino");
            Assert.AreEqual(0f, Vede(AdAngolo(fuoriCono, config.DistanzaPeriferica + 1f)), "di lato e lontano");
            Assert.AreEqual(0f, Vede(AdAngolo(180f, 2f)), "alle spalle");
            Assert.AreEqual(1f, Vede(AdAngolo(-config.AngoloVista * 0.5f + 5f, 5f)), Tolleranza, "dentro il cono, a sinistra");
        }

        [Test]
        public void Vista_NonGuardaITettiVicini()
        {
            Assert.AreEqual(0f, Vede(new Vector3(0f, Occhi.y + 5f, 5f)), "45° sopra gli occhi");
            Assert.Greater(Vede(new Vector3(0f, Occhi.y + 6f, 20f)), 0f, "lo stesso tetto da lontano");
            Assert.AreEqual(0f, Vede(new Vector3(0f, Occhi.y - 4f, 1f)), "proprio sotto i piedi");
        }

        [Test]
        public void Vista_AccovacciatoONascostoInParteSiVedeMeno()
        {
            var davanti = AdAngolo(0f, 4f);
            Assert.AreEqual(config.FattoreAccovacciato, Vede(davanti, accovacciato: true), Tolleranza);
            Assert.AreEqual(1f / 3f, Vede(davanti, 1f / 3f), Tolleranza, "un punto su tre scoperto");
            Assert.AreEqual(0f, Vede(davanti, 0f), "dietro un muro");
        }

        [Test]
        public void Udito_RaggioAccorciatoDaiMuri()
        {
            var rumore = new Rumore { Posizione = new Vector3(10f, 0f, 0f), Raggio = 12f };
            Assert.IsTrue(Udito.Sente(Vector3.zero, rumore, false, config));
            Assert.IsFalse(Udito.Sente(Vector3.zero, rumore, true, config), "con il muro arriva a 6 m");
            Assert.IsFalse(Udito.Sente(new Vector3(-3f, 0f, 0f), rumore, false, config), "a 13 m");
        }

        [Test]
        public void Passi_InCorsaFannoRumoreARitmo()
        {
            var passi = new RumoriPassi(config);
            const float dt = 0.05f;
            Assert.AreEqual(config.RaggioCorsa, passi.Aggiorna(StatoMovimento.Corsa, true, false, dt), Tolleranza, "il primo passo si sente subito");
            var rumori = 1;
            const float durata = 3.5f;
            for (var t = dt; t < durata - dt * 0.5f; t += dt)
                if (passi.Aggiorna(StatoMovimento.Corsa, true, false, dt) > 0f) rumori++;
            var attesi = durata / config.IntervalloPassiCorsa;
            Assert.That(rumori, Is.InRange(attesi - 1f, attesi + 1f));
        }

        [Test]
        public void Passi_CamminandoOAccovacciatoNessunRumore()
        {
            var passi = new RumoriPassi(config);
            for (var i = 0; i < 40; i++)
            {
                Assert.AreEqual(0f, passi.Aggiorna(StatoMovimento.Camminata, true, false, 0.05f));
                Assert.AreEqual(0f, passi.Aggiorna(StatoMovimento.Accovacciata, true, false, 0.05f));
            }
        }

        [Test]
        public void Passi_AtterraggioDopoUnVoloLungo()
        {
            var passi = new RumoriPassi(config);
            for (var i = 0; i < 10; i++) Assert.AreEqual(0f, passi.Aggiorna(StatoMovimento.InAria, false, true, 0.05f), "in volo");
            Assert.AreEqual(config.RaggioAtterraggio, passi.Aggiorna(StatoMovimento.Camminata, true, false, 0.05f), Tolleranza);
            Assert.AreEqual(0f, passi.Aggiorna(StatoMovimento.Camminata, true, false, 0.05f), "solo nel fotogramma dell'atterraggio");
        }

        [Test]
        public void Passi_GradinoEAppigliNonFannoRumore()
        {
            var passi = new RumoriPassi(config);
            for (var i = 0; i < 3; i++) passi.Aggiorna(StatoMovimento.InAria, false, true, 0.05f);
            Assert.AreEqual(0f, passi.Aggiorna(StatoMovimento.Fermo, true, false, 0.05f), "volo breve");
            for (var i = 0; i < 4; i++) passi.Aggiorna(StatoMovimento.InAria, false, true, 0.05f);
            for (var i = 0; i < 40; i++) passi.Aggiorna(StatoMovimento.Fermo, false, false, 0.05f);
            passi.Aggiorna(StatoMovimento.InAria, false, true, 0.05f);
            Assert.AreEqual(0f, passi.Aggiorna(StatoMovimento.Fermo, true, false, 0.05f), "appeso non conta come volo");
        }

        static TappaRonda Tappa(float x, float sosta) => new() { Posizione = new Vector3(x, 0f, 0f), Sosta = sosta };

        [Test]
        public void Ronda_SostaPoiVaAllaTappaDopoEGiraInCerchio()
        {
            var ronda = new RondaGuardia(new[] { Tappa(0f, 1f), Tappa(10f, 0f) }, config.DistanzaArrivo);
            ronda.Aggiorna(new Vector3(5f, 0f, 0f), 0.1f);
            Assert.AreEqual(0, ronda.Indice);
            Assert.IsFalse(ronda.InSosta, "ancora in cammino");
            ronda.Aggiorna(new Vector3(0.2f, 0.3f, 0.1f), 0.1f);
            Assert.IsTrue(ronda.InSosta, "arrivata: la quota non conta");
            for (var i = 0; i < 8; i++) ronda.Aggiorna(Vector3.zero, 0.1f);
            Assert.AreEqual(0, ronda.Indice, "sosta non finita");
            for (var i = 0; i < 3; i++) ronda.Aggiorna(Vector3.zero, 0.1f);
            Assert.AreEqual(1, ronda.Indice);
            Assert.IsFalse(ronda.InSosta);
            Assert.AreEqual(new Vector3(10f, 0f, 0f), ronda.Destinazione);
            ronda.Aggiorna(new Vector3(10f, 0f, 0f), 0.1f);
            Assert.AreEqual(0, ronda.Indice, "senza sosta riparte subito, dalla prima tappa");
        }

        [Test]
        public void Ronda_SentinellaRestaAlSuoPosto()
        {
            var ronda = new RondaGuardia(new[] { Tappa(3f, 2f) }, config.DistanzaArrivo);
            for (var i = 0; i < 50; i++) ronda.Aggiorna(new Vector3(3f, 0f, 0f), 0.1f);
            Assert.AreEqual(0, ronda.Indice);
            Assert.AreEqual(new Vector3(3f, 0f, 0f), ronda.Destinazione);
        }

        [Test]
        public void Ronda_RiprendeDallaTappaPiuVicina()
        {
            var ronda = new RondaGuardia(new[] { Tappa(0f, 1f), Tappa(10f, 1f), Tappa(20f, 1f) }, config.DistanzaArrivo);
            ronda.Aggiorna(Vector3.zero, 0.1f);
            ronda.RiprendiDallaPiuVicina(new Vector3(9f, 0f, 1f));
            Assert.AreEqual(1, ronda.Indice);
            Assert.IsFalse(ronda.InSosta);
        }

        [Test]
        public void Ronda_SenzaTappeNonSiFa() =>
            Assert.Throws<ArgumentException>(() => new RondaGuardia(Array.Empty<TappaRonda>(), config.DistanzaArrivo));

        [Test]
        public void Barra_SiRiempieDaSinistra()
        {
            var (scala, scostamento) = BarraSospetto.Riempimento(0.5f, 0.8f);
            Assert.AreEqual(0.5f, scala, Tolleranza);
            Assert.AreEqual(-0.2f, scostamento, Tolleranza, "il bordo sinistro resta fermo");
            Assert.AreEqual(1f, BarraSospetto.Riempimento(1.4f, 0.8f).Scala, Tolleranza, "oltre 1 resta piena");
            Assert.AreEqual(-0.4f, BarraSospetto.Riempimento(0f, 0.8f).Scostamento, Tolleranza);
        }

        [Test]
        public void Ricerca_PuntiAttornoAlCentroSempreUguali()
        {
            var centro = new Vector3(5f, 2f, -3f);
            var punti = PuntiRicerca.Genera(centro, 5, 6f, 7);
            Assert.AreEqual(5, punti.Count);
            foreach (var p in punti)
            {
                var distanza = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(centro.x, centro.z));
                Assert.That(distanza, Is.InRange(6f * 0.4f, 6f + Tolleranza));
                Assert.AreEqual(centro.y, p.y, Tolleranza);
            }
            CollectionAssert.AreEqual(punti, PuntiRicerca.Genera(centro, 5, 6f, 7), "stesso seme");
            Assert.IsFalse(punti.SequenceEqual(PuntiRicerca.Genera(centro, 5, 6f, 8)), "altro seme");
        }
    }
}
