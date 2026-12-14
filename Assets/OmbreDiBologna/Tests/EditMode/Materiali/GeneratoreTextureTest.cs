using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class GeneratoreTextureTest
    {
        const int Lato = 64;
        const int Seme = 1506;

        /// <summary>
        /// Il bordo della texture combacia: il pixel subito fuori dal lato destro è quello del lato sinistro, e così in
        /// alto. Prima si confrontava il salto del bordo con i salti vicini, ma su lastre e ciottoli (giunti scuri larghi un
        /// pixel) la misura ballava del doppio fra una colonna e l'altra; questa è esatta.
        /// </summary>
        [TestCase(TipoSuperficie.Mattone)]
        [TestCase(TipoSuperficie.Intonaco)]
        [TestCase(TipoSuperficie.Cotto)]
        [TestCase(TipoSuperficie.Coppi)]
        [TestCase(TipoSuperficie.Legno)]
        [TestCase(TipoSuperficie.Macigno)]
        [TestCase(TipoSuperficie.Selciato)]
        [TestCase(TipoSuperficie.TerraBattuta)]
        [TestCase(TipoSuperficie.Acqua)]
        public void SenzaCuciture(TipoSuperficie tipo)
        {
            for (var i = 0; i < Lato; i += 7)
            {
                Assert.AreEqual(Colore(tipo, 0, i), Colore(tipo, Lato, i), $"cucitura verticale su {tipo}, riga {i}");
                Assert.AreEqual(Colore(tipo, i, 0), Colore(tipo, i, Lato), $"cucitura orizzontale su {tipo}, colonna {i}");
            }
        }

        static Color32 Colore(TipoSuperficie tipo, int x, int y) =>
            GeneratoreTexture.Colore(tipo, x, y, Lato, Seme, PaletteStile.Bologna);

        [Test]
        public void StessoSeme_StessiPixel()
        {
            var primo = GeneratoreTexture.Genera(TipoSuperficie.Mattone, Lato, Seme, PaletteStile.Bologna);
            var secondo = GeneratoreTexture.Genera(TipoSuperficie.Mattone, Lato, Seme, PaletteStile.Bologna);
            CollectionAssert.AreEqual(primo, secondo);
        }

        /// <summary>La ripetizione è esatta: righe e mattoni interi nella texture, e la config dice la stessa misura.</summary>
        [Test]
        public void Mattone_RipetizioneEsatta()
        {
            var voce = ConfigMateriali.Predefinita().Voce(TipoSuperficie.Mattone);
            Assert.AreEqual(GeneratoreTexture.RipetizioneMattone, voce.MetriPerRipetizione, 1e-4f);
            Assert.AreEqual(512, voce.Lato, "512 px per avere un mattone alto almeno 5 px");
            Assert.AreEqual(GeneratoreTexture.RipetizioneMattone,
                GeneratoreTexture.RigheMattone * (GeneratoreTexture.AltezzaMattone + GeneratoreTexture.MaltaMattone), 1e-4f);
            Assert.AreEqual(GeneratoreTexture.RipetizioneMattone,
                GeneratoreTexture.MattoniMattone * (GeneratoreTexture.LarghezzaMattone + GeneratoreTexture.MaltaMattone), 1e-4f);
        }

        [Test]
        public void SemeDiverso_PixelDiversi()
        {
            var primo = GeneratoreTexture.Genera(TipoSuperficie.Mattone, Lato, Seme, PaletteStile.Bologna);
            var secondo = GeneratoreTexture.Genera(TipoSuperficie.Mattone, Lato, Seme + 1, PaletteStile.Bologna);
            CollectionAssert.AreNotEqual(primo, secondo);
        }

        [Test]
        public void LatoNonValido_Eccezione()
        {
            Assert.Throws<ArgumentException>(() => GeneratoreTexture.Genera(TipoSuperficie.Mattone, 32, Seme, PaletteStile.Bologna));
            Assert.Throws<ArgumentException>(() => GeneratoreTexture.Genera(TipoSuperficie.Mattone, 100, Seme, PaletteStile.Bologna));
            Assert.Throws<ArgumentException>(() => GeneratoreTexture.Genera(TipoSuperficie.Mattone, 2048, Seme, PaletteStile.Bologna));
        }

        [Test]
        public void TrimSheet_EdAtlante_HannoLeMisureChieste()
        {
            var config = ConfigMateriali.Predefinita();
            var trim = GeneratoreTexture.GeneraTrimSheet(64, 128, Seme, config.Palette, config.Fasce);
            var atlante = GeneratoreTexture.GeneraAtlante(256, Seme, config.Palette);
            Assert.AreEqual(64 * 128, trim.Length);
            Assert.AreEqual(256 * 256, atlante.Length);
            Assert.AreEqual(255, trim[0].a);
            Assert.AreEqual(255, atlante[0].a);
        }

        /// <summary>Ciottoli irregolari e non puntini a rombo: ogni ciottolo un colore pieno, toni diversi fra loro.</summary>
        /// <summary>
        /// Il mattone va a corsi sfalsati di mezzo: i giunti verticali di due righe vicine non coincidono, e la texture
        /// contiene un numero intero di righe e di mattoni (sfalsamento compreso), se no il bordo fa una cucitura.
        /// </summary>
        [Test]
        public void Mattone_CorsiSfalsati()
        {
            const int lato = 512;
            var passoY = lato / GeneratoreTexture.RigheMattone;
            var primo = PrimaMalta(0, passoY / 2, lato);
            var secondo = PrimaMalta(0, passoY + passoY / 2, lato);
            var mezzo = lato / (float)GeneratoreTexture.MattoniMattone * 0.5f;
            Assert.AreEqual(mezzo, Mathf.Abs(secondo - primo), 2f, $"righe sfalsate di mezzo mattone: {primo} e {secondo}");
            Assert.GreaterOrEqual(GeneratoreTexture.AltezzaMattone * lato / GeneratoreTexture.RipetizioneMattone, 5f,
                "un mattone alto almeno 5 px");
        }

        /// <summary>La malta non fa la griglia: è circa un quarto più chiara del mattone, non bianca.</summary>
        [Test]
        public void Mattone_MaltaPocoPiuChiara()
        {
            const int lato = 512;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Mattone, lato, Seme, PaletteStile.Bologna);
            var (malta, mattone) = Luminanze(pixel, lato, GeneratoreTexture.GiuntoMattone);
            var rapporto = malta / mattone;
            Assert.Greater(rapporto, 1.12f, $"la malta è troppo vicina al mattone: {rapporto:0.00}");
            Assert.Less(rapporto, 1.45f, $"la malta fa la griglia: {rapporto:0.00}");
        }

        /// <summary>Ogni mattone ha un tono suo (±6%) e qualcuno è più scuro, di cotto bruciato.</summary>
        [Test]
        public void Mattone_ToniVariati()
        {
            const int lato = 512;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Mattone, lato, Seme, PaletteStile.Bologna);
            var toni = new HashSet<int>();
            var minimo = float.MaxValue;
            var massimo = float.MinValue;
            for (var y = 0; y < lato; y += 2)
            for (var x = 0; x < lato; x += 2)
            {
                if (GeneratoreTexture.GiuntoMattone(x, y, lato)) continue;
                var luminanza = Luminanza(pixel[y * lato + x]);
                minimo = Mathf.Min(minimo, luminanza);
                massimo = Mathf.Max(massimo, luminanza);
                toni.Add(Mathf.RoundToInt(luminanza));
            }
            var media = (minimo + massimo) * 0.5f;
            Assert.Greater((massimo - minimo) / media, 0.05f, "i mattoni devono avere toni diversi");
            Assert.Less((massimo - minimo) / media, 0.35f, "la variazione resta piccola (i bruciati sono il caso peggiore)");
            Assert.Greater(toni.Count, 10, "qualche mattone più scuro (cotto bruciato)");
        }

        /// <summary>Il cotto ha gli stessi corsi sfalsati e la stessa malta bassa del mattone.</summary>
        [Test]
        public void Cotto_CorsiSfalsati()
        {
            const int lato = 256;
            var passoY = lato / GeneratoreTexture.RigheCotto;
            var primo = PrimaMaltaCotto(0, passoY / 2, lato);
            var secondo = PrimaMaltaCotto(0, passoY + passoY / 2, lato);
            var mezzo = lato / (float)GeneratoreTexture.MattoniCotto * 0.5f;
            Assert.AreEqual(mezzo, Mathf.Abs(secondo - primo), 2f, $"cotto sfalsato: {primo} e {secondo}");
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Cotto, lato, Seme, PaletteStile.Bologna);
            var (malta, mattone) = Luminanze(pixel, lato, GeneratoreTexture.GiuntoCotto);
            Assert.Less(malta / mattone, 1.45f, "anche il cotto non deve fare la griglia");
        }

        static int PrimaMalta(int da, int y, int lato)
        {
            for (var x = da; x < lato; x++)
                if (GeneratoreTexture.GiuntoMattone(x, y, lato)) return x;
            return -1;
        }

        static int PrimaMaltaCotto(int da, int y, int lato)
        {
            for (var x = da; x < lato; x++)
                if (GeneratoreTexture.GiuntoCotto(x, y, lato)) return x;
            return -1;
        }

        /// <summary>Luminanza media dei giunti e dei mattoni secondo il predicato dato.</summary>
        static (float malta, float mattone) Luminanze(Color32[] pixel, int lato, Func<int, int, int, bool> giunto)
        {
            var sommaMalta = 0f;
            var quantaMalta = 0;
            var sommaMattone = 0f;
            var quantiMattone = 0;
            for (var y = 0; y < lato; y++)
            for (var x = 0; x < lato; x++)
            {
                if (giunto(x, y, lato))
                {
                    sommaMalta += Luminanza(pixel[y * lato + x]);
                    quantaMalta++;
                }
                else
                {
                    sommaMattone += Luminanza(pixel[y * lato + x]);
                    quantiMattone++;
                }
            }
            return (sommaMalta / quantaMalta, sommaMattone / quantiMattone);
        }

        [Test]
        public void Selciato_CiottoliAColoriPieni()
        {
            const int lato = 128;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Selciato, lato, Seme, PaletteStile.Bologna);
            var colori = new HashSet<Color32>(pixel);
            Assert.LessOrEqual(colori.Count, lato * lato / 4, "un ciottolo è un colore pieno, non un puntino sfumato");
            Assert.GreaterOrEqual(colori.Count, 20, "i ciottoli devono avere toni diversi");
        }

        [Test]
        public void Selciato_GiuntiScuoriEStretti()
        {
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Selciato, 512, Seme, PaletteStile.Bologna);
            var chiaro = Luminanza(PaletteStile.Bologna.Selciato);
            var scuri = 0;
            foreach (var pixelSingolo in pixel)
                if (Luminanza(pixelSingolo) < chiaro * 0.75f) scuri++;
            var frazione = scuri / (float)pixel.Length;
            Assert.Greater(frazione, 0.02f, "i giunti scuri devono vedersi");
            Assert.Less(frazione, 0.25f, "i giunti devono essere stretti");
        }

        [Test]
        public void Macigno_CorsiSfalsati()
        {
            const int lato = 128;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Macigno, lato, Seme, PaletteStile.Bologna);
            var primo = PrimoGiunto(pixel, lato, 1);
            var secondo = PrimoGiunto(pixel, lato, lato / 4 + 1);
            Assert.AreNotEqual(primo, secondo, "i corsi devono essere sfalsati");
        }

        [Test]
        public void Macigno_GiuntiChiari()
        {
            const int lato = 128;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Macigno, lato, Seme, PaletteStile.Bologna);
            var baseLuminanza = Luminanza(PaletteStile.Bologna.Macigno);
            var giunti = 0;
            foreach (var pixelSingolo in pixel)
                if (Luminanza(pixelSingolo) > baseLuminanza + 20f) giunti++;
            Assert.Greater(giunti, 0, "i giunti del macigno sono chiari");
        }

        /// <summary>Variazione entro il ±4% di luminosità: nessun pixel scarta più del 6% dalla media.</summary>
        [Test]
        public void Intonaco_ScartiEntroSei_Per_Cento()
        {
            const int lato = 256;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Intonaco, lato, Seme, PaletteStile.Bologna);
            var media = 0f;
            foreach (var pixelSingolo in pixel) media += Luminanza(pixelSingolo);
            media /= pixel.Length;
            var massimo = 0f;
            foreach (var pixelSingolo in pixel)
                massimo = Mathf.Max(massimo, Mathf.Abs(Luminanza(pixelSingolo) - media));
            Assert.LessOrEqual(massimo / media, 0.06f, $"scarto del {massimo / media:0.0%} dalla media");
        }

        /// <summary>Il rumore frattale deve fare macchie, non una tinta piatta né puntini.</summary>
        [Test]
        public void Intonaco_MacchieLarghe()
        {
            const int lato = 64;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Intonaco, lato, Seme, PaletteStile.Bologna);
            Assert.Less(DistanzaMediaVicini(pixel, lato), 1.5f, "niente rumore fine");
            var (minimo, massimo) = BlocchiEstremi(pixel, lato, 8);
            Assert.Greater(massimo - minimo, 2f, "le macchie devono vedersi");
        }

        [Test]
        public void TerraBattuta_MacchieLargheESassoliniPochi()
        {
            const int lato = 128;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.TerraBattuta, lato, Seme, PaletteStile.Bologna);
            Assert.Less(DistanzaMediaVicini(pixel, lato), 1.5f, "macchie larghe: niente rumore fine");
            var chiaro = Luminanza(PaletteStile.Bologna.Terra);
            var sassolini = 0;
            foreach (var pixelSingolo in pixel)
                if (Luminanza(pixelSingolo) > chiaro + 20f) sassolini++;
            var frazione = sassolini / (float)pixel.Length;
            Assert.Greater(frazione, 0f, "qualche sassolino ci vuole");
            Assert.Less(frazione, 0.03f, "pochi sassolini");
        }

        [Test]
        public void Atlante_CorniceDiMacigno()
        {
            var config = ConfigMateriali.Predefinita();
            var pixel = GeneratoreTexture.GeneraAtlante(256, Seme, config.Palette);
            for (var indice = 0; indice < 7; indice++)
            {
                AssertMacigno(Pixel(pixel, 256, indice, 0.04f, 0.04f), $"cornice in basso a sinistra di {indice}");
                AssertMacigno(Pixel(pixel, 256, indice, 0.96f, 0.96f), $"cornice in alto a destra di {indice}");
            }
        }

        [Test]
        public void Atlante_ApertureScure()
        {
            var config = ConfigMateriali.Predefinita();
            var palette = config.Palette;
            var pixel = GeneratoreTexture.GeneraAtlante(256, Seme, palette);
            foreach (var indice in new[] { 0, 1, 3, 4 })
                Assert.Less(Luminanza(Pixel(pixel, 256, indice, 0.5f, 0.25f)), 60f, $"apertura scura del riquadro {indice}");
            // Bifora: due aperture con la colonnina di macigno in mezzo.
            Assert.Less(Luminanza(Pixel(pixel, 256, 2, 0.28f, 0.25f)), 60f, "apertura scura della bifora");
            AssertMacigno(Pixel(pixel, 256, 2, 0.5f, 0.25f), "colonnina della bifora");
            Assert.Less(Luminanza(palette.Apertura), 60f, "l'apertura è un blu notte quasi nero");
            Assert.Greater(palette.Apertura.b, palette.Apertura.r, "l'apertura è blu, non nera");
        }

        /// <summary>L'apertura riempie la cornice: circa il 76% della larghezza e l'80% dell'altezza.</summary>
        [Test]
        public void Atlante_AperturaQuasiTuttaLaCornice()
        {
            var config = ConfigMateriali.Predefinita();
            var pixel = GeneratoreTexture.GeneraAtlante(256, Seme, config.Palette);
            foreach (var indice in new[] { 0, 1, 2, 3 })
            {
                var scuri = 0;
                for (var y = 0; y < 64; y++)
                for (var x = 0; x < 64; x++)
                    if (Luminanza(Pixel(pixel, 256, indice, (x + 0.5f) / 64f, (y + 0.5f) / 64f)) < 60f) scuri++;
                var frazione = scuri / 4096f;
                Assert.Greater(frazione, 0.4f, $"il riquadro {indice} è quasi tutto cornice: {frazione:0.00} di apertura");
                Assert.Less(frazione, 0.75f, $"l'apertura del riquadro {indice} sborda dalla cornice: {frazione:0.00}");
                // A 0,25 non c'è nessuna barra dell'inferriata (stanno sui multipli di 0,2).
                Assert.Less(Luminanza(Pixel(pixel, 256, indice, 0.25f, 0.3f)), 60f, $"apertura bassa del riquadro {indice}");
                AssertMacigno(Pixel(pixel, 256, indice, 0.5f, 0.97f), $"cornice sopra il riquadro {indice}");
            }
            // L'arco dell'arco acuto arriva quasi in cima, e al centro.
            Assert.Less(Luminanza(Pixel(pixel, 256, 0, 0.5f, 0.82f)), 60f, "la punta dell'arco acuto");
        }

        [Test]
        public void Atlante_ScuriELegni()
        {
            var config = ConfigMateriali.Predefinita();
            var palette = config.Palette;
            var pixel = GeneratoreTexture.GeneraAtlante(256, Seme, palette);
            // Scuri: legno ai lati, apertura scura in mezzo.
            AssertLegno(Pixel(pixel, 256, 4, 0.2f, 0.4f), "scuro di legno a sinistra");
            AssertLegno(Pixel(pixel, 256, 4, 0.8f, 0.4f), "scuro di legno a destra");
            // Portone e bottega di legno.
            AssertLegno(Pixel(pixel, 256, 5, 0.5f, 0.4f), "portone");
            AssertLegno(Pixel(pixel, 256, 6, 0.5f, 0.5f), "bottega");
        }

        [Test]
        public void Atlante_RiquadroNeutroDiMacigno()
        {
            var palette = PaletteStile.Bologna;
            var pixel = GeneratoreTexture.GeneraAtlante(256, Seme, palette);
            var indice = Array.FindIndex(ConfigMateriali.Predefinita().Riquadri,
                r => r.Nome == SceltaUv.RiquadroNeutro);
            Assert.GreaterOrEqual(indice, 0, "il riquadro neutro deve stare nell'atlante");
            AssertMacigno(Pixel(pixel, 256, indice, 0.5f, 0.5f), "il riquadro neutro è macigno pieno");
            AssertMacigno(Pixel(pixel, 256, indice, 0.05f, 0.95f), "il riquadro neutro è macigno pieno, senza disegno");
        }

        static void AssertMacigno(Color32 pixel, string dove)
        {
            var macigno = PaletteStile.Bologna.Macigno;
            Assert.LessOrEqual(Mathf.Abs(Luminanza(pixel) - Luminanza(macigno)), 45f, $"{dove}: {pixel}");
        }

        static void AssertLegno(Color32 pixel, string dove)
        {
            Assert.Greater(pixel.r, pixel.b + 30, $"{dove}: il legno è marrone ({pixel})");
            Assert.Greater(pixel.g, pixel.b + 10, $"{dove}: il legno è marrone ({pixel})");
            Assert.Greater(pixel.r, 50, $"{dove}: il legno non è nero ({pixel})");
        }

        /// <summary>Un pixel del riquadro dell'atlante: quattro colonne per due righe.</summary>
        static Color32 Pixel(Color32[] atlante, int lato, int indice, float u, float v)
        {
            const int colonne = 4;
            const int righe = 2;
            var cellaX = lato / colonne;
            var cellaY = lato / righe;
            var x = indice % colonne * cellaX + Mathf.Clamp(Mathf.FloorToInt(u * cellaX), 0, cellaX - 1);
            var y = indice / colonne * cellaY + Mathf.Clamp(Mathf.FloorToInt(v * cellaY), 0, cellaY - 1);
            return atlante[y * lato + x];
        }

        /// <summary>La x del primo giunto chiaro della riga data.</summary>
        static int PrimoGiunto(Color32[] pixel, int lato, int y)
        {
            var soglia = (Luminanza(PaletteStile.Bologna.Macigno) + Luminanza(PaletteStile.Bologna.Malta)) * 0.5f;
            for (var x = 0; x < lato; x++)
                if (Luminanza(pixel[y * lato + x]) > soglia) return x;
            return -1;
        }

        static float Luminanza(Color32 colore) => (colore.r + colore.g + colore.b) / 3f;

        /// <summary>Media di luminosità dei blocchi di <paramref name="lato"/> pixel: minimo e massimo.</summary>
        static (float minimo, float massimo) BlocchiEstremi(Color32[] pixel, int latoTexture, int lato)
        {
            var minimo = float.MaxValue;
            var massimo = float.MinValue;
            for (var by = 0; by + lato <= latoTexture; by += lato)
            for (var bx = 0; bx + lato <= latoTexture; bx += lato)
            {
                var somma = 0f;
                for (var y = 0; y < lato; y++)
                for (var x = 0; x < lato; x++)
                    somma += Luminanza(pixel[(by + y) * latoTexture + bx + x]);
                var media = somma / (lato * lato);
                minimo = Mathf.Min(minimo, media);
                massimo = Mathf.Max(massimo, media);
            }
            return (minimo, massimo);
        }

        static float DistanzaMediaVicini(Color32[] pixel, int lato)
        {
            var somma = 0f;
            var quanti = 0;
            for (var y = 0; y < lato; y++)
            for (var x = 0; x + 1 < lato; x++)
            {
                somma += Distanza(pixel[y * lato + x], pixel[y * lato + x + 1]);
                quanti++;
            }
            return somma / quanti;
        }

        static float Distanza(Color32 a, Color32 b) =>
            (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)) / 3f;
    }
}
