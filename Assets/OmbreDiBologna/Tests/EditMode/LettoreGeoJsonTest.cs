using System;
using System.Linq;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    public class LettoreGeoJsonTest
    {
        static string Collezione(params string[] elementi) =>
            "{\"type\":\"FeatureCollection\",\"features\":[" + string.Join(",", elementi) + "]}";

        static string Elemento(string tipo, string nome, string geometria, string classe = "residential", bool coperto = false) =>
            $"{{\"type\":\"Feature\",\"properties\":{{\"osm\":\"way/1\",\"tipo\":\"{tipo}\",\"nome\":\"{nome}\"," +
            $"\"classe\":\"{classe}\",\"coperto\":{(coperto ? "true" : "false")}}},\"geometry\":{geometria}}}";

        const string Linea = "{\"type\":\"LineString\",\"coordinates\":[[11.34,44.49],[11.35,44.50]]}";
        const string Quadrato = "{\"type\":\"Polygon\",\"coordinates\":[[[11.34,44.49],[11.35,44.49],[11.35,44.50],[11.34,44.49]]]}";

        [Test]
        public void Strada_NomeClasseETratto()
        {
            var e = LettoreGeoJson.Leggi(Collezione(Elemento("strada", "Strada Maggiore", Linea, "tertiary"))).Single();
            Assert.AreEqual(TipoElemento.Strada, e.Tipo);
            Assert.AreEqual("Strada Maggiore", e.Nome);
            Assert.AreEqual("tertiary", e.Classe);
            Assert.AreEqual("way/1", e.Osm);
            Assert.IsFalse(e.Poligono);
            var tratto = e.Tratti.Single();
            Assert.AreEqual(2, tratto.Count);
            Assert.AreEqual(44.49, tratto[0].Lat, 1e-9);
            Assert.AreEqual(11.34, tratto[0].Lon, 1e-9);
        }

        [Test]
        public void Piazza_PoligonoConAnelloEsterno()
        {
            var e = LettoreGeoJson.Leggi(Collezione(Elemento("piazza", "Piazza Santo Stefano", Quadrato))).Single();
            Assert.AreEqual(TipoElemento.Piazza, e.Tipo);
            Assert.IsTrue(e.Poligono);
            Assert.AreEqual(4, e.Tratti.Single().Count);
        }

        [Test]
        public void MultiPoligono_UnTrattoPerAnello()
        {
            const string multi = "{\"type\":\"MultiPolygon\",\"coordinates\":[" +
                                 "[[[11.34,44.49],[11.35,44.49],[11.35,44.50],[11.34,44.49]]]," +
                                 "[[[11.36,44.49],[11.37,44.49],[11.37,44.50],[11.36,44.49]]]]}";
            var e = LettoreGeoJson.Leggi(Collezione(Elemento("piazza", "Doppia", multi))).Single();
            Assert.AreEqual(2, e.Tratti.Count);
        }

        [Test]
        public void Porta_Punto()
        {
            const string punto = "{\"type\":\"Point\",\"coordinates\":[11.34,44.49]}";
            var e = LettoreGeoJson.Leggi(Collezione(Elemento("porta", "Porta Lame", punto, "city_gate"))).Single();
            Assert.AreEqual(TipoElemento.Porta, e.Tipo);
            Assert.AreEqual(1, e.Tratti.Single().Count);
        }

        [Test]
        public void Canale_CopertoLetto()
        {
            var e = LettoreGeoJson.Leggi(Collezione(Elemento("canale", "Canale di Reno", Linea, "canal", true))).Single();
            Assert.AreEqual(TipoElemento.Canale, e.Tipo);
            Assert.IsTrue(e.Coperto);
        }

        [Test]
        public void ElementoSenzaNome_NomeVuoto()
        {
            const string senzaNome = "{\"type\":\"Feature\",\"properties\":{\"tipo\":\"canale\"},\"geometry\":" + Linea + "}";
            var e = LettoreGeoJson.Leggi(Collezione(senzaNome)).Single();
            Assert.AreEqual("", e.Nome);
            Assert.IsFalse(e.Coperto);
        }

        [Test]
        public void TipoSconosciuto_ErroreConIlNumeroDellElemento()
        {
            var errore = Assert.Throws<FormatException>(() =>
                LettoreGeoJson.Leggi(Collezione(Elemento("strada", "A", Linea), Elemento("fiume", "B", Linea))));
            StringAssert.Contains("elemento 2", errore.Message);
            StringAssert.Contains("fiume", errore.Message);
        }

        [Test]
        public void TestoNonJson_Errore()
        {
            Assert.Throws<FormatException>(() => LettoreGeoJson.Leggi("non è json"));
        }

        [Test]
        public void SenzaFeatures_Errore()
        {
            Assert.Throws<FormatException>(() => LettoreGeoJson.Leggi("{\"type\":\"FeatureCollection\"}"));
        }
    }
}
