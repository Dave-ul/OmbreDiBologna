using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>La sensibilità delle opzioni è un moltiplicatore d'istanza: la config della telecamera non si tocca.</summary>
    public class SensibilitaTest
    {
        ConfigTelecamera config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigTelecamera>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void DiPartenza_IlMoltiplicatoreEUno()
        {
            Assert.AreEqual(1f, new SguardoOrbitale(config).Sensibilita, 1e-6f);
        }

        [Test]
        public void ImpostaSensibilita_RaddoppiaIlGiroSenzaToccareLaConfig()
        {
            var sguardo = new SguardoOrbitale(config);
            sguardo.ImpostaSensibilita(2f);
            sguardo.Ruota(new Vector2(100f, 0f), Vector2.zero, 1f);
            Assert.AreEqual(200f * config.SensibilitaMouse, sguardo.Imbardata, 1e-3f);
            Assert.AreEqual(0.12f, config.SensibilitaMouse, 1e-6f, "la config resta com'era");
        }

        [Test]
        public void ImpostaSensibilita_MoltiplicaAncheLoStick()
        {
            var sguardo = new SguardoOrbitale(config);
            sguardo.ImpostaSensibilita(3f);
            sguardo.Ruota(Vector2.zero, new Vector2(1f, 0f), 0.1f);
            Assert.AreEqual(3f * config.VelocitaStick.x * 0.1f, sguardo.Imbardata, 1e-2f);
        }

        [Test]
        public void ImpostaSensibilita_NegativaOAZero_NonGiraLoSguardo()
        {
            var sguardo = new SguardoOrbitale(config);
            sguardo.ImpostaSensibilita(-2f);
            sguardo.Ruota(new Vector2(100f, 0f), Vector2.zero, 1f);
            Assert.AreEqual(0f, sguardo.Imbardata, 1e-3f, "una sensibilità assurda non deve rovesciare il mouse");
        }
    }
}
