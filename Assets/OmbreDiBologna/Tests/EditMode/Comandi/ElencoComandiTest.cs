using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// L'elenco dei comandi per la schermata dei tasti: una riga per ogni azione della mappa, nei gruppi giusti, con i tasti
    /// scritti in modo leggibile e nessun tasto che il browser si tiene per sé.
    /// </summary>
    public class ElencoComandiTest
    {
        const string PrefissoTastiera = "<Keyboard>/";
        const string PrefissoMouse = "<Mouse>/";

        InputActionMap mappa;
        List<RigaComando> righe;

        [SetUp]
        public void Prepara()
        {
            mappa = MappaGiocatore.Crea();
            righe = ElencoComandi.Da(mappa);
        }

        [TearDown]
        public void Pulisci() => mappa.Dispose();

        RigaComando Riga(string azione) => righe.FirstOrDefault(r => r.Azione == azione);

        [Test]
        public void OgniAzioneDellaMappa_HaLaSuaRiga()
        {
            foreach (var azione in mappa.actions)
            {
                var riga = Riga(azione.name);
                Assert.IsNotNull(riga, $"l'azione \"{azione.name}\" non ha una riga nei comandi");
                Assert.IsNotEmpty(riga.Etichetta, $"l'azione \"{azione.name}\" non ha un'etichetta");
                Assert.IsNotEmpty(riga.Tasti, $"l'azione \"{azione.name}\" non ha i tasti");
            }
        }

        [Test]
        public void LeRighe_SonoUnaPerAzione()
        {
            Assert.AreEqual(mappa.actions.Count, righe.Count);
            Assert.AreEqual(righe.Count, righe.Select(r => r.Azione).Distinct().Count());
        }

        [Test]
        public void IGruppi_SeguonoLOrdineDellaSchermata()
        {
            var gruppi = righe.Select(r => (int)r.Gruppo).ToList();
            for (var i = 1; i < gruppi.Count; i++)
                Assert.LessOrEqual(gruppi[i - 1], gruppi[i], "i gruppi si susseguono nell'ordine dichiarato");
        }

        [Test]
        public void Muoversi_ScriveWASD()
        {
            Assert.AreEqual("W A S D", Riga(MappaGiocatore.Movimento).Tasti);
            Assert.AreEqual(GruppoComandi.Movimento, Riga(MappaGiocatore.Movimento).Gruppo);
        }

        [Test]
        public void LaCorsaLibera_EMaiusc()
        {
            var riga = Riga(MappaGiocatore.CorsaLibera);

            StringAssert.Contains("Maiusc", riga.Tasti);
            Assert.AreEqual(GruppoComandi.Movimento, riga.Gruppo);
        }

        [Test]
        public void AttaccoEParata_MettonoIlMousePrima()
        {
            Assert.AreEqual("Clic sinistro / F", Riga(MappaGiocatore.Attacco).Tasti);
            Assert.AreEqual("Clic destro / R", Riga(MappaGiocatore.Parata).Tasti);
        }

        [Test]
        public void LaRotella_SiChiamaRotella()
        {
            Assert.AreEqual("Rotella", Riga(MappaGiocatore.ScorreAttrezzi).Tasti);
        }

        [Test]
        public void LaSchivata_EZ()
        {
            var riga = Riga(MappaGiocatore.Schivata);

            Assert.AreEqual("Z", riga.Tasti);
            CollectionAssert.Contains(
                mappa.FindAction(MappaGiocatore.Schivata).bindings.Select(b => b.path).ToList(), "<Keyboard>/z");
            Assert.AreEqual(GruppoComandi.Combattimento, riga.Gruppo);
        }

        [Test]
        public void NessunTastoDelBrowser()
        {
            var vietati = new[]
            {
                "leftAlt", "rightAlt", "alt", "leftCtrl", "rightCtrl", "leftMeta", "rightMeta", "leftCommand",
                "rightCommand", "tab", "backspace", "f1", "f2", "f3", "f4", "f5", "f6", "f7", "f8", "f9", "f10",
                "f11", "f12",
            };
            foreach (var azione in mappa.actions)
            foreach (var binding in azione.bindings)
            {
                var percorso = binding.path ?? "";
                if (percorso.StartsWith(PrefissoTastiera))
                {
                    var controllo = percorso[PrefissoTastiera.Length..];
                    CollectionAssert.DoesNotContain(vietati, controllo,
                        $"l'azione \"{azione.name}\" usa {controllo}, che il browser si tiene per sé");
                }
                if (percorso.StartsWith(PrefissoMouse))
                {
                    var controllo = percorso[PrefissoMouse.Length..];
                    Assert.AreNotEqual("backButton", controllo, $"\"{azione.name}\": indietro è del browser");
                    Assert.AreNotEqual("forwardButton", controllo, $"\"{azione.name}\": avanti è del browser");
                }
            }
        }
    }
}
