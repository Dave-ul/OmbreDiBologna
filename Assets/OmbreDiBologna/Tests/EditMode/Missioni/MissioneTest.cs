using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I dati di una missione: la validazione dice cosa manca prima della partita (niente eccezioni a metà), e la prima
    /// missione del design si costruisce in memoria con le sue cinque tappe.
    /// </summary>
    public class MissioneTest
    {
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

        Missione IlBando()
        {
            var missione = MissioniDelGioco.IlBando();
            create.Add(missione);
            return missione;
        }

        static ObiettivoMissione Raggiungi() => new()
        {
            Tipo = TipoObiettivo.Raggiungi, Descrizione = "Raggiungi il luogo", IdBersaglio = "luogo", Raggio = 4f,
        };

        static string[] Errori(Missione missione) => missione.Valida().ToArray();

        static void ContieneErrore(Missione missione, string parola)
        {
            var errori = Errori(missione);
            Assert.IsNotEmpty(errori, $"atteso un errore con \"{parola}\"");
            var elenco = string.Join(" | ", errori);
            Assert.IsTrue(errori.Any(e => e.Contains(parola)), $"nessun errore parla di \"{parola}\": {elenco}");
        }

        [Test]
        public void Valida_MissioneBuona_NonHaErrori()
        {
            CollectionAssert.IsEmpty(Errori(NuovaMissione(Raggiungi())));
        }

        [Test]
        public void Valida_MissioneSenzaObiettivi_Errore()
        {
            ContieneErrore(NuovaMissione(), "obiettivi");
        }

        [Test]
        public void Valida_SenzaId_Errore()
        {
            var missione = NuovaMissione(Raggiungi());
            missione.Id = "  ";
            ContieneErrore(missione, "id");
        }

        [Test]
        public void Valida_SenzaTitolo_Errore()
        {
            var missione = NuovaMissione(Raggiungi());
            missione.Titolo = "";
            ContieneErrore(missione, "titolo");
        }

        [Test]
        public void Valida_RaggioNonPositivo_Errore()
        {
            var zero = Raggiungi();
            zero.Raggio = 0f;
            ContieneErrore(NuovaMissione(zero), "raggio");

            var negativo = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta, Descrizione = "Ascolta", IdBersaglio = "voci", Raggio = -2f, Durata = 3f,
            };
            ContieneErrore(NuovaMissione(negativo), "raggio");
        }

        [Test]
        public void Valida_IdDelBersaglioMancanteDoveServe_Errore()
        {
            var elimina = new ObiettivoMissione { Tipo = TipoObiettivo.Elimina, Descrizione = "Elimina", IdBersaglio = "" };
            ContieneErrore(NuovaMissione(elimina), "bersaglio");

            var ruba = new ObiettivoMissione { Tipo = TipoObiettivo.Ruba, Descrizione = "Ruba", IdBersaglio = " " };
            ContieneErrore(NuovaMissione(ruba), "bersaglio");
        }

        [Test]
        public void Valida_SeguiSenzaDistanzaMassima_Errore()
        {
            var segui = new ObiettivoMissione { Tipo = TipoObiettivo.Segui, Descrizione = "Segui", IdBersaglio = "notaio" };
            ContieneErrore(NuovaMissione(segui), "raggio");
        }

        [Test]
        public void Valida_FuggiSenzaLuogo_Valido()
        {
            var fuggi = new ObiettivoMissione { Tipo = TipoObiettivo.Fuggi, Descrizione = "Fuggi", Raggio = 15f };
            CollectionAssert.IsEmpty(Errori(NuovaMissione(fuggi)), "il luogo di fuga è facoltativo");
        }

        [Test]
        public void Valida_AscoltaSenzaDurata_Errore()
        {
            var ascolta = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta, Descrizione = "Ascolta", IdBersaglio = "voci", Raggio = 4f,
            };
            ContieneErrore(NuovaMissione(ascolta), "durata");
        }

        [Test]
        public void Valida_SenzaDescrizione_Errore()
        {
            var obiettivo = Raggiungi();
            obiettivo.Descrizione = "";
            ContieneErrore(NuovaMissione(obiettivo), "descrizione");
        }

        [Test]
        public void Valida_TempoScadutoSenzaTempoLimite_Errore()
        {
            var missione = NuovaMissione(Raggiungi());
            missione.Fallimenti.Add(CondizioneFallimento.TempoScaduto);
            ContieneErrore(missione, "tempo");
        }

        [Test]
        public void Valida_CondizioneNessuna_Errore()
        {
            var missione = NuovaMissione(Raggiungi());
            missione.Fallimenti.Add(CondizioneFallimento.Nessuna);
            ContieneErrore(missione, "Nessuna");

            var obiettivo = Raggiungi();
            obiettivo.Fallimenti.Add(CondizioneFallimento.Nessuna);
            ContieneErrore(NuovaMissione(obiettivo), "Nessuna");
        }

        [Test]
        public void Valida_TempoLimiteConTempoScaduto_Valido()
        {
            var missione = NuovaMissione(Raggiungi());
            missione.TempoLimite = 120f;
            missione.Fallimenti.Add(CondizioneFallimento.TempoScaduto);
            CollectionAssert.IsEmpty(Errori(missione));
        }

        // --- La prima missione del design ---

        [Test]
        public void IlBando_HaLeTappeDelDesignEIlParlatoConNerina()
        {
            var missione = IlBando();

            Assert.AreEqual("il-bando", missione.Id);
            Assert.AreEqual("Il bando", missione.Titolo);
            Assert.AreEqual("1506", missione.Anno);
            StringAssert.Contains("ottobre", missione.Data);
            Assert.AreEqual("giorno", missione.Ora);

            CollectionAssert.AreEqual(
                new[]
                {
                    TipoObiettivo.Raggiungi, TipoObiettivo.Ascolta, TipoObiettivo.Segui, TipoObiettivo.Fuggi,
                    TipoObiettivo.Raggiungi, TipoObiettivo.Parla,
                },
                missione.Obiettivi.Select(o => o.Tipo).ToArray());

            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.BandiPiazzaMaggiore,
                    MissioniDelGioco.BandiPiazzaMaggiore,
                    MissioniDelGioco.SerAnselmo,
                    MissioniDelGioco.TettiTintori,
                    MissioniDelGioco.Nerina,
                    MissioniDelGioco.Nerina,
                },
                missione.Obiettivi.Select(o => o.IdBersaglio).ToArray());
        }

        [Test]
        public void IlBando_AscoltaIlBandoEParlaConNerina()
        {
            var missione = IlBando();

            var ascolta = missione.Obiettivi.First(o => o.Tipo == TipoObiettivo.Ascolta);
            Assert.AreEqual(MissioniDelGioco.DialogoBando, ascolta.IdDialogo, "l'ascolto ai bandi è il dialogo del bando");

            var parla = missione.Obiettivi.Last();
            Assert.AreEqual(TipoObiettivo.Parla, parla.Tipo);
            Assert.AreEqual(MissioniDelGioco.DialogoNerina, parla.IdDialogo);
            CollectionAssert.IsEmpty(missione.Valida());
        }

        [Test]
        public void IlBando_Valida()
        {
            CollectionAssert.IsEmpty(Errori(IlBando()));
        }

        [Test]
        public void IlBando_FallisceSeLucioEColtoInCastagna()
        {
            var missione = IlBando();
            CollectionAssert.Contains(missione.Fallimenti, CondizioneFallimento.LucioSconfitto);

            var segui = missione.Obiettivi.First(o => o.Tipo == TipoObiettivo.Segui);
            CollectionAssert.Contains(segui.Fallimenti, CondizioneFallimento.Avvistato);
            CollectionAssert.Contains(segui.Fallimenti, CondizioneFallimento.BersaglioUcciso);
        }

        [Test]
        public void IlBando_LAllarmeValeSoloPerLePrimeTreTappe()
        {
            var missione = IlBando();
            CollectionAssert.DoesNotContain(missione.Fallimenti, CondizioneFallimento.Allarme,
                "nella fuga la caccia è il gioco: l'allarme non deve far fallire tutta la missione");
            for (var i = 0; i < 3; i++)
                CollectionAssert.Contains(missione.Obiettivi[i].Fallimenti, CondizioneFallimento.Allarme,
                    $"la tappa {i + 1} fallisce se la città è in allarme");
            for (var i = 3; i < missione.Obiettivi.Count; i++)
                CollectionAssert.DoesNotContain(missione.Obiettivi[i].Fallimenti, CondizioneFallimento.Allarme,
                    $"la tappa {i + 1} è la fuga: l'allarme è previsto");
        }

        [Test]
        public void MostraSullaBussola_SoloITipiConUnPosto()
        {
            Assert.IsTrue(new ObiettivoMissione { Tipo = TipoObiettivo.Raggiungi }.MostraSullaBussola);
            Assert.IsTrue(new ObiettivoMissione { Tipo = TipoObiettivo.Ascolta }.MostraSullaBussola);
            Assert.IsTrue(new ObiettivoMissione { Tipo = TipoObiettivo.Parla }.MostraSullaBussola);
            Assert.IsTrue(new ObiettivoMissione { Tipo = TipoObiettivo.Segui }.MostraSullaBussola);
            Assert.IsTrue(new ObiettivoMissione { Tipo = TipoObiettivo.Elimina }.MostraSullaBussola);
            Assert.IsTrue(new ObiettivoMissione { Tipo = TipoObiettivo.Ruba }.MostraSullaBussola);
            Assert.IsFalse(new ObiettivoMissione { Tipo = TipoObiettivo.Fuggi }.MostraSullaBussola,
                "una fuga senza luogo non ha un segno da indicare");
        }

        [Test]
        public void IlBando_DescrizioniInItalianoPerLObiettivo()
        {
            foreach (var obiettivo in IlBando().Obiettivi)
                Assert.IsNotEmpty(obiettivo.Descrizione, $"{obiettivo.Tipo} senza descrizione");
        }
    }
}
