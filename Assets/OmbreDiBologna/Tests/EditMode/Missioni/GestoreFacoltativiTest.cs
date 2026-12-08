using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il gestore tiene i facoltativi come l'avanzamento: li aggiorna mentre l'obiettivo giusto è attivo, li scrive nel
    /// salvataggio e con Riprova riparte dall'obiettivo senza perdere quelli già presi.
    /// </summary>
    public class GestoreFacoltativiTest
    {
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

        static ObiettivoMissione Raggiungi(string id = "luogo") => new()
        {
            Tipo = TipoObiettivo.Raggiungi,
            Descrizione = "Raggiungi il luogo",
            IdBersaglio = id,
            Raggio = 3f,
        };

        static ObiettivoMissione Facoltativo(string id, int indice) => new()
        {
            Id = id,
            Tipo = TipoObiettivo.Ruba,
            Descrizione = $"Prendi {id}",
            IdBersaglio = id,
            DaObiettivo = indice,
            AObiettivo = indice,
        };

        static StatoMondoMissione Mondo(Vector3 lucio, Vector3 bersaglio) => new()
        {
            PosizioneLucio = lucio,
            PosizioneBersaglio = bersaglio,
            BersaglioVivo = true,
        };

        GestoreMissione PreparaGestore()
        {
            missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "il-guasto";
            missione.Titolo = "Il Guasto";
            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);
            missione.Obiettivi.Add(Raggiungi("strada"));
            missione.Obiettivi.Add(Raggiungi("cortile"));
            missione.Obiettivi.Add(Raggiungi("uscita"));
            missione.Facoltativi.Add(Facoltativo("cappella", 2));

            var oggetto = new GameObject("gestore missione");
            oggetti.Add(oggetto);
            gestore = oggetto.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, null, null, null, null);
            gestore.UsaSalvataggio(salvataggio);
            gestore.Avvia();
            return gestore;
        }

        [Test]
        public void EntrandoNelFuggi_LaNotorietaVaAlMassimo()
        {
            var configNotorieta = ScriptableObject.CreateInstance<ConfigNotorieta>();
            daDistruggere.Add(configNotorieta);
            var oggettoLucio = new GameObject("Lucio di prova");
            oggettoLucio.SetActive(false);
            var notorieta = oggettoLucio.AddComponent<NotorietaLucio>();
            notorieta.Imposta(configNotorieta);
            oggettoLucio.SetActive(true);
            oggetti.Add(oggettoLucio);
            notorieta.ImpostaPunti(10f);

            missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.Add(Raggiungi("strada"));
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Fuggi,
                Descrizione = "Fuggi",
                NotorietaMassima = true,
            });
            var oggetto = new GameObject("gestore notorieta");
            oggetti.Add(oggetto);
            gestore = oggetto.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, null, notorieta, null, null);
            gestore.UsaSalvataggio(salvataggio);
            gestore.Avvia();

            gestore.Avanza(0.05f, Mondo(Vector3.zero, Vector3.zero));

            Assert.AreEqual(1, gestore.IndiceObiettivo);
            Assert.AreEqual(0, notorieta.Soldi - configNotorieta.SoldiIniziali);
            Assert.AreEqual(configNotorieta.Massimo, notorieta.Punti,
                "all'inizio del fuggi la città intera lo conosce");
        }

        [Test]
        public void IlFacoltativo_SiSegnaMentreLObiettivoEAttivoESiSalva()
        {
            PreparaGestore();
            var vicino = Mondo(Vector3.zero, Vector3.zero);
            // Al terzo obiettivo il bersaglio resta lontano: il facoltativo si prende senza chiudere l'obiettivo.
            var fermo = Mondo(Vector3.zero, new Vector3(100f, 0f, 0f));

            gestore.Avanza(0.05f, vicino);
            gestore.Avanza(0.05f, vicino);
            Assert.AreEqual(2, gestore.IndiceObiettivo);

            gestore.NotificaFurto("cappella");
            gestore.Avanza(0.05f, fermo);
            Assert.IsTrue(gestore.Facoltativi.Fatto("cappella"));

            // Il checkpoint è la fine dell'obiettivo: lì il facoltativo va nel file.
            gestore.Avanza(0.05f, vicino);
            Assert.AreEqual(3, gestore.IndiceObiettivo);
            Assert.IsTrue(salvataggio.Carica(out var dati));
            CollectionAssert.AreEquivalent(new[] { "cappella" }, dati.Facoltativi["il-guasto"],
                "il facoltativo finisce nel salvataggio");
        }

        [Test]
        public void Riprova_RiparteDallObiettivoETieneIFacoltativi()
        {
            PreparaGestore();
            var vicino = Mondo(Vector3.zero, Vector3.zero);
            var fermo = Mondo(Vector3.zero, new Vector3(100f, 0f, 0f));
            gestore.Avanza(0.05f, vicino);
            gestore.Avanza(0.05f, vicino);
            gestore.NotificaFurto("cappella");
            gestore.Avanza(0.05f, fermo);

            var sconfitto = Mondo(Vector3.zero, new Vector3(100f, 0f, 0f));
            sconfitto.LucioSconfitto = true;
            gestore.Avanza(0.05f, sconfitto);
            Assert.AreEqual(StatoMissione.Fallita, gestore.Stato);

            Assert.IsTrue(gestore.Riprova());

            Assert.AreEqual(StatoMissione.InCorso, gestore.Stato);
            Assert.AreEqual(2, gestore.IndiceObiettivo, "si riparte dall'obiettivo del crollo");
            Assert.IsTrue(gestore.Facoltativi.Fatto("cappella"),
                "quello che era già salvato prima del checkpoint resta");
        }

        [Test]
        public void Riprendi_RimetteIFacoltativiDelSalvataggio()
        {
            salvataggio.Salva(new DatiSalvataggio
            {
                MissioneId = "il-guasto",
                IndiceObiettivo = 2,
                Facoltativi = new Dictionary<string, List<string>>
                {
                    ["il-guasto"] = new() { "cappella" },
                },
            });
            PreparaGestore();

            Assert.IsTrue(gestore.Facoltativi.Fatto("cappella"));
        }
    }
}
