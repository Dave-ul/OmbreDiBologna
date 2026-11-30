using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Gli obiettivi legati ai dialoghi: Parla si chiude quando il suo dialogo è finito, e l'Ascolta con un dialogo finisce
    /// quando quello finisce mentre Lucio è nel raggio; senza dialogo l'Ascolta resta a tempo.
    /// </summary>
    public class DialoghiMissioneTest
    {
        const float Dt = 0.05f;

        readonly List<Missione> create = new();

        [TearDown]
        public void Pulisci()
        {
            foreach (var missione in create)
                if (missione != null)
                    Object.DestroyImmediate(missione);
            create.Clear();
        }

        Missione NuovaMissione(params ObiettivoMissione[] obiettivi)
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            create.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.AddRange(obiettivi);
            return missione;
        }

        static ObiettivoMissione Parla(string dialogo = "nerina") => new()
        {
            Tipo = TipoObiettivo.Parla,
            Descrizione = "Parla con Nerina",
            IdDialogo = dialogo,
        };

        static ObiettivoMissione Ascolta(string dialogo) => new()
        {
            Tipo = TipoObiettivo.Ascolta,
            Descrizione = "Ascolta il bando",
            IdBersaglio = "voci",
            Raggio = 4f,
            IdDialogo = dialogo,
        };

        static StatoMondoMissione Mondo(Vector3 lucio, params string[] dialoghi)
        {
            var stato = new StatoMondoMissione { PosizioneLucio = lucio, PosizioneBersaglio = Vector3.zero };
            if (dialoghi.Length > 0) stato.DialoghiConclusi = new HashSet<string>(dialoghi);
            return stato;
        }

        [Test]
        public void Parla_SiCompletaQuandoIlDialogoEConcluso()
        {
            var av = new AvanzamentoMissione(NuovaMissione(Parla()));

            av.Aggiorna(Dt, Mondo(Vector3.zero));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);

            av.Aggiorna(Dt, Mondo(Vector3.zero, "nerina"));
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        [Test]
        public void Parla_UnAltroDialogoNonConta()
        {
            var av = new AvanzamentoMissione(NuovaMissione(Parla("nerina")));

            av.Aggiorna(Dt, Mondo(Vector3.zero, "bando"));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
        }

        [Test]
        public void Parla_NonServeNessunBersaglioNellaScena()
        {
            CollectionAssert.IsEmpty(NuovaMissione(Parla()).Valida());
            Assert.IsFalse(Parla().VuoleBersaglio);
            Assert.IsFalse(Parla().UsaRaggio);
            Assert.IsFalse(Parla().UsaDurata);
        }

        [Test]
        public void Parla_SenzaIdDialogo_ErroreDiValidazione()
        {
            var errori = NuovaMissione(Parla("")).Valida();
            Assert.That(errori, Has.Some.Contains("dialogo"));
        }

        [Test]
        public void AscoltaConDialogo_NonUsaIlTimer()
        {
            var av = new AvanzamentoMissione(NuovaMissione(Ascolta("bando")));

            for (var t = 0f; t < 10f; t += Dt) av.Aggiorna(Dt, Mondo(Vector3.zero));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "senza dialogo finito l'ascolto non si chiude a tempo");
            Assert.AreEqual(0f, av.SecondiAscolto, "con un dialogo il timer non conta");
        }

        [Test]
        public void AscoltaConDialogo_SiChiudeConIlDialogoNelRaggio()
        {
            var av = new AvanzamentoMissione(NuovaMissione(Ascolta("bando")));

            av.Aggiorna(Dt, Mondo(Vector3.zero, "bando"));
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        [Test]
        public void AscoltaConDialogo_FuoriDalRaggioNonConta()
        {
            var av = new AvanzamentoMissione(NuovaMissione(Ascolta("bando")));

            av.Aggiorna(Dt, Mondo(new Vector3(20f, 0f, 0f), "bando"));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
        }

        [Test]
        public void AscoltaSenzaDialogo_RestaATempo()
        {
            var ascolta = Ascolta("");
            ascolta.Durata = 1f;
            var av = new AvanzamentoMissione(NuovaMissione(ascolta));

            for (var t = 0f; t < 0.9f; t += Dt) av.Aggiorna(Dt, Mondo(Vector3.zero));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
            for (var t = 0f; t < 0.2f; t += Dt) av.Aggiorna(Dt, Mondo(Vector3.zero));
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }
    }
}
