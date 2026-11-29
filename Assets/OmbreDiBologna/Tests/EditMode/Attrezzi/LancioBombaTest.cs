using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>La bomba parte con l'alzo della configurazione e sale se la telecamera guarda in basso, come i sassi.</summary>
    public class LancioBombaTest
    {
        const float Tolleranza = 1e-3f;
        ConfigAttrezzi config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigAttrezzi>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static float Alzo(Vector3 velocita) => Mathf.Asin(velocita.y / velocita.magnitude) * Mathf.Rad2Deg;

        [Test]
        public void AlBeccheggioNeutroUsaLAlzoDellaConfigurazione()
        {
            var velocita = LancioBomba.VelocitaIniziale(90f, config.Nube.BeccheggioNeutro, config);
            Assert.AreEqual(config.Nube.Velocita, velocita.magnitude, Tolleranza);
            Assert.AreEqual(config.Nube.Alzo, Alzo(velocita), Tolleranza);
            Assert.Greater(velocita.x, 0f, "imbardata 90 è verso +X");
        }

        [Test]
        public void TelecameraBassaAlzaIlTiroEAltaLoAbbassa()
        {
            var bassa = LancioBomba.VelocitaIniziale(0f, config.Nube.BeccheggioNeutro - 10f, config);
            Assert.AreEqual(config.Nube.Alzo + 10f, Alzo(bassa), Tolleranza);
            var alta = LancioBomba.VelocitaIniziale(0f, config.Nube.BeccheggioNeutro + 10f, config);
            Assert.AreEqual(config.Nube.Alzo - 10f, Alzo(alta), Tolleranza);
        }

        [Test]
        public void LAlzoRestaNeiLimiti()
        {
            var bassissimo = LancioBomba.VelocitaIniziale(0f, -90f, config);
            Assert.AreEqual(config.Nube.AlzoMassimo, Alzo(bassissimo), Tolleranza);
            var altissimo = LancioBomba.VelocitaIniziale(0f, 90f, config);
            Assert.AreEqual(config.Nube.AlzoMinimo, Alzo(altissimo), Tolleranza);
        }

        [Test]
        public void LaGittataBastaPerUnaBombaAiPiedi()
        {
            // A terra pari: v² sin(2θ) / g.
            var gittata = config.Nube.Velocita * config.Nube.Velocita * Mathf.Sin(2f * config.Nube.Alzo * Mathf.Deg2Rad) /
                          config.Nube.Gravita;
            Assert.That(gittata, Is.InRange(3f, 9f), "una bomba si getta a pochi passi, non come un sasso");
        }
    }
}
