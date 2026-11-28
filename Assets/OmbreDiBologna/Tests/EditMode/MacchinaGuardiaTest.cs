using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Stati della guardia: Tranquilla, Sospettosa, In allerta, In caccia e Ricerca, guidati dal sospetto.</summary>
    public class MacchinaGuardiaTest
    {
        const float Tolleranza = 1e-3f;
        const float Dt = 0.05f;
        static readonly Vector3 Lucio = new(3f, 0f, 8f);
        static readonly Vector3 Sasso = new(-6f, 0f, 2f);

        ConfigGuardie config;
        MacchinaGuardia guardia;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigGuardie>();
            guardia = new MacchinaGuardia(config, 3);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static PercezioneGuardia Vede(float visibilita, Vector3 dove) => new() { Visibilita = visibilita, PosizioneBersaglio = dove };
        static PercezioneGuardia Sente(Vector3 dove) => new() { Sentito = true, PuntoRumore = dove };
        static PercezioneGuardia Niente(bool alPunto = false) => new() { AlPunto = alPunto };

        void Per(float secondi, PercezioneGuardia percezione)
        {
            for (var t = 0f; t < secondi - Dt * 0.5f; t += Dt) guardia.Aggiorna(percezione, Dt);
        }

        void PortaInCaccia()
        {
            Per(1f, Vede(1f, Lucio));
            Assert.AreEqual(StatoGuardia.InCaccia, guardia.Stato);
        }

        void PortaInRicerca()
        {
            PortaInCaccia();
            Per(config.TempoPerditaVista + 0.1f, Niente());
            Assert.AreEqual(StatoGuardia.Ricerca, guardia.Stato);
        }

        [Test]
        public void Inizio_TranquillaInRonda()
        {
            Assert.AreEqual(StatoGuardia.Tranquilla, guardia.Stato);
            Assert.AreEqual(AzioneGuardia.Ronda, guardia.Azione);
            Assert.AreEqual(0f, guardia.Sospetto);
            Assert.IsFalse(guardia.HaPunto);
        }

        [Test]
        public void Vista_IlSospettoSaleSecondoLaVisibilita()
        {
            guardia.Aggiorna(Vede(1f, Lucio), 0.1f);
            Assert.AreEqual(config.TassoSospetto * 0.1f, guardia.Sospetto, Tolleranza);
            Assert.AreEqual(StatoGuardia.Tranquilla, guardia.Stato, "un'occhiata non basta");
            Assert.AreEqual(AzioneGuardia.Guarda, guardia.Azione, "ma si ferma a guardare");
            Assert.AreEqual(Lucio, guardia.Punto);
            guardia.Aggiorna(Vede(1f, Lucio), 0.1f);
            Assert.AreEqual(StatoGuardia.Sospettosa, guardia.Stato);
        }

        [Test]
        public void Vista_DaLontanoSoloSospettosa()
        {
            Per(1f, Vede(config.VisibilitaAlLimite, Lucio));
            Assert.AreEqual(StatoGuardia.Sospettosa, guardia.Stato);
            Assert.AreEqual(config.VisibilitaAlLimite * config.TassoSospetto, guardia.Sospetto, 0.01f);
        }

        [Test]
        public void Vista_DaVicinoArrivaAllaCaccia()
        {
            Per(0.45f, Vede(1f, Lucio));
            Assert.AreEqual(StatoGuardia.InAllerta, guardia.Stato);
            Assert.IsTrue(guardia.Attenta);
            Per(0.3f, Vede(1f, Lucio));
            Assert.AreEqual(StatoGuardia.InCaccia, guardia.Stato);
            Assert.AreEqual(1f, guardia.Sospetto, Tolleranza);
            Assert.AreEqual(AzioneGuardia.Insegui, guardia.Azione);
        }

        [Test]
        public void Sospettosa_PrimaGuardaPoiControllaEIlSospettoCalaSoloAlPunto()
        {
            Per(0.25f, Vede(1f, Lucio));
            Assert.AreEqual(StatoGuardia.Sospettosa, guardia.Stato);
            var sospetto = guardia.Sospetto;
            guardia.Aggiorna(Niente(), Dt);
            Assert.AreEqual(AzioneGuardia.Guarda, guardia.Azione, "pausa per guardare");
            Per(config.PausaSospetto, Niente());
            Assert.AreEqual(AzioneGuardia.Controlla, guardia.Azione);
            Assert.AreEqual(Lucio, guardia.Punto, "va dove l'ha visto");
            Assert.AreEqual(sospetto, guardia.Sospetto, Tolleranza, "in cammino il sospetto non cala");
            Per(1f, Niente(true));
            Assert.AreEqual(sospetto - config.CaloSospetto, guardia.Sospetto, Tolleranza, "arrivata cala");
            Per(sospetto / config.CaloSospetto, Niente(true));
            Assert.AreEqual(StatoGuardia.Tranquilla, guardia.Stato);
            Assert.AreEqual(AzioneGuardia.Ronda, guardia.Azione);
            Assert.IsFalse(guardia.HaPunto);
        }

        [Test]
        public void Allerta_ScendeConIsteresi()
        {
            Per(0.45f, Vede(1f, Lucio));
            Assert.AreEqual(StatoGuardia.InAllerta, guardia.Stato);
            Per((guardia.Sospetto - config.SogliaAllerta) / config.CaloSospetto + 0.5f, Niente(true));
            Assert.AreEqual(StatoGuardia.InAllerta, guardia.Stato, "sotto la soglia d'allerta resta in allerta");
            Per((guardia.Sospetto - config.SogliaSospettosa) / config.CaloSospetto + 0.1f, Niente(true));
            Assert.AreEqual(StatoGuardia.Sospettosa, guardia.Stato, "sotto la soglia di sospetto torna sospettosa");
            Assert.AreEqual(AzioneGuardia.Controlla, guardia.Azione, "senza una nuova pausa");
            Per(guardia.Sospetto / config.CaloSospetto + 0.1f, Niente(true));
            Assert.AreEqual(StatoGuardia.Tranquilla, guardia.Stato);
        }

        [Test]
        public void Tranquilla_IlSospettoCalaAncheInRonda()
        {
            guardia.Aggiorna(Vede(1f, Lucio), 0.1f);
            Per(0.5f, Niente());
            Assert.AreEqual(config.TassoSospetto * 0.1f - config.CaloSospetto * 0.5f, guardia.Sospetto, Tolleranza);
            Assert.AreEqual(AzioneGuardia.Ronda, guardia.Azione);
        }

        [Test]
        public void Rumore_RendeSospettosaEMandaAControllare()
        {
            guardia.Aggiorna(Sente(Sasso), Dt);
            Assert.AreEqual(StatoGuardia.Sospettosa, guardia.Stato);
            Assert.AreEqual(config.SospettoDaRumore, guardia.Sospetto, Tolleranza);
            Assert.AreEqual(Sasso, guardia.Punto);
            Assert.AreEqual(AzioneGuardia.Guarda, guardia.Azione, "prima si gira verso il rumore");
        }

        [Test]
        public void Rumore_NonAbbassaUnSospettoPiuAlto()
        {
            Per(0.4f, Vede(1f, Lucio));
            var sospetto = guardia.Sospetto;
            guardia.Aggiorna(Sente(Sasso), Dt);
            Assert.AreEqual(sospetto, guardia.Sospetto, Tolleranza);
            Assert.AreEqual(Sasso, guardia.Punto, "ma va a vedere il rumore");
        }

        [Test]
        public void Caccia_SegueLucioEPoiLoPerde()
        {
            PortaInCaccia();
            var altrove = Lucio + Vector3.right * 4f;
            guardia.Aggiorna(Vede(0.3f, altrove), Dt);
            Assert.AreEqual(altrove, guardia.Punto);
            Per(config.TempoPerditaVista - 0.1f, Niente());
            Assert.AreEqual(StatoGuardia.InCaccia, guardia.Stato, "per un po' insegue l'ultimo punto");
            Assert.AreEqual(1f, guardia.Sospetto, Tolleranza);
            Per(0.2f, Niente());
            Assert.AreEqual(StatoGuardia.Ricerca, guardia.Stato);
            Assert.AreEqual(AzioneGuardia.Cerca, guardia.Azione);
            Assert.AreEqual(altrove, guardia.Punto, "comincia dall'ultimo avvistamento");
            Assert.AreEqual(config.SogliaAllerta, guardia.Sospetto, Tolleranza);
            Assert.IsTrue(guardia.Attenta);
        }

        [Test]
        public void Caccia_UnRumoreSpostaIlPuntoMaNonLaVista()
        {
            PortaInCaccia();
            Per(config.TempoPerditaVista - 0.3f, Niente());
            guardia.Aggiorna(Sente(Sasso), Dt);
            Assert.AreEqual(Sasso, guardia.Punto);
            Per(0.4f, Niente());
            Assert.AreEqual(StatoGuardia.Ricerca, guardia.Stato);
            Assert.AreEqual(Sasso, guardia.Punto);
        }

        [Test]
        public void Ricerca_VisitaIPuntiAttornoAllUltimoAvvistamento()
        {
            PortaInRicerca();
            Assert.AreEqual(config.PuntiRicerca, guardia.PuntiDiRicerca.Count);
            guardia.Aggiorna(Niente(true), Dt);
            Assert.AreEqual(guardia.PuntiDiRicerca[0], guardia.Punto);
            guardia.Aggiorna(Niente(), Dt);
            Assert.AreEqual(guardia.PuntiDiRicerca[0], guardia.Punto, "in cammino non cambia");
            guardia.Aggiorna(Niente(true), Dt);
            Assert.AreEqual(guardia.PuntiDiRicerca[1], guardia.Punto);
            foreach (var punto in guardia.PuntiDiRicerca)
                Assert.LessOrEqual(Vector3.Distance(punto, Lucio), config.RaggioRicerca + Tolleranza);
        }

        [Test]
        public void Ricerca_FinisceTranquilla()
        {
            PortaInRicerca();
            Per(config.DurataRicerca - 0.2f, Niente(true));
            Assert.AreEqual(StatoGuardia.Ricerca, guardia.Stato);
            Per(0.3f, Niente(true));
            Assert.AreEqual(StatoGuardia.Tranquilla, guardia.Stato);
            Assert.AreEqual(0f, guardia.Sospetto);
            Assert.AreEqual(AzioneGuardia.Ronda, guardia.Azione);
            Assert.Less(guardia.TempoNelloStato, 0.3f, "il tempo riparte a ogni cambio di stato");
        }

        [Test]
        public void Ricerca_SeLoRivedeTornaInCacciaInFretta()
        {
            PortaInRicerca();
            var tempo = (1f - config.SogliaAllerta) / (config.TassoSospetto * config.FattoreRicerca);
            Per(tempo - 0.05f, Vede(1f, Lucio));
            Assert.AreEqual(StatoGuardia.Ricerca, guardia.Stato);
            Per(0.1f, Vede(1f, Lucio));
            Assert.AreEqual(StatoGuardia.InCaccia, guardia.Stato);
        }

        [Test]
        public void Ricerca_UnRumoreSpostaLaRicerca()
        {
            PortaInRicerca();
            guardia.Aggiorna(Sente(Sasso), Dt);
            Assert.AreEqual(StatoGuardia.Ricerca, guardia.Stato);
            Assert.AreEqual(Sasso, guardia.Punto);
            foreach (var punto in guardia.PuntiDiRicerca)
                Assert.LessOrEqual(Vector3.Distance(punto, Sasso), config.RaggioRicerca + Tolleranza);
        }
    }
}
