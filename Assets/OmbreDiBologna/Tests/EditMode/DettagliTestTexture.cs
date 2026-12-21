using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove sulle texture nuove dei dettagli: intonaco scrostato e coppi con la neve.</summary>
    public class DettagliTestTexture
    {
        const int Lato = 64;
        const int Seme = 1506;

        static Color32 Colore(TipoSuperficie tipo, int x, int y) =>
            GeneratoreTexture.Colore(tipo, x, y, Lato, Seme, PaletteStile.Bologna);

        [TestCase(TipoSuperficie.IntonacoScrostato)]
        [TestCase(TipoSuperficie.CoppiNeve)]
        public void SenzaCuciture(TipoSuperficie tipo)
        {
            for (var i = 0; i < Lato; i += 7)
            {
                Assert.AreEqual(Colore(tipo, 0, i), Colore(tipo, Lato, i), $"cucitura verticale su {tipo}, riga {i}");
                Assert.AreEqual(Colore(tipo, i, 0), Colore(tipo, i, Lato), $"cucitura orizzontale su {tipo}, colonna {i}");
            }
        }

        [Test]
        public void NuoveSuperfici_StessoSemeStessiPixel()
        {
            foreach (var tipo in new[] { TipoSuperficie.IntonacoScrostato, TipoSuperficie.CoppiNeve })
            {
                var primo = GeneratoreTexture.Genera(tipo, Lato, Seme, PaletteStile.Bologna);
                var secondo = GeneratoreTexture.Genera(tipo, Lato, Seme, PaletteStile.Bologna);
                CollectionAssert.AreEqual(primo, secondo, tipo.ToString());
                var altro = GeneratoreTexture.Genera(tipo, Lato, Seme + 1, PaletteStile.Bologna);
                CollectionAssert.AreNotEqual(primo, altro, tipo.ToString() + ": semi diversi danno pixel uguali");
            }
        }

        [Test]
        public void IntonacoScrostato_ChiazzeDiMattoneESuperficie()
        {
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.IntonacoScrostato, 256, Seme, PaletteStile.Bologna);
            var palette = PaletteStile.Bologna;
            var rossi = 0;
            var ocra = 0;
            foreach (var p in pixel)
            {
                if (p.r - p.g > 60 && p.g - p.b > 10) rossi++;
                if (Mathf.Abs(p.r - palette.Ocra.r) < 45 && Mathf.Abs(p.g - palette.Ocra.g) < 45) ocra++;
            }
            var frazione = rossi / (float)pixel.Length;
            Assert.Greater(frazione, 0.05f, "le chiazze di mattone non si vedono");
            Assert.LessOrEqual(frazione, 0.25f, "lo scrostato supera un quarto della superficie");
            Assert.Greater(ocra / (float)pixel.Length, 0.3f, "l'intonaco resta la superficie principale");
        }

        [Test]
        public void CoppiNeve_NeveSopraECoppiCheAffiorano()
        {
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.CoppiNeve, 256, Seme, PaletteStile.Bologna);
            var neve = 0;
            var coppi = 0;
            foreach (var p in pixel)
            {
                var luminanza = (p.r + p.g + p.b) / 3f;
                if (luminanza > 190f && Mathf.Abs(p.r - p.b) < 35) neve++;
                if (p.r > p.b + 45 && luminanza < 165f) coppi++;
            }
            var frazioneNeve = neve / (float)pixel.Length;
            var frazioneCoppi = coppi / (float)pixel.Length;
            Assert.Greater(frazioneNeve, 0.05f, "la neve non si vede");
            Assert.Less(frazioneNeve, 0.9f, "i coppi non affiorano");
            Assert.Greater(frazioneCoppi, 0.05f, "i coppi non affiorano");
        }

        [Test]
        public void ConfigMateriali_HaLeNuoveSuperfici()
        {
            var config = ConfigMateriali.Predefinita();
            try
            {
                var scrostato = config.Voce(TipoSuperficie.IntonacoScrostato);
                Assert.AreEqual(FonteSuperficie.Generata, scrostato.Fonte);
                Assert.AreEqual(4f, scrostato.MetriPerRipetizione, 1e-4f);
                Assert.AreEqual(256, scrostato.Lato);
                var neve = config.Voce(TipoSuperficie.CoppiNeve);
                Assert.AreEqual(FonteSuperficie.Generata, neve.Fonte);
                Assert.AreEqual(1.2f, neve.MetriPerRipetizione, 1e-4f);
                Assert.AreEqual(256, neve.Lato);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void AssetConfigMateriali_HaLeVociNuove()
        {
            var config = AssetDatabase.LoadAssetAtPath<ConfigMateriali>("Assets/OmbreDiBologna/Generati/Config/ConfigMateriali.asset");
            Assert.IsNotNull(config, "manca ConfigMateriali.asset");
            Assert.IsTrue(System.Array.Exists(config.Superfici, v => v.Tipo == TipoSuperficie.IntonacoScrostato), "manca IntonacoScrostato nell'asset");
            Assert.IsTrue(System.Array.Exists(config.Superfici, v => v.Tipo == TipoSuperficie.CoppiNeve), "manca CoppiNeve nell'asset");
        }
    }
}
