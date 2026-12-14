using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Torri di osservazione: la cima dove Lucio si ferma, i punti d'interesse che si scoprono, il giro della telecamera, la
    /// sequenza che li lega e il salvataggio (per ora solo in memoria).
    /// </summary>
    public class OsservazioneTest
    {
        const float Tolleranza = 1e-3f;

        ConfigOsservazione config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigOsservazione>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static CimaTorre Cima(string nome, Vector2 centro, float raggio, float quota = 40f) => new()
        {
            Nome = nome, Centro = centro, Quota = quota, Imbardata = 0f, Larghezza = 8f, Profondita = 6f, Raggio = raggio,
        };

        static PuntoInteresse Punto(string nome, float x, float y, TipoPunto tipo = TipoPunto.Luogo) =>
            new() { Nome = nome, Tipo = tipo, Posizione = new Vector2(x, y) };

        [Test]
        public void Cima_ContieneSoloIPiediSullaTerrazza()
        {
            var cima = Cima("T", new Vector2(10f, 20f), 100f);
            Assert.IsTrue(cima.Contiene(new Vector3(13.9f, 40f, 22.9f), 0.5f, 0f), "dentro la terrazza");
            Assert.IsTrue(cima.Contiene(new Vector3(10f, 39.6f, 20f), 0.5f, 0f), "poco sotto la quota, nella tolleranza");
            Assert.IsFalse(cima.Contiene(new Vector3(10f, 39.4f, 20f), 0.5f, 0f), "appeso sotto il bordo");
            Assert.IsFalse(cima.Contiene(new Vector3(14.2f, 40f, 20f), 0.5f, 0f), "fuori dal lato largo");
            Assert.IsTrue(cima.Contiene(new Vector3(14.2f, 40f, 20f), 0.5f, 0.3f), "il margine allarga la terrazza");
        }

        [Test]
        public void Cima_GirataSegueLImbardata()
        {
            var cima = Cima("T", Vector2.zero, 100f);
            cima.Imbardata = 90f;
            Assert.IsTrue(cima.Contiene(new Vector3(2.9f, 40f, 3.9f), 0.1f, 0f), "girata di 90° la larghezza va lungo z");
            Assert.IsFalse(cima.Contiene(new Vector3(3.9f, 40f, 0f), 0.1f, 0f));
        }

        [Test]
        public void Raggio_CresceConLAltezzaNeiLimiti()
        {
            Assert.AreEqual(50f * config.RaggioPerMetro, CimaTorre.RaggioDa(50f, config), Tolleranza);
            Assert.AreEqual(config.RaggioMassimo, CimaTorre.RaggioDa(1000f, config), Tolleranza);
            Assert.AreEqual(config.RaggioMinimo, CimaTorre.RaggioDa(1f, config), Tolleranza);
        }

        [Test]
        public void CimaDiUnaTorre_SullaTerrazzaGirataComeLaTorre()
        {
            var torre = new TorrePosata { Nome = "Torre A", Centro = new Vector2(5f, 6f), Imbardata = 30f, Lato = 7f, Altezza = 50f };
            var cima = CimaTorre.DaTorre(torre, config);
            Assert.AreEqual("Torre A", cima.Nome);
            Assert.AreEqual(50f, cima.Quota, Tolleranza);
            Assert.AreEqual(30f, cima.Imbardata, Tolleranza);
            Assert.AreEqual(7f, cima.Larghezza, Tolleranza);
            Assert.AreEqual(CimaTorre.RaggioDa(50f, config), cima.Raggio, Tolleranza);
        }

        [Test]
        public void CimaDiUnLuogo_UsaLaBaseELAltezza()
        {
            var cima = CimaTorre.DaLuogo("Torre B", new ImprontaLuogo(new Vector2(1f, 2f), 200f, 8f, 9f), 97f, config);
            Assert.AreEqual(new Vector2(1f, 2f), cima.Centro);
            Assert.AreEqual(97f, cima.Quota, Tolleranza);
            Assert.AreEqual(200f, cima.Imbardata, Tolleranza);
            Assert.AreEqual(8f, cima.Larghezza, Tolleranza);
            Assert.AreEqual(9f, cima.Profondita, Tolleranza);
        }

        [Test]
        public void Osserva_ScopreSoloIPuntiNelRaggio_EUnaVoltaSola()
        {
            var scoperte = new ScoperteCitta();
            var punti = new[] { Punto("Vicino", 50f, 0f), Punto("Lontano", 500f, 0f), Punto("Al bordo", 0f, 100f) };
            var nuovi = scoperte.Osserva(Cima("T", Vector2.zero, 100f), punti);
            CollectionAssert.AreEquivalent(new[] { "Vicino", "Al bordo" }, nuovi.Select(p => p.Nome));
            Assert.IsTrue(scoperte.TorreScoperta("T"));
            Assert.IsTrue(scoperte.PuntoScoperto("Vicino"));
            Assert.IsFalse(scoperte.PuntoScoperto("Lontano"));
            var seconda = scoperte.Osserva(Cima("U", new Vector2(10f, 0f), 100f), punti);
            CollectionAssert.IsEmpty(seconda, "i punti già scoperti non tornano");
            Assert.IsTrue(scoperte.TorreScoperta("U"));
        }

        [Test]
        public void Arrivo_ScopreSoloIPuntiNelRaggio_EUnaVoltaSola()
        {
            var scoperte = new ScoperteCitta();
            var punti = new[] { Punto("Vicino", 20f, 0f), Punto("Lontano", 100f, 0f), Punto("Al bordo", 0f, 40f) };
            var nuovi = scoperte.Arrivo(Vector2.zero, punti, 40f);
            CollectionAssert.AreEquivalent(new[] { "Vicino", "Al bordo" }, nuovi.Select(p => p.Nome));
            Assert.IsTrue(scoperte.PuntoScoperto("Vicino"));
            Assert.IsFalse(scoperte.PuntoScoperto("Lontano"));
            CollectionAssert.IsEmpty(scoperte.Arrivo(new Vector2(19f, 0f), punti, 40f), "i punti già scoperti non tornano");
            CollectionAssert.IsEmpty(scoperte.Arrivo(new Vector2(60f, 0f), new[] { Punto("Fuori", 100f, 100f) }, 40f), "fuori dal raggio niente");
        }

        [Test]
        public void Arrivo_PassanoPerIlSalvataggioComeLeTorri()
        {
            var scoperte = new ScoperteCitta();
            scoperte.Osserva(Cima("T", Vector2.zero, 100f), new[] { Punto("A", 1f, 1f) });
            scoperte.Arrivo(new Vector2(300f, 0f), new[] { Punto("B", 300f, 0f) }, 40f);
            ISalvataggio salvataggio = new SalvataggioVuoto();
            salvataggio.Salva(scoperte.Esporta());
            Assert.IsTrue(salvataggio.Carica(out var dati));
            CollectionAssert.AreEqual(new[] { "A", "B" }, dati.PuntiScoperti, "arrivando e dalle torri finiscono nella stessa lista");
            var ricaricate = new ScoperteCitta();
            ricaricate.Carica(dati);
            Assert.IsTrue(ricaricate.PuntoScoperto("B"));
            CollectionAssert.IsEmpty(ricaricate.Arrivo(new Vector2(300f, 0f), new[] { Punto("B", 300f, 0f) }, 40f),
                "un punto scoperto arrivando non torna dopo il caricamento");
        }

        [Test]
        public void Config_ArrivoADefaultComeLAsset()
        {
            Assert.AreEqual(15f, config.RaggioPerMetro, Tolleranza);
            Assert.AreEqual(300f, config.RaggioMinimo, Tolleranza);
            Assert.AreEqual(900f, config.RaggioMassimo, Tolleranza);
            Assert.AreEqual(40f, config.RaggioArrivo, Tolleranza);
            Assert.AreEqual(0.5f, config.IntervalloArrivo, Tolleranza);
        }

        [Test]
        public void Scoperte_PassanoPerIlSalvataggioEtornanoUguali()
        {
            var scoperte = new ScoperteCitta();
            scoperte.Osserva(Cima("T", Vector2.zero, 100f), new[] { Punto("A", 1f, 1f), Punto("B", 2f, 2f) });
            ISalvataggio salvataggio = new SalvataggioVuoto();
            Assert.IsFalse(salvataggio.Carica(out _), "all'inizio non c'è niente da caricare");
            salvataggio.Salva(scoperte.Esporta());
            Assert.IsTrue(salvataggio.Carica(out var dati));
            Assert.AreEqual(DatiSalvataggio.VersioneAttuale, dati.Versione);
            CollectionAssert.AreEqual(new[] { "T" }, dati.TorriScoperte);
            CollectionAssert.AreEqual(new[] { "A", "B" }, dati.PuntiScoperti, "in ordine, così il file non cambia a ogni salvataggio");
            var ricaricate = new ScoperteCitta();
            ricaricate.Carica(dati);
            Assert.IsTrue(ricaricate.TorreScoperta("T"));
            Assert.IsTrue(ricaricate.PuntoScoperto("B"));
        }

        [Test]
        public void SalvataggioVuoto_TieneUnaCopia()
        {
            var salvataggio = new SalvataggioVuoto();
            var dati = new DatiSalvataggio();
            dati.TorriScoperte.Add("T");
            salvataggio.Salva(dati);
            dati.TorriScoperte.Add("U");
            salvataggio.Carica(out var letti);
            CollectionAssert.AreEqual(new[] { "T" }, letti.TorriScoperte, "cambiare i dati dopo il salvataggio non tocca la copia");
            letti.TorriScoperte.Clear();
            salvataggio.Carica(out var riletti);
            Assert.AreEqual(1, riletti.TorriScoperte.Count);
        }

        [Test]
        public void Carica_DatiSbagliati_Errore()
        {
            var scoperte = new ScoperteCitta();
            Assert.Throws<ArgumentNullException>(() => scoperte.Carica(null));
            Assert.Throws<ArgumentNullException>(() => new SalvataggioVuoto().Salva(null));
            var futuri = new DatiSalvataggio { Versione = DatiSalvataggio.VersioneAttuale + 1 };
            Assert.Throws<InvalidOperationException>(() => scoperte.Carica(futuri));
            Assert.DoesNotThrow(() => scoperte.Carica(new DatiSalvataggio { TorriScoperte = null, PuntiScoperti = null }), "liste mancanti = vuote");
        }

        [Test]
        public void Giro_ParteDallaTelecamera_FaUnGiroETorna()
        {
            var giro = new GiroCitta(config, 30f, 15f, 4.2f);
            Assert.AreEqual(30f, giro.Imbardata, Tolleranza);
            Assert.AreEqual(15f, giro.Beccheggio, Tolleranza);
            Assert.AreEqual(4.2f, giro.Distanza, Tolleranza);
            giro.Aggiorna(config.DurataGiro * 0.5f);
            Assert.AreEqual(-150f, giro.Imbardata, 0.01f, "a metà tempo è a metà giro");
            Assert.AreEqual(config.DistanzaGiro, giro.Distanza, Tolleranza, "lontana a metà giro");
            Assert.AreEqual(config.BeccheggioGiro, giro.Beccheggio, Tolleranza);
            Assert.IsFalse(giro.Finito);
            giro.Aggiorna(config.DurataGiro);
            Assert.IsTrue(giro.Finito);
            Assert.AreEqual(30f, giro.Imbardata, 0.01f);
            Assert.AreEqual(15f, giro.Beccheggio, Tolleranza);
            Assert.AreEqual(4.2f, giro.Distanza, Tolleranza);
        }

        [Test]
        public void Giro_ImbardataSempreAvanti()
        {
            var giro = new GiroCitta(config, 0f, 15f, 4.2f);
            var percorsi = 0f;
            var prima = giro.Imbardata;
            const int Passi = 200;
            for (var i = 0; i < Passi; i++)
            {
                giro.Aggiorna(config.DurataGiro / Passi);
                var passo = Mathf.DeltaAngle(prima, giro.Imbardata);
                Assert.GreaterOrEqual(passo, 0f, $"passo {i}");
                percorsi += passo;
                prima = giro.Imbardata;
            }
            Assert.AreEqual(360f, percorsi, 0.1f);
        }

        [Test]
        public void Sequenza_PartedopoLAttesaInCima_FermaEPoiFinisce()
        {
            var scoperte = new ScoperteCitta();
            var punti = new List<PuntoInteresse> { Punto("A", 10f, 0f) };
            var sequenza = new SequenzaOsservazione(config, scoperte, punti);
            var cima = Cima("T", Vector2.zero, 100f);
            Assert.AreEqual(EventoOsservazione.Nessuno, sequenza.Aggiorna(cima, true, config.AttesaInCima * 0.5f));
            Assert.AreEqual(EventoOsservazione.Nessuno, sequenza.Aggiorna(cima, false, config.AttesaInCima), "in aria l'attesa riparte");
            Assert.AreEqual(EventoOsservazione.Nessuno, sequenza.Aggiorna(cima, true, config.AttesaInCima * 0.5f));
            Assert.AreEqual(EventoOsservazione.Iniziata, sequenza.Aggiorna(cima, true, config.AttesaInCima * 0.6f));
            Assert.IsTrue(sequenza.InCorso);
            Assert.AreEqual("T", sequenza.Torre.Nome);
            CollectionAssert.AreEqual(new[] { "A" }, sequenza.Nuovi.Select(p => p.Nome));
            Assert.IsTrue(scoperte.TorreScoperta("T"));
            Assert.AreEqual(EventoOsservazione.Nessuno, sequenza.Aggiorna(null, false, config.DurataGiro * 0.9f), "il giro va avanti comunque");
            Assert.AreEqual(EventoOsservazione.Finita, sequenza.Aggiorna(cima, true, config.DurataGiro * 0.2f));
            Assert.IsFalse(sequenza.InCorso);
            Assert.AreEqual(EventoOsservazione.Nessuno, sequenza.Aggiorna(cima, true, config.AttesaInCima * 2f), "una torre già scoperta non riparte");
        }

        [Test]
        public void Sequenza_CambiareTorre_RicominciaLAttesa()
        {
            var sequenza = new SequenzaOsservazione(config, new ScoperteCitta(), new List<PuntoInteresse>());
            sequenza.Aggiorna(Cima("T", Vector2.zero, 100f), true, config.AttesaInCima * 0.8f);
            Assert.AreEqual(EventoOsservazione.Nessuno, sequenza.Aggiorna(Cima("U", Vector2.one, 100f), true, config.AttesaInCima * 0.8f));
            Assert.AreEqual(EventoOsservazione.Iniziata, sequenza.Aggiorna(Cima("U", Vector2.one, 100f), true, config.AttesaInCima * 0.3f));
        }

        [Test]
        public void Punti_NomiDoppi_Errore()
        {
            var errore = Assert.Throws<InvalidOperationException>(() =>
                PuntoInteresse.TuttiDiversi(new[] { Punto("A", 0f, 0f), Punto("B", 1f, 0f), Punto("A", 2f, 0f, TipoPunto.Porta) }));
            StringAssert.Contains("A", errore.Message);
            Assert.DoesNotThrow(() => PuntoInteresse.TuttiDiversi(new[] { Punto("A", 0f, 0f), Punto("B", 1f, 0f) }));
        }
    }
}
