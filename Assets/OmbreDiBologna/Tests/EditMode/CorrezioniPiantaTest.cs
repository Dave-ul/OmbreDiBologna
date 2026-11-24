using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    public class CorrezioniPiantaTest
    {
        const string Intestazione = "azione\tnome\tvalore\tfonte\tnota\n";

        static ElementoPianta Elemento(TipoElemento tipo, string nome, bool coperto = false) => new()
        {
            Tipo = tipo,
            Nome = nome,
            Classe = "residential",
            Osm = "way/" + nome.Length,
            Coperto = coperto,
            Tratti = { new List<PuntoGeo> { new(44.49, 11.34), new(44.50, 11.35) } },
        };

        static EsitoCorrezioni Applica(string righe, params ElementoPianta[] elementi) =>
            CorrezioniPianta.Applica(elementi, LettoreCorrezioni.Leggi(Intestazione + righe));

        [Test]
        public void Lettore_IgnoraCommentiERigheVuote()
        {
            var correzioni = LettoreCorrezioni.Leggi(Intestazione + "# commento\n\ntogli\tVia Nuova\t\tFONTE\tnota\n");
            var c = correzioni.Single();
            Assert.AreEqual(AzioneCorrezione.Togli, c.Azione);
            Assert.AreEqual("Via Nuova", c.Nome);
            Assert.AreEqual("FONTE", c.Fonte);
            Assert.AreEqual("nota", c.Nota);
            Assert.AreEqual(4, c.Riga);
        }

        [Test]
        public void Lettore_SenzaFonte_ErroreConLaRiga()
        {
            var errore = Assert.Throws<FormatException>(() => LettoreCorrezioni.Leggi(Intestazione + "togli\tVia Nuova\t\t\t\n"));
            StringAssert.Contains("riga 2", errore.Message);
            StringAssert.Contains("fonte", errore.Message);
        }

        [Test]
        public void Lettore_AzioneSconosciuta_Errore()
        {
            var errore = Assert.Throws<FormatException>(() => LettoreCorrezioni.Leggi(Intestazione + "allarga\tVia\t\tF\t\n"));
            StringAssert.Contains("allarga", errore.Message);
        }

        [Test]
        public void Lettore_StringiSenzaNumero_Errore()
        {
            Assert.Throws<FormatException>(() => LettoreCorrezioni.Leggi(Intestazione + "stringi\tVia\tstretta\tF\t\n"));
        }

        [Test]
        public void Lettore_IntestazioneSbagliata_Errore()
        {
            Assert.Throws<FormatException>(() => LettoreCorrezioni.Leggi("nome\tazione\n"));
        }

        [Test]
        public void Togli_TogliStradeEPiazzeConQuelNome()
        {
            var esito = Applica("togli\tPiazza Re Enzo\t\tWP\t\n",
                Elemento(TipoElemento.Strada, "Piazza Re Enzo"), Elemento(TipoElemento.Piazza, "Piazza Re Enzo"),
                Elemento(TipoElemento.Strada, "Via Rizzoli"));
            Assert.AreEqual(new[] { "Via Rizzoli" }, esito.Elementi.Select(e => e.Nome).ToArray());
            Assert.IsEmpty(esito.Inutili);
        }

        [Test]
        public void NomiMultipli_SeparatiDaBarra()
        {
            var esito = Applica("togli\tVia A|Via B\t\tF\t\n",
                Elemento(TipoElemento.Strada, "Via A"), Elemento(TipoElemento.Strada, "Via B"), Elemento(TipoElemento.Strada, "Via C"));
            Assert.AreEqual(new[] { "Via C" }, esito.Elementi.Select(e => e.Nome).ToArray());
        }

        [Test]
        public void Stringi_DaLaLarghezzaEAnnotaLaFonte()
        {
            var esito = Applica("stringi\tVia Rizzoli\t6\tBB-PRG\t\n", Elemento(TipoElemento.Strada, "Via Rizzoli"));
            var e = esito.Elementi.Single();
            Assert.AreEqual(6f, e.Larghezza);
            CollectionAssert.Contains(e.Fonti, "BB-PRG");
        }

        [Test]
        public void Scopri_TogliLaCoperturaSoloAiCanali()
        {
            var esito = Applica("scopri\tCanale di Reno\t\tWP-Canali\t\n",
                Elemento(TipoElemento.Canale, "Canale di Reno", true), Elemento(TipoElemento.Canale, "Torrente Aposa", true));
            Assert.IsFalse(esito.Elementi.Single(e => e.Nome == "Canale di Reno").Coperto);
            Assert.IsTrue(esito.Elementi.Single(e => e.Nome == "Torrente Aposa").Coperto);
        }

        [Test]
        public void Mura_TrasformaLeStradeInMura()
        {
            var esito = Applica("mura\tViale Silvani\t\tWP-Mura\t\n", Elemento(TipoElemento.Strada, "Viale Silvani"));
            Assert.AreEqual(TipoElemento.Mura, esito.Elementi.Single().Tipo);
        }

        [Test]
        public void AggiungiCanale_ConLeCoordinate()
        {
            var esito = Applica("aggiungi_canale\tCanale nuovo\t44.49 11.34; 44.50 11.35; 44.51 11.35\tF\t\n");
            var e = esito.Elementi.Single();
            Assert.AreEqual(TipoElemento.Canale, e.Tipo);
            Assert.IsFalse(e.Coperto);
            Assert.AreEqual(3, e.Tratti.Single().Count);
            Assert.AreEqual(44.51, e.Tratti[0][2].Lat, 1e-9);
            StringAssert.StartsWith("correzione/", e.Osm);
        }

        [Test]
        public void AggiungiCanale_CoordinateRotte_Errore()
        {
            Assert.Throws<FormatException>(() =>
                LettoreCorrezioni.Leggi(Intestazione + "aggiungi_canale\tC\t44.49 11.34; 44,50\tF\t\n"));
        }

        [Test]
        public void CorrezioneCheNonTrovaNulla_FinisceTraLeInutili()
        {
            var esito = Applica("togli\tVia che non c'è\t\tF\t\n", Elemento(TipoElemento.Strada, "Via Rizzoli"));
            Assert.AreEqual("Via che non c'è", esito.Inutili.Single().Nome);
            Assert.AreEqual(1, esito.Elementi.Count);
        }

        [Test]
        public void ElementiDiPartenza_NonCambiano()
        {
            var originale = Elemento(TipoElemento.Canale, "Canale di Reno", true);
            Applica("scopri\tCanale di Reno\t\tF\t\n", originale);
            Assert.IsTrue(originale.Coperto);
        }
    }
}
