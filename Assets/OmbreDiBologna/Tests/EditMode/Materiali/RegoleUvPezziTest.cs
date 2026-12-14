using System;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class RegoleUvPezziTest
    {
        [Test]
        public void Chiave_ScalaArrotondataAlCentimetro()
        {
            var prima = ChiavePezzoUv.Di("Cube", new Vector3(2.004f, 0.3f, 1f), "Citta_Selciato");
            var seconda = ChiavePezzoUv.Di("Cube", new Vector3(1.997f, 0.296f, 1.002f), "Citta_Selciato");
            Assert.AreEqual(prima, seconda);
            Assert.AreEqual(0f, (prima.ScalaInMetri - new Vector3(2f, 0.3f, 1f)).magnitude, 1e-4f);
        }

        [Test]
        public void Chiave_DifferiscePerPrimitivaScalaEMateriale()
        {
            var base1 = ChiavePezzoUv.Di("Cube", new Vector3(2f, 1f, 1f), "Citta_Selciato");
            Assert.AreNotEqual(base1, ChiavePezzoUv.Di("Cylinder", new Vector3(2f, 1f, 1f), "Citta_Selciato"));
            Assert.AreNotEqual(base1, ChiavePezzoUv.Di("Cube", new Vector3(2f, 1f, 2f), "Citta_Selciato"));
            Assert.AreNotEqual(base1, ChiavePezzoUv.Di("Cube", new Vector3(2f, 1f, 1f), "Citta_Pietra"));
        }

        [Test]
        public void Chiave_ScalaNegativaStessaChiave()
        {
            Assert.AreEqual(ChiavePezzoUv.Di("Cube", new Vector3(2f, 1f, 1f), "Citta_Coppi"),
                ChiavePezzoUv.Di("Cube", new Vector3(-2f, 1f, -1f), "Citta_Coppi"));
        }

        [Test]
        public void Chiave_NomeStabile()
        {
            var chiave = ChiavePezzoUv.Di("Cube", new Vector3(2f, 0.3f, 1f), "Citta_Selciato");
            Assert.AreEqual("Pezzo_Cube_200x30x100_Citta_Selciato", chiave.Nome);
            Assert.AreEqual(chiave.Nome, ChiavePezzoUv.Di("Cube", new Vector3(2f, 0.3f, 1f), "Citta_Selciato").Nome);
        }

        [Test]
        public void Chiave_NomiMancanti()
        {
            Assert.Throws<ArgumentException>(() => ChiavePezzoUv.Di(null, Vector3.one, "Citta_Selciato"));
            Assert.Throws<ArgumentException>(() => ChiavePezzoUv.Di("Cube", Vector3.one, ""));
        }

        [Test]
        public void DaTrattare_SoloPrimitiveConMaterialeDellaGuida()
        {
            Assert.IsTrue(RegoleUvPezzi.DaTrattare("Cube", "Citta_Lastricato"));
            Assert.IsTrue(RegoleUvPezzi.DaTrattare("Cylinder", "Citta_Pietra"));
            Assert.IsFalse(RegoleUvPezzi.DaTrattare("Casa 3", "Citta_Pietra"));
            Assert.IsFalse(RegoleUvPezzi.DaTrattare("Cube", "Missione_Legno"));
            Assert.IsFalse(RegoleUvPezzi.DaTrattare("Cube", "Palestra_Chiaro"));
            Assert.IsFalse(RegoleUvPezzi.DaTrattare("Cube", null));
        }

        [Test]
        public void Conosciuto_IMaterialiDellaGuidaDiStile()
        {
            Assert.IsTrue(SceltaUv.Conosciuto("Citta_Selciato"));
            Assert.IsTrue(SceltaUv.Conosciuto("Mura_Cotto"));
            Assert.IsTrue(SceltaUv.Conosciuto("Canali_Acqua"));
            Assert.IsTrue(SceltaUv.Conosciuto("Luoghi_Marmo"));
            Assert.IsFalse(SceltaUv.Conosciuto("Missione_Oro"));
            Assert.IsFalse(SceltaUv.Conosciuto("Atmosfera_Fiamma"));
            Assert.IsFalse(SceltaUv.Conosciuto(""));
            Assert.IsFalse(SceltaUv.Conosciuto(null));
        }
    }
}
