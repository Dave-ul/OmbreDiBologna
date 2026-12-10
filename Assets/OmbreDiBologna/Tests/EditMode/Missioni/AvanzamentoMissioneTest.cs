using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Gli obiettivi passano in sequenza, uno attivo alla volta; ognuno ha la sua regola (raggio, ascolto a tempo, distanza massima,
    /// bersaglio morto, furto, fuga) e i fallimenti della missione valgono sempre mentre quelli dell'obiettivo solo da attivo.
    /// </summary>
    public class AvanzamentoMissioneTest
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
            missione.Anno = "1506";
            missione.Data = "oggi";
            missione.Ora = "giorno";
            missione.Obiettivi.AddRange(obiettivi);
            return missione;
        }

        AvanzamentoMissione Avvio(params ObiettivoMissione[] obiettivi) => new(NuovaMissione(obiettivi));

        static ObiettivoMissione Raggiungi(float raggio = 3f) => new()
        {
            Tipo = TipoObiettivo.Raggiungi,
            Descrizione = "Raggiungi il luogo",
            IdBersaglio = "luogo",
            Raggio = raggio,
        };

        static ObiettivoMissione Elimina() => new()
        {
            Tipo = TipoObiettivo.Elimina,
            Descrizione = "Elimina il bersaglio",
            IdBersaglio = "vittima",
        };

        static ObiettivoMissione Ascolta(float durata = 2f) => new()
        {
            Tipo = TipoObiettivo.Ascolta,
            Descrizione = "Ascolta le voci",
            IdBersaglio = "voci",
            Raggio = 4f,
            Durata = durata,
        };

        static ObiettivoMissione Segui(float distanzaMassima = 10f) => new()
        {
            Tipo = TipoObiettivo.Segui,
            Descrizione = "Segui il notaio",
            IdBersaglio = "notaio",
            Raggio = distanzaMassima,
        };

        static ObiettivoMissione Ruba(string oggetto = "lettere") => new()
        {
            Tipo = TipoObiettivo.Ruba,
            Descrizione = "Ruba le lettere",
            IdBersaglio = oggetto,
        };

        static ObiettivoMissione Fuggi(string luogo = "", float raggio = 15f) => new()
        {
            Tipo = TipoObiettivo.Fuggi,
            Descrizione = "Fuggi",
            IdBersaglio = luogo,
            Raggio = raggio,
        };

        static StatoMondoMissione Mondo(Vector3 lucio, Vector3 bersaglio, bool vivo = true) => new()
        {
            PosizioneLucio = lucio,
            PosizioneBersaglio = bersaglio,
            BersaglioVivo = vivo,
        };

        static void Per(AvanzamentoMissione av, float secondi, StatoMondoMissione stato)
        {
            for (var t = 0f; t < secondi - Dt * 0.5f; t += Dt) av.Aggiorna(Dt, stato);
        }

        sealed class Segna
        {
            public int Completati;
            public int Riuscite;
            public int Fallimenti;
            public int UltimoIndice = -1;
            public CondizioneFallimento Motivo = CondizioneFallimento.Nessuna;

            public Segna(AvanzamentoMissione av)
            {
                av.ObiettivoCompletato += indice => { Completati++; UltimoIndice = indice; };
                av.MissioneRiuscita += () => Riuscite++;
                av.MissioneFallita += motivo => { Fallimenti++; Motivo = motivo; };
            }
        }

        // --- Raggiungi ---

        [Test]
        public void Raggiungi_SoloDentroIlRaggio()
        {
            var av = Avvio(Raggiungi(3f));
            var stato = Mondo(new Vector3(4f, 0f, 0f), Vector3.zero);

            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);

            stato.PosizioneLucio = new Vector3(2.9f, 0f, 0f);
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        [Test]
        public void Raggiungi_ConDislivelloMassimo_NonSiChiudeSottoIlBersaglio()
        {
            var obiettivo = Raggiungi(3f);
            obiettivo.DislivelloMassimo = 1f;
            var av = Avvio(obiettivo);
            var bersaglio = new Vector3(0f, 15f, 0f);
            var stato = Mondo(new Vector3(1f, 0f, 0f), bersaglio);

            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);

            stato.PosizioneLucio = new Vector3(1f, 14.6f, 0f);
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        [Test]
        public void Raggiungi_SenzaInseguitori_AspettaCheNonCiSianoPiu()
        {
            var obiettivo = Raggiungi(3f);
            obiettivo.Descrizione = "Porta le lettere a Bice";
            obiettivo.SenzaInseguitori = true;
            var av = Avvio(obiettivo);
            var stato = Mondo(Vector3.zero, Vector3.zero);
            stato.GuardieInseguono = 2;

            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "con le guardie addosso non finisce, anche arrivato");

            stato.GuardieInseguono = 0;
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        [Test]
        public void Raggiungi_IlRaggioSiMisuraInPianta()
        {
            var av = Avvio(Raggiungi(3f));
            av.Aggiorna(Dt, Mondo(new Vector3(0f, 40f, 0f), Vector3.zero));
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato, "stesso punto in pianta: sopra o sotto non conta");
        }

        [Test]
        public void Raggiungi_IlFlagSpentoNonGuardaGliInseguitori()
        {
            var av = Avvio(Raggiungi(3f));
            var stato = Mondo(Vector3.zero, Vector3.zero);
            stato.GuardieInseguono = 3;
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        // --- Ascolta ---

        [Test]
        public void Ascolta_ServeRestareNelRaggioPerLaDurataIntera()
        {
            var av = Avvio(Ascolta(2f));
            var dentro = Mondo(Vector3.zero, Vector3.zero);

            Per(av, 1.5f, dentro);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "poco più di un secondo non basta");
            Assert.That(av.SecondiAscolto, Is.GreaterThan(1.4f));

            Per(av, 0.6f, dentro);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        [Test]
        public void Ascolta_UscireDalRaggioAzzeraIlConteggio()
        {
            var av = Avvio(Ascolta(2f));
            var dentro = Mondo(Vector3.zero, Vector3.zero);
            Per(av, 1.5f, dentro);

            var fuori = Mondo(new Vector3(10f, 0f, 0f), Vector3.zero);
            av.Aggiorna(Dt, fuori);
            Assert.AreEqual(0f, av.SecondiAscolto, 1e-4f);

            Per(av, 1.5f, dentro);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "la durata riparte da capo");
            Per(av, 0.6f, dentro);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        // --- Segui ---

        [Test]
        public void Segui_FallisceSeLaDistanzaSuperaIlMassimo()
        {
            var av = Avvio(Segui(10f));
            var segna = new Segna(av);

            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);

            av.Aggiorna(Dt, Mondo(new Vector3(10.5f, 0f, 0f), Vector3.zero));
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.BersaglioPerso, av.Motivo);
            Assert.AreEqual(1, segna.Fallimenti);
            Assert.AreEqual(0, segna.Completati);
        }

        [Test]
        public void Segui_FallisceSeLucioEVisto()
        {
            var obiettivo = Segui();
            obiettivo.Fallimenti.Add(CondizioneFallimento.Avvistato);
            var av = Avvio(obiettivo);
            var segna = new Segna(av);

            var stato = Mondo(Vector3.zero, Vector3.zero);
            stato.LucioVisto = true;
            av.Aggiorna(Dt, stato);

            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.Avvistato, segna.Motivo);
        }

        [Test]
        public void Segui_SiCompletaQuandoIlBersaglioArriva()
        {
            var av = Avvio(Segui());
            var stato = Mondo(Vector3.zero, Vector3.zero);
            stato.BersaglioArrivato = true;
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        // --- Elimina ---

        [Test]
        public void Elimina_SoloQuandoIlBersaglioNonEVivo()
        {
            var av = Avvio(Elimina());
            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero, vivo: true));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);

            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero, vivo: false));
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        // --- Ruba ---

        [Test]
        public void Ruba_ContaSoloLOggettoGiusto()
        {
            var av = Avvio(Ruba("lettere"));
            var stato = Mondo(Vector3.zero, Vector3.zero);

            stato.OggettoRubato = "anello";
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "l'oggetto sbagliato non conta");

            stato.OggettoRubato = "lettere";
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        // --- Fuggi ---

        [Test]
        public void Fuggi_ServeNessunoCheInsegueEFuoriDalRaggioDiRicerca()
        {
            var av = Avvio(Fuggi());
            var stato = Mondo(Vector3.zero, Vector3.zero);
            stato.GuardieInseguono = 2;
            stato.DistanzaGuardieInseguono = 30f;
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "finché lo inseguono non è fuggito");

            stato.GuardieInseguono = 0;
            stato.DistanzaGuardieInseguono = 5f;
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato, "dentro il raggio di ricerca lo trovano ancora");

            stato.DistanzaGuardieInseguono = 30f;
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        [Test]
        public void Fuggi_AlLuogoDiFugaAncheConLeGuardieAddosso()
        {
            var av = Avvio(Fuggi("tetti", 8f));
            var stato = Mondo(new Vector3(7f, 0f, 0f), new Vector3(0f, 12f, 0f));
            stato.GuardieInseguono = 3;
            stato.DistanzaGuardieInseguono = 2f;

            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
        }

        // --- Sequenza ---

        [Test]
        public void Sequenza_UnObiettivoAllaVolta()
        {
            var av = Avvio(Raggiungi(3f), Elimina());
            var segna = new Segna(av);

            Assert.AreEqual(0, av.IndiceObiettivo);
            Assert.AreEqual(TipoObiettivo.Raggiungi, av.ObiettivoCorrente.Tipo);

            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero));
            Assert.AreEqual(1, av.IndiceObiettivo);
            Assert.AreEqual(TipoObiettivo.Elimina, av.ObiettivoCorrente.Tipo);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
            Assert.AreEqual(1, segna.Completati);
            Assert.AreEqual(0, segna.UltimoIndice);

            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero, vivo: false));
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
            Assert.AreEqual(2, segna.Completati);
            Assert.AreEqual(1, segna.UltimoIndice);
            Assert.AreEqual(1, segna.Riuscite);
        }

        [Test]
        public void Riuscita_UnaVoltaSola()
        {
            var av = Avvio(Raggiungi(3f));
            var segna = new Segna(av);

            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero));
            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero));
            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero));

            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
            Assert.AreEqual(1, segna.Riuscite);
            Assert.AreEqual(1, segna.Completati);
            Assert.IsNull(av.ObiettivoCorrente);
        }

        [Test]
        public void MissioneVuota_NonLanciaRestaInCorso()
        {
            var av = Avvio();
            Assert.DoesNotThrow(() => av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero)));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
            Assert.IsNull(av.ObiettivoCorrente);
        }

        // --- Fallimenti ---

        [Test]
        public void Fallimenti_DellaMissioneValgonoAnchePiuAvanti()
        {
            var missione = NuovaMissione(Raggiungi(3f), Elimina());
            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);
            var av = new AvanzamentoMissione(missione);
            var segna = new Segna(av);

            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero));
            Assert.AreEqual(1, av.IndiceObiettivo);

            var stato = Mondo(Vector3.zero, Vector3.zero);
            stato.LucioSconfitto = true;
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.LucioSconfitto, segna.Motivo);
        }

        [Test]
        public void Fallimenti_DellObiettivoSoloMentreEAttivo()
        {
            var secondo = Elimina();
            secondo.Fallimenti.Add(CondizioneFallimento.Allarme);
            var av = Avvio(Raggiungi(3f), secondo);

            var allarme = Mondo(Vector3.zero, Vector3.zero);
            allarme.Allarme = true;
            av.Aggiorna(Dt, allarme);
            Assert.AreEqual(1, av.IndiceObiettivo, "il fallimento del secondo obiettivo non vale sul primo");

            av.Aggiorna(Dt, allarme);
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.Allarme, av.Motivo);
        }

        [Test]
        public void TempoScaduto_ScattaAlTempoLimite()
        {
            var missione = NuovaMissione(Raggiungi(3f));
            missione.TempoLimite = 0.5f;
            missione.Fallimenti.Add(CondizioneFallimento.TempoScaduto);
            var av = new AvanzamentoMissione(missione);
            var lontano = Mondo(new Vector3(50f, 0f, 0f), Vector3.zero);

            Per(av, 0.4f, lontano);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);

            Per(av, 0.3f, lontano);
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(CondizioneFallimento.TempoScaduto, av.Motivo);
        }

        [Test]
        public void TempoScaduto_SenzaTempoLimiteNonScatta()
        {
            var missione = NuovaMissione(Raggiungi(3f));
            missione.Fallimenti.Add(CondizioneFallimento.TempoScaduto);
            var av = new AvanzamentoMissione(missione);
            Per(av, 5f, Mondo(new Vector3(50f, 0f, 0f), Vector3.zero));
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
        }

        [Test]
        public void PrimoMotivoVinceENonCambiaPiu()
        {
            var obiettivo = Elimina();
            obiettivo.Fallimenti.Add(CondizioneFallimento.Allarme);
            var missione = NuovaMissione(obiettivo);
            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);
            missione.Fallimenti.Add(CondizioneFallimento.Avvistato);
            var av = new AvanzamentoMissione(missione);
            var segna = new Segna(av);

            var stato = Mondo(Vector3.zero, Vector3.zero);
            stato.LucioSconfitto = true;
            stato.LucioVisto = true;
            stato.Allarme = true;
            av.Aggiorna(Dt, stato);

            Assert.AreEqual(CondizioneFallimento.LucioSconfitto, segna.Motivo, "vince il primo della lista della missione");
            Assert.AreEqual(1, segna.Fallimenti);

            stato.LucioSconfitto = false;
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(CondizioneFallimento.LucioSconfitto, av.Motivo);
            Assert.AreEqual(1, segna.Fallimenti);
        }

        [Test]
        public void DopoIlFallimento_NonCambiaPiuNiente()
        {
            var missione = NuovaMissione(Raggiungi(3f));
            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);
            var av = new AvanzamentoMissione(missione);
            var segna = new Segna(av);

            var sconfitto = Mondo(Vector3.zero, Vector3.zero);
            sconfitto.LucioSconfitto = true;
            av.Aggiorna(Dt, sconfitto);

            av.Aggiorna(Dt, Mondo(Vector3.zero, Vector3.zero));
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);
            Assert.AreEqual(0, av.IndiceObiettivo);
            Assert.AreEqual(0, segna.Completati);
            Assert.AreEqual(0, segna.Riuscite);
        }

        // --- Ripresa e ricomincia ---

        [Test]
        public void Riprendi_DaUnIndiceSalvato()
        {
            var av = Avvio(Raggiungi(3f), Elimina(), Ruba());
            var segna = new Segna(av);

            Assert.IsTrue(av.Riprendi(2));
            Assert.AreEqual(2, av.IndiceObiettivo);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
            Assert.AreEqual(0f, av.Tempo);

            var stato = Mondo(Vector3.zero, Vector3.zero);
            stato.OggettoRubato = "lettere";
            av.Aggiorna(Dt, stato);
            Assert.AreEqual(StatoMissione.Riuscita, av.Stato);
            Assert.AreEqual(1, segna.Completati);
            Assert.AreEqual(2, segna.UltimoIndice, "gli obiettivi saltati non danno eventi");
        }

        [Test]
        public void Riprendi_IndiceFuoriMisura_Falso()
        {
            var av = Avvio(Raggiungi(3f), Elimina());
            Assert.IsFalse(av.Riprendi(-1));
            Assert.IsFalse(av.Riprendi(2));
            Assert.IsFalse(av.Riprendi(99));
            Assert.AreEqual(0, av.IndiceObiettivo);
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
        }

        [Test]
        public void Ricomincia_TornaAlPrimoObiettivo()
        {
            var missione = NuovaMissione(Ascolta(1f), Elimina());
            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);
            var av = new AvanzamentoMissione(missione);
            var dentro = Mondo(Vector3.zero, Vector3.zero);
            Per(av, 0.5f, dentro);

            var sconfitto = Mondo(Vector3.zero, Vector3.zero, vivo: false);
            sconfitto.LucioSconfitto = true;
            av.Aggiorna(Dt, sconfitto);
            Assert.AreEqual(StatoMissione.Fallita, av.Stato);

            av.Ricomincia();
            Assert.AreEqual(StatoMissione.InCorso, av.Stato);
            Assert.AreEqual(0, av.IndiceObiettivo);
            Assert.AreEqual(0f, av.Tempo);
            Assert.AreEqual(0f, av.SecondiAscolto);
            Assert.AreEqual(CondizioneFallimento.Nessuna, av.Motivo);
            Assert.AreEqual(TipoObiettivo.Ascolta, av.ObiettivoCorrente.Tipo);
        }
    }
}
