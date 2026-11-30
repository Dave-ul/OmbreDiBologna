using System;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il lettore dei dialoghi da JSON: il modello (id, personaggi, nodi con uscite) e i dati sbagliati, che devono fermarsi
    /// subito con un messaggio chiaro invece di far fallire la conversazione a metà.
    /// </summary>
    public class LettoreDialoghiTest
    {
        const string Valido = @"{
            ""id"": ""saluto"",
            ""personaggi"": { ""nerina"": ""Nerina"", ""lucio"": ""Lucio"" },
            ""iniziale"": ""primo"",
            ""nodi"": [
                { ""id"": ""primo"", ""chi"": ""nerina"", ""testo"": ""Sei arrivato."", ""secondi"": 2.5, ""prossimo"": ""domanda"" },
                { ""id"": ""domanda"", ""chi"": ""nerina"", ""testo"": ""Che vuoi?"", ""secondi"": 3,
                  ""scelte"": [
                    { ""testo"": ""Vendetta"", ""prossimo"": ""fine"" },
                    { ""testo"": ""Difendere Bologna"", ""prossimo"": ""fine"" }
                  ] },
                { ""id"": ""fine"", ""chi"": ""lucio"", ""testo"": ""Vedremo."", ""secondi"": 2 }
            ]
        }";

        static Dialogo Leggi(string json) => LettoreDialoghi.Leggi(json);

        static FormatException Errore(string json) => Assert.Throws<FormatException>(() => Leggi(json));

        static void ContieneErrore(string json, string parola)
        {
            var errore = Errore(json);
            Assert.IsNotNull(errore);
            StringAssert.Contains(parola, errore.Message.ToLowerInvariant());
        }

        /// <summary>Il JSON valido con un nodo in più in testa che non porta da nessuna parte.</summary>
        static string ConNodo(string nodo) => Valido.Replace("\"nodi\": [", "\"nodi\": [" + nodo + ",");

        [Test]
        public void Leggi_JsonValido_DaIlModello()
        {
            var dialogo = Leggi(Valido);

            Assert.AreEqual("saluto", dialogo.Id);
            Assert.AreEqual("Nerina", dialogo.Personaggi["nerina"]);
            Assert.AreEqual("primo", dialogo.Iniziale);
            Assert.AreEqual(3, dialogo.Nodi.Count);
            Assert.AreEqual("domanda", dialogo.Nodi[0].Prossimo);
            Assert.AreEqual(2, dialogo.Nodi[1].Scelte.Count);
            Assert.AreEqual("Vendetta", dialogo.Nodi[1].Scelte[0].Testo);
            Assert.AreEqual("fine", dialogo.Nodi[1].Scelte[1].Prossimo);
            Assert.AreEqual(2f, dialogo.Nodi[2].Secondi, 1e-4f);
        }

        [Test]
        public void Leggi_JsonVuoto_Errore()
        {
            ContieneErrore("", "vuoto");
        }

        [Test]
        public void Leggi_JsonRotto_Errore()
        {
            ContieneErrore("{ \"id\": ", "json");
        }

        [Test]
        public void Leggi_SenzaId_Errore()
        {
            ContieneErrore(Valido.Replace("\"id\": \"saluto\",", ""), "id del dialogo");
        }

        [Test]
        public void Leggi_SenzaNodi_Errore()
        {
            ContieneErrore(@"{ ""id"": ""prova"", ""iniziale"": ""a"", ""nodi"": [] }", "nodi");
        }

        [Test]
        public void Leggi_IdDelNodoRipetuto_Errore()
        {
            ContieneErrore(Valido.Replace("\"id\": \"fine\"", "\"id\": \"primo\""), "ripetuto");
        }

        [Test]
        public void Leggi_NodoSenzaId_Errore()
        {
            ContieneErrore(Valido.Replace("\"id\": \"fine\",", ""), "senza l'id");
        }

        [Test]
        public void Leggi_ChiSconosciuto_Errore()
        {
            ContieneErrore(Valido.Replace("\"chi\": \"lucio\"", "\"chi\": \"un-passante\""), "non è fra i personaggi");
        }

        [Test]
        public void Leggi_ProssimoInesistente_Errore()
        {
            ContieneErrore(Valido.Replace("\"prossimo\": \"domanda\"", "\"prossimo\": \"buco\""), "non esiste");
        }

        [Test]
        public void Leggi_SceltaSenzaUscita_Errore()
        {
            // Una scelta che non porta a nessun nodo è un vicolo cieco: solo un nodo senza uscite è la fine del dialogo.
            ContieneErrore(Valido.Replace("{ \"testo\": \"Vendetta\", \"prossimo\": \"fine\" }",
                "{ \"testo\": \"Vendetta\", \"prossimo\": \"\" }"), "non porta a nessun nodo");
        }

        [Test]
        public void Leggi_NodoIrraggiungibile_Errore()
        {
            ContieneErrore(ConNodo("{ \"id\": \"orfano\", \"chi\": \"nerina\", \"testo\": \"Nessuno mi sente.\", \"secondi\": 2 }"),
                "non si raggiunge");
        }

        [Test]
        public void Leggi_NodoInizialeInesistente_Errore()
        {
            ContieneErrore(Valido.Replace("\"iniziale\": \"primo\"", "\"iniziale\": \"altrove\""), "non esiste");
        }

        [Test]
        public void Leggi_PiuDiTreScelte_Errore()
        {
            const string quattro = @"{
                ""id"": ""scelte"", ""iniziale"": ""a"",
                ""personaggi"": { ""nerina"": ""Nerina"" },
                ""nodi"": [
                    { ""id"": ""a"", ""chi"": ""nerina"", ""testo"": ""Scegli."", ""secondi"": 3,
                      ""scelte"": [
                        { ""testo"": ""Una"", ""prossimo"": ""b"" },
                        { ""testo"": ""Due"", ""prossimo"": ""b"" },
                        { ""testo"": ""Tre"", ""prossimo"": ""b"" },
                        { ""testo"": ""Quattro"", ""prossimo"": ""b"" }
                      ] },
                    { ""id"": ""b"", ""chi"": ""nerina"", ""testo"": ""Fine."", ""secondi"": 2 }
                ]
            }";
            ContieneErrore(quattro, "al massimo 3");
        }

        [Test]
        public void Leggi_TestoVuoto_Errore()
        {
            ContieneErrore(Valido.Replace("\"testo\": \"Vedremo.\"", "\"testo\": \"  \""), "testo");
        }

        [Test]
        public void Leggi_SecondiNonPositivi_Errore()
        {
            ContieneErrore(Valido.Replace("\"secondi\": 2 ", "\"secondi\": 0 "), "secondi");
        }
    }
}
