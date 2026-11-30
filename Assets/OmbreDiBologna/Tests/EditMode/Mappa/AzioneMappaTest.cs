using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace OmbreDiBologna.Tests
{
    /// <summary>L'azione che apre la mappa: M sulla tastiera, Start sul gamepad.</summary>
    public class AzioneMappaTest
    {
        InputActionMap mappa;

        [SetUp]
        public void Prepara() => mappa = MappaGiocatore.Crea();

        [TearDown]
        public void Pulisci() => mappa.Dispose();

        [Test]
        public void Mappa_ESuMEStart()
        {
            var azione = mappa.FindAction(MappaGiocatore.Mappa, throwIfNotFound: true);
            Assert.AreEqual(InputActionType.Button, azione.type);
            var percorsi = azione.bindings.Select(b => b.path).ToList();
            CollectionAssert.Contains(percorsi, "<Keyboard>/m");
            CollectionAssert.Contains(percorsi, "<Gamepad>/start");
        }
    }
}
