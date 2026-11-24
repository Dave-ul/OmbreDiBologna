using System;
using System.Linq;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    public class DivisioneLottiTest
    {
        const int Minimo = 10;
        const int Massimo = 18;
        const int Semi = 30;

        [Test]
        public void SommaDeiLotti_EUgualeAlFronte([Values(10, 18, 25, 48, 88, 200)] int moduli)
        {
            for (var seme = 0; seme < Semi; seme++)
                Assert.AreEqual(moduli, DivisioneLotti.Dividi(moduli, Minimo, Massimo, new Random(seme)).Sum(), $"seme {seme}");
        }

        [Test]
        public void OgniLotto_StaTraMinimoEMassimo([Values(25, 48, 88, 200)] int moduli)
        {
            for (var seme = 0; seme < Semi; seme++)
            {
                var lotti = DivisioneLotti.Dividi(moduli, Minimo, Massimo, new Random(seme));
                Assert.That(lotti, Is.All.InRange(Minimo, Massimo), $"seme {seme}");
            }
        }

        [Test]
        public void StessoSeme_StessiLotti()
        {
            var a = DivisioneLotti.Dividi(88, Minimo, Massimo, new Random(7));
            var b = DivisioneLotti.Dividi(88, Minimo, Massimo, new Random(7));
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void SemiDiversi_CambianoLaDivisione()
        {
            var primo = DivisioneLotti.Dividi(88, Minimo, Massimo, new Random(0));
            var diversi = Enumerable.Range(1, Semi)
                .Count(seme => !primo.SequenceEqual(DivisioneLotti.Dividi(88, Minimo, Massimo, new Random(seme))));
            Assert.Greater(diversi, Semi / 2);
        }

        [Test]
        public void FronteCortoQuantoIlMinimo_UnSoloLotto()
        {
            CollectionAssert.AreEqual(new[] { Minimo }, DivisioneLotti.Dividi(Minimo, Minimo, Massimo, new Random(0)));
        }

        [Test]
        public void FronteTroppoCorto_Errore()
        {
            Assert.Throws<ArgumentException>(() => DivisioneLotti.Dividi(Minimo - 1, Minimo, Massimo, new Random(0)));
        }

        [Test]
        public void FronteCheNessunNumeroDiLottiCopre_Errore()
        {
            // Un lotto arriva a 18 moduli, due partono da 20: 19 non si copre.
            Assert.Throws<ArgumentException>(() => DivisioneLotti.Dividi(19, Minimo, Massimo, new Random(0)));
        }

        [Test]
        public void MinimoSopraIlMassimo_Errore()
        {
            Assert.Throws<ArgumentException>(() => DivisioneLotti.Dividi(40, Massimo, Minimo, new Random(0)));
        }
    }

    public class PianiTest
    {
        const int Semi = 30;

        [Test]
        public void OgniCasa_HaPianiTraMinimoEMassimo()
        {
            for (var seme = 0; seme < Semi; seme++)
                Assert.That(Piani.Sequenza(12, 2, 4, 1, new Random(seme)), Is.All.InRange(2, 4), $"seme {seme}");
        }

        [Test]
        public void CaseVicine_DifferisconoAlMassimoDelSalto()
        {
            for (var seme = 0; seme < Semi; seme++)
            {
                var piani = Piani.Sequenza(12, 2, 5, 1, new Random(seme));
                for (var i = 1; i < piani.Length; i++)
                    Assert.LessOrEqual(Math.Abs(piani[i] - piani[i - 1]), 1, $"seme {seme}, case {i - 1} e {i}");
            }
        }

        [Test]
        public void SaltoZero_TutteUguali()
        {
            var piani = Piani.Sequenza(8, 2, 4, 0, new Random(3));
            Assert.That(piani, Is.All.EqualTo(piani[0]));
        }

        [Test]
        public void SuMoltiSemi_EsconoTuttiINumeriDiPiani()
        {
            var visti = Enumerable.Range(0, Semi).SelectMany(seme => Piani.Sequenza(12, 2, 4, 1, new Random(seme))).Distinct();
            CollectionAssert.AreEquivalent(new[] { 2, 3, 4 }, visti);
        }

        [Test]
        public void StessoSeme_StessiPiani()
        {
            CollectionAssert.AreEqual(Piani.Sequenza(10, 2, 4, 1, new Random(5)), Piani.Sequenza(10, 2, 4, 1, new Random(5)));
        }

        [Test]
        public void ValoriIncoerenti_Errore()
        {
            Assert.Throws<ArgumentException>(() => Piani.Sequenza(3, 4, 2, 1, new Random(0)));
            Assert.Throws<ArgumentException>(() => Piani.Sequenza(3, 2, 4, -1, new Random(0)));
            Assert.Throws<ArgumentException>(() => Piani.Sequenza(3, 0, 4, 1, new Random(0)));
        }

        [Test]
        public void AltezzaFacciata_PorticoPiuIPianiSopra()
        {
            Assert.AreEqual(4.2f, Piani.AltezzaFacciata(1, 4.2f, 3.2f), 1e-4f);
            Assert.AreEqual(4.2f + 3.2f * 2f, Piani.AltezzaFacciata(3, 4.2f, 3.2f), 1e-4f);
        }
    }
}
