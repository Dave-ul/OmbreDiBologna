using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La pianta antica dipinta sulla tela: carta dentro le mura, campagna tratteggiata fuori, isolati in coppo con contorno,
    /// strade e piazze di carta, canali verde-azzurri, mura spesse con le porte segnate, cornice e rosa dei venti.
    /// </summary>
    public class PiantaAnticaTest
    {
        const float Tolleranza = 1e-3f;

        ConfigMappa config;
        PiantaAntica antica;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigMappa>();
            config.LatoPianta = 320;
            config.MargineMondo = 60f;
            config.NumeroMacchie = 4;
            config.RaggioRosa = 14f;
            config.LatoPorta = 6f;
            antica = PiantaAntica.Dipingi(Finta(), config);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static List<Vector2> Quadrato(float x, float y, float lato) => new()
        {
            new Vector2(x, y), new Vector2(x + lato, y), new Vector2(x + lato, y + lato), new Vector2(x, y + lato),
        };

        /// <summary>Una città finta ma con tutto: mura quadrate, un isolato, una via, un canale e una porta.</summary>
        static PiantaStorica Finta()
        {
            var pianta = new PiantaStorica
            {
                Confine = Quadrato(-200f, -200f, 400f),
            };
            pianta.Strade.Add(new TracciatoPianta
            {
                Nome = "Via", Larghezza = 8f, Punti = { new Vector2(-190f, 0f), new Vector2(190f, 0f) },
            });
            pianta.Isolati.Add(new IsolatoPianta { Contorno = Quadrato(-150f, -150f, 90f) });
            pianta.Canali.Add(new TracciatoPianta
            {
                Nome = "Canale", Punti = { new Vector2(0f, -190f), new Vector2(0f, 190f) },
            });
            pianta.Porte.Add(new TracciatoPianta { Nome = "Porta", Punti = { new Vector2(200f, 60f) } });
            return pianta;
        }

        Color32 Colore(Vector2 mondo)
        {
            var uv = antica.Proiezione.InUv(mondo);
            var x = Mathf.Clamp(Mathf.FloorToInt(uv.x * antica.Tela.Larghezza), 0, antica.Tela.Larghezza - 1);
            var y = Mathf.Clamp(Mathf.FloorToInt(uv.y * antica.Tela.Altezza), 0, antica.Tela.Altezza - 1);
            return antica.Tela.Leggi(x, y);
        }

        bool UnoDi(Vector2 mondo, params Color[] ammessi) => ammessi.Select(c => (Color32)c).Contains(Colore(mondo));

        [Test]
        public void Dipingi_TuttiIPixelSonoOpachi()
        {
            Assert.AreEqual(320 * 320, antica.Tela.Pixel.Length);
            foreach (var pixel in antica.Tela.Pixel) Assert.AreEqual(255, pixel.a);
        }

        [Test]
        public void Mondo_EEQquadratoEComprendeLaCittaConIlMargine()
        {
            Assert.AreEqual(antica.Mondo.width, antica.Mondo.height, Tolleranza);
            Assert.IsTrue(antica.Mondo.Contains(new Vector2(-200f, -200f)));
            Assert.IsTrue(antica.Mondo.Contains(new Vector2(200f, 200f)));
            Assert.Greater(antica.Mondo.width, 400f, "attorno alle mura c'è la campagna");
            Assert.AreEqual(320, antica.Tela.Larghezza);
        }

        [Test]
        public void Dipingi_FuoriLeMuraECampagna()
        {
            Assert.IsTrue(UnoDi(new Vector2(224f, 224f), config.Campagna, config.CampagnaTratteggio), "campagna a nord-est");
            Assert.IsTrue(UnoDi(new Vector2(-224f, -224f), config.Campagna, config.CampagnaTratteggio), "campagna a sud-ovest");
        }

        [Test]
        public void Dipingi_DentroLeMuraECarta()
        {
            Assert.IsTrue(UnoDi(new Vector2(100f, 150f), config.Carta, config.CartaMacchia), "il suolo della città");
        }

        [Test]
        public void Dipingi_IsolatiInCoppoConTratteggio()
        {
            Assert.IsTrue(UnoDi(new Vector2(-100f, -100f), config.IsolatoCoppo, config.IsolatoOcra, config.IsolatoTratteggio),
                "dentro l'isolato");
        }

        [Test]
        public void Dipingi_IlCanaleHaIlColoreDellAcqua()
        {
            Assert.AreEqual((Color32)config.Canale, Colore(new Vector2(0f, -120f)));
        }

        [Test]
        public void Dipingi_LeMuraSonoScureELaPortaESegnata()
        {
            Assert.AreEqual((Color32)config.Mura, Colore(new Vector2(200f, -100f)), "la cortina a est");
            Assert.AreEqual((Color32)config.Carta, Colore(new Vector2(200f, 60f)), "la porta è un varco di carta");
        }

        [Test]
        public void RosaDeiVenti_StaInAltoASinistraFuoriDalleMura()
        {
            var centro = new Vector2(antica.Tela.Larghezza * config.PosizioneRosa.x, antica.Tela.Altezza * config.PosizioneRosa.y);
            Assert.Greater(centro.y, antica.Tela.Altezza * 0.7f, "in alto");
            Assert.Less(centro.x, antica.Tela.Larghezza * 0.3f, "a sinistra");
            var rubrica = (Color32)config.Rubrica;
            var inchiostro = (Color32)config.Inchiostro;
            var punte = 0;
            for (var y = 0; y < antica.Tela.Altezza; y++)
                for (var x = 0; x < antica.Tela.Larghezza; x++)
                {
                    var pixel = antica.Tela.Leggi(x, y);
                    var eRubrica = pixel.r == rubrica.r && pixel.g == rubrica.g && pixel.b == rubrica.b;
                    var eInchiostro = pixel.r == inchiostro.r && pixel.g == inchiostro.g && pixel.b == inchiostro.b;
                    if (!eRubrica && !eInchiostro) continue;
                    var dentroLaRosa = Vector2.Distance(new Vector2(x, y), centro) <= config.RaggioRosa * 1.1f;
                    if (dentroLaRosa) punte++;
                    if (x > antica.Tela.Larghezza * 0.6f && y < antica.Tela.Altezza * 0.4f && eRubrica)
                        Assert.Fail($"la rosa non deve stare in basso a destra (pixel {x},{y})");
                }
            Assert.Greater(punte, 100, "la stella è piena di inchiostro e rubrica");
        }

        [Test]
        public void Dipingi_DueVolte_LoStessoDisegno()
        {
            var seconda = PiantaAntica.Dipingi(Finta(), config);
            CollectionAssert.AreEqual(antica.Tela.Pixel, seconda.Tela.Pixel, "le macchie hanno un seme fisso");
        }

        [Test]
        public void Conta_ContaIPixelDiOgniCategoria()
        {
            var conteggi = PiantaAntica.Conta(antica, config);
            Assert.AreEqual(320 * 320, conteggi.Totale);
            Assert.Greater(conteggi.Campagna, 0);
            Assert.Greater(conteggi.Carta, 0);
            Assert.Greater(conteggi.Isolati, 0);
            Assert.Greater(conteggi.Canali, 0);
            Assert.Greater(conteggi.Mura, 0);
            Assert.AreEqual(320 * 320, conteggi.Campagna + conteggi.Carta + conteggi.Isolati + conteggi.Canali + conteggi.Mura +
                                      conteggi.Inchiostro + conteggi.Altro);
        }

        [Test]
        public void Dipingi_SenzaMura_NonEsplode()
        {
            var vuota = new PiantaStorica();
            var dipinta = PiantaAntica.Dipingi(vuota, config);
            Assert.AreEqual(320 * 320, dipinta.Tela.Pixel.Length);
        }
    }
}
