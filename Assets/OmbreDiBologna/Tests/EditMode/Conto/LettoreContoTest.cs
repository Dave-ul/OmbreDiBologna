using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il lettore del conto di Nerina: un file valido dà le regole di ogni missione, e ogni riferimento sbagliato (missione,
    /// momento, tipo, dialogo, nodo, facoltativo, obiettivo, battuta) si ferma con un <see cref="FormatException"/>.
    /// </summary>
    public class LettoreContoTest
    {
        const string MomentoBase = "{\"id\":\"m\",\"tipo\":\"solo-bersaglio\",\"peso\":1,\"descrizione\":\"x\"}";

        ContoDiProva prova;

        [SetUp]
        public void Prepara() => prova = new ContoDiProva();

        [TearDown]
        public void Pulisci() => prova.Dispose();

        /// <summary>Un file valido: tutte le missioni dell'ordine, con un momento che non chiede riferimenti.</summary>
        static string Base(string missione = null, string momenti = null, string salta = null)
        {
            var righe = new List<string>();
            foreach (var id in MissioniDelGioco.Ordine)
            {
                if (string.Equals(id, salta, StringComparison.Ordinal)) continue;
                var corpo = string.Equals(id, missione, StringComparison.Ordinal) ? momenti : MomentoBase;
                righe.Add($"{{\"missione\":\"{id}\",\"momenti\":[{corpo}]," +
                          "\"battute\":{\"alto\":\"Alto.\",\"pari\":\"Pari.\",\"basso\":\"Basso.\"}}");
            }
            return "{\"missioni\":[" + string.Join(",", righe) + "]}";
        }

        static RegoleConto Leggi(string json, ContoDiProva prova) =>
            LettoreConto.Leggi(json, prova.Dialogo, prova.Missione);

        [Test]
        public void Leggi_UnContoValido_DaUnaRegolaPerOgniMissione()
        {
            var regole = Leggi(Base(), prova);

            Assert.AreEqual(MissioniDelGioco.Ordine.Count, regole.Missioni.Count);
            var bando = regole.Di(MissioniDelGioco.IdIlBando);
            Assert.IsNotNull(bando);
            Assert.AreEqual(1, bando.Momenti.Count);
            Assert.AreEqual("Alto.", bando.Battute.Alto);
            Assert.AreEqual("Pari.", bando.Battute.Pari);
            Assert.AreEqual("Basso.", bando.Battute.Basso);
            Assert.AreEqual("m", bando.Momenti[0].Id);
            Assert.AreEqual(TipoMomento.SoloBersaglio, bando.Momenti[0].Tipo);
            Assert.IsNull(regole.Di("missione-inventata"));
        }

        [Test]
        public void Leggi_UnaScelta_SiLeggeConDialogoENodo()
        {
            const string momento = "{\"id\":\"scelta\",\"tipo\":\"scelta\",\"peso\":-1," +
                                   "\"dialogo\":\"nerina\",\"nodo\":\"nessuno\"}";

            var regole = Leggi(Base(MissioniDelGioco.IdIlBando, momento), prova);

            var scelta = regole.Di(MissioniDelGioco.IdIlBando).Momenti[0];
            Assert.AreEqual(TipoMomento.Scelta, scelta.Tipo);
            Assert.AreEqual("nerina", scelta.Dialogo);
            Assert.AreEqual("nessuno", scelta.Nodo);
            Assert.AreEqual(-1, scelta.Peso);
        }

        [Test]
        public void Leggi_FileVuoto_FormatException()
        {
            Assert.Throws<FormatException>(() => Leggi("", prova));
            Assert.Throws<FormatException>(() => Leggi("   ", prova));
            Assert.Throws<FormatException>(() => Leggi("{ non è json }", prova));
        }

        [Test]
        public void Leggi_MissioneSconosciuta_FormatException()
        {
            var json = Base().Replace("\"missione\":\"il-bando\"", "\"missione\":\"missione-inventata\"");

            var errore = Assert.Throws<FormatException>(() => Leggi(json, prova));
            StringAssert.Contains("missione-inventata", errore.Message);
        }

        [Test]
        public void Leggi_MissioneMancante_FormatException()
        {
            var errore = Assert.Throws<FormatException>(() => Leggi(Base(salta: MissioniDelGioco.IdIlGuasto), prova));
            StringAssert.Contains(MissioniDelGioco.IdIlGuasto, errore.Message);
        }

        [Test]
        public void Leggi_MissioneDoppia_FormatException()
        {
            var json = Base().Replace("\"missione\":\"il-guasto\"", "\"missione\":\"il-bando\"");

            Assert.Throws<FormatException>(() => Leggi(json, prova));
        }

        [Test]
        public void Leggi_MomentoDueVolteConLoStessoId_FormatException()
        {
            const string doppio = "{\"id\":\"m\",\"tipo\":\"solo-bersaglio\",\"peso\":1}," +
                                  "{\"id\":\"m\",\"tipo\":\"solo-bersaglio\",\"peso\":2}";

            var errore = Assert.Throws<FormatException>(() => Leggi(Base(MissioniDelGioco.IdIlBando, doppio), prova));
            StringAssert.Contains("m", errore.Message);
        }

        [Test]
        public void Leggi_MomentoSenzaId_FormatException()
        {
            const string senza = "{\"tipo\":\"solo-bersaglio\",\"peso\":1}";

            Assert.Throws<FormatException>(() => Leggi(Base(MissioniDelGioco.IdIlBando, senza), prova));
        }

        [Test]
        public void Leggi_TipoSconosciuto_FormatException()
        {
            const string senza = "{\"id\":\"m\",\"tipo\":\"inventato\",\"peso\":1}";

            var errore = Assert.Throws<FormatException>(() => Leggi(Base(MissioniDelGioco.IdIlBando, senza), prova));
            StringAssert.Contains("inventato", errore.Message);
        }

        [Test]
        public void Leggi_DialogoInesistente_FormatException()
        {
            const string senza = "{\"id\":\"m\",\"tipo\":\"scelta\",\"peso\":1," +
                                 "\"dialogo\":\"nessun-dialogo\",\"nodo\":\"x\"}";

            var errore = Assert.Throws<FormatException>(() => Leggi(Base(MissioniDelGioco.IdIlBando, senza), prova));
            StringAssert.Contains("nessun-dialogo", errore.Message);
        }

        [Test]
        public void Leggi_NodoInesistente_FormatException()
        {
            const string senza = "{\"id\":\"m\",\"tipo\":\"scelta\",\"peso\":1," +
                                 "\"dialogo\":\"nerina\",\"nodo\":\"nessun-nodo\"}";

            var errore = Assert.Throws<FormatException>(() => Leggi(Base(MissioniDelGioco.IdIlBando, senza), prova));
            StringAssert.Contains("nessun-nodo", errore.Message);
        }

        [Test]
        public void Leggi_SceltaSenzaNodo_FormatException()
        {
            const string senza = "{\"id\":\"m\",\"tipo\":\"scelta\",\"peso\":1,\"dialogo\":\"nerina\"}";

            Assert.Throws<FormatException>(() => Leggi(Base(MissioniDelGioco.IdIlBando, senza), prova));
        }

        [Test]
        public void Leggi_FacoltativoCheLaMissioneNonHa_FormatException()
        {
            const string senza = "{\"id\":\"m\",\"tipo\":\"facoltativo\",\"peso\":1,\"facoltativo\":\"serva\"}";

            var errore = Assert.Throws<FormatException>(
                () => Leggi(Base(MissioniDelGioco.IdIlBando, senza), prova));
            StringAssert.Contains("serva", errore.Message);
        }

        [Test]
        public void Leggi_FacoltativoDellaMissione_SiLegge()
        {
            const string con = "{\"id\":\"m\",\"tipo\":\"facoltativo\",\"peso\":2,\"facoltativo\":\"serva\"}";

            var regole = Leggi(Base(MissioniDelGioco.IdIlGuasto, con), prova);

            Assert.AreEqual("serva", regole.Di(MissioniDelGioco.IdIlGuasto).Momenti[0].Facoltativo);
        }

        [Test]
        public void Leggi_IndiceDiObiettivoFuori_FormatException()
        {
            const string senza = "{\"id\":\"m\",\"tipo\":\"senza-caccia\",\"peso\":2,\"indiceObiettivo\":99}";

            var errore = Assert.Throws<FormatException>(() => Leggi(Base(MissioniDelGioco.IdIlBando, senza), prova));
            StringAssert.Contains("99", errore.Message);
        }

        [Test]
        public void Leggi_IndiceDiObiettivoNegativo_FormatException()
        {
            const string senza = "{\"id\":\"m\",\"tipo\":\"senza-caccia\",\"peso\":2,\"indiceObiettivo\":-1}";

            Assert.Throws<FormatException>(() => Leggi(Base(MissioniDelGioco.IdIlBando, senza), prova));
        }

        [Test]
        public void Leggi_BattutaVuota_FormatException()
        {
            var json = Base().Replace("\"basso\":\"Basso.\"", "\"basso\":\"  \"");

            Assert.Throws<FormatException>(() => Leggi(json, prova));
        }

        [Test]
        public void Leggi_MissioneSenzaMomenti_FormatException()
        {
            var errore = Assert.Throws<FormatException>(
                () => Leggi(Base(MissioniDelGioco.IdIlBando, ""), prova));
            StringAssert.Contains(MissioniDelGioco.IdIlBando, errore.Message);
        }
    }
}
