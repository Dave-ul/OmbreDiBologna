using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class RicercaAppigliTest
    {
        const float Tolleranza = 1e-4f;
        const float Portata = 1.5f;
        const float Cono = 45f;
        const float AngoloTraMuri = 45f;
        const float RaggioPresa = 0.6f;
        const float AngoloPresa = 60f;

        static PresaAppiglio Presa(int id, float x, float y, float larghezza = 0f) =>
            new(id, new Vector3(x, y, 0f), Vector3.back, larghezza, false);

        static readonly PresaAppiglio Attuale = Presa(0, 0f, 2f);
        static readonly Vector3 Mani = Attuale.Centro;

        bool Prossimo(Vector2 direzione, List<PresaAppiglio> candidati, out PresaAppiglio scelto, out float scostamento) =>
            RicercaAppigli.Prossimo(Attuale, Mani, direzione, candidati, Portata, Cono, AngoloTraMuri, out scelto, out scostamento);

        [Test]
        public void Prossimo_VersoLAlto_SceglieQuelloSopra()
        {
            var candidati = new List<PresaAppiglio> { Attuale, Presa(1, 0f, 3.2f), Presa(2, 1.2f, 2f), Presa(3, 0f, 0.8f) };
            Assert.IsTrue(Prossimo(Vector2.up, candidati, out var scelto, out _));
            Assert.AreEqual(1, scelto.Id);
        }

        [Test]
        public void Prossimo_EscludeLAppiglioAttuale()
        {
            var candidati = new List<PresaAppiglio> { Attuale };
            Assert.IsFalse(Prossimo(Vector2.up, candidati, out _, out _));
        }

        [Test]
        public void Prossimo_PreferisceIlPiuVicinoNellaDirezione()
        {
            var candidati = new List<PresaAppiglio> { Presa(1, 0f, 3.4f), Presa(2, 0.1f, 3f) };
            Assert.IsTrue(Prossimo(Vector2.up, candidati, out var scelto, out _));
            Assert.AreEqual(2, scelto.Id);
        }

        [Test]
        public void Prossimo_IgnoraQuelliFuoriDalCono()
        {
            var candidati = new List<PresaAppiglio> { Presa(1, 1.2f, 2.3f) };
            Assert.IsFalse(Prossimo(Vector2.up, candidati, out _, out _));
        }

        [Test]
        public void Prossimo_IgnoraQuelliOltreLaPortata()
        {
            var candidati = new List<PresaAppiglio> { Presa(1, 0f, 2f + Portata + 0.1f) };
            Assert.IsFalse(Prossimo(Vector2.up, candidati, out _, out _));
        }

        [Test]
        public void Prossimo_IgnoraIMuriDiTraverso()
        {
            var traverso = new PresaAppiglio(1, new Vector3(0f, 3f, 0f), Vector3.left, 0f, false);
            Assert.IsFalse(Prossimo(Vector2.up, new List<PresaAppiglio> { traverso }, out _, out _));
        }

        [Test]
        public void Prossimo_SuUnaCornice_UsaIlPuntoPiuVicino()
        {
            var cornice = Presa(1, 3f, 3f, 8f);
            Assert.IsTrue(Prossimo(Vector2.up, new List<PresaAppiglio> { cornice }, out _, out var scostamento));
            Assert.AreEqual(-3f, scostamento, Tolleranza);
        }

        [Test]
        public void PiuVicino_SceglieQuelloEntroIlRaggio()
        {
            var candidati = new List<PresaAppiglio> { Presa(1, 0f, 2f), Presa(2, 0f, 2.4f) };
            var mani = new Vector3(0f, 2.3f, -0.1f);
            Assert.IsTrue(RicercaAppigli.PiuVicino(mani, Vector3.forward, candidati, RaggioPresa, AngoloPresa, out var scelto, out _));
            Assert.AreEqual(2, scelto.Id);
        }

        [Test]
        public void PiuVicino_FuoriDalRaggio_NonTrovaNulla()
        {
            var candidati = new List<PresaAppiglio> { Presa(1, 0f, 2f) };
            var mani = new Vector3(0f, 2f, -RaggioPresa - 0.1f);
            Assert.IsFalse(RicercaAppigli.PiuVicino(mani, Vector3.forward, candidati, RaggioPresa, AngoloPresa, out _, out _));
        }

        [Test]
        public void PiuVicino_DiSpalleAlMuro_NonTrovaNulla()
        {
            var candidati = new List<PresaAppiglio> { Presa(1, 0f, 2f) };
            var mani = new Vector3(0f, 2f, -0.2f);
            Assert.IsFalse(RicercaAppigli.PiuVicino(mani, Vector3.back, candidati, RaggioPresa, AngoloPresa, out _, out _));
        }

        [Test]
        public void PiuVicino_SuUnaCornice_DaLoScostamentoDelleMani()
        {
            var candidati = new List<PresaAppiglio> { Presa(1, 0f, 2f, 4f) };
            var mani = new Vector3(1.5f, 2f, -0.2f);
            Assert.IsTrue(RicercaAppigli.PiuVicino(mani, Vector3.forward, candidati, RaggioPresa, AngoloPresa, out _, out var scostamento));
            Assert.AreEqual(1.5f, scostamento, Tolleranza);
        }
    }
}
