using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>La posa del braccio armato: a riposo pende, in combattimento punta avanti lungo +Z del perno.</summary>
    public class PosaBraccioTest
    {
        const float Tolleranza = 0.01f;

        [Test]
        public void ARiposo_IlPernoNonGira_IlBraccioPendeLungoIlFianco()
        {
            var pronto = PoseCombattimento.DiLucio(FaseLucio.Pronto, 0f);
            var attesa = PoseCombattimento.DellaGuardia(FaseCombattimento.Attesa, 0f);
            foreach (var posa in new[] { pronto, attesa })
            {
                Assert.IsTrue(posa.Riposo);
                var perno = PoseCombattimento.RotazionePerno(posa);
                Assert.That(Quaternion.Angle(Quaternion.identity, perno), Is.LessThan(Tolleranza));
                var direzione = perno * Vector3.down;
                Assert.That(Vector3.Dot(direzione, Vector3.down), Is.GreaterThan(0.999f));
            }
        }

        [Test]
        public void InGuardia_ConBraccioAZero_OssoPuntaAvanti()
        {
            var posa = new PosaCorpo { Braccio = Vector3.zero };
            Assert.IsFalse(posa.Riposo);
            var perno = PoseCombattimento.RotazionePerno(posa);
            var direzione = perno * Vector3.down;
            Assert.That(Vector3.Dot(direzione, Vector3.forward), Is.GreaterThan(0.999f));
        }

        [Test]
        public void InGuardia_IlBraccioAbbassatoDiTrentacinqueGradi()
        {
            var posa = PoseCombattimento.DiLucio(FaseLucio.Barcollo, 1f);
            Assert.IsFalse(posa.Riposo);
            var direzione = (PoseCombattimento.RotazionePerno(posa) * Vector3.down).normalized;
            var attesa = (Mathf.Cos(35f * Mathf.Deg2Rad) * Vector3.forward +
                          Mathf.Sin(35f * Mathf.Deg2Rad) * Vector3.down).normalized;
            Assert.That(Vector3.Dot(direzione, attesa), Is.GreaterThan(0.999f));
        }

        [Test]
        public void LeFasiDiCombattimento_NonSonoARiposo()
        {
            Assert.IsFalse(PoseCombattimento.DiLucio(FaseLucio.Anticipo, 0f).Riposo);
            Assert.IsFalse(PoseCombattimento.DiLucio(FaseLucio.Recupero, 0.5f).Riposo);
            Assert.IsFalse(PoseCombattimento.DellaGuardia(FaseCombattimento.Anticipo, 0f).Riposo);
            Assert.IsFalse(PoseCombattimento.DellaGuardia(FaseCombattimento.Abbattuta, 0.5f).Riposo);
        }
    }
}
