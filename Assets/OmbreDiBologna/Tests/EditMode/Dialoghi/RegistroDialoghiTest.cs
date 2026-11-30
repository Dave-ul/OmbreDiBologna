using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il registro dei dialoghi della scena: id (nome del file) verso TextAsset, con la lettura che non lancia mai e dice
    /// perché un dialogo non si può avviare.
    /// </summary>
    public class RegistroDialoghiTest
    {
        const string Valido = @"{
            ""id"": ""saluto"",
            ""personaggi"": { ""nerina"": ""Nerina"" },
            ""iniziale"": ""a"",
            ""nodi"": [ { ""id"": ""a"", ""chi"": ""nerina"", ""testo"": ""Ciao."", ""secondi"": 2 } ]
        }";

        static TextAsset File(string nome, string testo)
        {
            var file = new TextAsset(testo);
            file.name = nome;
            return file;
        }

        static RegistroDialoghi Registro(params TextAsset[] file) => new(file);

        [Test]
        public void Leggi_UnDialogoDelRegistro_DaLoStessoId()
        {
            var registro = Registro(File("saluto", Valido));

            Assert.IsTrue(registro.Contiene("saluto"));
            Assert.IsTrue(registro.Leggi("saluto", out var dialogo));
            Assert.AreEqual("saluto", dialogo.Id);
            Assert.AreEqual("Nerina", dialogo.Personaggi["nerina"]);
            Assert.AreEqual("", registro.UltimoErrore);
        }

        [Test]
        public void Leggi_UnIdCheNonCe_NonLLanciaEDicePerche()
        {
            var registro = Registro(File("saluto", Valido));

            Assert.IsFalse(registro.Leggi("bando", out var dialogo));
            Assert.IsNull(dialogo);
            StringAssert.Contains("bando", registro.UltimoErrore);
        }

        [Test]
        public void Leggi_UnIdSenzaFile_NonLLancia()
        {
            var registro = Registro();
            Assert.IsFalse(registro.Leggi("", out _));
            Assert.IsNotEmpty(registro.UltimoErrore);
        }

        [Test]
        public void Leggi_UnFileRotto_NonLLanciaEDiceCosaNonVa()
        {
            var registro = Registro(File("rotto", "{ \"id\": "));

            Assert.IsFalse(registro.Leggi("rotto", out var dialogo));
            Assert.IsNull(dialogo);
            StringAssert.Contains("rotto", registro.UltimoErrore);
            StringAssert.Contains("json", registro.UltimoErrore.ToLowerInvariant());
        }

        [Test]
        public void Registro_ConDueFileConLoStessoNome_TieneIlPrimo()
        {
            var registro = Registro(File("saluto", Valido), File("saluto", Valido.Replace("Ciao.", "Altro.")));
            Assert.IsTrue(registro.Leggi("saluto", out var dialogo));
            Assert.AreEqual("Ciao.", dialogo.Nodi[0].Testo);
        }

        [Test]
        public void Registro_IgnoraIFileVuoti()
        {
            var registro = Registro(null, File("saluto", Valido));
            Assert.IsTrue(registro.Contiene("saluto"));
            Assert.AreEqual(1, new List<TextAsset>(new[] { File("x", Valido) }).Count);
            Object.DestroyImmediate(null);
        }
    }
}
