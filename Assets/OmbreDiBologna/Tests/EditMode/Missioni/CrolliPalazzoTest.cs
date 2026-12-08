using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I crolli a tempo del palazzo: ogni tratto ha il suo istante, il preavviso di polvere e tremore e un volume in
    /// pianta e quota; chi è dentro il volume quando il tratto crolla prende danno, e l'ultimo crollo è la scadenza
    /// dell'obiettivo del salvataggio.
    /// </summary>
    public class CrolliPalazzoTest
    {
        readonly List<Object> daDistruggere = new();
        ConfigGuasto config;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigGuasto>();
            daDistruggere.Add(config);
        }

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        static ImprontaLuogo Palazzo() => new(new Vector2(0f, 0f), 180f, 40f, 18f);

        PostiMissioneGuasto Posti() => PianoMissioneGuasto.Calcola(Palazzo(), 18f, 12f);

        [Test]
        public void Stato_IntattoPreavvisoCrollato()
        {
            var crolli = new CrolliPalazzo(config);
            crolli.Aggiungi(new TrattoCrollo("muro", 10f, 3f, Vector3.zero, new Vector3(5f, 5f, 5f)));

            Assert.AreEqual(StatoTratto.Intatto, crolli.StatoDi(crolli.Tratti[0], 6f));
            Assert.AreEqual(StatoTratto.Preavviso, crolli.StatoDi(crolli.Tratti[0], 8f));
            Assert.AreEqual(StatoTratto.Crollato, crolli.StatoDi(crolli.Tratti[0], 10f));
            Assert.AreEqual(StatoTratto.Crollato, crolli.StatoDi(crolli.Tratti[0], 30f));
        }

        [Test]
        public void IlVolume_ContieneSoloChiCiStaDentro()
        {
            var tratto = new TrattoCrollo("muro", 10f, 3f, new Vector3(1f, 2f, 3f), new Vector3(4f, 3f, 2f));

            Assert.IsTrue(tratto.Contiene(new Vector3(1f, 2f, 3f)));
            Assert.IsTrue(tratto.Contiene(new Vector3(5f, 5f, 5f)), "il bordo vale");
            Assert.IsFalse(tratto.Contiene(new Vector3(5.1f, 2f, 3f)), "un metro di là è fuori");
            Assert.IsFalse(tratto.Contiene(new Vector3(1f, 2f, 5.1f)));
            Assert.IsFalse(tratto.Contiene(new Vector3(1f, 5.1f, 3f)), "sopra il volume è fuori");
        }

        [Test]
        public void ChiIsNelVolumeQuandoCrolla_PrendeDanno()
        {
            var crolli = new CrolliPalazzo(config);
            crolli.Aggiungi(new TrattoCrollo("muro", 10f, 3f, new Vector3(0f, 0f, 0f), new Vector3(4f, 4f, 4f)));

            Assert.AreEqual(0f, crolli.DannoSubito(0f, 9f, Vector3.zero), "prima del crollo non c'è danno");
            Assert.AreEqual(0f, crolli.DannoSubito(0f, 9f, new Vector3(20f, 0f, 0f)), "fuori dal volume nessun danno");
            Assert.AreEqual(config.DannoDaCrollo, crolli.DannoSubito(9f, 10f, Vector3.zero),
                "dentro il volume al crollo prende il danno del tratto");
            Assert.AreEqual(0f, crolli.DannoSubito(11f, 12f, Vector3.zero), "il crollo conta una volta sola");
        }

        [Test]
        public void DueTrattiNelloStessoIntervallo_SommanoIlDanno()
        {
            var crolli = new CrolliPalazzo(config);
            crolli.Aggiungi(new TrattoCrollo("primo", 10f, 0f, Vector3.zero, new Vector3(4f, 4f, 4f)));
            crolli.Aggiungi(new TrattoCrollo("secondo", 10f, 0f, Vector3.zero, new Vector3(4f, 4f, 4f)));

            Assert.AreEqual(config.DannoDaCrollo * 2f, crolli.DannoSubito(9f, 10f, Vector3.zero));
        }

        [Test]
        public void IlPalazzo_CrollaATratti_ConLUltimoAllaScadenza()
        {
            var missione = MissioniDelGioco.IlGuasto();
            daDistruggere.Add(missione);
            var crolli = CrolliPalazzo.DelPalazzo(Posti(), 18f, config);

            Assert.AreEqual(4, crolli.Tratti.Count, "facciata, cortile, cappella e uscita sui tetti");

            var precedente = -1f;
            foreach (var tratto in crolli.Tratti)
            {
                Assert.That(tratto.Istante, Is.GreaterThan(precedente), "i crolli vengono in ordine");
                Assert.That(tratto.Preavviso, Is.GreaterThan(0f), "ogni tratto avverte prima");
                precedente = tratto.Istante;
            }

            Assert.AreEqual(missione.Obiettivi[3].TempoLimite, crolli.UltimoCrollo,
                "l'ultimo crollo coincide con lo scadere dell'obiettivo del salvataggio");
            Assert.AreEqual(MissioniDelGioco.SecondiDelCrollo, crolli.UltimoCrollo);
        }

        [Test]
        public void LaFacciataECoperta_DalPrimoCrollo()
        {
            var posti = Posti();
            var crolli = CrolliPalazzo.DelPalazzo(posti, 18f, config);

            Assert.IsTrue(crolli.Tratti[0].Contiene(posti.Folla), "la folla davanti alla facciata è nel primo tratto");
            Assert.IsFalse(crolli.Tratti[0].Contiene(new Vector3(500f, 0f, 500f)));
        }
    }
}
