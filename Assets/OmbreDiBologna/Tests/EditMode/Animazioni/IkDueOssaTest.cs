using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class IkDueOssaTest
    {
        const float Primo = 0.24f;
        const float Secondo = 0.23f;

        [Test]
        public void Raggiunge_IlBersaglioTenendoLeLunghezze()
        {
            var radice = new Vector3(0.2f, 1.4f, 0f);
            var bersaglio = new Vector3(0.3f, 1.5f, 0.3f);
            var arto = IkDueOssa.Risolvi(radice, bersaglio, Vector3.down, Primo, Secondo);
            Assert.Less(Vector3.Distance(arto.Punta, bersaglio), 1e-3f);
            Assert.AreEqual(Primo, Vector3.Distance(radice, arto.Snodo), 1e-3f);
            Assert.AreEqual(Secondo, Vector3.Distance(arto.Snodo, arto.Punta), 1e-3f);
        }

        [Test]
        public void Snodo_SporgeDallaParteChiesta()
        {
            var su = IkDueOssa.Risolvi(Vector3.zero, Vector3.forward * 0.3f, Vector3.up, Primo, Secondo);
            var giu = IkDueOssa.Risolvi(Vector3.zero, Vector3.forward * 0.3f, Vector3.down, Primo, Secondo);
            Assert.Greater(su.Snodo.y, 0.05f);
            Assert.Less(giu.Snodo.y, -0.05f);
        }

        [Test]
        public void TroppoLontano_ArtoTesoVersoIlBersaglio()
        {
            var arto = IkDueOssa.Risolvi(Vector3.zero, Vector3.forward * 3f, Vector3.up, Primo, Secondo);
            Assert.AreEqual(Primo + Secondo, arto.Punta.z, 1e-3f);
            Assert.Less(Mathf.Abs(arto.Snodo.y), 0.02f);
        }

        [Test]
        public void VersoLungoLArtoOBersaglioSullaRadice_NienteNaN()
        {
            foreach (var bersaglio in new[] { Vector3.zero, Vector3.forward * 0.3f, Vector3.up * 0.3f })
            {
                var arto = IkDueOssa.Risolvi(Vector3.zero, bersaglio, bersaglio, Primo, Secondo);
                Assert.IsFalse(float.IsNaN(arto.Snodo.x + arto.Snodo.y + arto.Snodo.z));
                Assert.AreEqual(Primo, arto.Snodo.magnitude, 1e-3f);
            }
        }
    }
}
