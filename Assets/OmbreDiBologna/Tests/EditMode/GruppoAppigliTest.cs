using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class GruppoAppigliTest
    {
        GameObject oggetto;

        [TearDown]
        public void Pulisci()
        {
            if (oggetto == null) return;
            oggetto.GetComponent<GruppoAppigli>().Cancella();
            Object.DestroyImmediate(oggetto);
        }

        [Test]
        public void LePreseDelGruppoSiTrovanoNelMondoESparisconoQuandoSiCancella()
        {
            oggetto = new GameObject("Isolato");
            oggetto.transform.SetPositionAndRotation(new Vector3(500, 0, 500), Quaternion.Euler(0, 90, 0));
            var gruppo = oggetto.AddComponent<GruppoAppigli>();
            gruppo.Imposta(new List<AppiglioLocale> { new() { Posizione = new Vector3(0, 3, 2), Imbardata = 0f, Larghezza = 2f, Sommita = true } });
            gruppo.Registra();
            var vicini = new List<PresaAppiglio>();
            Appiglio.Vicini(new Vector3(502, 3, 500), 0.5f, vicini);
            Assert.AreEqual(1, vicini.Count, "la posizione locale (0, 3, 2) girata di 90 gradi è (2, 3, 0)");
            Assert.Less(Vector3.Distance(Vector3.right, vicini[0].Normale), 1e-4f);
            Assert.IsTrue(vicini[0].Sommita);
            gruppo.Cancella();
            Appiglio.Vicini(new Vector3(502, 3, 500), 0.5f, vicini);
            Assert.AreEqual(0, vicini.Count);
        }
    }
}
