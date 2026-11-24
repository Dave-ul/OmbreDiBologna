using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Specchi d'acqua, regole per galleggiare e attutire le cadute, scelta e lancio del tuffo.</summary>
    public class AcquaETuffoTest
    {
        const float Tolleranza = 1e-3f;
        const float Gravita = 22f;

        ConfigAcqua config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigAcqua>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        /// <summary>Canale lungo X: 20 m per 6, fondo a -5, superficie a -0,5.</summary>
        static SpecchioAcqua Canale(float imbardata = 0f, bool nasconde = false) =>
            new(new Vector3(0f, -2.75f, 0f), new Vector3(20f, 4.5f, 6f), imbardata, nasconde);

        [Test]
        public void Specchio_SuperficieEFondo()
        {
            var canale = Canale();
            Assert.AreEqual(-0.5f, canale.Superficie, Tolleranza);
            Assert.AreEqual(-5f, canale.Fondo, Tolleranza);
            Assert.AreEqual(4.5f, canale.Profondita, Tolleranza);
        }

        [Test]
        public void Specchio_ContieneSoloSottoLaSuperficie()
        {
            var canale = Canale();
            Assert.IsTrue(canale.Contiene(new Vector3(5f, -1f, 2f)));
            Assert.IsFalse(canale.Contiene(new Vector3(5f, 0f, 2f)));
            Assert.IsFalse(canale.Contiene(new Vector3(5f, -6f, 2f)));
        }

        [Test]
        public void Specchio_FuoriDaiBordi_NonContiene()
        {
            var canale = Canale();
            Assert.IsFalse(canale.Contiene(new Vector3(11f, -1f, 0f)));
            Assert.IsFalse(canale.Contiene(new Vector3(0f, -1f, 3.5f)));
        }

        [Test]
        public void Specchio_RuotatoSegueLImbardata()
        {
            // Ruotato di 90° il canale corre lungo Z.
            var canale = Canale(90f);
            Assert.IsTrue(canale.Contiene(new Vector3(0f, -1f, 9f)));
            Assert.IsFalse(canale.Contiene(new Vector3(9f, -1f, 0f)));
        }

        [Test]
        public void Regole_AcquaProfonda_AttutisceLaCaduta()
        {
            Assert.IsTrue(RegoleAcqua.Attutisce(Canale(), config));
            var pozza = new SpecchioAcqua(Vector3.zero, new Vector3(4f, config.ProfonditaSicura * 0.5f, 4f), 0f, false);
            Assert.IsFalse(RegoleAcqua.Attutisce(pozza, config));
        }

        [Test]
        public void Regole_SiNuotaSoloInAcquaAlta()
        {
            Assert.IsTrue(RegoleAcqua.Galleggia(config.ProfonditaNuoto + 0.01f, config));
            Assert.IsFalse(RegoleAcqua.Galleggia(config.ProfonditaNuoto - 0.01f, config));
        }

        [Test]
        public void Regole_ANuotoSiEsceSoloSottoLaSogliaDUscita()
        {
            var tra = (config.ProfonditaNuoto + config.ProfonditaUscita) * 0.5f;
            Assert.IsFalse(RegoleAcqua.Galleggia(tra, config));
            Assert.IsTrue(RegoleAcqua.RestaANuoto(tra, config));
            Assert.IsFalse(RegoleAcqua.RestaANuoto(config.ProfonditaUscita - 0.01f, config));
        }

        [Test]
        public void Regole_AGalla_SiRestaANuoto()
        {
            Assert.IsTrue(RegoleAcqua.RestaANuoto(config.ProfonditaGalleggiamento, config));
            Assert.IsTrue(RegoleAcqua.Galleggia(config.ProfonditaGalleggiamento, config));
        }

        static DatiTuffo TuffoVersoZ(Vector3 partenza) =>
            new(partenza, Vector3.forward, partenza + new Vector3(0f, -12f, 7f));

        [Test]
        public void Tuffo_SulPuntoGuardandoAvanti_EValido()
        {
            var punto = TuffoVersoZ(new Vector3(0f, 12f, 0f));
            Assert.IsTrue(Tuffo.Valido(punto.Partenza, Vector3.forward, punto, config));
        }

        [Test]
        public void Tuffo_Lontano_NonEValido()
        {
            var punto = TuffoVersoZ(new Vector3(0f, 12f, 0f));
            var piedi = punto.Partenza + Vector3.left * (config.RaggioTuffo + 0.1f);
            Assert.IsFalse(Tuffo.Valido(piedi, Vector3.forward, punto, config));
        }

        [Test]
        public void Tuffo_DaUnAltraQuota_NonEValido()
        {
            var punto = TuffoVersoZ(new Vector3(0f, 12f, 0f));
            var piedi = punto.Partenza + Vector3.down * (config.DislivelloTuffo + 0.1f);
            Assert.IsFalse(Tuffo.Valido(piedi, Vector3.forward, punto, config));
        }

        [Test]
        public void Tuffo_GuardandoAltrove_NonEValido()
        {
            var punto = TuffoVersoZ(new Vector3(0f, 12f, 0f));
            var fuoriCono = Quaternion.Euler(0f, config.AngoloTuffo + 5f, 0f) * Vector3.forward;
            Assert.IsFalse(Tuffo.Valido(punto.Partenza, fuoriCono, punto, config));
            var dentroCono = Quaternion.Euler(0f, config.AngoloTuffo - 5f, 0f) * Vector3.forward;
            Assert.IsTrue(Tuffo.Valido(punto.Partenza, dentroCono, punto, config));
        }

        [Test]
        public void Tuffo_Scegli_IlPiuVicinoTraIValidi()
        {
            var lontano = TuffoVersoZ(new Vector3(1f, 12f, 0f));
            var vicino = TuffoVersoZ(new Vector3(0.3f, 12f, 0f));
            var dietro = new DatiTuffo(Vector3.up * 12f, Vector3.back, new Vector3(0f, 0f, -7f));
            var punti = new List<DatiTuffo> { lontano, dietro, vicino };
            Assert.IsTrue(Tuffo.Scegli(Vector3.up * 12f, Vector3.forward, punti, config, out var scelto));
            Assert.AreEqual(vicino.Partenza, scelto.Partenza);
        }

        [Test]
        public void Tuffo_Scegli_NessunoValido_Falso()
        {
            var punti = new List<DatiTuffo> { TuffoVersoZ(new Vector3(0f, 12f, 0f)) };
            Assert.IsFalse(Tuffo.Scegli(Vector3.zero, Vector3.forward, punti, config, out _));
        }

        [Test]
        public void Tuffo_Lancio_ArrivaAlBersaglio()
        {
            var piedi = new Vector3(0.2f, 12f, -0.3f);
            var bersaglio = new Vector3(0f, -0.5f, 7.4f);
            Assert.IsTrue(Tuffo.Lancio(piedi, bersaglio, config.AltezzaTuffo, Gravita, out var velocita, out var durata));
            var arrivo = Traiettoria.Punto(piedi, velocita, Gravita, durata);
            Assert.AreEqual(0f, Vector3.Distance(bersaglio, arrivo), Tolleranza);
        }

        [Test]
        public void Tuffo_Lancio_SaleDellAltezzaData()
        {
            Tuffo.Lancio(Vector3.zero, new Vector3(0f, -10f, 5f), config.AltezzaTuffo, Gravita, out var velocita, out _);
            Assert.AreEqual(config.AltezzaTuffo, velocita.y * velocita.y / (2f * Gravita), Tolleranza);
        }

        [Test]
        public void Tuffo_Lancio_BersaglioTroppoAlto_Falso() =>
            Assert.IsFalse(Tuffo.Lancio(Vector3.zero, new Vector3(0f, config.AltezzaTuffo + 1f, 5f), config.AltezzaTuffo,
                Gravita, out _, out _));
    }
}
