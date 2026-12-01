using System;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La lettura della scena per <see cref="StatoMondoMissione"/>: chi vede Lucio, quante guardie lo inseguono, quanto è lontana
    /// la più vicina di quelle che lo cercano. Sono le parti pure del <see cref="GestoreMissione"/>.
    /// </summary>
    public class LetturaMissioneTest
    {
        const float Tolleranza = 1e-3f;

        [Test]
        public void Visto_SoloDallaSogliaInSu()
        {
            const float soglia = 0.25f;
            Assert.IsFalse(LetturaMissione.Visto(Array.Empty<float>(), soglia), "senza guardie non lo vede nessuno");
            Assert.IsFalse(LetturaMissione.Visto(new[] { 0f, 0.24f, 0f }, soglia), "un'ombra al bordo del cono non basta");
            Assert.IsTrue(LetturaMissione.Visto(new[] { 0f, 0.25f, 0f }, soglia), "alla soglia del testimone sì");
            Assert.IsTrue(LetturaMissione.Visto(new[] { 0.9f }, soglia));
        }

        [Test]
        public void Visto_ChiENascostoNonSiVedeMai()
        {
            // I nascondigli mettono la visibilità a zero: nessuna soglia lo fa vedere.
            Assert.IsFalse(LetturaMissione.Visto(new[] { 0f, 0f }, 0.05f));
            Assert.IsFalse(LetturaMissione.Visto(new[] { 0f, 0f }, 0.5f));
        }

        [Test]
        public void Inseguono_SoloQuelleInCaccia()
        {
            Assert.AreEqual(0, LetturaMissione.Inseguono(Array.Empty<StatoGuardia>()));
            Assert.AreEqual(2, LetturaMissione.Inseguono(new[]
            {
                StatoGuardia.InCaccia, StatoGuardia.Ricerca, StatoGuardia.InCaccia, StatoGuardia.Tranquilla,
            }));
            Assert.AreEqual(0, LetturaMissione.Inseguono(new[] { StatoGuardia.Ricerca, StatoGuardia.InAllerta }));
        }

        [Test]
        public void DistanzaDaiCercatori_LaPiuVicinaInPianta()
        {
            var lucio = new Vector3(3f, 10f, 4f);
            Assert.IsTrue(float.IsPositiveInfinity(LetturaMissione.DistanzaDaiCercatori(lucio, Array.Empty<Vector3>())),
                "senza nessuno che lo cerca la distanza non conta");
            var distanza = LetturaMissione.DistanzaDaiCercatori(lucio, new[]
            {
                new Vector3(3f, 0f, 14f),
                new Vector3(6f, 99f, 4f),
            });
            Assert.AreEqual(3f, distanza, Tolleranza, "la quota non conta: si misura in pianta");
        }

        [Test]
        public void DistanzaInseguitoriDalPapa_SiMisuraDalPapaNonDaLucio()
        {
            // La missione 3 la riempie così: la stessa distanza dei cercatori, ma dal papa in movimento.
            var papa = new Vector3(40f, 0f, -10f);
            var cercatori = new[] { new Vector3(55f, 0f, -10f), new Vector3(40f, 3f, 2f) };
            Assert.AreEqual(12f, LetturaMissione.DistanzaDaiCercatori(papa, cercatori), Tolleranza);
            Assert.IsTrue(float.IsPositiveInfinity(LetturaMissione.DistanzaDaiCercatori(papa, Array.Empty<Vector3>())),
                "senza nessuno che insegue il corteo non è disturbato");
        }

        [Test]
        public void DistanzaDaiCercatori_ChiEAddossoZero()
        {
            var posizione = new Vector3(2f, 0f, 2f);
            Assert.AreEqual(0f, LetturaMissione.DistanzaDaiCercatori(posizione, new[] { posizione }), Tolleranza);
        }
    }
}
