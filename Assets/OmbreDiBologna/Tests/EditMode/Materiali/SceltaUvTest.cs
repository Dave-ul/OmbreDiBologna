using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class SceltaUvTest
    {
        [Test]
        public void Proiezione_CorniciAllaFascia()
        {
            Assert.AreEqual(TipoProiezione.Fascia, SceltaUv.Proiezione("Citta_Cornice"));
            Assert.AreEqual(TipoProiezione.Fascia, SceltaUv.Proiezione("Luoghi_Cornice"));
        }

        [Test]
        public void Proiezione_FinestreAllAtlante()
        {
            Assert.AreEqual(TipoProiezione.Atlante, SceltaUv.Proiezione("Citta_Atlante"));
            Assert.AreEqual(TipoProiezione.Atlante, SceltaUv.Proiezione("Citta_Finestre"));
            Assert.AreEqual(TipoProiezione.Scatola, SceltaUv.Proiezione("Citta_Mattone"));
            Assert.AreEqual(TipoProiezione.Scatola, SceltaUv.Proiezione("Citta_Tinta_3"));
            Assert.AreEqual(TipoProiezione.Scatola, SceltaUv.Proiezione(null));
        }

        [Test]
        public void Superficie_DeiMaterialiDellaCitta()
        {
            Assert.AreEqual(TipoSuperficie.Intonaco, SceltaUv.Superficie("Citta_Tinta_0"));
            Assert.AreEqual(TipoSuperficie.Intonaco, SceltaUv.Superficie("Luoghi_Intonaco"));
            Assert.AreEqual(TipoSuperficie.Mattone, SceltaUv.Superficie("Citta_Mattone"));
            Assert.AreEqual(TipoSuperficie.Coppi, SceltaUv.Superficie("Citta_Coppi"));
            Assert.AreEqual(TipoSuperficie.Macigno, SceltaUv.Superficie("Citta_Pietra"));
            Assert.AreEqual(TipoSuperficie.Legno, SceltaUv.Superficie("Citta_Legno"));
            Assert.AreEqual(TipoSuperficie.Selciato, SceltaUv.Superficie("Citta_Selciato"));
            Assert.AreEqual(TipoSuperficie.Selciato, SceltaUv.Superficie("Citta_Lastricato"));
            Assert.AreEqual(TipoSuperficie.Cotto, SceltaUv.Superficie("Mura_Cotto"));
            Assert.AreEqual(TipoSuperficie.Acqua, SceltaUv.Superficie("Canali_Acqua"));
            Assert.AreEqual(TipoSuperficie.Intonaco, SceltaUv.Superficie("Materiale sconosciuto"));
        }

        /// <summary>Mura e luoghi: i materiali hanno i nomi della loro famiglia, la superficie deve arrivarci lo stesso.</summary>
        [Test]
        public void Superficie_MuraELuoghi()
        {
            Assert.AreEqual(TipoSuperficie.Mattone, SceltaUv.Superficie("Mura_Mattone"));
            Assert.AreEqual(TipoSuperficie.Mattone, SceltaUv.Superficie("Luoghi_Mattone"));
            Assert.AreEqual(TipoSuperficie.Mattone, SceltaUv.Superficie("Luoghi_MattoneGrezzo"));
            Assert.AreEqual(TipoSuperficie.Macigno, SceltaUv.Superficie("Luoghi_Marmo"));
            Assert.AreEqual(TipoSuperficie.Intonaco, SceltaUv.Superficie("Luoghi_Intonaco"));
            Assert.AreEqual(TipoSuperficie.Acqua, SceltaUv.Superficie("Canali_Acqua"));
            Assert.AreEqual(TipoSuperficie.Acqua, SceltaUv.Superficie("Canali_Robbia"));
            Assert.AreEqual(TipoSuperficie.Acqua, SceltaUv.Superficie("Canali_Guado"));
        }

        [Test]
        public void RiquadroFinestra_StessoSemeStessoRiquadro()
        {
            foreach (var seme in new[] { 0, 1, -7, 1506, int.MinValue })
            {
                var primo = SceltaUv.RiquadroFinestra(seme);
                Assert.AreEqual(primo, SceltaUv.RiquadroFinestra(seme), $"seme {seme}");
                CollectionAssert.Contains(SceltaUv.RiquadriFinestra, primo);
            }
        }

        [Test]
        public void Seme_Stabile()
        {
            Assert.AreEqual(SceltaUv.Seme("Bologna_12"), SceltaUv.Seme("Bologna_12"));
            Assert.AreNotEqual(SceltaUv.Seme("Bologna_12"), SceltaUv.Seme("Bologna_13"));
        }

        [Test]
        public void UvDaRicalcolare_SoloSeMancanoOTutteZero()
        {
            Assert.IsTrue(SceltaUv.UvDaRicalcolare(null));
            Assert.IsTrue(SceltaUv.UvDaRicalcolare(new Vector2[0]));
            Assert.IsTrue(SceltaUv.UvDaRicalcolare(new[] { Vector2.zero, Vector2.zero }));
            Assert.IsFalse(SceltaUv.UvDaRicalcolare(new[] { Vector2.zero, new Vector2(0.2f, 0f) }));
            Assert.IsFalse(SceltaUv.UvDaRicalcolare(new[] { new Vector2(-3f, 1.5f) }));
        }
    }
}
