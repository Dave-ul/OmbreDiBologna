using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Il file vero delle porte e la pianta vera: dodici porte posate sulle mura, torresotti in città, canali e opifici.</summary>
    public class DatiMuraTest
    {
        const int PorteDellaCircla = 12;
        const int TorresottiMinimi = 5;
        /// <summary>La Grada dei dati e quella di OSM distano al massimo così (metri di gioco).</summary>
        const float ScartoGrada = 30f;
        const int MuliniMinimi = 3;
        const float DietroLaPorta = 10f;
        /// <summary>Oltre il bordo esterno del fossato, che con la pianta a grandezza vera sta a circa 19 m dalle mura.</summary>
        const float OltreIlFossato = 5f;

        static string Dati(string file) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", file);

        ConfigPianta configPianta;
        ConfigMura config;
        ConfigCanali canali;
        PiantaStorica pianta;
        AnelloMura anello;
        System.Collections.Generic.List<PortaPosata> posate;

        [OneTimeSetUp]
        public void Prepara()
        {
            configPianta = ScriptableObject.CreateInstance<ConfigPianta>();
            config = ScriptableObject.CreateInstance<ConfigMura>();
            canali = ScriptableObject.CreateInstance<ConfigCanali>();
            var osm = LettoreGeoJson.Leggi(File.ReadAllText(Dati("pianta-osm.geojson")));
            pianta = PiantaStorica.Costruisci(osm, LettoreCorrezioni.Leggi(File.ReadAllText(Dati("correzioni-1506.tsv"))), configPianta);
            (anello, posate) = PostiPorte.PosaTutte(Porte(), pianta, config, configPianta.Scala);
        }

        [OneTimeTearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(configPianta);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(canali);
        }

        static System.Collections.Generic.List<PortaDati> Porte() => LettoreLuoghi.Porte(File.ReadAllText(Dati("porte-1506.tsv")));

        PortaPosata Posa(PortaDati dati) => PostiPorte.Posa(dati, pianta, anello, config);

        [Test]
        public void LettorePorte_LeggeTipiEPosizioni()
        {
            var porte = LettoreLuoghi.Porte(LettoreLuoghi.IntestazionePorte +
                                             "\n# commento\nporta\tPorta A\tvia:Via A\tF\tnota\nmurata\tPorta B\tvia:Via B\tF\t\ntorresotto\tT\tosm:T\tF\t\ngrada\tG\tcanale:C\tF\t\n");
            CollectionAssert.AreEqual(new[] { TipoPorta.Porta, TipoPorta.Murata, TipoPorta.Torresotto, TipoPorta.Grada }, porte.Select(p => p.Tipo));
            Assert.AreEqual("Porta A", porte[0].Nome);
            Assert.AreEqual("via:Via A", porte[0].Posizione);
            Assert.AreEqual("F", porte[0].Fonte);
        }

        [Test]
        public void LettorePorte_TipoSconosciutoDiceLaRiga()
        {
            var errore = Assert.Throws<FormatException>(() =>
                LettoreLuoghi.Porte(LettoreLuoghi.IntestazionePorte + "\nponte\tPonte\tvia:Via A\tF\t\n"));
            StringAssert.Contains("riga 2", errore.Message);
        }

        [Test]
        public void OgniFonteDellePorte_EInStoria1506()
        {
            var storia = File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "storia-1506.md"));
            CollectionAssert.IsEmpty(Porte().Select(p => p.Fonte).Distinct().Where(s => !storia.Contains($"**{s}**")));
        }

        [Test]
        public void LeDodiciPorteDel1506_ConPeradelliMurataESenzaSantIsaia()
        {
            var porte = Porte();
            Assert.AreEqual(PorteDellaCircla, porte.Count(p => p.Tipo is TipoPorta.Porta or TipoPorta.Murata));
            Assert.AreEqual("Porta Peradelli", porte.Single(p => p.Tipo == TipoPorta.Murata).Nome);
            Assert.IsFalse(porte.Any(p => p.Nome.Contains("Isaia")), "Porta Sant'Isaia è del 1568");
            Assert.GreaterOrEqual(porte.Count(p => p.Tipo == TipoPorta.Torresotto), TorresottiMinimi);
            Assert.AreEqual(porte.Count, porte.Select(p => p.Nome).Distinct().Count());
        }

        [Test]
        public void LePorteSulleMura_SonoDistinteENonSiToccano()
        {
            var perimetro = CerchiaMura.Perimetro(anello.Interno);
            var ascisse = Porte().Where(p => p.Tipo is TipoPorta.Porta or TipoPorta.Murata).Select(Posa).Select(p => p.Ascissa).OrderBy(s => s).ToList();
            for (var i = 0; i < ascisse.Count; i++)
            {
                var distanza = (ascisse[(i + 1) % ascisse.Count] - ascisse[i] + perimetro) % perimetro;
                Assert.Greater(distanza, config.LarghezzaCassero * 2f, $"porte {i} e {i + 1} troppo vicine");
            }
        }

        [Test]
        public void LePorte_GuardanoFuoriDalleMura()
        {
            foreach (var porta in posate.Where(p => p.Tipo is TipoPorta.Porta or TipoPorta.Murata))
            {
                Assert.IsTrue(Geometria2D.Contiene(anello.Interno, porta.Centro - porta.Avanti * DietroLaPorta), $"{porta.Nome}: dietro c'è la città");
                var davanti = (config.DistanzaFossato + config.LarghezzaFossato) * configPianta.Scala + config.SporgenzaFuori + OltreIlFossato;
                Assert.IsFalse(Geometria2D.Contiene(anello.FossatoFuori, porta.Centro + porta.Avanti * davanti), $"{porta.Nome}: davanti, oltre il fossato");
            }
        }

        [Test]
        public void ITorresotti_StannoInCittaLontanoDalleMura()
        {
            foreach (var torresotto in Porte().Where(p => p.Tipo == TipoPorta.Torresotto).Select(Posa))
            {
                Assert.IsTrue(Geometria2D.Contiene(pianta.Confine, torresotto.Centro), torresotto.Nome);
                Assert.Greater(Facciate.DistanzaDalBordo(pianta.Confine, torresotto.Centro), config.DistanzaMassimaPorta, torresotto.Nome);
            }
        }

        [Test]
        public void LaGrada_VicinaAQuellaDiOpenStreetMap()
        {
            var grada = Posa(Porte().Single(p => p.Tipo == TipoPorta.Grada));
            var osm = pianta.Porte.Single(p => p.Nome == "Grada").Punti[0];
            Assert.Less(Vector2.Distance(osm, grada.Centro), ScartoGrada);
        }

        [Test]
        public void LAnelloVero_EsempliceELeLineeNonSiIncrociano()
        {
            Assert.Less(anello.Interno.Count, pianta.Confine.Count / 2, "il confine si semplifica");
            foreach (var linea in new[] { anello.Interno, anello.Esterno, anello.FossatoDentro, anello.FossatoFuori, anello.Barriera })
                Assert.IsTrue(Facciate.Semplice(linea));
            Assert.IsTrue(anello.Barriera.All(p => !Geometria2D.Contiene(anello.FossatoFuori, p)));
        }

        [Test]
        public void LaReteVera_ConVolteVarchiEIlNavileFuori()
        {
            var rete = CostruzioneCanali.Costruisci(pianta, anello.Barriera, canali, configPianta.Scala);
            Assert.IsTrue(rete.Pezzi.Any(p => p.Nome == canali.CanaleOpifici));
            Assert.IsTrue(rete.Pezzi.Any(p => p.Fuori && p.Nome.Contains("Navile")), "il Navile esce verso il Macagnano");
            Assert.IsTrue(rete.Varchi.Any(v => v.Nome == "Canale di Reno"), "il Reno entra alla Grada");
            Assert.IsNotEmpty(rete.Volte);
            var opifici = DisposizioneOpifici.Disponi(rete, canali);
            Assert.GreaterOrEqual(opifici.Mulini.Count, MuliniMinimi);
            Assert.IsNotEmpty(opifici.Tintorie);
        }
    }
}
