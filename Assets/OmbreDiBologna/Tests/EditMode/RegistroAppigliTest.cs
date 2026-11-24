using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class RegistroAppigliTest
    {
        const float LatoCella = 4f;

        RegistroAppigli registro;
        List<PresaAppiglio> vicini;

        [SetUp]
        public void Prepara()
        {
            registro = new RegistroAppigli(LatoCella);
            vicini = new List<PresaAppiglio>();
        }

        [Test]
        public void TrovaSoloLePreseEntroIlRaggio()
        {
            var vicina = registro.Aggiungi(new Vector3(1, 2, 0), Vector3.back, 1f, false);
            registro.Aggiungi(new Vector3(30, 2, 0), Vector3.back, 1f, false);
            registro.Vicini(new Vector3(0, 2, 0), 2f, vicini);
            Assert.AreEqual(1, vicini.Count);
            Assert.AreEqual(vicina, vicini[0].Id);
        }

        [Test]
        public void UnBordoLungoSiTrovaDaUnaSuaEstremita()
        {
            registro.Aggiungi(new Vector3(0, 3, 0), Vector3.back, 20f, true);
            registro.Vicini(new Vector3(9.5f, 3, -0.5f), 1f, vicini);
            Assert.AreEqual(1, vicini.Count, "il bordo va da x = -10 a x = 10");
            Assert.IsTrue(vicini[0].Sommita);
        }

        [Test]
        public void NessunDoppioneQuandoLaPresaStaInPiuCelle()
        {
            registro.Aggiungi(new Vector3(0, 3, 0), Vector3.back, 20f, false);
            registro.Vicini(new Vector3(0, 3, 0), 12f, vicini);
            Assert.AreEqual(1, vicini.Count);
        }

        [Test]
        public void UnaPresaToltaNonSiTrovaPiu()
        {
            var id = registro.Aggiungi(Vector3.zero, Vector3.forward, 1f, false);
            registro.Togli(id);
            registro.Vicini(Vector3.zero, 2f, vicini);
            Assert.AreEqual(0, vicini.Count);
            Assert.AreEqual(0, registro.Conteggio);
        }

        [Test]
        public void GliIdentificativiSonoDiversi()
        {
            var ids = Enumerable.Range(0, 50).Select(i => registro.Aggiungi(new Vector3(i, 0, 0), Vector3.forward, 0.5f, false)).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count());
        }

        [Test]
        public void LaRicercaAggiungeSenzaCancellare()
        {
            registro.Aggiungi(Vector3.zero, Vector3.forward, 1f, false);
            vicini.Add(new PresaAppiglio(-1, Vector3.one, Vector3.forward, 1f, false));
            registro.Vicini(Vector3.zero, 1f, vicini);
            Assert.AreEqual(2, vicini.Count);
        }

        [Test]
        public void TorreConAppigliSuQuattroFacceELaSommitaInCima()
        {
            const float lato = 7f, altezza = 20f, passo = 2.5f, primo = 2.5f, margine = 0.5f;
            var appigli = TorreGentilizia.Appigli(lato, altezza, passo, primo, margine);
            var cima = appigli.Where(a => a.Sommita).ToList();
            Assert.AreEqual(4, cima.Count);
            foreach (var a in cima) Assert.AreEqual(altezza, a.Posizione.y, 1e-4f);
            var righe = appigli.Where(a => !a.Sommita).Select(a => a.Posizione.y).Distinct().OrderBy(y => y).ToList();
            Assert.AreEqual(primo, righe[0], 1e-4f);
            for (var i = 1; i < righe.Count; i++) Assert.LessOrEqual(righe[i] - righe[i - 1], passo + 1e-4f);
            Assert.LessOrEqual(altezza - righe[^1], passo + 1e-4f, "dall'ultima riga si arriva alla cima");
            foreach (var a in appigli)
            {
                var fuori = Quaternion.Euler(0f, a.Imbardata, 0f) * Vector3.forward;
                var sulPiano = new Vector2(a.Posizione.x, a.Posizione.z);
                Assert.AreEqual(lato * 0.5f, Vector2.Dot(sulPiano, new Vector2(fuori.x, fuori.z)), 1e-3f, "l'appiglio sta sulla faccia");
                Assert.AreEqual(lato - margine * 2f, a.Larghezza, 1e-4f);
            }
        }
    }
}
