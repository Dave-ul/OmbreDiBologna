using System;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class ProiezioneUvTest
    {
        const float Tolleranza = 1e-4f;
        const int FacciaPiuX = 0;
        const int FacciaMenoX = 4;
        const int FacciaPiuZ = 16;

        [Test]
        public void Cubo_UvInMetri()
        {
            var cubo = MeshDiProva.Cubo(Vector3.zero, new Vector3(2f, 3f, 1f));
            var uv = ProiezioneUv.Scatola(cubo.Vertici, cubo.Normali, cubo.Triangoli, 1f);
            var (minimo, massimo) = Estremi(uv, FacciaPiuZ);
            Assert.AreEqual(2f, massimo.x - minimo.x, Tolleranza, "la faccia larga 2 m deve avere u largo 2");
            Assert.AreEqual(3f, massimo.y - minimo.y, Tolleranza, "la faccia alta 3 m deve avere v alto 3");
        }

        [Test]
        public void FacceOpposte_NonSpecchiate()
        {
            var cubo = MeshDiProva.Cubo(Vector3.zero, new Vector3(2f, 3f, 1f));
            var uv = ProiezioneUv.Scatola(cubo.Vertici, cubo.Normali, cubo.Triangoli, 1f);
            // +X: il primo vertice è a z massimo, il secondo a z zero. u cresce verso -z.
            Assert.Less(uv[FacciaPiuX].x, uv[FacciaPiuX + 1].x, "+X: u deve crescere verso -z");
            // -X: il primo vertice è a z zero, il secondo a z massimo. u cresce verso +z.
            Assert.Less(uv[FacciaMenoX].x, uv[FacciaMenoX + 1].x, "-X: u deve crescere verso +z");
            // Su resta +y sui muri.
            Assert.AreEqual(0f, uv[FacciaPiuX].y, Tolleranza);
            Assert.AreEqual(3f, uv[FacciaPiuX + 2].y, Tolleranza);
        }

        [Test]
        public void IsolaLontana_UvPiccoli()
        {
            var quad = MeshDiProva.Quad(new Vector3(1500f, 0f, 0f), new Vector3(1502f, 0f, 0f),
                new Vector3(1502f, 1f, 0f), new Vector3(1500f, 1f, 0f), Vector3.forward);
            const float ripetizione = 0.5f;
            var uv = ProiezioneUv.Scatola(quad.Vertici, quad.Normali, quad.Triangoli, ripetizione);
            var (minimo, massimo) = Estremi(uv, 0);
            Assert.GreaterOrEqual(minimo.x, -Tolleranza, "l'isola parte da zero ripetizioni");
            Assert.Less(massimo.x, 2f / ripetizione + 1f, "l'isola lontana resta su UV piccoli");
        }

        [Test]
        public void BlocchiAccostati_Continuano()
        {
            var sinistra = MeshDiProva.Cubo(Vector3.zero, new Vector3(2f, 3f, 1f));
            var destra = MeshDiProva.Cubo(new Vector3(2f, 0f, 0f), new Vector3(4f, 3f, 1f));
            var uvSinistra = ProiezioneUv.Scatola(sinistra.Vertici, sinistra.Normali, sinistra.Triangoli, 1f);
            var uvDestra = ProiezioneUv.Scatola(destra.Vertici, destra.Normali, destra.Triangoli, 1f);
            // Sulla faccia +Z di sinistra il vertice 2 sta a x = 2, quello di destra in 0.
            var bordo = uvSinistra[FacciaPiuZ + 2].x;
            var attacco = uvDestra[FacciaPiuZ].x;
            var scarto = bordo - attacco;
            Assert.AreEqual(0f, Mathf.Abs(scarto - Mathf.Round(scarto)), Tolleranza,
                $"i corsi devono continuare: u {bordo} e {attacco} differiscono di un intero");
            Assert.AreEqual(uvSinistra[FacciaPiuZ + 2].y, uvDestra[FacciaPiuZ + 3].y, Tolleranza);
        }

        [Test]
        public void ArgomentiNonValidi()
        {
            var cubo = MeshDiProva.Cubo(Vector3.zero, Vector3.one);
            Assert.Throws<ArgumentException>(() => ProiezioneUv.Scatola(null, cubo.Normali, cubo.Triangoli, 1f));
            Assert.Throws<ArgumentException>(() => ProiezioneUv.Scatola(cubo.Vertici, null, cubo.Triangoli, 1f));
            Assert.Throws<ArgumentException>(() => ProiezioneUv.Scatola(cubo.Vertici, cubo.Normali, null, 1f));
            Assert.Throws<ArgumentException>(() => ProiezioneUv.Scatola(cubo.Vertici, cubo.Normali, cubo.Triangoli, 0f));
            Assert.Throws<ArgumentException>(() => ProiezioneUv.Scatola(cubo.Vertici, cubo.Normali, cubo.Triangoli, -1f));
        }

        static (Vector2 minimo, Vector2 massimo) Estremi(Vector2[] uv, int primo)
        {
            var minimo = new Vector2(float.MaxValue, float.MaxValue);
            var massimo = new Vector2(float.MinValue, float.MinValue);
            for (var i = primo; i < primo + MeshDiProva.VerticiPerFaccia; i++)
            {
                minimo = Vector2.Min(minimo, uv[i]);
                massimo = Vector2.Max(massimo, uv[i]);
            }
            return (minimo, massimo);
        }
    }
}
