using System;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class UnioneMeshTest
    {
        const float Tolleranza = 1e-4f;

        /// <summary>Quadrato unitario sul piano XY, normale verso -Z come la faccia davanti di un cubo.</summary>
        static readonly Vector3[] Vertici = { new(0f, 0f, 0f), new(0f, 1f, 0f), new(1f, 1f, 0f), new(1f, 0f, 0f) };
        static readonly Vector3[] Normali = { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        static readonly Vector2[] Uv = { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        static readonly int[] Triangoli = { 0, 1, 2, 0, 2, 3 };

        static void Quadrato(UnioneMesh unione, int sottoMesh, Matrix4x4 trasformazione) =>
            unione.Aggiungi(sottoMesh, Vertici, Normali, Uv, Triangoli, trasformazione);

        [Test]
        public void Vuota_SenzaVerticiNeSottoMesh()
        {
            var unione = new UnioneMesh();
            Assert.AreEqual(0, unione.Vertici.Count);
            Assert.AreEqual(0, unione.SottoMesh);
            Assert.IsFalse(unione.ServonoIndiciA32Bit);
        }

        [Test]
        public void Aggiungi_SpostaIVerticiETieneLeUv()
        {
            var unione = new UnioneMesh();
            Quadrato(unione, 0, Matrix4x4.Translate(new Vector3(5f, 0f, 2f)));
            Assert.AreEqual(4, unione.Vertici.Count);
            Assert.AreEqual(new Vector3(6f, 1f, 2f), unione.Vertici[2]);
            Assert.AreEqual(Vector2.one, unione.Uv[2]);
            CollectionAssert.AreEqual(Triangoli, unione.Triangoli(0));
        }

        [Test]
        public void DuePezziNellaStessaSottoMesh_IndiciDelSecondoSpostati()
        {
            var unione = new UnioneMesh();
            Quadrato(unione, 0, Matrix4x4.identity);
            Quadrato(unione, 0, Matrix4x4.Translate(Vector3.right * 3f));
            Assert.AreEqual(8, unione.Vertici.Count);
            Assert.AreEqual(1, unione.SottoMesh);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 }, unione.Triangoli(0));
        }

        [Test]
        public void SottoMeshDiverse_TriangoliSeparatiEBuchiVuoti()
        {
            var unione = new UnioneMesh();
            Quadrato(unione, 2, Matrix4x4.identity);
            Quadrato(unione, 0, Matrix4x4.identity);
            Assert.AreEqual(3, unione.SottoMesh);
            CollectionAssert.AreEqual(new[] { 4, 5, 6, 4, 6, 7 }, unione.Triangoli(0));
            CollectionAssert.IsEmpty(unione.Triangoli(1));
            CollectionAssert.AreEqual(Triangoli, unione.Triangoli(2));
        }

        [Test]
        public void ScalaNonUniforme_NormaliUnitarieEPerpendicolariAllaFaccia()
        {
            // Quadrato inclinato a 45 gradi: con la scala non uniforme la normale non segue la matrice diretta.
            var inclinati = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 1f, 1f), new Vector3(1f, 1f, 1f), new Vector3(1f, 0f, 0f) };
            var normale = new Vector3(0f, 1f, -1f).normalized;
            var normali = new[] { normale, normale, normale, normale };
            var unione = new UnioneMesh();
            unione.Aggiungi(0, inclinati, normali, Uv, Triangoli, Matrix4x4.Scale(new Vector3(1f, 3f, 1f)));
            var v = unione.Vertici;
            var faccia = Vector3.Cross(v[1] - v[0], v[2] - v[0]).normalized;
            Assert.AreEqual(1f, unione.Normali[0].magnitude, Tolleranza);
            Assert.AreEqual(1f, Vector3.Dot(faccia, unione.Normali[0]), Tolleranza);
        }

        [Test]
        public void ScalaSpecchiata_GiraITriangoliVersoLaNormale()
        {
            var unione = new UnioneMesh();
            Quadrato(unione, 0, Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)));
            var v = unione.Vertici;
            var t = unione.Triangoli(0);
            for (var i = 0; i < t.Count; i += 3)
            {
                var faccia = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                Assert.Greater(Vector3.Dot(faccia, unione.Normali[t[i]]), 0f, $"triangolo {i / 3} girato al contrario");
            }
        }

        [Test]
        public void OltreSessantacinquemilaVertici_ServonoIndiciA32Bit()
        {
            var unione = new UnioneMesh();
            const int Pezzi = ushort.MaxValue / 4 + 1;
            for (var i = 0; i < Pezzi; i++) Quadrato(unione, 0, Matrix4x4.identity);
            Assert.Greater(unione.Vertici.Count, ushort.MaxValue);
            Assert.IsTrue(unione.ServonoIndiciA32Bit);
        }

        [Test]
        public void DatiIncoerenti_Rifiutati()
        {
            var unione = new UnioneMesh();
            var poche = new[] { Vector3.back };
            Assert.Throws<ArgumentException>(() => unione.Aggiungi(0, Vertici, poche, Uv, Triangoli, Matrix4x4.identity));
            Assert.Throws<ArgumentException>(() => unione.Aggiungi(0, Vertici, Normali, new[] { Vector2.zero }, Triangoli, Matrix4x4.identity));
            Assert.Throws<ArgumentException>(() => unione.Aggiungi(0, Vertici, Normali, Uv, new[] { 0, 1 }, Matrix4x4.identity));
            Assert.Throws<ArgumentException>(() => unione.Aggiungi(0, Vertici, Normali, Uv, new[] { 0, 1, 4 }, Matrix4x4.identity));
            Assert.Throws<ArgumentOutOfRangeException>(() => unione.Aggiungi(-1, Vertici, Normali, Uv, Triangoli, Matrix4x4.identity));
            Assert.AreEqual(0, unione.Vertici.Count, "un pezzo rifiutato non lascia vertici");
        }
    }
}
