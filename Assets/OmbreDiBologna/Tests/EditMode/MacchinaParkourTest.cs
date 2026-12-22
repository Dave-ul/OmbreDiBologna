using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class MacchinaParkourTest
    {
        const float Tolleranza = 1e-3f;
        const float Passo = 1f / 60f;
        const float VelocitaCorsa = 6f;
        const float QuotaCima = 1f;
        static readonly Vector3 Piedi = Vector3.zero;
        static readonly Vector3 OltreLOstacolo = new(0f, 0f, 2f);
        static readonly Vector3 SopraLOstacolo = new(0f, QuotaCima, 1.2f);

        ConfigParkour config;
        MacchinaParkour macchina;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigParkour>();
            macchina = new MacchinaParkour(config);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        bool Volteggia() => macchina.Inizia(TipoOstacolo.Volteggio, Piedi, OltreLOstacolo, QuotaCima, Vector3.forward, VelocitaCorsa);

        bool Sali() => macchina.Inizia(TipoOstacolo.Salita, Piedi, SopraLOstacolo, QuotaCima, Vector3.forward, VelocitaCorsa);

        void Ripeti(float secondi)
        {
            for (var t = 0f; t < secondi; t += Passo) macchina.Aggiorna(Passo);
        }

        [Test]
        public void AllInizio_ELibera()
        {
            Assert.AreEqual(StatoParkour.Libera, macchina.Stato);
            Assert.IsFalse(macchina.Attiva);
        }

        [Test]
        public void Volteggio_Parte()
        {
            Assert.IsTrue(Volteggia());
            Assert.AreEqual(StatoParkour.Volteggio, macchina.Stato);
            Assert.IsTrue(macchina.Attiva);
        }

        [Test]
        public void SenzaOstacolo_NonParte()
        {
            Assert.IsFalse(macchina.Inizia(TipoOstacolo.Nessuno, Piedi, OltreLOstacolo, QuotaCima, Vector3.forward, VelocitaCorsa));
            Assert.IsFalse(macchina.Attiva);
        }

        [Test]
        public void Volteggio_IPiediPassanoSopraLaCima()
        {
            Volteggia();
            var piuAlto = float.MinValue;
            for (var t = 0f; t < config.DurataVolteggio; t += Passo)
            {
                macchina.Aggiorna(Passo);
                piuAlto = Mathf.Max(piuAlto, macchina.PosizioneCorpo.y);
            }
            Assert.GreaterOrEqual(piuAlto, QuotaCima);
        }

        [Test]
        public void Volteggio_FinisceAllArrivo()
        {
            Volteggia();
            Ripeti(config.DurataVolteggio + Passo);
            Assert.AreEqual(StatoParkour.Libera, macchina.Stato);
            Assert.AreEqual(0f, Vector3.Distance(OltreLOstacolo, macchina.PosizioneCorpo), Tolleranza);
        }

        [Test]
        public void AppenaFinita_SoloNelFotogrammaDellArrivo()
        {
            Volteggia();
            var volte = 0;
            for (var t = 0f; t < config.DurataVolteggio * 2f; t += Passo)
            {
                macchina.Aggiorna(Passo);
                if (macchina.AppenaFinita) volte++;
            }
            Assert.AreEqual(1, volte);
        }

        [Test]
        public void Volteggio_EsceConLaVelocitaDiCorsa()
        {
            Volteggia();
            Assert.AreEqual(0f, Vector3.Distance(Vector3.forward * VelocitaCorsa, macchina.VelocitaUscita), Tolleranza);
        }

        [Test]
        public void Salita_ArrivaSopraERallenta()
        {
            Assert.IsTrue(Sali());
            Assert.AreEqual(StatoParkour.Salita, macchina.Stato);
            Ripeti(config.DurataSalita + Passo);
            Assert.AreEqual(0f, Vector3.Distance(SopraLOstacolo, macchina.PosizioneCorpo), Tolleranza);
            Assert.AreEqual(VelocitaCorsa * config.FattoreUscitaSalita, macchina.VelocitaUscita.magnitude, Tolleranza);
        }

        [Test]
        public void Imbardata_GuardaInAvanti()
        {
            macchina.Inizia(TipoOstacolo.Volteggio, Piedi, new Vector3(2f, 0f, 0f), QuotaCima, Vector3.right, VelocitaCorsa);
            Assert.AreEqual(90f, macchina.Imbardata, Tolleranza);
        }

        [Test]
        public void MentreEAttiva_NonRiparte()
        {
            Volteggia();
            Assert.IsFalse(Sali());
            Assert.AreEqual(StatoParkour.Volteggio, macchina.Stato);
        }

        [Test]
        public void Progresso_CresceLungoIlTragittoETornaAZero()
        {
            Assert.AreEqual(0f, macchina.Progresso);
            Assert.IsTrue(Volteggia());
            Assert.AreEqual(0f, macchina.Progresso, Tolleranza);

            macchina.Aggiorna(config.DurataVolteggio * 0.5f);
            Assert.AreEqual(0.5f, macchina.Progresso, Tolleranza);

            macchina.Aggiorna(config.DurataVolteggio * 0.5f + Passo);
            Assert.AreEqual(StatoParkour.Libera, macchina.Stato);
            Assert.AreEqual(0f, macchina.Progresso, Tolleranza);
        }
    }
}
