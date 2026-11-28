using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace OmbreDiBologna.Tests
{
    public class MappaGiocatoreTest
    {
        InputActionMap mappa;

        [SetUp]
        public void Prepara() => mappa = MappaGiocatore.Crea();

        [TearDown]
        public void Pulisci() => mappa.Dispose();

        [Test]
        public void LaMappaSiChiamaGiocatore() => Assert.AreEqual("Giocatore", mappa.name);

        [TestCase(MappaGiocatore.Movimento, InputActionType.Value)]
        [TestCase(MappaGiocatore.SguardoMouse, InputActionType.Value)]
        [TestCase(MappaGiocatore.SguardoStick, InputActionType.Value)]
        [TestCase(MappaGiocatore.CorsaLibera, InputActionType.Button)]
        [TestCase(MappaGiocatore.Accovacciata, InputActionType.Button)]
        [TestCase(MappaGiocatore.Salto, InputActionType.Button)]
        [TestCase(MappaGiocatore.Attacco, InputActionType.Button)]
        [TestCase(MappaGiocatore.Parata, InputActionType.Button)]
        [TestCase(MappaGiocatore.Schivata, InputActionType.Button)]
        [TestCase(MappaGiocatore.CambiaArma, InputActionType.Button)]
        public void HaLAzione(string nome, InputActionType tipo)
        {
            var azione = mappa.FindAction(nome, throwIfNotFound: true);
            Assert.AreEqual(tipo, azione.type);
        }

        [Test]
        public void CorsaLibera_SuShiftEGrillettoDestro()
        {
            Assert.AreEqual("CorsaLibera", MappaGiocatore.CorsaLibera);
            var percorsi = mappa.FindAction(MappaGiocatore.CorsaLibera).bindings.Select(b => b.path).ToList();
            CollectionAssert.Contains(percorsi, "<Keyboard>/leftShift");
            CollectionAssert.Contains(percorsi, "<Gamepad>/rightTrigger");
        }

        [TestCase(MappaGiocatore.Movimento)]
        [TestCase(MappaGiocatore.CorsaLibera)]
        [TestCase(MappaGiocatore.Accovacciata)]
        [TestCase(MappaGiocatore.Salto)]
        [TestCase(MappaGiocatore.Attacco)]
        [TestCase(MappaGiocatore.Parata)]
        [TestCase(MappaGiocatore.Schivata)]
        [TestCase(MappaGiocatore.CambiaArma)]
        public void OgniAzioneHaTastieraEGamepad(string nome)
        {
            var percorsi = mappa.FindAction(nome).bindings.Select(b => b.path).ToList();
            Assert.IsTrue(percorsi.Any(p => p.StartsWith("<Keyboard>")), nome + " senza tastiera");
            Assert.IsTrue(percorsi.Any(p => p.StartsWith("<Gamepad>")), nome + " senza gamepad");
        }

        [Test]
        public void AttaccoEParata_HannoIlMouse()
        {
            CollectionAssert.Contains(Percorsi(MappaGiocatore.Attacco), "<Mouse>/leftButton");
            CollectionAssert.Contains(Percorsi(MappaGiocatore.Parata), "<Mouse>/rightButton");
        }

        List<string> Percorsi(string nome) => mappa.FindAction(nome).bindings.Select(b => b.path).ToList();
    }
}
