using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I nomi sulla mappa non si accavallano: prima i punti importanti, chi non sta su una fila scende sull'altra, chi non sta
    /// da nessuna parte si salta e nessun nome esce dalla tela. La disposizione non dipende dall'ordine in cui arrivano i segni.
    /// </summary>
    public class DisposizioneSegniTest
    {
        ConfigMappa config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigMappa>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void SegniLontani_StannoTuttiESullaStessaFila()
        {
            var segni = new[]
            {
                new SegnoMappa("Torre degli Asinelli", new Vector2(0.2f, 0.2f), 0),
                new SegnoMappa("Piazza Maggiore", new Vector2(0.6f, 0.6f), 1),
                new SegnoMappa("Porta Maggiore", new Vector2(0.8f, 0.2f), 2),
            };
            var posati = new DisposizioneSegni(config).Disponi(segni);
            Assert.AreEqual(3, posati.Count);
            foreach (var posato in posati) Assert.AreEqual(0, posato.Riga);
        }

        [Test]
        public void SegniLunghiSullaStessaFila_VannoSuFileDiverse()
        {
            var segni = new[]
            {
                new SegnoMappa("Campanile di San Francesco", new Vector2(0.40f, 0.50f), 0),
                new SegnoMappa("Torre degli Asinelli", new Vector2(0.50f, 0.50f), 0),
            };
            var posati = new DisposizioneSegni(config).Disponi(segni);
            Assert.AreEqual(2, posati.Count, "sulla fila di sotto ci stanno tutti e due");
            Assert.AreNotEqual(posati[0].Riga, posati[1].Riga);
            var scarto = Mathf.Abs(posati[0].Uv.y - posati[1].Uv.y - config.SfalsamentoSegni * (posati[1].Riga - posati[0].Riga));
            Assert.GreaterOrEqual(scarto, config.AltezzaSegni, "una fila deve stare sotto l'altra, non addosso");
        }

        [Test]
        public void SegniCheNonStannoNeancheSuDueFile_SiSaltaIlMenoImportante()
        {
            var segni = new[]
            {
                new SegnoMappa("Campanile di San Giacomo Maggiore", new Vector2(0.50f, 0.50f), 0),
                new SegnoMappa("Torre degli Asinelli", new Vector2(0.505f, 0.50f), 1),
                new SegnoMappa("Porta Maggiore", new Vector2(0.51f, 0.50f), 2),
            };
            var posati = new DisposizioneSegni(config).Disponi(segni);
            Assert.AreEqual(2, posati.Count);
            Assert.AreEqual("Campanile di San Giacomo Maggiore", posati[0].Nome);
            Assert.AreEqual("Torre degli Asinelli", posati[1].Nome);
        }

        [Test]
        public void SegniInColonna_UnaFilaSopraLAltra_SiTengono()
        {
            var segni = new[]
            {
                new SegnoMappa("Torre degli Asinelli", new Vector2(0.40f, 0.50f), 0),
                new SegnoMappa("Torre della Garisenda", new Vector2(0.40f, 0.54f), 0),
            };
            Assert.AreEqual(2, new DisposizioneSegni(config).Disponi(segni).Count);
        }

        [Test]
        public void NomiLarghi_RestanoDentroLaTela()
        {
            var disposizione = new DisposizioneSegni(config);
            var meta = disposizione.LarghezzaStimata("Campanile di San Francesco") * 0.5f;
            Assert.Greater(meta, 0.05f);
            Assert.AreEqual(meta, disposizione.CentroInTela("Campanile di San Francesco", 0f));
            Assert.AreEqual(1f - meta, disposizione.CentroInTela("Campanile di San Francesco", 1f));
            Assert.AreEqual(0.5f, disposizione.CentroInTela("Campanile di San Francesco", 0.5f));
        }

        [Test]
        public void LarghezzaStimata_CresceConLeLettere()
        {
            var disposizione = new DisposizioneSegni(config);
            Assert.Greater(disposizione.LarghezzaStimata("Campanile di San Giacomo Maggiore"),
                disposizione.LarghezzaStimata("Porta Maggiore"));
        }

        [Test]
        public void OrdineDellaLista_NonCambiaIlRisultato()
        {
            var segni = new[]
            {
                new SegnoMappa("Torre degli Asinelli", new Vector2(0.2f, 0.2f), 0),
                new SegnoMappa("Piazza Maggiore", new Vector2(0.6f, 0.6f), 1),
                new SegnoMappa("Porta Maggiore", new Vector2(0.8f, 0.2f), 2),
            };
            var dritti = new DisposizioneSegni(config).Disponi(segni);
            var rovesci = new DisposizioneSegni(config).Disponi(new List<SegnoMappa> { segni[2], segni[1], segni[0] });
            Assert.AreEqual(dritti.Count, rovesci.Count);
            for (var i = 0; i < dritti.Count; i++)
            {
                Assert.AreEqual(dritti[i].Nome, rovesci[i].Nome);
                Assert.AreEqual(dritti[i].Riga, rovesci[i].Riga);
            }
        }

        [Test]
        public void Posizione_RestaQuellaDelPunto()
        {
            var segno = new SegnoMappa("Torre degli Asinelli", new Vector2(0.31f, 0.72f), 0);
            var posato = new DisposizioneSegni(config).Disponi(new[] { segno })[0];
            Assert.AreEqual(segno.Uv, posato.Uv);
        }

        [Test]
        public void SenzaSegni_NonMetteNiente()
        {
            Assert.AreEqual(0, new DisposizioneSegni(config).Disponi(new List<SegnoMappa>()).Count);
        }
    }
}
