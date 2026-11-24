using System.Runtime.InteropServices;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class VerticeCompattoTest
    {
        /// <summary>Un passo di 1/127 sulla normale a 8 bit sposta la direzione di meno di un grado.</summary>
        const float GradiNormale = 1f;
        const float ScartoUv = 0.01f;

        [Test]
        public void Occupa20Byte()
        {
            Assert.AreEqual(20, Marshal.SizeOf<VerticeCompatto>());
        }

        [Test]
        public void Posizione_Esatta()
        {
            var posizione = new Vector3(123.456f, -7.25f, 0.001f);
            Assert.AreEqual(posizione, new VerticeCompatto(posizione, Vector3.up, Vector2.zero).Posizione);
        }

        [TestCase(0f, 1f, 0f)]
        [TestCase(0.3f, -0.5f, 0.81f)]
        [TestCase(-1f, 0f, 0f)]
        public void Normale_QuasiUguale(float x, float y, float z)
        {
            var normale = new Vector3(x, y, z).normalized;
            var compatto = new VerticeCompatto(Vector3.zero, normale, Vector2.zero);
            Assert.Less(Vector3.Angle(normale, compatto.Normale), GradiNormale);
        }

        [Test]
        public void Uv_AMezzaPrecisione()
        {
            var uv = new Vector2(12.37f, -3.5f);
            var compatto = new VerticeCompatto(Vector3.zero, Vector3.up, uv);
            Assert.AreEqual(uv.x, compatto.Uv.x, ScartoUv);
            Assert.AreEqual(uv.y, compatto.Uv.y, ScartoUv);
        }
    }
}
