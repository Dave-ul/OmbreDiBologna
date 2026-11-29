using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>La mira della corda con il rampino e la salita rapida che porta Lucio aggrappato alla presa.</summary>
    public class RampinoTest
    {
        const float Tolleranza = 1e-3f;
        const float Passo = 1f / 60f;
        static readonly Vector3 Mani = new(0f, 1.55f, 0f);
        static readonly Vector3 SopraIlBordo = new(0f, 5f, 5f);

        ConfigAttrezzi config;
        ConfigArrampicata arrampicata;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigAttrezzi>();
            arrampicata = ScriptableObject.CreateInstance<ConfigArrampicata>();
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(arrampicata);
        }

        static PresaAppiglio Presa(int id, Vector3 centro, float larghezza = 0f) =>
            new(id, centro, Vector3.back, larghezza, false);

        static Vector3 Verso(Vector3 punto) => (punto - Mani).normalized;

        static bool Libera(Vector3 da, Vector3 a) => true;

        bool Mira(IReadOnlyList<PresaAppiglio> candidati, Vector3 mira, out PresaAppiglio scelta, out float scostamento,
            System.Func<Vector3, Vector3, bool> linea = null) =>
            MiraRampino.Scegli(Mani, mira, candidati, config, linea ?? Libera, out scelta, out scostamento);

        [Test]
        public void SceglieLaPresaPiuAlta()
        {
            var candidati = new[] { Presa(1, new Vector3(0f, 4f, 5f)), Presa(2, new Vector3(0f, 6f, 5f)) };
            Assert.IsTrue(Mira(candidati, Verso(SopraIlBordo), out var scelta, out _));
            Assert.AreEqual(2, scelta.Id);
        }

        [Test]
        public void AParitaDiAltezzaVinceLaPiuVicinaAllAsse()
        {
            var asse = new Vector3(0f, 5f, 5f);
            var candidati = new[] { Presa(1, asse + new Vector3(2f, 0f, 0f)), Presa(2, asse) };
            Assert.IsTrue(Mira(candidati, Verso(asse), out var scelta, out _));
            Assert.AreEqual(2, scelta.Id);
        }

        [Test]
        public void FuoriPortataNonSiPrende()
        {
            var lontana = new Vector3(0f, 5f, 20f);
            Assert.IsFalse(Mira(new[] { Presa(1, lontana) }, Verso(lontana), out _, out _));
        }

        [Test]
        public void FuoriDallAngoloDiMiraNonSiPrende()
        {
            var fuori = new Vector3(12f, 8f, 5f);
            Assert.IsFalse(Mira(new[] { Presa(1, fuori) }, Verso(SopraIlBordo), out _, out _));
        }

        [Test]
        public void SottoLAltezzaMinimaNonSiPrende()
        {
            var bassa = new Vector3(0f, Mani.y + config.Corda.AltezzaMinima - 0.1f, 5f);
            Assert.IsFalse(Mira(new[] { Presa(1, bassa) }, Verso(bassa), out _, out _));
        }

        [Test]
        public void ProprioSullAltezzaMinimaSiPrende()
        {
            var bassa = new Vector3(0f, Mani.y + config.Corda.AltezzaMinima, 5f);
            Assert.IsTrue(Mira(new[] { Presa(1, bassa) }, Verso(bassa), out var scelta, out _));
            Assert.AreEqual(1, scelta.Id);
        }

        [Test]
        public void ConLaLineaBloccataNonSiPrende()
        {
            Assert.IsFalse(Mira(new[] { Presa(1, SopraIlBordo) }, Verso(SopraIlBordo), out _, out _, (_, _) => false));
        }

        [Test]
        public void LaLineaLiberaVale()
        {
            Assert.IsTrue(Mira(new[] { Presa(1, SopraIlBordo) }, Verso(SopraIlBordo), out var scelta, out _,
                (da, a) => da == Mani && Vector3.Distance(a, SopraIlBordo) < Tolleranza));
            Assert.AreEqual(1, scelta.Id);
        }

        [Test]
        public void SenzaCandidatiNonSiPrende()
        {
            Assert.IsFalse(Mira(new PresaAppiglio[0], Verso(SopraIlBordo), out _, out _));
            Assert.IsFalse(MiraRampino.Scegli(Mani, Vector3.zero, new[] { Presa(1, SopraIlBordo) }, config, Libera,
                out _, out _), "senza direzione di mira non si mira");
        }

        [Test]
        public void DietroLeSpalleNonSiPrende()
        {
            Assert.IsFalse(Mira(new[] { Presa(1, new Vector3(0f, 5f, -5f)) }, Verso(SopraIlBordo), out _, out _));
        }

        [Test]
        public void SceglieIlPuntoDelBordoPiuVicinoAlleMani()
        {
            var presa = Presa(1, new Vector3(3f, 5f, 0f), larghezza: 10f);
            Assert.IsTrue(MiraRampino.Scegli(Mani, Vector3.up, new[] { presa }, config, Libera, out var scelta,
                out var scostamento));
            Assert.AreEqual(1, scelta.Id);
            Assert.AreEqual(-3f, scostamento, Tolleranza, "le mani vanno sul punto del bordo più vicino");
        }

        [Test]
        public void AggrappatiA_PortaAllaPresaELasciaAggrappato()
        {
            var macchina = new MacchinaArrampicata(arrampicata);
            var presa = Presa(7, new Vector3(0f, 5f, 0f));
            macchina.Aggiorna(new IngressoArrampicata { Piedi = Vector3.zero, Avanti = Vector3.forward }, Passo);
            Assert.IsTrue(macchina.AggrappatiA(presa, config.Corda.VelocitaSalita));
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);

            for (var t = 0f; t < 2f && macchina.Stato != StatoArrampicata.Aggrappato; t += Passo)
                macchina.Aggiorna(new IngressoArrampicata(), Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.AreEqual(7, macchina.Presa.Id);
            var atteso = presa.Punto(0f) + presa.Normale * arrampicata.DistanzaDalMuro - Vector3.up * arrampicata.AltezzaMani;
            Assert.AreEqual(0f, Vector3.Distance(atteso, macchina.PosizioneCorpo), Tolleranza);
        }

        [Test]
        public void AggrappatiA_SalePiuInFrettaDeiPassi()
        {
            var macchina = new MacchinaArrampicata(arrampicata);
            var presa = Presa(1, new Vector3(0f, 5f, 0f));
            macchina.Aggiorna(new IngressoArrampicata { Piedi = Vector3.zero, Avanti = Vector3.forward }, Passo);
            var distanza = Vector3.Distance(Vector3.zero,
                presa.Punto(0f) + presa.Normale * arrampicata.DistanzaDalMuro - Vector3.up * arrampicata.AltezzaMani);
            var aMano = distanza / arrampicata.VelocitaArrampicata;
            var salita = 0f;
            macchina.AggrappatiA(presa, config.Corda.VelocitaSalita);
            while (macchina.Stato != StatoArrampicata.Aggrappato && salita < aMano)
            {
                macchina.Aggiorna(new IngressoArrampicata(), Passo);
                salita += Passo;
            }
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.Less(salita, aMano, "il rampino tira su più in fretta della salita a mano");
        }

        [Test]
        public void AggrappatiA_DaAppesoNonRiparte()
        {
            var macchina = new MacchinaArrampicata(arrampicata);
            var presa = Presa(1, new Vector3(0f, 5f, 0f));
            macchina.Aggiorna(new IngressoArrampicata { Piedi = Vector3.zero, Avanti = Vector3.forward }, Passo);
            Assert.IsTrue(macchina.AggrappatiA(presa, config.Corda.VelocitaSalita));
            Assert.IsFalse(macchina.AggrappatiA(Presa(2, new Vector3(0f, 8f, 0f)), config.Corda.VelocitaSalita),
                "mentre sale non si riparte");
            for (var t = 0f; t < 2f && macchina.Stato != StatoArrampicata.Aggrappato; t += Passo)
                macchina.Aggiorna(new IngressoArrampicata(), Passo);
            Assert.IsFalse(macchina.AggrappatiA(Presa(2, new Vector3(0f, 8f, 0f)), config.Corda.VelocitaSalita),
                "già aggrappato non si riparte");
        }
    }
}
