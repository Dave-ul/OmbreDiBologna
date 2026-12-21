using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class ProiezioneAtlanteTest
    {
        static AtlanteEdifici Atlante()
        {
            return new AtlanteEdifici(new[]
            {
                new RiquadroAtlante(AtlanteEdifici.FinestraArcoAcuto, new Rect(0f, 0f, 0.5f, 0.5f)),
                new RiquadroAtlante(AtlanteEdifici.Macigno, new Rect(0.5f, 0f, 0.5f, 0.5f)),
            }, 0.01f);
        }

        [Test]
        public void Riquadri_DentroLeZone()
        {
            var cubo = MeshDiProva.Cubo(Vector3.zero, Vector3.one);
            var uv = ProiezioneAtlante.Riquadri(cubo.Vertici, cubo.Normali, cubo.Triangoli, Atlante(),
                AtlanteEdifici.FinestraArcoAcuto);
            Assert.AreEqual(cubo.Vertici.Length, uv.Length);
            // Le quattro facce verticali, in qualunque direzione, finiscono nella finestra; sopra e sotto nel neutro.
            for (var faccia = 0; faccia < 6; faccia++)
            {
                var normale = cubo.Normali[faccia * MeshDiProva.VerticiPerFaccia];
                var dentroFinestra = Mathf.Abs(normale.y) < 0.5f;
                var area = dentroFinestra ? new Rect(0f, 0f, 0.5f, 0.5f) : new Rect(0.5f, 0f, 0.5f, 0.5f);
                for (var v = 0; v < MeshDiProva.VerticiPerFaccia; v++)
                {
                    var punto = uv[faccia * MeshDiProva.VerticiPerFaccia + v];
                    Assert.IsTrue(area.Contains(punto), $"faccia {faccia}, vertice {v}: {punto} fuori da {area}");
                }
            }
        }

        [Test]
        public void Riquadri_FinestraPienaSulDavanti()
        {
            var quad = MeshDiProva.Quad(Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, Vector3.forward);
            var uv = ProiezioneAtlante.Riquadri(quad.Vertici, quad.Normali, quad.Triangoli, Atlante(),
                AtlanteEdifici.FinestraArcoAcuto);
            Assert.AreEqual(0.01f, uv[0].x, 1e-4f);
            Assert.AreEqual(0.01f, uv[0].y, 1e-4f);
            Assert.AreEqual(0.49f, uv[2].x, 1e-4f);
            Assert.AreEqual(0.49f, uv[2].y, 1e-4f);
        }

        [Test]
        public void Riquadri_CoordinaliFuoriDallAtlante()
        {
            var quad = MeshDiProva.Quad(Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, Vector3.up);
            Assert.Throws<System.ArgumentException>(() =>
                ProiezioneAtlante.Riquadri(quad.Vertici, quad.Normali, quad.Triangoli, Atlante(), string.Empty));
        }
    }
}
