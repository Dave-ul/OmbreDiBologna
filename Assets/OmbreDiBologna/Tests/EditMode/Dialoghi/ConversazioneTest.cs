using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La conversazione senza scena: un nodo alla volta, i nodi senza scelte scorrono coi secondi, quelli con scelte aspettano
    /// solo una scelta e mai il tempo, e la fine arriva una volta sola con il suo evento.
    /// </summary>
    public class ConversazioneTest
    {
        Dialogo dialogo;

        [SetUp]
        public void Prepara() => dialogo = Dialogo();

        static Dialogo Dialogo()
        {
            return new Dialogo
            {
                Id = "prova",
                Iniziale = "primo",
                Personaggi = new Dictionary<string, string> { ["nerina"] = "Nerina", ["lucio"] = "Lucio" },
                Nodi = new List<BattutaDialogo>
                {
                    new()
                    {
                        Id = "primo", Chi = "nerina", Testo = "Sei arrivato.", Secondi = 2f, Prossimo = "domanda",
                    },
                    new()
                    {
                        Id = "domanda", Chi = "nerina", Testo = "Che vuoi?", Secondi = 3f,
                        Scelte = new List<SceltaDialogo>
                        {
                            new() { Testo = "Vendetta", Prossimo = "fine" },
                            new() { Testo = "Difendere Bologna", Prossimo = "fine" },
                        },
                    },
                    new()
                    {
                        Id = "fine", Chi = "lucio", Testo = "Vedremo.", Secondi = 1f,
                    },
                },
            };
        }

        sealed class Segna
        {
            public int Cambi;
            public int Conclusa;
            public string UltimoTesto = "";

            public Segna(Conversazione conversazione)
            {
                conversazione.BattutaCambiata += battuta => { Cambi++; UltimoTesto = battuta.Testo; };
                conversazione.Conclusa += () => Conclusa++;
            }
        }

        Conversazione Avvia(out Segna segna)
        {
            var conversazione = new Conversazione();
            segna = new Segna(conversazione);
            conversazione.Inizia(dialogo);
            return conversazione;
        }

        [Test]
        public void Inizia_MostraIlPrimoNodo()
        {
            var conversazione = Avvia(out var segna);

            Assert.IsFalse(conversazione.Finita);
            Assert.IsNotNull(conversazione.Corrente);
            Assert.AreEqual("Nerina", conversazione.Corrente.Value.NomePersonaggio);
            Assert.AreEqual("Sei arrivato.", conversazione.Corrente.Value.Testo);
            Assert.IsEmpty(conversazione.Corrente.Value.Scelte);
            Assert.AreEqual(2f, conversazione.Resta, 1e-4f);
            Assert.AreEqual(1, segna.Cambi);
            Assert.AreEqual("Sei arrivato.", segna.UltimoTesto);
        }

        [Test]
        public void Aggiorna_AvanzaDaSoloDopoISecondi()
        {
            var conversazione = Avvia(out var segna);

            conversazione.Aggiorna(1.5f);
            Assert.AreEqual("Sei arrivato.", conversazione.Corrente.Value.Testo, "prima dei secondi resta la stessa battuta");

            conversazione.Aggiorna(0.6f);
            Assert.AreEqual("Che vuoi?", conversazione.Corrente.Value.Testo);
            Assert.AreEqual(2, segna.Cambi);
            Assert.AreEqual("Vendetta", conversazione.Corrente.Value.Scelte[0].Testo);
            Assert.IsFalse(conversazione.Finita);
        }

        [Test]
        public void NodoConScelte_AspettaSoloLaScelta()
        {
            var conversazione = Avvia(out _);
            conversazione.Aggiorna(2f);

            conversazione.Aggiorna(60f);
            Assert.AreEqual("Che vuoi?", conversazione.Corrente.Value.Testo, "il tempo non consuma un nodo con scelte");
            Assert.IsFalse(conversazione.Finita);

            conversazione.Scegli(0);
            Assert.AreEqual("Vedremo.", conversazione.Corrente.Value.Testo);
        }

        [Test]
        public void Scegli_PortaAlNodoScelto()
        {
            var conversazione = Avvia(out _);
            conversazione.Aggiorna(2f);

            conversazione.Scegli(1);
            Assert.AreEqual("Lucio", conversazione.Corrente.Value.NomePersonaggio);
            Assert.AreEqual("Vedremo.", conversazione.Corrente.Value.Testo);
        }

        [Test]
        public void Scegli_FuoriRange_Eccezione()
        {
            var conversazione = Avvia(out _);
            conversazione.Aggiorna(2f);

            Assert.Throws<ArgumentOutOfRangeException>(() => conversazione.Scegli(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => conversazione.Scegli(-1));
            Assert.AreEqual("Che vuoi?", conversazione.Corrente.Value.Testo, "una scelta sbagliata non cambia battuta");
        }

        [Test]
        public void Scegli_SuUnNodoSenzaScelte_Eccezione()
        {
            var conversazione = Avvia(out _);
            Assert.Throws<ArgumentOutOfRangeException>(() => conversazione.Scegli(0));
        }

        [Test]
        public void Salta_PassaSubitoSenzaAspettareISecondi()
        {
            var conversazione = Avvia(out var segna);
            conversazione.Salta();

            Assert.AreEqual("Che vuoi?", conversazione.Corrente.Value.Testo);
            Assert.AreEqual(2, segna.Cambi);
        }

        [Test]
        public void Salta_SuUnNodoConScelte_NonFaNulla()
        {
            var conversazione = Avvia(out var segna);
            conversazione.Aggiorna(2f);
            conversazione.Salta();

            Assert.AreEqual("Che vuoi?", conversazione.Corrente.Value.Testo);
            Assert.AreEqual(2, segna.Cambi);
        }

        [Test]
        public void Fine_ArrivaUnaVoltaSolaConIlSuoEvento()
        {
            var conversazione = Avvia(out var segna);
            conversazione.Aggiorna(2f);
            conversazione.Scegli(0);

            conversazione.Aggiorna(0.5f);
            Assert.IsFalse(conversazione.Finita);

            conversazione.Aggiorna(0.6f);
            Assert.IsTrue(conversazione.Finita);
            Assert.IsNull(conversazione.Corrente);
            Assert.AreEqual(1, segna.Conclusa);

            conversazione.Aggiorna(5f);
            Assert.AreEqual(1, segna.Conclusa, "dopo la fine non succede più niente");
        }

        [Test]
        public void Inizia_SenzaDialogo_Eccezione()
        {
            var conversazione = new Conversazione();
            Assert.Throws<ArgumentNullException>(() => conversazione.Inizia(null));
        }
    }
}
