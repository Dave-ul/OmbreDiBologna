using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il gestore della missione in scena: avvia l'avanzamento, ne espone il testo, manda gli eventi, salva l'indice e riparte
    /// dall'obiettivo fallito con Riprova. Il mondo gli arriva dall'esterno con Avanza, così si prova senza una scena intera.
    /// </summary>
    public class GestoreMissioneTest
    {
        const float Dt = 0.05f;

        readonly List<Object> daDistruggere = new();
        readonly List<GameObject> oggetti = new();
        Missione missione;
        ConfigMissioni config;
        GestoreMissione gestore;
        SalvataggioVuoto salvataggio;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigMissioni>();
            daDistruggere.Add(config);
            salvataggio = new SalvataggioVuoto();
        }

        [TearDown]
        public void Pulisci()
        {
            RegistroBersagli.Svuota();
            foreach (var oggetto in oggetti)
                if (oggetto != null)
                    Object.DestroyImmediate(oggetto);
            oggetti.Clear();
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        static StatoMondoMissione Mondo(Vector3 lucio, Vector3 bersaglio, bool vivo = true) => new()
        {
            PosizioneLucio = lucio,
            PosizioneBersaglio = bersaglio,
            BersaglioVivo = vivo,
        };

        GestoreMissione PreparaGestore(params ObiettivoMissione[] obiettivi)
        {
            missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.AddRange(obiettivi);

            var oggetto = new GameObject("gestore missione");
            oggetti.Add(oggetto);
            gestore = oggetto.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, null, null, null, null);
            gestore.UsaSalvataggio(salvataggio);
            return gestore;
        }

        static ObiettivoMissione Raggiungi(string id = "luogo", float raggio = 3f) => new()
        {
            Tipo = TipoObiettivo.Raggiungi,
            Descrizione = "Raggiungi il luogo",
            IdBersaglio = id,
            Raggio = raggio,
        };

        static ObiettivoMissione Ruba(string oggetto = "lettere") => new()
        {
            Tipo = TipoObiettivo.Ruba,
            Descrizione = "Ruba le lettere",
            IdBersaglio = oggetto,
        };

        [Test]
        public void Avvia_MostraIlTitoloEIlPrimoObiettivo()
        {
            PreparaGestore(Raggiungi(), Ruba()).Avvia();

            Assert.AreEqual(StatoMissione.InCorso, gestore.Stato);
            Assert.AreEqual(0, gestore.IndiceObiettivo);
            Assert.AreEqual("Raggiungi il luogo", gestore.TestoObiettivo);
        }

        [Test]
        public void Avanza_PassaAlSecondoObiettivo()
        {
            PreparaGestore(Raggiungi(), Ruba()).Avvia();
            var mondo = Mondo(Vector3.zero, Vector3.zero);

            gestore.Avanza(Dt, mondo);

            Assert.AreEqual(1, gestore.IndiceObiettivo);
            Assert.AreEqual("Ruba le lettere", gestore.TestoObiettivo);
            Assert.AreEqual(StatoMissione.InCorso, gestore.Stato);
        }

        [Test]
        public void Avviso_Inseguitori_AlPostoDelTestoFincheInseguono()
        {
            var obiettivo = Raggiungi();
            obiettivo.Descrizione = "Porta le lettere a Bice";
            obiettivo.SenzaInseguitori = true;
            PreparaGestore(obiettivo, Ruba()).Avvia();
            var mondo = Mondo(Vector3.zero, Vector3.zero);
            mondo.GuardieInseguono = 1;

            gestore.Avanza(Dt, mondo);
            Assert.AreEqual(0, gestore.IndiceObiettivo);
            Assert.AreEqual(TestoMissione.SeminaGliInseguitori, gestore.TestoObiettivo);

            mondo.GuardieInseguono = 0;
            gestore.Avanza(Dt, mondo);
            Assert.AreEqual(1, gestore.IndiceObiettivo, "seminate le guardie l'obiettivo si chiude");
            Assert.AreEqual("Ruba le lettere", gestore.TestoObiettivo);
        }

        [Test]
        public void LeggiMondo_IbersagliAbbattutiSonoQuelliNonPiuVivi()
        {
            RegistroBersagli.Registra(new BersaglioFinto("ser-anselmo", vivo: false));
            RegistroBersagli.Registra(new BersaglioFinto("torrani", vivo: true));
            PreparaGestore(Raggiungi());
            missione.Facoltativi.Add(new ObiettivoMissione
            {
                Id = "guarnaschi",
                Tipo = TipoObiettivo.Elimina,
                Descrizione = "Elimina Guarnaschi",
                IdBersaglio = "ser-anselmo",
            });
            gestore.Avvia();

            var mondo = gestore.LeggiMondo();
            CollectionAssert.Contains(mondo.BersagliAbbattuti, "ser-anselmo");
            CollectionAssert.DoesNotContain(mondo.BersagliAbbattuti, "torrani");
        }

        sealed class BersaglioFinto : IBersaglioMissione
        {
            readonly string id;
            readonly bool vivo;

            public BersaglioFinto(string id, bool vivo)
            {
                this.id = id;
                this.vivo = vivo;
            }

            public string Id => id;
            public Vector3 Posizione => Vector3.zero;
            public bool Vivo => vivo;
            public bool Arrivato => true;
            public bool VedeLucio => false;
        }

        [Test]
        public void Avanza_IlFurtoGiustoChiudeLaMissione()
        {
            PreparaGestore(Raggiungi(), Ruba()).Avvia();
            var mondo = Mondo(Vector3.zero, Vector3.zero);
            gestore.Avanza(Dt, mondo);

            gestore.NotificaFurto("anello");
            gestore.Avanza(Dt, mondo);
            Assert.AreEqual(StatoMissione.InCorso, gestore.Stato, "l'oggetto sbagliato non conta");

            gestore.NotificaFurto("lettere");
            gestore.Avanza(Dt, mondo);
            Assert.AreEqual(StatoMissione.Riuscita, gestore.Stato);
        }

        [Test]
        public void Fallimento_MandaLEventoEESpostoIlMotivo()
        {
            missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.Add(Raggiungi());
            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            var oggetto = new GameObject("gestore missione");
            oggetti.Add(oggetto);
            gestore = oggetto.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, null, null, null, null);
            gestore.UsaSalvataggio(salvataggio);
            CondizioneFallimento sentito = CondizioneFallimento.Nessuna;
            gestore.MissioneFallita += motivo => sentito = motivo;

            gestore.Avvia();
            var mondo = Mondo(new Vector3(20f, 0f, 0f), Vector3.zero);
            mondo.LucioSconfitto = true;
            gestore.Avanza(Dt, mondo);

            Assert.AreEqual(StatoMissione.Fallita, gestore.Stato);
            Assert.AreEqual(CondizioneFallimento.LucioSconfitto, gestore.Motivo);
            Assert.AreEqual(CondizioneFallimento.LucioSconfitto, sentito);
        }

        [Test]
        public void Riprova_RiparteDallObiettivoFallito()
        {
            missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.Add(Raggiungi("primo"));
            missione.Obiettivi.Add(Raggiungi("secondo"));
            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            var oggetto = new GameObject("gestore missione");
            oggetti.Add(oggetto);
            gestore = oggetto.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, null, null, null, null);
            gestore.UsaSalvataggio(salvataggio);

            gestore.Avvia();
            gestore.Avanza(Dt, Mondo(Vector3.zero, Vector3.zero));
            Assert.AreEqual(1, gestore.IndiceObiettivo, "il primo obiettivo è passato");

            var sconfitto = Mondo(Vector3.zero, Vector3.zero);
            sconfitto.LucioSconfitto = true;
            gestore.Avanza(Dt, sconfitto);
            Assert.AreEqual(StatoMissione.Fallita, gestore.Stato);

            Assert.IsTrue(gestore.Riprova());
            Assert.AreEqual(StatoMissione.InCorso, gestore.Stato);
            Assert.AreEqual(1, gestore.IndiceObiettivo, "riparte dall'ultimo obiettivo raggiunto, non da capo");
            Assert.AreEqual("Raggiungi il luogo", gestore.TestoObiettivo);
        }

        [Test]
        public void Riprova_SoloDopoUnFallimento()
        {
            PreparaGestore(Raggiungi()).Avvia();
            Assert.IsFalse(gestore.Riprova());
        }

        [Test]
        public void Salva_LIndiceDellaMissione()
        {
            PreparaGestore(Raggiungi(), Ruba()).Avvia();
            gestore.Avanza(Dt, Mondo(Vector3.zero, Vector3.zero));

            Assert.IsTrue(salvataggio.Carica(out var dati));
            Assert.AreEqual("prova", dati.MissioneId);
            Assert.AreEqual(1, dati.IndiceObiettivo);
        }

        [Test]
        public void Avvia_RiprendeDallIndiceSalvato()
        {
            salvataggio.Salva(new DatiSalvataggio { MissioneId = "prova", IndiceObiettivo = 1 });
            PreparaGestore(Raggiungi(), Ruba()).Avvia();

            Assert.AreEqual(1, gestore.IndiceObiettivo);
            Assert.AreEqual("Ruba le lettere", gestore.TestoObiettivo);
        }

        [Test]
        public void Avvia_SalvataggioDiUnAltraMissione_RiparteDaCapo()
        {
            salvataggio.Salva(new DatiSalvataggio { MissioneId = "un-altra", IndiceObiettivo = 1 });
            PreparaGestore(Raggiungi(), Ruba()).Avvia();
            Assert.AreEqual(0, gestore.IndiceObiettivo);
        }

        [Test]
        public void LeggiMondo_IlBersaglioSiPrendeDalRegistroPerId()
        {
            var oggetto = new GameObject("bandi");
            oggetti.Add(oggetto);
            oggetto.transform.position = new Vector3(50f, 0f, 0f);
            var luogo = oggetto.AddComponent<LuogoMissione>();
            luogo.Imposta("bandi", 1f);

            PreparaGestore(Raggiungi("bandi", 1f)).Avvia();

            var mondo = gestore.LeggiMondo();
            Assert.AreEqual(new Vector3(50f, 0f, 0f), mondo.PosizioneBersaglio);
            mondo.PosizioneLucio = new Vector3(50f, 0f, 0f);
            gestore.Avanza(Dt, mondo);
            Assert.AreEqual(StatoMissione.Riuscita, gestore.Stato);
        }
    }
}
