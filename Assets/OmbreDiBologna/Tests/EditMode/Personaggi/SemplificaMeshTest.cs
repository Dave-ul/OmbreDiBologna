using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>I controlli sulla riduzione QEM del 9.4 (logica pura).</summary>
    public class SemplificaMeshTest
    {
        static DatiMeshFigura Icosfera(int suddivisioni)
        {
            var t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var vertici = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (var i = 0; i < vertici.Count; i++) vertici[i] = vertici[i].normalized;
            var facce = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (var s = 0; s < suddivisioni; s++)
            {
                var medie = new Dictionary<long, int>();
                var nuove = new List<int>();
                int Medio(int a, int b)
                {
                    var chiave = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (medie.TryGetValue(chiave, out var m)) return m;
                    var p = ((vertici[a] + vertici[b]) * 0.5f).normalized;
                    vertici.Add(p);
                    m = vertici.Count - 1;
                    medie[chiave] = m;
                    return m;
                }
                for (var i = 0; i < facce.Count; i += 3)
                {
                    var a = facce[i]; var b = facce[i + 1]; var c = facce[i + 2];
                    var ab = Medio(a, b); var bc = Medio(b, c); var ca = Medio(c, a);
                    nuove.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                facce = nuove;
            }
            var d = new DatiMeshFigura();
            var colore = new Color32(160, 42, 34, 255);
            for (var i = 0; i < vertici.Count; i++)
            {
                d.Posizioni.Add(vertici[i]);
                d.Normali.Add(vertici[i]);
                d.Colori.Add(colore);
                d.Uv.Add(new Vector2(vertici[i].x * 0.5f + 0.5f, vertici[i].y * 0.5f + 0.5f));
                d.Pesi.Add(new BoneWeight { boneIndex0 = 0, weight0 = 1f });
            }
            d.Triangoli = facce;
            return d;
        }

        [Test]
        public void Icosfera_1280In150()
        {
            var originale = Icosfera(3);
            Assert.AreEqual(1280, originale.TriangoliConteggio);
            var ridotta = SemplificaMesh.Riduci(originale, 150);
            Assert.AreEqual(150, ridotta.TriangoliConteggio);

            var b0 = originale.Ingombro();
            var b1 = ridotta.Ingombro();
            Assert.AreEqual(b0.size.x, b1.size.x, b0.size.x * 0.05f, "larghezza");
            Assert.AreEqual(b0.size.y, b1.size.y, b0.size.y * 0.05f, "altezza");
            Assert.AreEqual(b0.size.z, b1.size.z, b0.size.z * 0.05f, "profondità");
        }

        [Test]
        public void Ridotta_NienteTriangoliDegeneriOoCapovolti()
        {
            var originale = Icosfera(3);
            var ridotta = SemplificaMesh.Riduci(originale, 150);
            var centro = Vector3.zero;
            for (var t = 0; t + 2 < ridotta.Triangoli.Count; t += 3)
            {
                var a = ridotta.Posizioni[ridotta.Triangoli[t]];
                var b = ridotta.Posizioni[ridotta.Triangoli[t + 1]];
                var c = ridotta.Posizioni[ridotta.Triangoli[t + 2]];
                var n = Vector3.Cross(b - a, c - a);
                Assert.IsTrue(n.sqrMagnitude > 1e-12f, $"triangolo degenere {t / 3}");
                var baricentro = (a + b + c) / 3f;
                Assert.IsTrue(Vector3.Dot(n, baricentro - centro) > 0f, $"triangolo capovolto {t / 3}");
            }
        }

        [Test]
        public void ConservaColoriUvEPesi()
        {
            var originale = Icosfera(2);
            var ridotta = SemplificaMesh.Riduci(originale, 100);
            Assert.IsTrue(ridotta.TriangoliConteggio > 0);
            Assert.AreEqual(ridotta.Posizioni.Count, ridotta.Colori.Count);
            Assert.AreEqual(ridotta.Posizioni.Count, ridotta.Uv.Count);
            Assert.AreEqual(ridotta.Posizioni.Count, ridotta.Pesi.Count);
            Assert.AreEqual(ridotta.Posizioni.Count, ridotta.Normali.Count);
            foreach (var c in ridotta.Colori) Assert.AreEqual(new Color32(160, 42, 34, 255), c);
            foreach (var p in ridotta.Pesi) Assert.AreEqual(0, p.boneIndex0);
            foreach (var uv in ridotta.Uv)
                Assert.That(uv.x, Is.InRange(0f, 1f));
        }

        [Test]
        public void SottoIlBersaglio_NonCambia()
        {
            var originale = Icosfera(1);
            var ridotta = SemplificaMesh.Riduci(originale, 1000);
            Assert.AreEqual(originale.TriangoliConteggio, ridotta.TriangoliConteggio);
        }

        [Test]
        public void Salda_UniscePosizioniUguali()
        {
            var d = new DatiMeshFigura();
            var colore = new Color32(255, 255, 255, 255);
            d.Posizioni.AddRange(new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.zero, Vector3.right, Vector3.up });
            for (var i = 0; i < 6; i++) { d.Colori.Add(colore); d.Uv.Add(Vector2.zero); d.Pesi.Add(new BoneWeight()); }
            d.Triangoli.AddRange(new[] { 0, 1, 2, 3, 4, 5 });
            var saldata = SemplificaMesh.Salda(d);
            Assert.AreEqual(3, saldata.Posizioni.Count);
            Assert.AreEqual(2, saldata.TriangoliConteggio);
        }

        [Test]
        public void ColoriDiversi_SuStessaPosizione_SiSaldano()
        {
            var d = new DatiMeshFigura();
            var a = new Color32(255, 0, 0, 255);
            var b = new Color32(0, 0, 255, 255);
            d.Posizioni.AddRange(new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.zero });
            d.Colori.AddRange(new[] { a, a, a, b });
            d.Uv.AddRange(new[] { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero });
            d.Pesi.AddRange(new[] { new BoneWeight(), new BoneWeight(), new BoneWeight(), new BoneWeight() });
            d.Triangoli.AddRange(new[] { 0, 1, 2, 1, 2, 3 });
            var saldata = SemplificaMesh.Salda(d);
            Assert.AreEqual(3, saldata.Posizioni.Count, "stessa posizione = stesso vertice, anche con colore diverso");
            Assert.AreEqual(2, saldata.TriangoliConteggio);
        }
    }
}
