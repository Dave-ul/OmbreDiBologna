using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il piano della missione 3 su una pianta finta: il corteo parte dalla porta, cammina lungo la strada e finisce in piazza,
    /// e accoglienza, folla, vicolo e Nerina stanno tutti dentro le mura, sui punti della strada.
    /// </summary>
    public class PianoMissioneIngressoTest
    {
        static PiantaStorica PiantaFinta()
        {
            return new PiantaStorica
            {
                Confine = new List<Vector2> { new(-60f, -60f), new(100f, -60f), new(100f, 60f), new(-60f, 60f) },
                Strade = new List<TracciatoPianta>
                {
                    new()
                    {
                        Nome = PianoMissioneIngresso.NomeStrada,
                        Punti = new List<Vector2>
                        {
                            new(80f, 2f), new(60f, 4f), new(40f, 2f), new(20f, 0f), new(10f, 0f),
                        },
                    },
                    new()
                    {
                        Nome = "Via del Vicolo",
                        Punti = new List<Vector2> { new(30f, -30f), new(30f, 30f) },
                    },
                },
                Piazze = new List<TracciatoPianta>
                {
                    new()
                    {
                        Nome = PianoMissioneIngresso.NomePiazza,
                        Punti = new List<Vector2> { new(-10f, -12f), new(12f, -12f), new(12f, 12f), new(-10f, 12f) },
                    },
                },
            };
        }

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);

        static IEnumerable<Vector3> Punti(PostiMissioneIngresso piano)
        {
            yield return piano.PartenzaLucio;
            yield return piano.FollaAllaPorta;
            yield return piano.Accoglienza;
            yield return piano.Vicolo;
            yield return piano.Nerina;
            foreach (var punto in piano.PercorsoCorteo) yield return punto;
            foreach (var punto in piano.PercorsoSassoferri) yield return punto;
        }

        [Test]
        public void IlPiano_StaTuttoDentroLeMura()
        {
            var pianta = PiantaFinta();
            var piano = PianoMissioneIngresso.Calcola(pianta);

            foreach (var punto in Punti(piano))
                Assert.IsTrue(Geometria2D.Contiene(pianta.Confine, InPianta(punto)), $"{punto} è fuori dalle mura");
        }

        [Test]
        public void IlCorteo_ParteDallaPortaEFinisceInPiazza()
        {
            var pianta = PiantaFinta();
            var piano = PianoMissioneIngresso.Calcola(pianta);
            var piazza = pianta.Piazze[0];

            Assert.That(piano.PercorsoCorteo.Length, Is.GreaterThan(2));
            Assert.Less(Vector2.Distance(InPianta(piano.PercorsoCorteo[0]), new Vector2(80f, 2f)), 1f,
                "il corteo entra dalla porta e comincia lì");
            Assert.IsTrue(Geometria2D.Contiene(piazza.Punti, InPianta(piano.PercorsoCorteo[^1])),
                "il corteo finisce dentro Piazza Maggiore");

            var centro = Geometria2D.Baricentro(piazza.Punti);
            var precedente = float.MaxValue;
            foreach (var punto in piano.PercorsoCorteo)
            {
                var distanza = Vector2.Distance(InPianta(punto), centro);
                Assert.LessOrEqual(distanza, precedente + 0.01f, "il cammino non torna indietro");
                precedente = distanza;
            }
        }

        [Test]
        public void PartenzaFollaEAccoglienza_StannoSullaStradaVicinoAllaPorta()
        {
            var piano = PianoMissioneIngresso.Calcola(PiantaFinta());

            Assert.That(Vector2.Distance(InPianta(piano.PartenzaLucio), new Vector2(80f, 2f)),
                Is.LessThan(PianoMissioneIngresso.DistanzaAccoglienza), "Lucio parte subito dentro la porta");
            Assert.That(Vector2.Distance(InPianta(piano.Accoglienza), new Vector2(80f, 2f)),
                Is.LessThan(PianoMissioneIngresso.DistanzaAccoglienza * 2f), "l'accoglienza è davanti alla porta");
            Assert.That(Vector2.Distance(InPianta(piano.FollaAllaPorta), InPianta(piano.Accoglienza)),
                Is.GreaterThan(1f), "la folla guarda di lato, non addosso a Sassoferri");
        }

        [Test]
        public void IlVicolo_EUnAltroDallaStrada_ConNerinaInFondo()
        {
            var piano = PianoMissioneIngresso.Calcola(PiantaFinta());

            Assert.That(piano.Vicolo.x, Is.EqualTo(30f).Within(0.5f), "la fuga imbocca il vicolo laterale");
            Assert.That(piano.Vicolo.z, Is.Not.EqualTo(0f).Within(0.5f));
            Assert.That(piano.Nerina.x, Is.EqualTo(30f).Within(0.5f));
            Assert.That(Vector2.Distance(InPianta(piano.Nerina), InPianta(piano.Vicolo)),
                Is.GreaterThan(5f), "Nerina aspetta più avanti nel vicolo");
        }

        [Test]
        public void SenzaStradaMaggiore_IlPianoNonSiFa()
        {
            var pianta = PiantaFinta();
            pianta.Strade.RemoveAt(0);

            Assert.Throws<InvalidOperationException>(() => PianoMissioneIngresso.Calcola(pianta));
        }
    }
}
