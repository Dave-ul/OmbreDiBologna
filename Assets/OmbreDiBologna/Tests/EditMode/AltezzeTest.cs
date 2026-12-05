using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Lettura di altezze-1506.tsv, altezze delle case per zona, tolleranze e confronto con gli edifici generati.</summary>
    public class AltezzeTest
    {
        const float Tolleranza = 1e-4f;
        ConfigAltezze config;

        [SetUp]
        public void Prepara() => config = AltezzeDiProva.Config();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static string Riga(string nome, string tipo, string zona, string altezza, string oggi, string piani, string fonte, string certezza,
            string nota) => string.Join("\t", nome, tipo, zona, altezza, oggi, piani, fonte, certezza, nota) + "\n";

        static FormatException Errore(string righe) =>
            Assert.Throws<FormatException>(() => LettoreAltezze.Leggi(LettoreAltezze.Intestazione + "\n# commento\n" + righe));

        [Test]
        public void Lettore_LeggeLeRigheESaltaICommenti()
        {
            var tabella = LettoreAltezze.Leggi(LettoreAltezze.Intestazione + "\n# commento\n\n" +
                Riga("Torre A", "torre", "centro", "61", "61", "", "WP-Torri; BW-Torri", "stimata", "forse più alta") +
                Riga("Palazzo B", "luogo", "strade-maggiori", "18,5", "0", "3", "WP-Palazzo", "storica", ""));
            Assert.AreEqual(2, tabella.Righe.Count);
            var torre = tabella.Di("Torre A");
            Assert.AreEqual(TipoAltezza.Torre, torre.Tipo);
            Assert.AreEqual(ZonaAltezza.Centro, torre.Zona);
            Assert.AreEqual(61f, torre.Altezza1506, Tolleranza);
            Assert.AreEqual(61f, torre.AltezzaOggi.Value, Tolleranza);
            Assert.IsNull(torre.Piani);
            CollectionAssert.AreEqual(new[] { "WP-Torri", "BW-Torri" }, torre.Fonti);
            Assert.AreEqual(CertezzaAltezza.Stimata, torre.Certezza);
            var palazzo = tabella.Di("Palazzo B");
            Assert.AreEqual(18.5f, palazzo.Altezza1506, Tolleranza, "si accetta anche la virgola");
            Assert.IsNull(palazzo.AltezzaOggi, "zero vuol dire che oggi non c'è più");
            Assert.AreEqual(3, palazzo.Piani);
            Assert.AreEqual(ZonaAltezza.StradeMaggiori, palazzo.Zona);
            Assert.AreEqual(4, torre.Riga, "intestazione, commento e riga vuota prima");
        }

        [Test]
        public void Lettore_ZonaVuotaENessuna()
        {
            var riga = LettoreAltezze.Leggi(LettoreAltezze.Intestazione + "\n" + Riga("X", "luogo", "", "5", "", "", "WP-Torri", "misurata", ""))
                .Di("X");
            Assert.AreEqual(ZonaAltezza.Nessuna, riga.Zona);
            Assert.IsNull(riga.AltezzaOggi);
        }

        [Test]
        public void Lettore_IntestazioneSbagliata()
        {
            var errore = Assert.Throws<FormatException>(() => LettoreAltezze.Leggi("nome\ttipo\n"));
            StringAssert.Contains("riga 1", errore.Message);
        }

        [Test]
        public void Lettore_ValoriSconosciutiDiconoLaRiga()
        {
            StringAssert.Contains("riga 3", Errore(Riga("X", "castello", "centro", "5", "", "", "F", "misurata", "")).Message);
            StringAssert.Contains("zona", Errore(Riga("X", "torre", "collina", "5", "", "", "F", "misurata", "")).Message);
            StringAssert.Contains("certezza", Errore(Riga("X", "torre", "centro", "5", "", "", "F", "forse", "")).Message);
        }

        [Test]
        public void Lettore_NumeriSbagliati()
        {
            StringAssert.Contains("positiv", Errore(Riga("X", "torre", "centro", "0", "", "", "F", "misurata", "")).Message);
            StringAssert.Contains("numero", Errore(Riga("X", "torre", "centro", "alta", "", "", "F", "misurata", "")).Message);
            StringAssert.Contains("piani", Errore(Riga("X", "torre", "centro", "5", "", "2.5", "F", "misurata", "")).Message);
            StringAssert.Contains("piani", Errore(Riga("X", "torre", "centro", "5", "", "0", "F", "misurata", "")).Message);
            StringAssert.Contains("oggi", Errore(Riga("X", "torre", "centro", "5", "-3", "", "F", "misurata", "")).Message);
        }

        [Test]
        public void Lettore_StimataSenzaNotaFonteVuotaENomeDoppio()
        {
            StringAssert.Contains("nota", Errore(Riga("X", "torre", "centro", "5", "", "", "F", "stimata", "")).Message);
            StringAssert.Contains("fonte", Errore(Riga("X", "torre", "centro", "5", "", "", "", "misurata", "")).Message);
            var doppio = Errore(Riga("X", "torre", "centro", "5", "", "", "F", "misurata", "") + Riga("X", "torre", "centro", "6", "", "", "F", "misurata", ""));
            StringAssert.Contains("riga 4", doppio.Message);
            StringAssert.Contains("X", doppio.Message);
        }

        [Test]
        public void Tabella_NomeSconosciutoLoDice()
        {
            var errore = Assert.Throws<KeyNotFoundException>(() => AltezzeDiProva.Tabella().Di("Torre che non c'è"));
            StringAssert.Contains("Torre che non c'è", errore.Message);
            Assert.IsFalse(AltezzeDiProva.Tabella().Prova("Torre che non c'è", out _));
        }

        [Test]
        public void Case_FacciataDaPianoTerraPianiAltiESottotetto()
        {
            var altezze = AltezzeDiProva.Case(config);
            Assert.AreEqual(3.6f, altezze.PianoTerra, Tolleranza);
            Assert.AreEqual(3.1f, altezze.PianoAlto, Tolleranza);
            Assert.AreEqual(2.0f, altezze.Sottotetto, Tolleranza);
            Assert.AreEqual(3.6f + 2f * 3.1f + 2f, altezze.Facciata(3), Tolleranza);
            Assert.AreEqual(3.6f + 3.1f + 2f, altezze.Facciata(2), Tolleranza);
            Assert.AreEqual(2, altezze.PianiChiostro);
        }

        [Test]
        public void Case_PianiDellaZonaConUnPianoInMenoMaMaiSottoIlMinimo()
        {
            config.VariazionePiani = 1;
            config.PianiMinimi = 2;
            var altezze = AltezzeDiProva.Case(config);
            Assert.AreEqual(new Vector2Int(2, 3), altezze.Intervallo(ZonaAltezza.Centro));
            Assert.AreEqual(new Vector2Int(2, 3), altezze.Intervallo(ZonaAltezza.StradeMaggiori));
            Assert.AreEqual(new Vector2Int(2, 3), altezze.Intervallo(ZonaAltezza.Canali));
            Assert.AreEqual(new Vector2Int(2, 2), altezze.Intervallo(ZonaAltezza.Mura), "le case a un piano non hanno appigli fino alla gronda");
            Assert.AreEqual(3, altezze.PianiMassimi(ZonaAltezza.Centro));
            Assert.AreEqual(new Vector2Int(2, 3), altezze.Intervallo(ZonaAltezza.Nessuna), "senza zona vale il centro");
        }

        [Test]
        public void Case_ManCaUnaCategoriaLoDice()
        {
            var testo = AltezzeDiProva.Testo().Replace("sottotetto\tcategoria", "sottotetti\tcategoria");
            var errore = Assert.Throws<ArgumentException>(() => AltezzeCase.Da(LettoreAltezze.Leggi(testo), config));
            StringAssert.Contains("sottotetto", errore.Message);
        }

        [Test]
        public void Case_UnaCasaSenzaPianiLoDice()
        {
            var testo = AltezzeDiProva.Testo().Replace("casa centro\tcategoria\tcentro\t11\t14\t3", "casa centro\tcategoria\tcentro\t11\t14\t");
            var errore = Assert.Throws<ArgumentException>(() => AltezzeCase.Da(LettoreAltezze.Leggi(testo), config));
            StringAssert.Contains("casa centro", errore.Message);
        }

        [Test]
        public void Case_ApplicaPortaLeAltezzeNellaConfigurazioneDelleCase()
        {
            var citta = ScriptableObject.CreateInstance<ConfigCitta>();
            AltezzeDiProva.Case(config).Applica(citta);
            Assert.AreEqual(3.6f, citta.AltezzaPortico, Tolleranza);
            Assert.AreEqual(3.1f, citta.AltezzaPiano, Tolleranza);
            Assert.AreEqual(2.0f, citta.AltezzaSottotetto, Tolleranza);
            Assert.AreEqual(3.6f + 2f * 3.1f + 2f, Piani.AltezzaFacciata(3, citta.AltezzaPortico, citta.AltezzaPiano, citta.AltezzaSottotetto), Tolleranza);
            DisposizioneCitta.Valida(citta);
            Object.DestroyImmediate(citta);
        }

        [Test]
        public void Opere_ApplicaPortaCasseriTorresottiMuliniETintorie()
        {
            var mura = ScriptableObject.CreateInstance<ConfigMura>();
            var canali = ScriptableObject.CreateInstance<ConfigCanali>();
            AltezzeOpere.Applica(AltezzeDiProva.Tabella(), mura, canali);
            Assert.AreEqual(15f, mura.AltezzaCassero, Tolleranza);
            Assert.AreEqual(20f, mura.AltezzaTorresotto, Tolleranza);
            Assert.AreEqual(7f, canali.AltezzaMulino, Tolleranza);
            Assert.AreEqual(5f, canali.AltezzaCasotto, Tolleranza);
            Object.DestroyImmediate(mura);
            Object.DestroyImmediate(canali);
        }

        [Test]
        public void Luoghi_PrendonoLAltezzaDallaTabella()
        {
            var luoghi = new List<LuogoDati> { new() { Nome = "Torre X", Altezza = 40f } };
            var tabella = AltezzeDiProva.Tabella(Riga("Torre X", "luogo", "centro", "46.2", "46.2", "", "WP-Torri", "misurata", ""));
            AltezzeLuoghi.Applica(luoghi, tabella);
            Assert.AreEqual(46.2f, luoghi[0].Altezza, Tolleranza);
            Assert.Throws<KeyNotFoundException>(() => AltezzeLuoghi.Applica(new List<LuogoDati> { new() { Nome = "Altro" } }, tabella));
        }

        [Test]
        public void Luoghi_IMuriSottoIlColmoLascianoLaCimaAllAltezzaDellaRiga()
        {
            var muri = AltezzeLuoghi.MuriSottoIlColmo(51f, 22f, 0.6f, 28f);
            Assert.AreEqual(51f, muri + Tetto.AltezzaColmo(22f, 0.6f, 28f), Tolleranza);
            Assert.Less(muri, 51f);
        }

        [Test]
        public void Tolleranza_DipendeDallaCertezza()
        {
            Assert.AreEqual(config.MisurataMetri, config.Tolleranza(CertezzaAltezza.Misurata, 10f), Tolleranza, "sotto la soglia vale il minimo");
            Assert.AreEqual(97.2f * config.MisurataQuota, config.Tolleranza(CertezzaAltezza.Misurata, 97.2f), Tolleranza);
            Assert.AreEqual(Mathf.Max(config.StoricaMetri, 48f * config.StoricaQuota), config.Tolleranza(CertezzaAltezza.Storica, 48f), Tolleranza);
            Assert.AreEqual(Mathf.Max(config.StimataMetri, 61f * config.StimataQuota), config.Tolleranza(CertezzaAltezza.Stimata, 61f), Tolleranza);
            Assert.Less(config.Tolleranza(CertezzaAltezza.Misurata, 20f), config.Tolleranza(CertezzaAltezza.Stimata, 20f));
        }

        [Test]
        public void Confronto_DentroEFuoriDallaTolleranza()
        {
            var tabella = AltezzeDiProva.Tabella(Riga("Torre X", "torre", "centro", "30", "30", "", "WP-Torri", "misurata", ""));
            var dentro = ConfrontoAltezze.Confronta("Torre X", tabella.Di("Torre X"), 30.4f, 30f, config);
            Assert.IsTrue(dentro.Dentro);
            Assert.AreEqual(0.4f, dentro.Scarto, Tolleranza);
            var fuori = ConfrontoAltezze.Confronta("Torre X", tabella.Di("Torre X"), 31f, 30f, config);
            Assert.IsFalse(fuori.Dentro);
            StringAssert.Contains("Torre X", fuori.ToString());
        }

        [Test]
        public void Confronto_LaCasaConUnPianoInMenoSiConfrontaConLaRigaMenoUnPiano()
        {
            var altezze = AltezzeDiProva.Case(config);
            var tabella = AltezzeDiProva.Tabella();
            var casa = new Casa { Piani = 2, AltezzaFacciata = altezze.Facciata(2), Zona = ZonaAltezza.Centro };
            var scarto = ConfrontoAltezze.Casa("casa", casa.Zona, casa.Piani, casa.AltezzaFacciata, tabella, altezze, config);
            Assert.AreEqual(11f - 3.1f, scarto.Attesa, Tolleranza);
            Assert.IsTrue(scarto.Dentro, scarto.ToString());
        }

        [Test]
        public void Confronto_TuttaLaCittaFinta()
        {
            var altezze = AltezzeDiProva.Case(config);
            var tabella = AltezzeDiProva.Tabella(Riga("Torre X", "torre", "centro", "30", "30", "", "WP-Torri", "misurata", ""));
            var citta = new CittaStorica();
            var isolato = new IsolatoCostruito();
            isolato.Case.Add(new Casa { Piani = 3, AltezzaFacciata = altezze.Facciata(3), Zona = ZonaAltezza.StradeMaggiori });
            isolato.Angoli.Add(new CorpoAngolo { Piani = 2, AltezzaFacciata = altezze.Facciata(2), Zona = ZonaAltezza.Mura });
            isolato.Torri.Add(new TorrePosata { Nome = "Torre X", Altezza = 30f });
            isolato.Torri.Add(new TorrePosata { Nome = "Torre X", Altezza = 40f });
            citta.Isolati.Add(isolato);
            var scarti = ConfrontoAltezze.Citta(citta, tabella, altezze, config);
            Assert.AreEqual(4, scarti.Count);
            Assert.AreEqual(1, scarti.Count(s => !s.Dentro), string.Join("\n", scarti));
            Assert.AreEqual(40f, scarti.Single(s => !s.Dentro).Generata, Tolleranza);
        }

        [Test]
        public void Confronto_IlChiostroSiConfrontaConLaSuaRiga()
        {
            var altezze = AltezzeDiProva.Case(config);
            var citta = new CittaStorica();
            var isolato = new IsolatoCostruito { Tipo = TipoIsolato.Convento };
            isolato.Case.Add(new Casa { Piani = 2, AltezzaFacciata = altezze.Facciata(2), Zona = ZonaAltezza.Centro, Fronte = DisposizioneBologna.PrimoFronteChiostro });
            citta.Isolati.Add(isolato);
            var scarto = ConfrontoAltezze.Citta(citta, AltezzeDiProva.Tabella(), altezze, config).Single();
            Assert.AreEqual(CategorieAltezze.Chiostro, scarto.Riga.Nome);
            Assert.IsTrue(scarto.Dentro, scarto.ToString());
        }

        [Test]
        public void Controllo_NomiMancantiTipiSbagliatiEAltezzeDiverse()
        {
            var tabella = AltezzeDiProva.Tabella(
                Riga("Torre X", "torre", "centro", "30", "30", "", "WP-Torri", "misurata", "") +
                Riga("Porta Y", "luogo", "mura", "15", "", "", "WP-Mura", "misurata", ""));
            var errori = ControlloAltezze.Errori(tabella, new[]
            {
                new EdificioDaControllare("Torre X", TipoAltezza.Torre, 31f),
                new EdificioDaControllare("Porta Y", TipoAltezza.Porta, null),
                new EdificioDaControllare("Torre Z", TipoAltezza.Torre, 20f),
            });
            Assert.AreEqual(3, errori.Count, string.Join("\n", errori));
            Assert.IsTrue(errori.Any(e => e.Contains("Torre X") && e.Contains("31")));
            Assert.IsTrue(errori.Any(e => e.Contains("Porta Y") && e.Contains("porta")));
            Assert.IsTrue(errori.Any(e => e.Contains("Torre Z")));
        }

        [Test]
        public void Controllo_TuttoGiustoNessunErrore()
        {
            var tabella = AltezzeDiProva.Tabella(Riga("Torre X", "torre", "centro", "30", "30", "", "WP-Torri", "misurata", ""));
            CollectionAssert.IsEmpty(ControlloAltezze.Errori(tabella, new[] { new EdificioDaControllare("Torre X", TipoAltezza.Torre, 30f) }));
        }

        [Test]
        public void Configurazione_ValoriSbagliatiDannoErrori()
        {
            CollectionAssert.IsEmpty(config.Errori());
            config.PianiMinimi = 0;
            config.SogliaMura = 1.5f;
            config.StimataMetri = -1f;
            Assert.AreEqual(3, config.Errori().Count, string.Join("; ", config.Errori()));
        }
    }
}
