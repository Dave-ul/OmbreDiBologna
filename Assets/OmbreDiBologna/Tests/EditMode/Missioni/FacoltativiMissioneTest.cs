using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I facoltativi sono tappe che contano solo mentre un obiettivo principale preciso è attivo: si prendono in
    /// qualsiasi ordine, non fanno mai fallire la missione e chi non si prende resta perso.
    /// </summary>
    public class FacoltativiMissioneTest
    {
        readonly List<Object> daDistruggere = new();

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null)
                    Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        static ObiettivoMissione Obiettivo(string id = "luogo") => new()
        {
            Tipo = TipoObiettivo.Raggiungi,
            Descrizione = "Raggiungi il luogo",
            IdBersaglio = id,
            Raggio = 3f,
        };

        static ObiettivoMissione Facoltativo(string id, int da, int a) => new()
        {
            Id = id,
            Tipo = TipoObiettivo.Ruba,
            Descrizione = $"Prendi {id}",
            IdBersaglio = id,
            DaObiettivo = da,
            AObiettivo = a,
        };

        Missione ConFacoltativi(params ObiettivoMissione[] facoltativi)
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            daDistruggere.Add(missione);
            missione.Id = "prova";
            missione.Titolo = "Prova";
            missione.Obiettivi.Add(Obiettivo("primo"));
            missione.Obiettivi.Add(Obiettivo("secondo"));
            missione.Obiettivi.Add(Obiettivo("terzo"));
            foreach (var facoltativo in facoltativi) missione.Facoltativi.Add(facoltativo);
            return missione;
        }

        static StatoMondoMissione Furto(string id) => new()
        {
            PosizioneLucio = Vector3.zero,
            OggettoRubato = id,
        };

        [Test]
        public void Attivo_SoloDentroLIntervallo()
        {
            var facoltativo = Facoltativo("carte", 1, 2);

            Assert.IsFalse(FacoltativiMissione.Attivo(facoltativo, 0), "prima dell'intervallo non è attivo");
            Assert.IsTrue(FacoltativiMissione.Attivo(facoltativo, 1), "il primo indice dell'intervallo vale");
            Assert.IsTrue(FacoltativiMissione.Attivo(facoltativo, 2), "l'ultimo indice dell'intervallo vale");
            Assert.IsFalse(FacoltativiMissione.Attivo(facoltativo, 3), "dopo l'intervallo non è attivo");
        }

        [Test]
        public void FuoriDallIntervallo_NonConta()
        {
            var missione = ConFacoltativi(Facoltativo("carte", 1, 1));
            var facoltativi = new FacoltativiMissione(missione);

            facoltativi.Aggiorna(0, Furto("carte"));

            Assert.IsFalse(facoltativi.Fatto("carte"), "preso prima del suo obiettivo non vale");
            Assert.IsEmpty(facoltativi.Compiuti);
        }

        [Test]
        public void DentroLIntervallo_Conta()
        {
            var missione = ConFacoltativi(Facoltativo("carte", 1, 1));
            var facoltativi = new FacoltativiMissione(missione);

            facoltativi.Aggiorna(1, Furto("carte"));

            Assert.IsTrue(facoltativi.Fatto("carte"));
        }

        [Test]
        public void IDiversi_SiPrendonoInQualsiasiOrdine()
        {
            var missione = ConFacoltativi(
                Facoltativo("cappella", 1, 1), Facoltativo("serva", 1, 1), Facoltativo("carte", 1, 1));
            var facoltativi = new FacoltativiMissione(missione);
            var completati = new List<string>();
            facoltativi.Completato += completati.Add;

            facoltativi.Aggiorna(1, Furto("carte"));
            facoltativi.Aggiorna(1, Furto("cappella"));
            facoltativi.Aggiorna(1, Furto("serva"));

            CollectionAssert.AreEquivalent(new[] { "carte", "cappella", "serva" }, facoltativi.Compiuti);
            CollectionAssert.AreEquivalent(new[] { "carte", "cappella", "serva" }, completati);
        }

        [Test]
        public void LoStessoFacoltativo_NonSiSegnaDueVolte()
        {
            var missione = ConFacoltativi(Facoltativo("carte", 1, 1));
            var facoltativi = new FacoltativiMissione(missione);
            var eventi = 0;
            facoltativi.Completato += _ => eventi++;

            facoltativi.Aggiorna(1, Furto("carte"));
            facoltativi.Aggiorna(1, Furto("carte"));

            Assert.AreEqual(1, eventi);
            Assert.AreEqual(1, facoltativi.Compiuti.Count);
        }

        [Test]
        public void Riprendi_TieneSoloIFacoltativiDellaMissione()
        {
            var missione = ConFacoltativi(Facoltativo("carte", 1, 1), Facoltativo("serva", 1, 1));
            var facoltativi = new FacoltativiMissione(missione);

            facoltativi.Riprendi(new[] { "carte", "inventato", " ", "carte" });

            CollectionAssert.AreEqual(new[] { "carte" }, facoltativi.Compiuti,
                "un salvataggio vecchio non introduce tappe che non esistono");
        }

        [Test]
        public void UnFacoltativoNonFatto_RestaPerso()
        {
            var missione = ConFacoltativi(Facoltativo("carte", 1, 1), Facoltativo("serva", 1, 1));
            var facoltativi = new FacoltativiMissione(missione);
            facoltativi.Aggiorna(1, Furto("carte"));

            // Il crollo porta l'obiettivo dopo: quello che non si è preso non si può più prendere.
            facoltativi.Aggiorna(2, Furto("serva"));

            Assert.IsTrue(facoltativi.Fatto("carte"));
            Assert.IsFalse(facoltativi.Fatto("serva"));
            Assert.AreEqual(1, facoltativi.Compiuti.Count);
        }
    }
}
