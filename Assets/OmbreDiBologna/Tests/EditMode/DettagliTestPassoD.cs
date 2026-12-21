using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove del passo D prima parte: dettagli sui canali (ponticelli, gradini, lavatoi) e loro regole.</summary>
    public class DettagliTestPassoD
    {
        static ConfigCanali Config()
        {
            var config = ScriptableObject.CreateInstance<ConfigCanali>();
            return config;
        }

        static ReteCanali Rete(float lunghezza, float larghezza = 6f)
        {
            var rete = new ReteCanali();
            rete.Tratti.Add(new TrattoCanale { Nome = "Canale di Reno", A = new Vector2(0f, 0f), B = new Vector2(lunghezza, 0f), Larghezza = larghezza });
            rete.Pezzi.Add(new PezzoCanale { Nome = "Canale di Reno", Larghezza = larghezza });
            return rete;
        }

        [Test]
        public void Dettagli_MaiPiuDiDodici_EAlternati()
        {
            var config = Config();
            try
            {
                var dettagli = DisposizioneDettagliCanali.Disponi(Rete(1200f), new Opifici(), config);
                Assert.LessOrEqual(dettagli.Count, config.MassimoDettagliCanali);
                Assert.Greater(dettagli.Count, 0, "servono almeno alcuni dettagli su un canale lungo");
                Assert.IsTrue(dettagli.Any(d => d.Tipo == TipoDettaglioCanale.Ponticello));
                Assert.IsTrue(dettagli.Any(d => d.Tipo == TipoDettaglioCanale.Gradini));
                Assert.IsTrue(dettagli.Any(d => d.Tipo == TipoDettaglioCanale.Lavatoio));
                for (var i = 0; i < dettagli.Count; i++)
                for (var j = i + 1; j < dettagli.Count; j++)
                    Assert.GreaterOrEqual(Vector2.Distance(dettagli[i].Centro, dettagli[j].Centro), config.PassoMinimoDettagli - 1e-3f,
                        "due dettagli troppo vicini");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Dettagli_LontaniDaVolteOpificiTuffiEEstremi()
        {
            var config = Config();
            try
            {
                var rete = Rete(400f);
                rete.Volte.Add(new VoltaCanale { Centro = new Vector2(150f, 0f), Lunghezza = 6f });
                var opifici = new Opifici();
                opifici.Mulini.Add(new Mulino { Centro = new Vector2(250f, 0f) });
                var tuffi = new List<Vector2> { new(80f, 0f), new(330f, 0f) };
                var dettagli = DisposizioneDettagliCanali.Disponi(rete, opifici, config, tuffi);
                var esclusi = new List<Vector2> { new(150f, 0f), new(250f, 0f), new(80f, 0f), new(330f, 0f), new(0f, 0f), new(400f, 0f) };
                foreach (var d in dettagli)
                {
                    foreach (var punto in esclusi)
                        Assert.GreaterOrEqual(Vector2.Distance(d.Centro, punto), config.DistanzaDettagliLibera - 1e-3f,
                            $"{d.Tipo} a {d.Centro} troppo vicino a {punto}");
                    Assert.GreaterOrEqual(d.Centro.x, config.DistanzaDettagliLibera - 1e-3f, "dettaglio su un capo");
                    Assert.LessOrEqual(d.Centro.x, 400f - config.DistanzaDettagliLibera + 1e-3f, "dettaglio su un capo");
                }
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void CoppiNeve_MantoContinuoESottiliTrattiRossi()
        {
            const int lato = 256;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.CoppiNeve, lato, 1506, PaletteStile.Bologna);
            var chiari = 0;
            var rosso = new bool[pixel.Length];
            for (var i = 0; i < pixel.Length; i++)
            {
                var p = pixel[i];
                var lum = (p.r + p.g + p.b) / 3f;
                if (lum > 190f && Mathf.Abs(p.r - p.b) < 35) chiari++;
                rosso[i] = p.r > p.b + 45 && lum < 165f;
            }
            var frazione = chiari / (float)pixel.Length;
            Assert.GreaterOrEqual(frazione, 0.85f, "il manto bianco è troppo poco continuo: " + frazione.ToString("0.000"));
            Assert.LessOrEqual(frazione, 0.92f, "la neve copre troppo il tetto: " + frazione.ToString("0.000"));
            var visitati = new bool[pixel.Length];
            var massima = 0;
            var pila = new Stack<int>();
            for (var i = 0; i < pixel.Length; i++)
            {
                if (!rosso[i] || visitati[i]) continue;
                var conta = 0;
                visitati[i] = true;
                pila.Push(i);
                while (pila.Count > 0)
                {
                    var q = pila.Pop();
                    conta++;
                    var x = q % lato;
                    var y = q / lato;
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        var nx = x + dx;
                        var ny = y + dy;
                        if (nx < 0 || nx >= lato || ny < 0 || ny >= lato) continue;
                        var n = ny * lato + nx;
                        if (!rosso[n] || visitati[n]) continue;
                        visitati[n] = true;
                        pila.Push(n);
                    }
                }
                if (conta > massima) massima = conta;
            }
            Assert.LessOrEqual(massima, 40, "un tratto rosso connesso è più grande di 40 pixel: " + massima);
        }

        [Test]
        public void Dettagli_SoloCanaliDentroLeMura()
        {
            var config = Config();
            try
            {
                var rete = Rete(400f);
                rete.Pezzi[0].Fuori = true;
                var dettagli = DisposizioneDettagliCanali.Disponi(rete, new Opifici(), config);
                Assert.IsEmpty(dettagli, "un canale fuori dalle mura non riceve dettagli");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
