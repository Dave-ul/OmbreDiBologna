using System.Collections.Generic;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il filtro dei sottotitoli nei dialoghi: con l'opzione spenta restano visibili le battute con le scelte e quella che le
    /// precede, perché senza leggerla le scelte non avrebbero senso; il resto scorre lo stesso.
    /// </summary>
    public class RegoleDialoghiTest
    {
        static Dialogo Dialogo()
        {
            return new Dialogo
            {
                Id = "prova",
                Iniziale = "prima",
                Personaggi = new Dictionary<string, string> { ["nerina"] = "Nerina" },
                Nodi = new List<BattutaDialogo>
                {
                    new() { Id = "prima", Chi = "nerina", Testo = "Sei arrivato.", Secondi = 2f, Prossimo = "domanda" },
                    new()
                    {
                        Id = "domanda", Chi = "nerina", Testo = "Che vuoi?", Secondi = 3f,
                        Scelte = new List<SceltaDialogo>
                        {
                            new() { Testo = "Vendetta", Prossimo = "dopo" },
                            new() { Testo = "Difendere Bologna", Prossimo = "dopo" },
                        },
                    },
                    new() { Id = "dopo", Chi = "nerina", Testo = "Va bene.", Secondi = 2f, Prossimo = "fine" },
                    new() { Id = "fine", Chi = "nerina", Testo = "Domani.", Secondi = 2f },
                },
            };
        }

        [Test]
        public void ConISottotitoliAccesi_SiMostraTutto()
        {
            var dialogo = Dialogo();
            foreach (var nodo in dialogo.Nodi) Assert.IsTrue(RegoleDialoghi.SiMostra(dialogo, nodo, true), nodo.Id);
        }

        [Test]
        public void ConISottotitoliSpenti_LaBattutaSempliceNonSiMostra()
        {
            var dialogo = Dialogo();
            Assert.IsFalse(RegoleDialoghi.SiMostra(dialogo, dialogo.Nodo("dopo"), false));
            Assert.IsFalse(RegoleDialoghi.SiMostra(dialogo, dialogo.Nodo("fine"), false));
        }

        [Test]
        public void ConISottotitoliSpenti_LeScelteESoloLaBattutaCheLePrecedeRestano()
        {
            var dialogo = Dialogo();
            Assert.IsTrue(RegoleDialoghi.SiMostra(dialogo, dialogo.Nodo("domanda"), false), "le scelte si leggono sempre");
            Assert.IsTrue(RegoleDialoghi.SiMostra(dialogo, dialogo.Nodo("prima"), false), "senza la domanda le scelte sono mute");
        }

        [Test]
        public void SenzaDialogo_NonSiMostraNulla()
        {
            Assert.IsFalse(RegoleDialoghi.SiMostra(null, null, false));
            Assert.IsFalse(RegoleDialoghi.SiMostra(null, null, true));
        }
    }
}
