using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class SguardoOrbitaleTest
    {
        const float Tolleranza = 1e-3f;

        ConfigTelecamera config;
        SguardoOrbitale sguardo;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigTelecamera>();
            sguardo = new SguardoOrbitale(config);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void ParteDalBeccheggioIniziale()
        {
            Assert.AreEqual(config.BeccheggioIniziale, sguardo.Beccheggio, Tolleranza);
            Assert.AreEqual(0f, sguardo.Imbardata, Tolleranza);
        }

        [Test]
        public void Orienta_PortaLImbardataEAvvolge()
        {
            sguardo.Orienta(270f);
            Assert.AreEqual(-90f, sguardo.Imbardata, Tolleranza);
            Assert.AreEqual(config.BeccheggioIniziale, sguardo.Beccheggio, Tolleranza, "il beccheggio non cambia");
        }

        [Test]
        public void Mouse_UsaLaSensibilita()
        {
            sguardo.Ruota(new Vector2(10f, 0f), Vector2.zero, 0f);
            Assert.AreEqual(10f * config.SensibilitaMouse, sguardo.Imbardata, Tolleranza);
        }

        [Test]
        public void Stick_DipendeDalTempo()
        {
            const float Dt = 0.5f;
            sguardo.Ruota(Vector2.zero, new Vector2(1f, 0f), Dt);
            Assert.AreEqual(config.VelocitaStick.x * Dt, sguardo.Imbardata, Tolleranza);
        }

        [Test]
        public void MouseInSu_AlzaLoSguardo_CioeAbbassaIlBeccheggio()
        {
            sguardo.Ruota(new Vector2(0f, 5f), Vector2.zero, 0f);
            Assert.Less(sguardo.Beccheggio, config.BeccheggioIniziale);
        }

        [Test]
        public void AsseInvertito_RibaltaIlVerticale()
        {
            config.InvertiVerticale = true;
            sguardo.Ruota(new Vector2(0f, 5f), Vector2.zero, 0f);
            Assert.Greater(sguardo.Beccheggio, config.BeccheggioIniziale);
        }

        [Test]
        public void Beccheggio_RestaNeiLimiti()
        {
            sguardo.Ruota(new Vector2(0f, -100000f), Vector2.zero, 0f);
            Assert.AreEqual(config.BeccheggioMassimo, sguardo.Beccheggio, Tolleranza);
            sguardo.Ruota(new Vector2(0f, 100000f), Vector2.zero, 0f);
            Assert.AreEqual(config.BeccheggioMinimo, sguardo.Beccheggio, Tolleranza);
        }

        [Test]
        public void Imbardata_SiAvvolgeTraMenoEPiu180()
        {
            sguardo.Ruota(new Vector2(200f / config.SensibilitaMouse, 0f), Vector2.zero, 0f);
            Assert.AreEqual(-160f, sguardo.Imbardata, Tolleranza);
        }

        [Test]
        public void Configurazione_LimitiCoerenti()
        {
            Assert.Less(config.BeccheggioMinimo, config.BeccheggioIniziale);
            Assert.Less(config.BeccheggioIniziale, config.BeccheggioMassimo);
            Assert.Greater(config.Distanza, config.DistanzaMinima);
        }
    }
}
