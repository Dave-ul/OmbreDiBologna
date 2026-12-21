using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using OmbreDiBologna.Editor;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove della seconda parte del passo C: mura, torri, chiese, palazzo, rocca, mulini, guasto e stemmi.</summary>
    public class DettagliTestSecondaParte
    {
        ConfigDettagli config;

        [SetUp]
        public void Prepara() => config = ConfigDettagli.Predefinita();

        [TearDown]
        public void Pulisci() => UnityEngine.Object.DestroyImmediate(config);

        static void Controlla(DettaglioMesh pezzo, string dove)
        {
            var d = pezzo.Dati;
            Assert.IsNotEmpty(d.Vertici, dove + ": mesh vuota");
            Assert.AreEqual(d.Vertici.Count, d.Normali.Count, dove + ": normali");
            Assert.AreEqual(d.Vertici.Count, d.Uv.Count, dove + ": UV");
            Assert.AreEqual(0, d.Triangoli.Count % 3, dove + ": triangoli");
            foreach (var v in d.Vertici)
                Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z), dove + ": vertice non finito");
            foreach (var n in d.Normali)
                Assert.IsFalse(float.IsNaN(n.x) || float.IsNaN(n.y) || float.IsNaN(n.z), dove + ": normale NaN");
        }

        static float MinY(DettaglioMesh p) => p.Dati.Vertici.Min(v => v.y);
        static float MaxY(DettaglioMesh p) => p.Dati.Vertici.Max(v => v.y);

        [Test]
        public void Mura_CordoloInCottoEFeritoie()
        {
            var pezzi = DettagliOpere.MuraCortina(30f, 7f, config);
            foreach (var p in pezzi) Controlla(p, p.Nome);
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("cordolo")), "manca il cordolo");
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("feritoie")), "mancano le feritoie");
            var cordolo = pezzi.First(p => p.Nome.Contains("cordolo"));
            Assert.AreEqual(7f, MaxY(cordolo), 1e-3f);
            Assert.LessOrEqual(MaxY(cordolo), 7f + 1e-3f, "il cordolo supera il camminamento");
        }

        [Test]
        public void Cassero_ApertoHaVarcoEFinestraNelBuco()
        {
            var aperto = DettagliOpere.Cassero(14f, 8f, 12f, 5f, 4f, true, config);
            var murato = DettagliOpere.Cassero(14f, 8f, 12f, 5f, 4f, false, config);
            foreach (var p in aperto) Controlla(p, p.Nome);
            Assert.IsTrue(aperto.Any(p => p.Nome.Contains("beccatelli")), "mancano i beccatelli");
            Assert.IsTrue(aperto.Any(p => p.Nome.Contains("lunetta")), "manca la lunetta");
            Assert.IsTrue(aperto.Any(p => p.Nome.Contains("ghiera")), "manca la ghiera");
            Assert.IsTrue(aperto.Any(p => p.Nome.Contains("Grata")), "manca la grata");
            Assert.IsTrue(aperto.Any(p => p.Nome.Contains("portone")), "manca il portone aperto");
            Assert.Greater(aperto.Sum(p => p.Triangoli), murato.Sum(p => p.Triangoli), "il cassero aperto deve avere i pezzi del varco");
            Assert.IsFalse(murato.Any(p => p.Nome.Contains("grata") || p.Nome.Contains("portone")), "il murato non ha varco");
        }

        [Test]
        public void Torre_BugnatoMonoforeEBuche_CampanileConTettoSoloSeServe()
        {
            var torre = DettagliOpere.Torre(8f, 40f, false, false, config);
            foreach (var p in torre) Controlla(p, p.Nome);
            Assert.IsTrue(torre.Any(p => p.Nome.Contains("bugnato")), "manca il basamento");
            Assert.IsTrue(torre.Any(p => p.Nome.Contains("monofora")), "mancano le monofore");
            Assert.IsTrue(torre.Any(p => p.Nome.Contains("buche")), "mancano le buche pontaie");
            Assert.IsFalse(torre.Any(p => p.Nome.Contains("tettuccio")), "una torre gentilizia non ha il tettuccio");
            Assert.AreEqual(2f, MaxY(torre.First(p => p.Nome.Contains("bugnato"))), 1e-3f);

            var campanileConTetto = DettagliOpere.Torre(6f, 30f, true, true, config);
            var campanileSenza = DettagliOpere.Torre(6f, 30f, true, false, config);
            Assert.IsTrue(campanileConTetto.Any(p => p.Nome.Contains("tettuccio")), "il campanile vuole il tettuccio");
            Assert.IsTrue(campanileConTetto.Any(p => p.Nome.Contains("apertura campanaria")), "mancano le aperture");
            Assert.IsFalse(campanileSenza.Any(p => p.Nome.Contains("tettuccio")), "con la terrazza da scalare niente tettuccio");
            Assert.Greater(MaxY(campanileConTetto.First(p => p.Nome.Contains("tettuccio"))), 30f, "il tettuccio sta sopra la terrazza");
        }

        [Test]
        public void Chiesa_RosonePortaleMonoforeLeseneEArchetti()
        {
            var chiesa = DettagliOpere.Chiesa(16f, 30f, 18f, false, 0f, 0f, 4f, 0.6f, config);
            foreach (var p in chiesa) Controlla(p, p.Nome);
            Assert.IsTrue(chiesa.Any(p => p.Nome.Contains("rosone")), "manca il rosone");
            Assert.IsTrue(chiesa.Any(p => p.Nome.Contains("cornice portale")), "manca la cornice del portale");
            Assert.IsTrue(chiesa.Any(p => p.Nome.Contains("monofora")), "mancano le monofore");
            Assert.IsTrue(chiesa.Any(p => p.Nome.Contains("lesena")), "mancano le lesene");
            Assert.IsTrue(chiesa.Any(p => p.Nome.Contains("archetti pensili")), "mancano gli archetti pensili");
            var conPortico = DettagliOpere.Chiesa(16f, 30f, 18f, true, 4f, 4.5f, 4f, 0.6f, config);
            Assert.IsTrue(conPortico.Any(p => p.Nome.Contains("arco portico")), "mancano gli archi del portico di San Giacomo");
        }

        [Test]
        public void PalazzoBentivoglio_BiforeScrostatoEPuntelli()
        {
            var pezzi = DettagliOpere.PalazzoBentivoglio(40f, 20f, 18f, config);
            foreach (var p in pezzi) Controlla(p, p.Nome);
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("bifora")), "mancano le bifore");
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("cornice in cotto")), "manca la cornice di coronamento");
            Assert.GreaterOrEqual(pezzi.Count(p => p.Nome.Contains("intonaco scrostato")), 2, "servono due o tre zone scorticate");
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("puntello")), "mancano i puntelli");
        }

        [Test]
        public void Guasto_TraviMattoniEMonconeConFinestraVuota()
        {
            var pezzi = DettagliOpere.Guasto(config);
            foreach (var p in pezzi) Controlla(p, p.Nome);
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("travi spezzate")), "mancano le travi");
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("mattoni sparsi")), "mancano i mattoni");
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("moncone")), "manca il moncone");
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("finestra vuota")), "manca la finestra vuota");
        }

        [Test]
        public void RoccaCortina_BeccatelliEFeritoie()
        {
            var pezzi = DettagliOpere.RoccaCortina(24f, 10f, config);
            foreach (var p in pezzi) Controlla(p, p.Nome);
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("beccatelli")), "mancano i beccatelli della rocca");
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("feritoie")), "mancano le feritoie della rocca");
        }

        [Test]
        public void RuotaMulino_CerchioneRaggiEPale()
        {
            var ruota = DettagliOpere.RuotaMulino(config, 1.6f, 0.5f);
            Controlla(ruota, ruota.Nome);
            Assert.Greater(ruota.Triangoli, 4 * config.RaggiRuota, "la ruota deve avere raggi e pale, non un cilindro pieno");
            var raggio = ruota.Dati.Vertici.Max(v => Mathf.Sqrt(v.x * v.x + v.y * v.y));
            Assert.GreaterOrEqual(raggio, 1.6f - 0.01f, "il cerchione arriva al raggio");
            Assert.LessOrEqual(raggio, 2.3f, "le pale sporgono dal cerchione ma non troppo");
        }

        [Test]
        public void Stemmi_Texture256QuattroRiquadriDiversi()
        {
            var pixel = GeneratoreTexture.GeneraStemmi(256, PaletteStile.Bologna);
            Assert.AreEqual(256 * 256, pixel.Length);
            var colori = new List<Color32>[4];
            for (var i = 0; i < 4; i++) colori[i] = new List<Color32>();
            for (var y = 0; y < 256; y++)
            for (var x = 0; x < 256; x++)
            {
                var indice = (y / 128) * 2 + x / 128;
                var p = pixel[y * 256 + x];
                Assert.AreEqual(255, p.a, "i riquadri sono opachi");
                if (!colori[indice].Contains(p)) colori[indice].Add(p);
            }
            for (var i = 0; i < 4; i++) Assert.GreaterOrEqual(colori[i].Count, 3, $"lo stemma {i} è troppo semplice");
            var medie = colori.Select(c => new Color((float)c.Average(p => p.r), (float)c.Average(p => p.g), (float)c.Average(p => p.b)));
            var lista = medie.ToList();
            for (var i = 0; i < 4; i++)
            for (var j = i + 1; j < 4; j++)
                Assert.AreNotEqual(lista[i], lista[j], $"gli stemmi {i} e {j} hanno lo stesso campo");
        }

        [Test]
        public void Stemma_PannelloConUVDelSuoRiquadro()
        {
            for (var i = 0; i < 4; i++)
            {
                var pezzo = DettagliOpere.Stemma(i, 1.1f, 1.3f, config);
                Controlla(pezzo, pezzo.Nome);
                Assert.AreEqual(RuoloMateriale.Stemmi, pezzo.Ruolo);
                var u = pezzo.Dati.Uv.Min(p => p.x);
                var v = pezzo.Dati.Uv.Min(p => p.y);
                Assert.AreEqual((i % 2) * 0.5f, u, 1e-4f);
                Assert.AreEqual((i / 2) * 0.5f, v, 1e-4f);
                Assert.IsFalse(pezzo.Dettaglio, "lo stemma si vede anche da lontano");
            }
        }

        [Test]
        public void MascheraOrti_NonCopreLeCelleDiScavo()
        {
            var scavo = new RasterSuolo(Vector2.zero, new Vector2(20f, 20f), 0.5f);
            scavo.Capsula(new Vector2(10f, 0f), new Vector2(10f, 20f), 1.2f, RasterSuolo.Scavo);
            var orto = new List<Vector2> { new(2f, 2f), new(18f, 2f), new(18f, 18f), new(2f, 18f) };
            var maschera = SuoloBologna.Maschera(scavo, new[] { orto }, RasterSuolo.Citta);
            var coperte = 0;
            for (var r = 0; r < maschera.Righe; r++)
            for (var c = 0; c < maschera.Colonne; c++)
            {
                if (maschera[c, r] == RasterSuolo.Citta) coperte++;
                Assert.IsFalse(maschera[c, r] == RasterSuolo.Citta && scavo[c, r] == RasterSuolo.Scavo, $"orticello sopra lo scavo in {c},{r}");
            }
            Assert.Greater(coperte, 800, "l'orto deve restare quasi tutto");
        }

        [Test]
        public void Opere_SottoIlTettoDiTriangoli()
        {
            Assert.LessOrEqual(DettagliOpere.Chiesa(16f, 30f, 18f, true, 4f, 4.5f, 4f, 0.6f, config).Sum(p => p.Triangoli), 8700);
            Assert.LessOrEqual(DettagliOpere.PalazzoBentivoglio(40f, 20f, 18f, config).Sum(p => p.Triangoli), 8700);
            Assert.LessOrEqual(DettagliOpere.Torre(8f, 40f, true, true, config).Sum(p => p.Triangoli), 8700);
            Assert.LessOrEqual(DettagliOpere.Cassero(14f, 8f, 12f, 5f, 4f, true, config).Sum(p => p.Triangoli), 8700);
        }
    }
}
