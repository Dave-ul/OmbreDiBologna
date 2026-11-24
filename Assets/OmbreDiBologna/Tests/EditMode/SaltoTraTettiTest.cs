using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Nerina parte dall'origine guardando verso +Z.</summary>
    public class SaltoTraTettiTest
    {
        const float Tolleranza = 1e-2f;
        const float Gravita = 22f;

        ConfigParkour config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigParkour>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        /// <summary>Campioni dopo un vuoto, come quando Nerina è sul bordo.</summary>
        bool Scegli(out Vector3 velocita, params Vector3[] atterraggi)
        {
            var campioni = new List<Vector3> { SaltoTraTetti.Vuoto };
            campioni.AddRange(atterraggi);
            return SaltoTraTetti.Scegli(Vector3.zero, Vector3.forward, campioni, config, Gravita, out velocita);
        }

        bool ScegliTra(out Vector3 velocita, params Vector3[] campioni) =>
            SaltoTraTetti.Scegli(Vector3.zero, Vector3.forward, campioni, config, Gravita, out velocita);

        static Vector3 DoveAtterra(Vector3 velocita, float quota)
        {
            Assert.IsTrue(Traiettoria.TempoDiDiscesa(velocita.y, Gravita, quota, out var tempo), "il salto non arriva a quella quota");
            return Traiettoria.Punto(Vector3.zero, velocita, Gravita, tempo);
        }

        [Test]
        public void StessaQuota_AtterraOltreIlBordoDelMargine()
        {
            Assert.IsTrue(Scegli(out var velocita, new Vector3(0f, 0f, 3f)));
            var arrivo = DoveAtterra(velocita, 0f);
            Assert.AreEqual(3f + config.MargineAtterraggio, arrivo.z, Tolleranza);
            Assert.AreEqual(0f, arrivo.x, Tolleranza);
        }

        [Test]
        public void VelocitaVerticale_EQuellaDelSaltoTraTetti()
        {
            Scegli(out var velocita, new Vector3(0f, 0f, 3f));
            Assert.AreEqual(Traiettoria.VelocitaPerAltezza(config.AltezzaSalto, Gravita), velocita.y, Tolleranza);
        }

        [Test]
        public void TettoVicino_RallentaPerNonSuperarlo()
        {
            Assert.IsTrue(Scegli(out var velocita, new Vector3(0f, 0f, 1.2f)));
            Assert.AreEqual(1.2f + config.MargineAtterraggio, DoveAtterra(velocita, 0f).z, Tolleranza);
        }

        [Test]
        public void TettoPiuAlto_AtterraAllaSuaQuota()
        {
            Assert.IsTrue(Scegli(out var velocita, new Vector3(0f, 0.5f, 2.5f)));
            Assert.AreEqual(2.5f + config.MargineAtterraggio, DoveAtterra(velocita, 0.5f).z, Tolleranza);
        }

        [Test]
        public void CorreggeAncheDiLato()
        {
            Assert.IsTrue(Scegli(out var velocita, new Vector3(0.6f, 0f, 3f)));
            var arrivo = DoveAtterra(velocita, 0f);
            Assert.AreEqual(0.6f, arrivo.x, Tolleranza);
            Assert.AreEqual(3f + config.MargineAtterraggio, arrivo.z, Tolleranza);
        }

        [Test]
        public void SceglieIlTettoPiuVicino()
        {
            Assert.IsTrue(Scegli(out var velocita, new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, 2.5f)));
            Assert.AreEqual(2.5f + config.MargineAtterraggio, DoveAtterra(velocita, 0f).z, Tolleranza);
        }

        [Test]
        public void TroppoLontano_NonSalta() => Assert.IsFalse(Scegli(out _, new Vector3(0f, 0f, 20f)));

        [Test]
        public void StradaMoltoPiuInBasso_NonEUnAtterraggio() =>
            Assert.IsFalse(Scegli(out _, new Vector3(0f, -config.DiscesaMassima - 1f, 3f)));

        [Test]
        public void TettoTroppoAlto_NonEUnAtterraggio() =>
            Assert.IsFalse(Scegli(out _, new Vector3(0f, config.SalitaMassima + 0.5f, 3f)));

        [Test]
        public void TroppoVicinoODietro_NonEUnAtterraggio() =>
            Assert.IsFalse(Scegli(out _, new Vector3(0f, 0f, config.DistanzaMinimaSalto * 0.5f), new Vector3(0f, 0f, -3f)));

        const float AltezzaMani = 1.55f;

        bool VersoUnBordo(out Vector3 velocita, params Vector3[] atterraggi)
        {
            var campioni = new List<Vector3> { SaltoTraTetti.Vuoto };
            campioni.AddRange(atterraggi);
            return SaltoTraTetti.VersoUnBordo(Vector3.zero, Vector3.forward, campioni, config, Gravita, AltezzaMani, out velocita);
        }

        [Test]
        public void TroppoLontanoPerAtterrare_SiSaltaAlMassimoVersoIlBordo()
        {
            var tetto = new Vector3(0f, 0.5f, 5.5f);
            Assert.IsFalse(Scegli(out _, tetto));
            Assert.IsTrue(VersoUnBordo(out var velocita, tetto));
            Assert.AreEqual(config.VelocitaSaltoMassima, new Vector3(velocita.x, 0f, velocita.z).magnitude, Tolleranza);
            Assert.AreEqual(Traiettoria.VelocitaPerAltezza(config.AltezzaSalto, Gravita), velocita.y, Tolleranza);
        }

        [Test]
        public void VersoUnBordo_LeManiArrivanoAllaCima()
        {
            var tetto = new Vector3(0f, 0.5f, 5.5f);
            VersoUnBordo(out var velocita, tetto);
            var tempo = tetto.z / velocita.z;
            Assert.GreaterOrEqual(Traiettoria.Punto(Vector3.zero, velocita, Gravita, tempo).y + AltezzaMani, tetto.y);
        }

        [Test]
        public void VersoUnBordo_TroppoLontano_NonSalta() => Assert.IsFalse(VersoUnBordo(out _, new Vector3(0f, 0f, 12f)));

        [Test]
        public void VersoUnBordo_TroppoAlto_NonSalta() => Assert.IsFalse(VersoUnBordo(out _, new Vector3(0f, 3f, 3f)));

        [Test]
        public void VersoUnBordo_SenzaVuoto_NonSalta() =>
            Assert.IsFalse(SaltoTraTetti.VersoUnBordo(Vector3.zero, Vector3.forward, new List<Vector3> { new(0f, 0.5f, 5.5f) },
                config, Gravita, AltezzaMani, out _));

        [Test]
        public void SenzaAtterraggi_NonSalta() => Assert.IsFalse(Scegli(out _));

        [Test]
        public void SenzaVuoto_IlTettoSucuiCorreNonEUnAtterraggio() =>
            Assert.IsFalse(ScegliTra(out _, new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, 2.5f)));

        [Test]
        public void PrimaDelVuoto_NonConta()
        {
            Assert.IsTrue(ScegliTra(out var velocita, new Vector3(0f, 0f, 1.5f), SaltoTraTetti.Vuoto, new Vector3(0f, 0f, 3f)));
            Assert.AreEqual(3f + config.MargineAtterraggio, DoveAtterra(velocita, 0f).z, Tolleranza);
        }
    }
}
