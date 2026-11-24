using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Nuoto, immersione, respiro e nascondiglio. La profondità è quella dei piedi sotto la superficie.</summary>
    public class MotoreNuotoTest
    {
        const float Tolleranza = 1e-3f;
        const float TolleranzaQuota = 0.05f;
        const float Passo = 1f / 60f;

        ConfigAcqua config;
        MotoreNuoto nuoto;
        float profondita;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigAcqua>();
            nuoto = new MotoreNuoto(config);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        /// <summary>Simula il corpo: la profondità cambia con la velocità verticale, il fondo la ferma.</summary>
        float Ripeti(IngressoNuoto ingresso, float secondi, bool nasconde = false, float fondo = float.MaxValue)
        {
            var massima = profondita;
            for (var t = 0f; t < secondi; t += Passo)
            {
                var v = nuoto.Aggiorna(ingresso, profondita, nasconde, Passo);
                profondita = Mathf.Min(profondita - v.y * Passo, fondo);
                massima = Mathf.Max(massima, profondita);
            }
            return massima;
        }

        void EntraFermo()
        {
            profondita = config.ProfonditaGalleggiamento;
            nuoto.Entra(Vector3.zero, 0f);
        }

        static IngressoNuoto Immergiti => new() { ImmersionePremuta = true };

        [Test]
        public void Entra_EAttivo()
        {
            EntraFermo();
            Assert.IsTrue(nuoto.Attivo);
            nuoto.Esci();
            Assert.IsFalse(nuoto.Attivo);
        }

        [Test]
        public void Tuffo_LAcquaFrenaLaDiscesa()
        {
            profondita = config.ProfonditaNuoto;
            const float velocitaTuffo = 24f;
            nuoto.Entra(Vector3.down * velocitaTuffo, 0f);
            var massima = Ripeti(default, 2f);
            var arresto = velocitaTuffo * velocitaTuffo / (2f * config.FrenataIngresso);
            Assert.LessOrEqual(massima, config.ProfonditaNuoto + arresto + TolleranzaQuota);
        }

        [Test]
        public void Tuffo_DopoTornaAGalla()
        {
            profondita = config.ProfonditaNuoto;
            nuoto.Entra(Vector3.down * 24f, 0f);
            Ripeti(default, 8f);
            Assert.AreEqual(config.ProfonditaGalleggiamento, profondita, TolleranzaQuota);
        }

        [Test]
        public void AGalla_RestaFerma()
        {
            EntraFermo();
            Ripeti(default, 3f);
            Assert.AreEqual(config.ProfonditaGalleggiamento, profondita, TolleranzaQuota);
            Assert.AreEqual(0f, nuoto.Velocita.magnitude, TolleranzaQuota);
        }

        [Test]
        public void Nuota_FinoAllaVelocitaDiNuoto()
        {
            EntraFermo();
            Ripeti(new IngressoNuoto { Direzione = Vector3.forward }, 5f);
            Assert.AreEqual(config.VelocitaNuoto, nuoto.Velocita.z, Tolleranza);
        }

        [Test]
        public void NuotaVeloce_ConLaCorsa()
        {
            EntraFermo();
            Ripeti(new IngressoNuoto { Direzione = Vector3.forward, Veloce = true }, 5f);
            Assert.AreEqual(config.VelocitaNuotoVeloce, nuoto.Velocita.z, Tolleranza);
        }

        [Test]
        public void Ingresso_LaVelocitaOrizzontaleSiSmorza()
        {
            profondita = config.ProfonditaNuoto;
            nuoto.Entra(new Vector3(0f, -10f, 8f), 0f);
            Ripeti(default, 5f);
            Assert.AreEqual(0f, nuoto.Velocita.z, Tolleranza);
        }

        [Test]
        public void Nuota_SiGiraVersoLaDirezione()
        {
            EntraFermo();
            Ripeti(new IngressoNuoto { Direzione = Vector3.right }, 2f);
            Assert.AreEqual(90f, nuoto.Imbardata, Tolleranza);
        }

        [Test]
        public void Immersione_ScendeSottoLaSuperficie()
        {
            EntraFermo();
            Ripeti(Immergiti, Passo);
            Assert.IsTrue(nuoto.Immersa);
            Ripeti(default, 4f);
            Assert.AreEqual(config.ProfonditaImmersione, profondita, TolleranzaQuota);
        }

        [Test]
        public void Immersione_PremutaDiNuovo_Riemerge()
        {
            EntraFermo();
            Ripeti(Immergiti, Passo);
            Ripeti(default, 1f);
            Ripeti(Immergiti, Passo);
            Assert.IsFalse(nuoto.Immersa);
        }

        [Test]
        public void Immersa_NuotaPiuPiano()
        {
            EntraFermo();
            Ripeti(Immergiti, Passo);
            Ripeti(new IngressoNuoto { Direzione = Vector3.forward, Veloce = true }, 3f);
            Assert.AreEqual(config.VelocitaImmersa, nuoto.Velocita.z, Tolleranza);
        }

        [Test]
        public void Respiro_FinitoRiemerge()
        {
            EntraFermo();
            Ripeti(Immergiti, Passo);
            Ripeti(default, config.RespiroMassimo + Passo * 2f);
            Assert.IsFalse(nuoto.Immersa);
        }

        [Test]
        public void Respiro_SenzaFiato_NonSiRiimmerge()
        {
            EntraFermo();
            Ripeti(Immergiti, Passo);
            Ripeti(default, config.RespiroMassimo + Passo * 2f);
            Ripeti(Immergiti, Passo);
            Assert.IsFalse(nuoto.Immersa);
        }

        [Test]
        public void Respiro_RecuperatoSiRiimmerge()
        {
            EntraFermo();
            Ripeti(Immergiti, Passo);
            Ripeti(default, config.RespiroMassimo + Passo * 2f);
            Ripeti(default, config.RespiroPerImmergersi / config.RecuperoRespiro + Passo * 2f);
            Ripeti(Immergiti, Passo);
            Assert.IsTrue(nuoto.Immersa);
        }

        [Test]
        public void Respiro_IniziaPieno()
        {
            EntraFermo();
            Assert.AreEqual(config.RespiroMassimo, nuoto.Respiro, Tolleranza);
        }

        [Test]
        public void Nascosta_NelCanaleSoloImmersa()
        {
            EntraFermo();
            Ripeti(default, Passo);
            Assert.IsFalse(nuoto.Nascosta);
            Ripeti(Immergiti, Passo);
            Assert.IsTrue(nuoto.Nascosta);
        }

        [Test]
        public void Nascosta_NellaVascaAncheAGalla()
        {
            EntraFermo();
            Ripeti(default, Passo, nasconde: true);
            Assert.IsTrue(nuoto.Nascosta);
        }

        [Test]
        public void Nascosta_FuoriDallAcqua_No()
        {
            EntraFermo();
            Ripeti(default, Passo, nasconde: true);
            nuoto.Esci();
            Assert.IsFalse(nuoto.Nascosta);
            Assert.IsFalse(nuoto.Immersa);
        }

        [Test]
        public void Immersa_SulFondoBasso_RestaSulFondo()
        {
            EntraFermo();
            var fondo = config.ProfonditaImmersione - 0.3f;
            Ripeti(Immergiti, Passo, fondo: fondo);
            Ripeti(default, 3f, fondo: fondo);
            Assert.AreEqual(fondo, profondita, Tolleranza);
            Assert.IsTrue(nuoto.Immersa);
        }
    }
}
