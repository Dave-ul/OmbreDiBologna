using System;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il lettore delle schede del taccuino: un file valido dà la scheda, i dati sbagliati si fermano subito con un
    /// messaggio chiaro, e le fonti citate devono esistere in Docs/storia-1506.md.
    /// </summary>
    public class LettoreTaccuinoTest
    {
        const string Valida = @"{
            ""id"": ""piazza-maggiore"",
            ""nome"": ""Piazza Maggiore"",
            ""riferimenti"": [""Palazzo comunale"", ""Palazzo del Podestà""],
            ""raggioScoperta"": 22,
            ""epoche"": [
                { ""dal"": ""1506"", ""al"": ""1506"", ""testo"": ""La piazza dei bandi e del mercato."" },
                { ""dal"": ""1510"", ""al"": ""1512"", ""testo"": ""La piazza guarda cadere la statua."" }
            ],
            ""fatti"": [
                { ""testo"": ""Giulio II entra a Bologna l'11 novembre 1506."", ""fonte"": ""NC-Giulio"" }
            ],
            ""oggi"": ""Oggi la piazza è lo stesso spazio chiuso dai palazzi del Comune e di San Petronio."",
            ""oggiBreve"": ""Oggi puoi vedere la piazza con il palazzo comunale e San Petronio incompiuta."",
            ""inventato"": ""Il gioco ci mette i bandi dell'Ordine e la folla che guarda la statua: persone e scontri sono inventati."",
            ""principaleDi"": [""il-bando""]
        }";

        static SchedaLuogo Leggi(string json) => LettoreTaccuino.Leggi(json);

        static FormatException Errore(string json) => Assert.Throws<FormatException>(() => Leggi(json));

        static void ContieneErrore(string json, string parola)
        {
            var errore = Errore(json);
            Assert.IsNotNull(errore);
            StringAssert.Contains(parola, errore.Message.ToLowerInvariant());
        }

        static string Senza(string campo, string valore) => Valida.Replace(valore, "");

        [Test]
        public void Leggi_JsonValido_DaLaScheda()
        {
            var scheda = Leggi(Valida);

            Assert.AreEqual("piazza-maggiore", scheda.Id);
            Assert.AreEqual("Piazza Maggiore", scheda.Nome);
            CollectionAssert.AreEqual(new[] { "Palazzo comunale", "Palazzo del Podestà" }, scheda.Riferimenti);
            Assert.AreEqual(22f, scheda.RaggioScoperta, 1e-4f);
            Assert.AreEqual(2, scheda.Epoche.Count);
            Assert.AreEqual(1, scheda.Fatti.Count);
            Assert.AreEqual("NC-Giulio", scheda.Fatti[0].Fonte);
            StringAssert.StartsWith("Oggi puoi vedere", scheda.OggiBreve);
            CollectionAssert.AreEqual(new[] { "il-bando" }, scheda.PrincipaleDi);
        }

        [Test]
        public void Leggi_JsonVuoto_Errore()
        {
            ContieneErrore("", "vuota");
        }

        [Test]
        public void Leggi_JsonRotto_Errore()
        {
            ContieneErrore("{ \"id\": ", "json");
        }

        [Test]
        public void Leggi_SenzaId_Errore()
        {
            ContieneErrore(Senza("id", "\"id\": \"piazza-maggiore\","), "id");
        }

        [TestCase("nome", "\"nome\": \"Piazza Maggiore\",")]
        [TestCase("oggi", "\"oggi\": \"Oggi la piazza è lo stesso spazio chiuso dai palazzi del Comune e di San Petronio.\",")]
        [TestCase("oggiBreve", "\"oggiBreve\": \"Oggi puoi vedere la piazza con il palazzo comunale e San Petronio incompiuta.\",")]
        [TestCase("inventato", "\"inventato\": \"Il gioco ci mette i bandi dell'Ordine e la folla che guarda la statua: persone e scontri sono inventati.\",")]
        public void Leggi_CampoDiTestoVuoto_Errore(string campo, string valore)
        {
            ContieneErrore(Senza(campo, valore), campo.ToLowerInvariant());
        }

        [Test]
        public void Leggi_OggiBreveTroppoLungo_Errore()
        {
            var lungo = new string('a', 141);
            ContieneErrore(Valida.Replace(
                "\"oggiBreve\": \"Oggi puoi vedere la piazza con il palazzo comunale e San Petronio incompiuta.\"",
                $"\"oggiBreve\": \"{lungo}\""), "140");
        }

        [Test]
        public void Leggi_NessunRiferimento_Errore()
        {
            ContieneErrore(Valida.Replace("\"riferimenti\": [\"Palazzo comunale\", \"Palazzo del Podestà\"]", "\"riferimenti\": []"),
                "riferiment");
        }

        [Test]
        public void Leggi_RaggioNonPositivo_Errore()
        {
            ContieneErrore(Valida.Replace("\"raggioScoperta\": 22", "\"raggioScoperta\": 0"), "raggio");
        }

        [Test]
        public void Leggi_EpocaSenzaTesto_Errore()
        {
            ContieneErrore(Valida.Replace("\"testo\": \"La piazza dei bandi e del mercato.\"", "\"testo\": \"\""), "testo");
        }

        [Test]
        public void Leggi_DataIlleggibile_Errore()
        {
            ContieneErrore(Valida.Replace("\"dal\": \"1506\"", "\"dal\": \"cinquecento\""), "data");
        }

        [Test]
        public void Leggi_DalDopoIlAl_Errore()
        {
            ContieneErrore(Valida.Replace("\"dal\": \"1510\", \"al\": \"1512\"", "\"dal\": \"1512\", \"al\": \"1510\""), "prima");
        }

        [Test]
        public void Leggi_FattoSenzaFonte_Errore()
        {
            ContieneErrore(Valida.Replace("\"fonte\": \"NC-Giulio\"", "\"fonte\": \"\""), "fonte");
        }

        [Test]
        public void Leggi_FattoSenzaTesto_Errore()
        {
            ContieneErrore(Valida.Replace("Giulio II entra a Bologna l'11 novembre 1506.", ""), "testo");
        }

        [Test]
        public void ControllaFonti_SiglaAssente_Errore()
        {
            var scheda = Leggi(Valida);
            var errore = Assert.Throws<FormatException>(() =>
                LettoreTaccuino.ControllaFonti(new[] { scheda }, "## Fonti\n- **WP-Mura**: Wikipedia"));
            StringAssert.Contains("sconosciuta", errore.Message.ToLowerInvariant());
        }

        [Test]
        public void ControllaFonti_SiglePresenti_NonLancia()
        {
            var scheda = Leggi(Valida);
            Assert.DoesNotThrow(() =>
                LettoreTaccuino.ControllaFonti(new[] { scheda }, "## Fonti\n- **NC-Giulio**: Treccani\n- **WP-Mura**: Wikipedia"));
        }
    }
}
