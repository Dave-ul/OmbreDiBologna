using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I controlli sugli asset veri della guida di stile, scritti dopo che il builder li ha prodotti: materiali
    /// compatibili con lo SRP Batcher, ogni texture CC0 nei crediti, lato e MB delle texture dentro il bilancio.
    /// </summary>
    public class ContenutiMaterialiTest
    {
        const string CartellaMateriali = "Assets/OmbreDiBologna/Generati/Materiali";
        const string CartellaTexture = "Assets/OmbreDiBologna/Generati/Texture";
        const string CartellaEsterni = "Assets/OmbreDiBologna/Esterni";
        const string Config = "Assets/OmbreDiBologna/Generati/Config/ConfigMateriali.asset";
        const string Crediti = "Docs/crediti.md";

        static readonly string[] ShaderAmmessi =
        {
            "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit", "Universal Render Pipeline/Particles/Lit",
        };

        [Test]
        public void Materiali_ShaderCompatibiliConSrpBatcher()
        {
            var file = Directory.Exists(CartellaMateriali) ? Directory.GetFiles(CartellaMateriali, "*.mat") : System.Array.Empty<string>();
            if (file.Length == 0) Assert.Ignore("Nessun materiale generato: lancia prima il builder di Bologna 1506.");
            foreach (var percorso in file)
            {
                var materiale = AssetDatabase.LoadAssetAtPath<Material>(percorso);
                Assert.IsNotNull(materiale, percorso);
                Assert.IsNotNull(materiale.shader, percorso);
                CollectionAssert.Contains(ShaderAmmessi, materiale.shader.name, percorso);
            }
        }

        /// <summary>Mattone e marmo di mura e luoghi portano una texture, non una tinta unita (9.1, passo F).</summary>
        [Test]
        public void MattoneMuraELuoghi_HannoLaTexture()
        {
            foreach (var nome in new[] { "Mura_Mattone", "Luoghi_Mattone", "Luoghi_MattoneGrezzo", "Luoghi_Marmo" })
            {
                var materiale = AssetDatabase.LoadAssetAtPath<Material>($"{CartellaMateriali}/{nome}.mat");
                if (materiale == null) Assert.Ignore($"Manca {nome}: lancia prima il builder di Bologna 1506.");
                Assert.IsNotNull(materiale.GetTexture("_BaseMap"), nome);
                Assert.IsTrue(materiale.GetTexture("_BaseMap").name is "Mattone" or "sandstone_blocks_05" or "Macigno",
                    $"{nome}: texture {materiale.GetTexture("_BaseMap").name}");
            }
        }

        /// <summary>L'acqua dei canali ha la texture generata e resta trasparente.</summary>
        [Test]
        public void Acqua_TextureETrasparente()
        {
            foreach (var nome in new[] { "Canali_Acqua", "Canali_Robbia", "Canali_Guado" })
            {
                var materiale = AssetDatabase.LoadAssetAtPath<Material>($"{CartellaMateriali}/{nome}.mat");
                if (materiale == null) Assert.Ignore($"Manca {nome}: lancia prima il builder di Bologna 1506.");
                Assert.AreEqual("Acqua", materiale.GetTexture("_BaseMap")?.name, nome);
                Assert.AreEqual(3000, materiale.renderQueue, nome);
            }
        }

        [Test]
        public void Esterni_OgniFileHaLaSuaRigaNeiCrediti()
        {
            if (!Directory.Exists(CartellaEsterni)) Assert.Ignore("Nessuna texture esterna importata.");
            var crediti = File.ReadAllText(Crediti);
            var file = Directory.GetFiles(CartellaEsterni, "*.png", SearchOption.AllDirectories);
            Assert.IsNotEmpty(file, "La cartella Esterni esiste ma non ha PNG.");
            foreach (var percorso in file)
                Assert.IsTrue(crediti.Contains(Path.GetFileName(percorso)), $"manca la riga nei crediti per {percorso}");
        }

        [Test]
        public void Texture_DentroLatoEMegabyte()
        {
            var config = AssetDatabase.LoadAssetAtPath<ConfigMateriali>(Config);
            if (config == null) Assert.Ignore("Manca ConfigMateriali: lancia prima il builder di Bologna 1506.");
            var oltre = new List<string>();
            var totale = 0f;
            foreach (var percorso in Texture())
            {
                var pixel = Leggi(percorso, out var lato);
                var voce = config.Superfici.FirstOrDefault(v => v.Tipo.ToString() == pixel);
                var massimo = voce.Lato > 0 ? voce.Lato : config.Superfici.Max(v => v.Lato);
                if (lato > massimo) oltre.Add($"{percorso}: {lato} px contro {massimo}");
                totale += BilancioTexture.Megabyte(lato, false);
            }
            CollectionAssert.IsEmpty(oltre);
            Assert.LessOrEqual(totale, config.MegabyteTextureMassimi, $"{totale:0.00} MB stimati contro il tetto di {config.MegabyteTextureMassimi}");
        }

        static IEnumerable<string> Texture()
        {
            var generati = Directory.Exists(CartellaTexture) ? Directory.GetFiles(CartellaTexture, "*.png") : System.Array.Empty<string>();
            var esterni = Directory.Exists(CartellaEsterni)
                ? Directory.GetFiles(CartellaEsterni, "*.png", SearchOption.AllDirectories)
                : System.Array.Empty<string>();
            return generati.Concat(esterni);
        }

        /// <summary>Nome del file senza estensione (la superficie) e lato vero dell'immagine.</summary>
        static string Leggi(string percorso, out int lato)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(percorso));
            lato = Mathf.Max(texture.width, texture.height);
            Object.DestroyImmediate(texture);
            var nome = Path.GetFileNameWithoutExtension(percorso);
            return nome == "IntonacoTinta" ? TipoSuperficie.Intonaco.ToString() : nome;
        }
    }
}
