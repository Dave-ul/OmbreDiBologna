using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Porte su mura quadrate di 100 m in scala 1: dove arrivano le strade, i canali, le sagome OSM e gli incroci.</summary>
    public class PostiPorteTest
    {
        const float Lato = 100f;
        ConfigMura config;
        PiantaStorica pianta;
        AnelloMura anello;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigMura>();
            var quadrato = new List<Vector2> { new(0, 0), new(Lato, 0), new(Lato, Lato), new(0, Lato) };
            pianta = new PiantaStorica { Confine = quadrato };
            pianta.Strade.Add(new TracciatoPianta { Nome = "Via Sud", Larghezza = 6f, Punti = { new(50, 50), new(50, 1.5f) } });
            pianta.Strade.Add(new TracciatoPianta { Nome = "Via Est", Larghezza = 6f, Punti = { new(50, 50), new(120, 50) } });
            pianta.Strade.Add(new TracciatoPianta { Nome = "Via Corta", Larghezza = 6f, Punti = { new(45, 48), new(55, 48) } });
            pianta.Strade.Add(new TracciatoPianta { Nome = "Via Lunga", Larghezza = 6f, Punti = { new(10, 70), new(90, 70) } });
            pianta.Strade.Add(new TracciatoPianta { Nome = "Via Traversa", Larghezza = 6f, Punti = { new(20, 60), new(20, 90) } });
            pianta.Canali.Add(new TracciatoPianta { Nome = "Canale di Reno", Punti = { new(0, 30), new(30, 30) } });
            pianta.Porte.Add(new TracciatoPianta
            {
                Nome = "Torresotto di Prova", Punti = { new(60, 70) },
                Sagoma = { new(57, 66), new(63, 66), new(63, 74), new(57, 74) },
            });
            anello = CerchiaMura.Traccia(quadrato, config, 1f);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        PortaPosata Posa(TipoPorta tipo, string posizione) =>
            PostiPorte.Posa(new PortaDati { Tipo = tipo, Nome = "Porta di Prova", Posizione = posizione, Fonte = "F" }, pianta, anello, config);

        static void Vicini(Vector2 atteso, Vector2 vero, float tolleranza = 1e-2f) =>
            Assert.That(Vector2.Distance(atteso, vero), Is.LessThan(tolleranza), $"atteso {atteso}, trovato {vero}");

        [Test]
        public void Via_LaPortaStaDoveLaStradaArrivaAlleMura()
        {
            var porta = Posa(TipoPorta.Porta, "via:Via Sud");
            Vicini(new Vector2(50, 0), porta.Centro);
            Vicini(Vector2.down, porta.Avanti, 1e-4f);
            Assert.AreEqual(50f, porta.Ascissa, 1e-2f);
            Assert.AreEqual(config.LarghezzaCassero, porta.Larghezza, 1e-4f);
            Assert.AreEqual("Porta di Prova", porta.Nome);
            Assert.AreEqual("F", porta.Fonte);
        }

        [Test]
        public void Via_AncheQuandoLaStradaPassaOltreLeMura()
        {
            var porta = Posa(TipoPorta.Porta, "via:Via Est");
            Vicini(new Vector2(Lato, 50), porta.Centro);
            Vicini(Vector2.right, porta.Avanti, 1e-4f);
        }

        [Test]
        public void Cassero_SuUnoSpigoloStaSullaCordaTraLeCortine()
        {
            pianta.Strade.Add(new TracciatoPianta { Nome = "Via dello Spigolo", Larghezza = 6f, Punti = { new(80, 30), new(98, -1) } });
            var porta = Posa(TipoPorta.Porta, "via:Via dello Spigolo");
            var mezza = config.LarghezzaCassero / 2f;
            var prima = CerchiaMura.PuntoA(anello.Interno, porta.Ascissa - mezza, out _);
            var dopo = CerchiaMura.PuntoA(anello.Interno, porta.Ascissa + mezza, out _);
            Assert.Less(Vector2.Distance(prima, new Vector2(Lato, 0)), config.LarghezzaCassero, "la porta è vicino allo spigolo");
            Vicini((prima + dopo) / 2f, porta.Centro);
            Assert.AreEqual(0f, Vector2.Dot(porta.Avanti, dopo - prima), 1e-3f, "il cassero è girato come la corda");
            Assert.Greater(porta.Avanti.x, 0f);
            Assert.Less(porta.Avanti.y, 0f, "verso fuori, tra est e sud");
        }

        [Test]
        public void Cassero_ImprontaDalDentroAlFuoriDelleMura()
        {
            var porta = Posa(TipoPorta.Porta, "via:Via Sud");
            Assert.IsTrue(Geometria2D.Contiene(porta.Impronta, new Vector2(50, config.SporgenzaDentro - 0.1f)));
            Assert.IsTrue(Geometria2D.Contiene(porta.Impronta, new Vector2(50, -config.SpessoreCinta - config.SporgenzaFuori + 0.1f)));
            Assert.IsFalse(Geometria2D.Contiene(porta.Impronta, new Vector2(50, config.SporgenzaDentro + 0.1f)));
            Assert.IsTrue(Geometria2D.Contiene(porta.Impronta, new Vector2(50 + config.LarghezzaCassero / 2 - 0.1f, 0)));
            Assert.IsFalse(Geometria2D.Contiene(porta.Impronta, new Vector2(50 + config.LarghezzaCassero / 2 + 0.1f, 0)));
        }

        [Test]
        public void Via_TroppoLontanaDalleMura_ErroreColNome()
        {
            config.DistanzaMassimaPorta = 40f;
            var errore = Assert.Throws<InvalidOperationException>(() => Posa(TipoPorta.Porta, "via:Via Corta"));
            StringAssert.Contains("Porta di Prova", errore.Message);
            StringAssert.Contains("Via Corta", errore.Message);
        }

        [Test]
        public void Via_Inesistente_ErroreColNome()
        {
            var errore = Assert.Throws<InvalidOperationException>(() => Posa(TipoPorta.Porta, "via:Via Mai Vista"));
            StringAssert.Contains("Via Mai Vista", errore.Message);
        }

        [Test]
        public void Posizione_SenzaPrefissoNoto_Errore() =>
            Assert.Throws<FormatException>(() => Posa(TipoPorta.Porta, "piazza:Piazza Maggiore"));

        [Test]
        public void Canale_LaGradaStaDoveIlCanaleTraversaLeMura()
        {
            var grada = Posa(TipoPorta.Grada, "canale:Canale di Reno");
            Vicini(new Vector2(0, 30), grada.Centro);
            Vicini(Vector2.left, grada.Avanti, 1e-4f);
            CollectionAssert.IsEmpty(grada.Impronta, "la grada non toglie case");
        }

        [Test]
        public void Osm_IlTorresottoPrendeLaSagomaGirataComeLaStrada()
        {
            var torresotto = Posa(TipoPorta.Torresotto, "osm:Torresotto di Prova");
            Vicini(new Vector2(60, 70), torresotto.Centro);
            Assert.AreEqual(1f, Mathf.Abs(torresotto.Avanti.x), 1e-4f, "lungo Via Lunga");
            Assert.AreEqual(6f, torresotto.Profondita, 1e-3f);
            Assert.AreEqual(8f, torresotto.Larghezza, 1e-3f);
            Assert.AreEqual(48f, Geometria2D.Area(torresotto.Impronta), 1e-2f);
        }

        [Test]
        public void Incrocio_IlTorresottoSenzaSagomaPrendeLeMisureDellaConfigurazione()
        {
            var torresotto = Posa(TipoPorta.Torresotto, "incrocio:Via Lunga|Via Traversa");
            Vicini(new Vector2(20, 70), torresotto.Centro);
            Assert.AreEqual(1f, Mathf.Abs(torresotto.Avanti.x), 1e-4f, "lungo la prima strada");
            Assert.AreEqual(config.ProfonditaTorresotto, torresotto.Profondita, 1e-4f);
            Assert.AreEqual(config.LarghezzaTorresotto, torresotto.Larghezza, 1e-4f);
        }

        [Test]
        public void Incrocio_TraStradeCheNonSiToccano_Errore()
        {
            var errore = Assert.Throws<InvalidOperationException>(() => Posa(TipoPorta.Torresotto, "incrocio:Via Sud|Via Lunga"));
            StringAssert.Contains("non si incrociano", errore.Message);
        }

        [Test]
        public void Osm_SagomaMancante_ErroreColNome()
        {
            var errore = Assert.Throws<InvalidOperationException>(() => Posa(TipoPorta.Torresotto, "osm:Torresotto Sparito"));
            StringAssert.Contains("Torresotto Sparito", errore.Message);
        }

        [Test]
        public void Osm_UnaPortaConLaSagomaVaSulleMuraDavanti()
        {
            pianta.Porte.Add(new TracciatoPianta
            {
                Nome = "Porta di Sagoma", Punti = { new(80, 103) }, Sagoma = { new(77, 101), new(83, 101), new(83, 105), new(77, 105) },
            });
            var porta = Posa(TipoPorta.Porta, "osm:Porta di Sagoma");
            Vicini(new Vector2(80, Lato), porta.Centro);
            Vicini(Vector2.up, porta.Avanti, 1e-4f);
            Assert.AreEqual(4, porta.Impronta.Count);
        }

        [Test]
        public void Murata_ComeUnaPortaSulleMura()
        {
            var murata = Posa(TipoPorta.Murata, "via:Via Sud");
            Assert.AreEqual(TipoPorta.Murata, murata.Tipo);
            Assert.That(murata.Impronta.Count, Is.EqualTo(4));
        }
    }
}
