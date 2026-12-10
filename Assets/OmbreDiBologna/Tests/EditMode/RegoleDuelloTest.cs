using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il duello di Ferracane: è sempre in guardia e para i colpi semplici da qualunque lato, non si abbatte con un attacco
    /// silenzioso e si apre solo quando Lucio gli para un colpo. Servono i contrattacchi di <see cref="ConfigRitorno"/> per
    /// vincerlo, e l'apertura dura poco.
    /// </summary>
    public class RegoleDuelloTest
    {
        const float Tolleranza = 1e-3f;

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

        [Test]
        public void UnColpoSemplice_EBloccatoAncheDiLato()
        {
            var duello = new RegoleDuello(config);

            // Non c'è un arco di difesa: la regola non riceve nemmeno il lato da cui arriva il colpo.
            Assert.AreEqual(EsitoDuello.Parato, duello.ColpoDiLucio());
            Assert.AreEqual(EsitoDuello.Parato, duello.ColpoDiLucio());
            Assert.AreEqual(0, duello.Contrattacchi);
            Assert.IsFalse(duello.Aperto);
        }

        [Test]
        public void LaParataDiLucio_LoSbilanciaEIlContrattaccoVaASegno()
        {
            var duello = new RegoleDuello(config);

            duello.ParataDiLucio();
            Assert.IsTrue(duello.Aperto, "la parata di Lucio lo sbilancia");

            Assert.AreEqual(EsitoDuello.Colpito, duello.ColpoDiLucio());
            Assert.AreEqual(1, duello.Contrattacchi);
            Assert.IsFalse(duello.Aperto, "l'apertura si chiude con il colpo");
            Assert.AreEqual(EsitoDuello.Parato, duello.ColpoDiLucio(), "tornato in guardia para di nuovo");
        }

        [Test]
        public void ServonoIContrattacchiDelConfigPerVincerlo()
        {
            var duello = new RegoleDuello(config);
            Assert.That(config.ContrattacchiPerVincerlo, Is.GreaterThanOrEqualTo(2), "un duello, non un colpo solo");

            for (var i = 0; i < config.ContrattacchiPerVincerlo; i++)
            {
                duello.ParataDiLucio();
                var ultimo = i == config.ContrattacchiPerVincerlo - 1;
                Assert.AreEqual(ultimo ? EsitoDuello.Abbattuto : EsitoDuello.Colpito, duello.ColpoDiLucio(),
                    $"contrattacco {i + 1}");
                Assert.AreEqual(i + 1, duello.Contrattacchi);
            }

            Assert.IsTrue(duello.Abbattuto);
            Assert.AreEqual(EsitoDuello.Rifiutato, duello.ColpoDiLucio(), "abbattuto non si colpisce più");
        }

        [Test]
        public void LAttaccoFurtivo_ERifiutatoSenzaToccareIlDuello()
        {
            var duello = new RegoleDuello(config);

            Assert.AreEqual(EsitoDuello.Rifiutato, duello.AttaccoFurtivo());
            Assert.AreEqual(0, duello.Contrattacchi);
            Assert.IsFalse(duello.Aperto);
            Assert.IsFalse(duello.Abbattuto);
        }

        [Test]
        public void LApertura_ScadeSeLucioNonColpisce()
        {
            var duello = new RegoleDuello(config);

            duello.ParataDiLucio();
            duello.Aggiorna(config.AperturaDuellante + 0.01f);

            Assert.IsFalse(duello.Aperto);
            Assert.AreEqual(EsitoDuello.Parato, duello.ColpoDiLucio());
            Assert.AreEqual(0, duello.Contrattacchi);
        }

        [Test]
        public void Ferracane_HaPiuSaluteDiUnaGuardia()
        {
            var combattimento = ScriptableObject.CreateInstance<ConfigCombattimento>();
            daDistruggere.Add(combattimento);

            Assert.That(config.SaluteDuellante, Is.GreaterThan(combattimento.SaluteGuardia));
            Assert.AreEqual(config.SaluteDuellante, new RegoleDuello(config).SaluteMassima, Tolleranza);
        }
    }
}
