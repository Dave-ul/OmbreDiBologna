using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La statua di Giulio II tirata giù dalla facciata di San Petronio: prima oscilla, poi cade ruotando sul perno della base
    /// e arriva al punto previsto in piazza. Il rumore e la polvere sono l'evento d'impatto, che arriva una volta sola.
    /// </summary>
    public class CadutaStatuaTest
    {
        const float Passo = 0.05f;
        const float Tolleranza = 1e-2f;

        /// <summary>La base della statua sulla facciata, a 30 m, e il punto dove deve fermarsi in piazza.</summary>
        static readonly Vector3 Perno = new(0f, 30f, 0f);
        static readonly Vector3 Terra = new(0f, 0f, 30f);
        const float Altezza = 6f;
        static readonly Vector3 CimaInPiedi = Perno + Vector3.up * Altezza;

        readonly List<Object> daDistruggere = new();
        ConfigRitorno config;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigRitorno>();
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

        CadutaStatua Nuova() => new(config, Perno, Altezza, Terra);

        List<EventoCadutaStatua> FaiCadere(CadutaStatua statua, out int inizio, out int impatti)
        {
            var eventi = new List<EventoCadutaStatua>();
            inizio = 0;
            impatti = 0;
            var totale = config.OscillazioneStatua + config.CadutaStatua + 3f;
            for (var t = 0f; t < totale; t += Passo)
            {
                var evento = statua.Aggiorna(Passo);
                if (evento == EventoCadutaStatua.Nessuno) continue;
                eventi.Add(evento);
                if (evento == EventoCadutaStatua.InizioCaduta) inizio++;
                if (evento == EventoCadutaStatua.Impatto) impatti++;
            }
            return eventi;
        }

        [Test]
        public void SenzaIlVia_RestaFerma()
        {
            var statua = Nuova();

            Assert.AreEqual(FaseCadutaStatua.Ferma, statua.Fase);
            Assert.AreEqual(EventoCadutaStatua.Nessuno, statua.Aggiorna(1f));
            Assert.AreEqual(0f, statua.Angolo, Tolleranza);
        }

        [Test]
        public void PrimaOscilla_PoiCominciaACadere()
        {
            var statua = Nuova();
            statua.Avvia();
            Assert.AreEqual(FaseCadutaStatua.Oscillazione, statua.Fase);

            var eventi = new List<EventoCadutaStatua>();
            for (var t = 0f; t < config.OscillazioneStatua - 0.1f; t += Passo)
                eventi.Add(statua.Aggiorna(Passo));
            CollectionAssert.DoesNotContain(eventi, EventoCadutaStatua.InizioCaduta,
                "finché oscilla non comincia a cadere");

            Assert.AreEqual(EventoCadutaStatua.InizioCaduta, statua.Aggiorna(0.2f));
            Assert.AreEqual(FaseCadutaStatua.Caduta, statua.Fase);
        }

        [Test]
        public void AMetaCaduta_LaStatuaEInRotazione()
        {
            var statua = Nuova();
            statua.Avvia();
            statua.Aggiorna(config.OscillazioneStatua);
            statua.Aggiorna(config.CadutaStatua * 0.5f);

            Assert.That(statua.Angolo, Is.GreaterThan(0f).And.LessThan(90f), "inclinata ma non ancora a terra");
            Assert.That(statua.Cima.y, Is.GreaterThan(Terra.y).And.LessThan(CimaInPiedi.y), "a mezz'aria");
            Assert.That(statua.Cima.z, Is.GreaterThan(Perno.z).And.LessThan(Terra.z), "verso la piazza");
            Assert.AreNotEqual(FaseCadutaStatua.ATerra, statua.Fase);
        }

        [Test]
        public void AllaFine_ArrivaAlPuntoPrevisto()
        {
            var statua = Nuova();
            statua.Avvia();
            var eventi = FaiCadere(statua, out _, out _);

            Assert.AreEqual(FaseCadutaStatua.ATerra, statua.Fase);
            Assert.That(statua.Cima.x, Is.EqualTo(Terra.x).Within(Tolleranza), "la cima arriva dove il piano la aspetta");
            Assert.That(statua.Cima.y, Is.EqualTo(Terra.y).Within(Tolleranza));
            Assert.That(statua.Cima.z, Is.EqualTo(Terra.z).Within(Tolleranza));
            Assert.AreEqual(90f, statua.Angolo, Tolleranza);
            CollectionAssert.Contains(eventi, EventoCadutaStatua.Impatto);
        }

        [Test]
        public void GliEventi_ArrivanoUnaVoltaSola()
        {
            var statua = Nuova();
            statua.Avvia();
            FaiCadere(statua, out var inizio, out var impatti);

            Assert.AreEqual(1, inizio, "la caduta comincia una volta");
            Assert.AreEqual(1, impatti, "rumore e polvere una volta sola");

            // Anche continuando ad aggiornare non si ripetono.
            for (var t = 0f; t < 2f; t += Passo)
                Assert.AreEqual(EventoCadutaStatua.Nessuno, statua.Aggiorna(Passo));
        }
    }
}
