using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class ConfigMaterialiTest
    {
        const float Tolleranza = 1e-4f;

        [Test]
        public void Predefinita_UnaVocePerSuperficie()
        {
            var config = ConfigMateriali.Predefinita();
            foreach (TipoSuperficie tipo in Enum.GetValues(typeof(TipoSuperficie)))
                Assert.IsTrue(Array.Exists(config.Superfici, v => v.Tipo == tipo), $"manca {tipo}");
            foreach (var voce in config.Superfici)
            {
                Assert.GreaterOrEqual(voce.Lato, GeneratoreTexture.LatoMinimo, voce.Tipo.ToString());
                Assert.LessOrEqual(voce.Lato, GeneratoreTexture.LatoMassimo, voce.Tipo.ToString());
                Assert.Greater(voce.MetriPerRipetizione, 0f, voce.Tipo.ToString());
                if (voce.Fonte == FonteSuperficie.Cc0) Assert.IsFalse(string.IsNullOrWhiteSpace(voce.FileCc0), voce.Tipo.ToString());
            }
        }

        [Test]
        public void Predefinita_StaNelSuoBilancio()
        {
            var config = ConfigMateriali.Predefinita();
            var megabyte = BilancioTexture.Megabyte(config.Superfici);
            Assert.Greater(config.MegabyteTextureMassimi, 0f);
            Assert.LessOrEqual(megabyte, config.MegabyteTextureMassimi, $"{megabyte} MB di texture contro il tetto di {config.MegabyteTextureMassimi}");
            Assert.Greater(config.TriangoliPerCasa, 0);
            Assert.Greater(config.TriangoliPerLuogo, 0);
            Assert.Greater(config.MaterialiPerCasa, 0);
        }

        /// <summary>Le tre sagome della figura: piena vicino, semplice a media distanza, sagoma da lontano (9.4).</summary>
        [Test]
        public void Bilancio_FigureATreLivelli()
        {
            var config = ConfigMateriali.Predefinita();
            Assert.AreEqual(3000, config.TriangoliPerFiguraVicina, "figura vicina");
            Assert.AreEqual(800, config.TriangoliPerFiguraMedia, "figura a media distanza");
            Assert.AreEqual(150, config.TriangoliPerFiguraSagoma, "sagoma lontana");
            Assert.Greater(config.TriangoliPerFiguraVicina, config.TriangoliPerFiguraMedia);
            Assert.Greater(config.TriangoliPerFiguraMedia, config.TriangoliPerFiguraSagoma);
        }

        /// <summary>Il tetto delle texture degli edifici resta quello del bilancio dell'8.1.</summary>
        [Test]
        public void Bilancio_TextureEdificiOttoMegabyte()
        {
            Assert.AreEqual(8f, ConfigMateriali.Predefinita().MegabyteTextureMassimi, 1e-4f);
        }

        /// <summary>
        /// I tetti di casa e luogo vengono dai numeri veri di MisuraBilancio: la casa vale il doppio del misurato di oggi
        /// (i dettagli del 9.3), il luogo il più grande di oggi più metà. I valori sono fissati perché il test li veda
        /// cambiare se qualcuno li ritocca a mano.
        /// </summary>
        [Test]
        public void Bilancio_CasaELuogoDaiNumeriVeri()
        {
            var config = ConfigMateriali.Predefinita();
            Assert.AreEqual(490, config.TriangoliPerCasa, "casa: il doppio dei 246 misurati");
            Assert.AreEqual(8700, config.TriangoliPerLuogo, "luogo: i 5.736 della Rocca di Galliera più metà");
        }

        [Test]
        public void Fasce_Valide()
        {
            var config = ConfigMateriali.Predefinita();
            CollectionAssert.IsNotEmpty(config.Fasce);
            foreach (var fascia in config.Fasce)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(fascia.Nome));
                Assert.GreaterOrEqual(fascia.VMin, 0f, fascia.Nome);
                Assert.Less(fascia.VMin, fascia.VMax, fascia.Nome);
                Assert.LessOrEqual(fascia.VMax, 1f, fascia.Nome);
            }
        }

        [Test]
        public void Riquadri_PerTuttiIPezzi()
        {
            var config = ConfigMateriali.Predefinita();
            var nomi = new List<string>
            {
                AtlanteEdifici.FinestraArcoAcuto, AtlanteEdifici.FinestraArcoRibassato, AtlanteEdifici.Bifora,
                AtlanteEdifici.Inferriata, AtlanteEdifici.Scuri, AtlanteEdifici.Portone, AtlanteEdifici.PortaBottega,
                AtlanteEdifici.Macigno,
            };
            Assert.AreEqual(nomi.Count, config.Riquadri.Length);
            foreach (var nome in nomi)
            {
                var trovato = Array.Find(config.Riquadri, r => r.Nome == nome);
                Assert.IsFalse(string.IsNullOrWhiteSpace(trovato.Nome), $"manca il riquadro {nome}");
                Assert.GreaterOrEqual(trovato.Area.xMin, 0f, nome);
                Assert.GreaterOrEqual(trovato.Area.yMin, 0f, nome);
                Assert.LessOrEqual(trovato.Area.xMax, 1f, nome);
                Assert.LessOrEqual(trovato.Area.yMax, 1f, nome);
            }
            for (var i = 0; i < config.Riquadri.Length; i++)
            for (var j = i + 1; j < config.Riquadri.Length; j++)
                Assert.IsFalse(config.Riquadri[i].Area.Overlaps(config.Riquadri[j].Area),
                    $"{config.Riquadri[i].Nome} e {config.Riquadri[j].Nome} si sovrappongono");
        }

        [Test]
        public void PredefinitaCc0_SeiFontiEUnFileOgnuna()
        {
            var config = ConfigMateriali.PredefinitaCc0();
            var conFile = System.Array.FindAll(config.Superfici, v => v.Fonte == FonteSuperficie.Cc0);
            Assert.AreEqual(6, conFile.Length);
            foreach (var voce in conFile)
            {
                Assert.AreEqual(ConfigMateriali.FileCc0(voce.Tipo), voce.FileCc0, voce.Tipo.ToString());
                Assert.IsFalse(string.IsNullOrWhiteSpace(voce.FileCc0));
            }
            Assert.AreEqual(FonteSuperficie.Generata, System.Array.Find(config.Superfici, v => v.Tipo == TipoSuperficie.Acqua).Fonte);
        }

        /// <summary>La scelta fatta guardando le foto: solo il macigno viene da una texture CC0.</summary>
        [Test]
        public void Predefinita_SoloIlMacignoDaCc0()
        {
            var config = ConfigMateriali.Predefinita();
            foreach (var tipo in new[]
                     {
                         TipoSuperficie.Coppi, TipoSuperficie.Legno, TipoSuperficie.Intonaco, TipoSuperficie.Cotto,
                         TipoSuperficie.Mattone, TipoSuperficie.Selciato, TipoSuperficie.TerraBattuta, TipoSuperficie.Acqua,
                     })
                Assert.AreEqual(FonteSuperficie.Generata, config.Voce(tipo).Fonte, tipo.ToString());
            var macigno = config.Voce(TipoSuperficie.Macigno);
            Assert.AreEqual(FonteSuperficie.Cc0, macigno.Fonte, "il macigno è CC0");
            Assert.AreEqual("sandstone_blocks_05", macigno.FileCc0, "il macigno è sandstone_blocks_05");
        }

        [Test]
        public void Selciato_CiottoliDaDodiciAQuindiciCentimetri()
        {
            var config = ConfigMateriali.Predefinita();
            Assert.AreEqual(1.5f, config.MetriDi(TipoSuperficie.Selciato), Tolleranza,
                "una ripetizione del selciato copre 1,5 m");
        }

        /// <summary>L'arenaria grigia bolognese: 0,60 0,58 0,53 circa, più grigia della prima palette.</summary>
        [Test]
        public void Palette_MacignoArenariaGrigia()
        {
            var macigno = PaletteStile.Bologna.Macigno;
            Assert.LessOrEqual(Mathf.Abs(macigno.r - 153), 5, "il rosso sta sul 60%");
            Assert.LessOrEqual(Mathf.Abs(macigno.g - 148), 5, "il verde sta sul 58%");
            Assert.LessOrEqual(Mathf.Abs(macigno.b - 135), 5, "il blu sta sul 53%");
            Assert.Greater(macigno.r, macigno.g);
            Assert.Greater(macigno.g, macigno.b);
        }

        [Test]
        public void Palette_AperturaBluNotte()
        {
            var apertura = PaletteStile.Bologna.Apertura;
            var luminanza = (apertura.r + apertura.g + apertura.b) / 3f;
            Assert.Less(luminanza, 60f, "quasi nera");
            Assert.Greater(apertura.b, apertura.r, "blu, non nera");
        }

        [Test]
        public void MetriDi_UsaLaVoce()
        {
            var config = ConfigMateriali.Predefinita();
            foreach (var voce in config.Superfici)
                Assert.AreEqual(voce.MetriPerRipetizione, config.MetriDi(voce.Tipo), Tolleranza, voce.Tipo.ToString());
            var vuota = ScriptableObject.CreateInstance<ConfigMateriali>();
            try
            {
                Assert.AreEqual(TipoSuperficie.Intonaco, vuota.Voce(TipoSuperficie.Mattone).Tipo, "una superficie senza voce ripiega sull'intonaco");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(vuota);
            }
        }

        [Test]
        public void Bilancio_Dxt1ConMipmap()
        {
            var voci = new[] { new VoceSuperficie(TipoSuperficie.Intonaco, FonteSuperficie.Generata, "", 1f, 256, 1, false) };
            // 256^2 pixel * 0,5 byte * 4/3 = 43690,7 byte = 1/24 MB.
            Assert.AreEqual(1f / 24f, BilancioTexture.Megabyte(voci), Tolleranza);
            var conAlfa = new[] { new VoceSuperficie(TipoSuperficie.Acqua, FonteSuperficie.Generata, "", 1f, 256, 1, true) };
            Assert.AreEqual(1f / 12f, BilancioTexture.Megabyte(conAlfa), Tolleranza);
        }

        [Test]
        public void BilancioTexture_SommaVoci()
        {
            var voci = new[]
            {
                new VoceSuperficie(TipoSuperficie.Intonaco, FonteSuperficie.Generata, "", 1f, 256, 1, false),
                new VoceSuperficie(TipoSuperficie.Cotto, FonteSuperficie.Generata, "", 1f, 512, 2, false),
            };
            Assert.AreEqual(1f / 24f + 1f / 6f, BilancioTexture.Megabyte(voci), Tolleranza);
        }
    }
}
