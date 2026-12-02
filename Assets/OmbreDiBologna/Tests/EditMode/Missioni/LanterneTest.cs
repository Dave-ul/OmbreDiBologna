using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le lanterne di ronda della missione 4: accese pesano sulla vista delle guardie vicine, e si spengono con il
    /// coltello da lontano o a mano da vicino; il resto della vista resta com'era.
    /// </summary>
    public class LanterneTest
    {
        static ConfigLanterne Config()
        {
            var config = ScriptableObject.CreateInstance<ConfigLanterne>();
            config.RaggioLuce = 15f;
            config.PesoLuce = 0.75f;
            config.DistanzaAMano = 2f;
            config.PortataColtello = 15f;
            return config;
        }

        static LanternaDiRonda Lanterna() => new()
        {
            Posizione = new Vector3(3f, 2.6f, 0f),
            Accesa = true,
        };

        [Test]
        public void Accesa_PesaSullaVistaDellaGuardiaVicina()
        {
            var config = Config();
            try
            {
                var lanterna = Lanterna();
                var occhi = new Vector3(0f, 1.6f, 0f);

                var scura = lanterna.VisibilitaAllaLuce(0.2f, occhi, config);
                lanterna.Spegni(TipoSpegnimento.Coltello, occhi, config);
                var chiara = lanterna.VisibilitaAllaLuce(0.2f, occhi, config);

                Assert.That(scura, Is.GreaterThan(0.2f), "la lanterna accesa fa vedere di più");
                Assert.That(chiara, Is.EqualTo(0.2f).Within(0.01f), "spenta la vista torna com'era");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Lontano_LaLanternaNonCambiaLaVista()
        {
            var config = Config();
            try
            {
                var lanterna = Lanterna();
                var occhi = new Vector3(0f, 1.6f, -40f);

                Assert.AreEqual(0f, lanterna.Luce(occhi, config), 0.001f);
                Assert.AreEqual(0.2f, lanterna.VisibilitaAllaLuce(0.2f, occhi, config), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void AMMano_VicinoSiSpegne_LontanoNo()
        {
            var config = Config();
            var lanterna = Lanterna();
            try
            {
                Assert.AreEqual(EsitoSpegnimento.TroppoLontano,
                    lanterna.Spegni(TipoSpegnimento.AMano, new Vector3(3f, 0f, 5f), config));
                Assert.IsTrue(lanterna.Accesa);

                Assert.AreEqual(EsitoSpegnimento.Spenta,
                    lanterna.Spegni(TipoSpegnimento.AMano, new Vector3(3f, 0f, 0.5f), config));
                Assert.IsFalse(lanterna.Accesa);
                Assert.AreEqual(EsitoSpegnimento.GiaSpenta,
                    lanterna.Spegni(TipoSpegnimento.Coltello, new Vector3(0f, 0f, 0f), config));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ConIlColtello_SiSpegneAncheDaLontano_MaNonOltreLaPortata()
        {
            var config = Config();
            var lanterna = Lanterna();
            try
            {
                Assert.AreEqual(EsitoSpegnimento.TroppoLontano,
                    lanterna.Spegni(TipoSpegnimento.Coltello, new Vector3(30f, 0f, 0f), config));
                Assert.IsTrue(lanterna.Accesa);

                Assert.AreEqual(EsitoSpegnimento.Spenta,
                    lanterna.Spegni(TipoSpegnimento.Coltello, new Vector3(10f, 0f, 0f), config));
                Assert.IsFalse(lanterna.Accesa);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
