using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Muro sul piano z = 0 che guarda verso -Z, con la cima a 2 m.</summary>
    public class RilevaBordoTest
    {
        const float Tolleranza = 1e-4f;
        const int IdMuro = 7;
        static readonly Vector3 Mani = new(0f, 1.8f, -0.3f);
        static readonly Vector3 PuntoMuro = new(0.2f, 1.8f, 0f);
        static readonly Vector3 PuntoCima = new(0.2f, 2f, 0.15f);

        ConfigParkour config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigParkour>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        bool Valuta(Vector3 normaleMuro, Vector3 puntoCima, Vector3 normaleCima, out PresaAppiglio presa) =>
            RilevaBordo.Valuta(PuntoMuro, normaleMuro, puntoCima, normaleCima, Mani, IdMuro, config, out presa);

        [Test]
        public void MuroDrittoECimaPiana_DaUnaPresaConSommita()
        {
            Assert.IsTrue(Valuta(Vector3.back, PuntoCima, Vector3.up, out var presa));
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0.2f, 2f, 0f), presa.Centro), Tolleranza);
            Assert.AreEqual(0f, Vector3.Distance(Vector3.back, presa.Normale), Tolleranza);
            Assert.IsTrue(presa.Sommita);
            Assert.AreEqual(IdMuro, presa.Id);
        }

        [Test]
        public void MuroInclinato_NonEUnBordo() =>
            Assert.IsFalse(Valuta(new Vector3(0f, 0.7f, -0.7f).normalized, PuntoCima, Vector3.up, out _));

        [Test]
        public void CimaTroppoRipida_NonEUnBordo() =>
            Assert.IsFalse(Valuta(Vector3.back, PuntoCima, Quaternion.Euler(60f, 0f, 0f) * Vector3.up, out _));

        [Test]
        public void CimaTroppoSopraLeMani_NonEUnBordo() =>
            Assert.IsFalse(Valuta(Vector3.back, new Vector3(0.2f, Mani.y + config.SopraMani + 0.1f, 0.15f), Vector3.up, out _));

        [Test]
        public void CimaSottoLeMani_NonEUnBordo() =>
            Assert.IsFalse(Valuta(Vector3.back, new Vector3(0.2f, Mani.y - 0.1f, 0.15f), Vector3.up, out _));
    }
}
