using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class MeshCorpoTest
    {
        const float Pendenza = 28f;
        static readonly List<Vector2> Esagono = new() { new(0, 0), new(10, 0), new(14, 6), new(10, 12), new(0, 12), new(-3, 6) };

        static float Area(DatiMesh mesh, Vector3 normale)
        {
            var area = 0f;
            for (var t = 0; t < mesh.Triangoli.Count; t += 3)
            {
                var a = mesh.Vertici[mesh.Triangoli[t]];
                var croce = Vector3.Cross(mesh.Vertici[mesh.Triangoli[t + 1]] - a, mesh.Vertici[mesh.Triangoli[t + 2]] - a);
                area += Vector3.Dot(croce, normale) * 0.5f;
            }
            return area;
        }

        [Test]
        public void ParetiVerticaliConLeNormaliInFuori()
        {
            var pareti = MeshCorpo.Pareti(Esagono, 8f);
            Assert.AreEqual(Esagono.Count * 6, pareti.Triangoli.Count);
            var centro = Geometria2D.Baricentro(Esagono);
            for (var i = 0; i < pareti.Vertici.Count; i++)
            {
                var n = pareti.Normali[i];
                Assert.AreEqual(0f, n.y, 1e-5f);
                var fuori = new Vector2(pareti.Vertici[i].x, pareti.Vertici[i].z) - centro;
                Assert.Greater(Vector2.Dot(new Vector2(n.x, n.z), fuori), 0f);
            }
        }

        [Test]
        public void PadiglioneSaleAlColmoSenzaSuperareLaPendenza()
        {
            var tetto = MeshCorpo.Padiglione(Esagono, 8f, Pendenza);
            var cima = tetto.Vertici.Max(v => v.y);
            Assert.Greater(cima, 8f);
            for (var i = 0; i < tetto.Normali.Count; i++)
            {
                var gradi = Vector3.Angle(tetto.Normali[i], Vector3.up);
                Assert.LessOrEqual(gradi, Pendenza + 1e-3f, "ogni falda si cammina");
            }
            Assert.AreEqual(Geometria2D.Area(Esagono), Area(tetto, Vector3.up), 0.01f, "copre tutta la pianta del corpo");
        }

        [Test]
        public void TerrazzaPianaSuUnPoligonoConcavo()
        {
            var elle = new List<Vector2> { new(0, 0), new(30, 0), new(30, 10), new(10, 10), new(10, 30), new(0, 30) };
            var terrazza = MeshCorpo.Terrazza(elle, 5f);
            Assert.IsTrue(terrazza.Vertici.All(v => Mathf.Approximately(v.y, 5f)));
            Assert.IsTrue(terrazza.Normali.All(n => n == Vector3.up));
            Assert.AreEqual(Geometria2D.Area(elle), Area(terrazza, Vector3.up), 0.01f);
        }
    }
}
