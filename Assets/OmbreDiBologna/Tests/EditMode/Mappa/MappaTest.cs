using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La mappa come pianta antica: la proiezione dal rettangolo di mondo alle uv della tela e la nebbia a griglia che le
    /// torri di osservazione scoprono, con il bordo sfumato e la ricostruzione da un salvataggio.
    /// </summary>
    public class MappaTest
    {
        const float Tolleranza = 1e-3f;
        static readonly Rect Citta = new(-400f, -400f, 800f, 800f);

        static PuntoInteresse Punto(string nome, float x, float y, TipoPunto tipo = TipoPunto.Torre) =>
            new() { Nome = nome, Tipo = tipo, Posizione = new Vector2(x, y) };

        [Test]
        public void Proiezione_GliAngoliDelMargineSonoZeroEUni()
        {
            var proiezione = new ProiezioneMappa(Citta, 20f);
            Assert.AreEqual(Citta.width + 40f, proiezione.Interno.width, Tolleranza);
            Assert.AreEqual(Citta.height + 40f, proiezione.Interno.height, Tolleranza);
            Assert.AreEqual(Vector2.zero, proiezione.InUv(proiezione.Interno.min));
            Assert.AreEqual(Vector2.one, proiezione.InUv(proiezione.Interno.max));
            Assert.AreEqual(new Vector2(0.5f, 0.5f), proiezione.InUv(Vector2.zero), "il centro della città è al centro della tela");
        }

        [Test]
        public void Proiezione_AndataERitorno_TornanoAlPunto()
        {
            var proiezione = new ProiezioneMappa(Citta, 12f);
            var punto = new Vector2(37f, -212f);
            var giro = proiezione.InMondo(proiezione.InUv(punto));
            Assert.AreEqual(punto.x, giro.x, Tolleranza);
            Assert.AreEqual(punto.y, giro.y, Tolleranza);
            var uv = proiezione.InUv(punto);
            Assert.IsTrue(uv.x > 0f && uv.x < 1f && uv.y > 0f && uv.y < 1f, "il punto sta dentro la tela");
        }

        [Test]
        public void Proiezione_RettangoloSbagliato_MargineNegativo_Errore()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ProiezioneMappa(new Rect(0f, 0f, 0f, 10f), 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ProiezioneMappa(new Rect(0f, 0f, 10f, -1f), 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ProiezioneMappa(Citta, -1f));
        }

        [Test]
        public void Nebbia_AllInizioCopreTutto()
        {
            var nebbia = new NebbiaMappa(new ProiezioneMappa(Citta, 0f), 40, 10f);
            foreach (var uv in new[] { Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.one, new Vector2(0.3f, 0.8f) })
                Assert.AreEqual(1f, nebbia.Copertura(uv), Tolleranza, $"uv {uv}");
        }

        [Test]
        public void Nebbia_RivelaAlCentroESfumaSulBordo()
        {
            var proiezione = new ProiezioneMappa(new Rect(-50f, -50f, 100f, 100f), 0f);
            var nebbia = new NebbiaMappa(proiezione, 50, 10f);
            nebbia.Rivela(Vector2.zero, 20f);
            Assert.AreEqual(0f, nebbia.Copertura(proiezione.InUv(Vector2.zero)), Tolleranza, "il centro è scoperto");
            var bordo = nebbia.Copertura(proiezione.InUv(new Vector2(15f, 0f)));
            Assert.Greater(bordo, 0.3f, "sul bordo la nebbia è a metà");
            Assert.Less(bordo, 0.7f);
            Assert.AreEqual(1f, nebbia.Copertura(proiezione.InUv(new Vector2(30f, 0f))), Tolleranza, "lontano resta coperto");
        }

        [Test]
        public void Nebbia_DueRivelazioniSiSommandoEResetRiportaLaNebbia()
        {
            var proiezione = new ProiezioneMappa(Citta, 0f);
            var nebbia = new NebbiaMappa(proiezione, 80, 5f);
            nebbia.Rivela(new Vector2(-200f, 0f), 40f);
            nebbia.Rivela(new Vector2(200f, 0f), 40f);
            Assert.AreEqual(0f, nebbia.Copertura(proiezione.InUv(new Vector2(-200f, 0f))), Tolleranza);
            Assert.AreEqual(0f, nebbia.Copertura(proiezione.InUv(new Vector2(200f, 0f))), Tolleranza);
            Assert.AreEqual(1f, nebbia.Copertura(proiezione.InUv(Vector2.zero)), Tolleranza, "in mezzo resta la nebbia");
            nebbia.Reset();
            Assert.AreEqual(1f, nebbia.Copertura(proiezione.InUv(new Vector2(-200f, 0f))), Tolleranza);
        }

        [Test]
        public void Nebbia_FuoriDallaTela_ValeLaCellaDelBordo()
        {
            var proiezione = new ProiezioneMappa(Citta, 0f);
            var nebbia = new NebbiaMappa(proiezione, 40, 5f);
            nebbia.Rivela(Vector2.zero, 100f);
            Assert.AreEqual(1f, nebbia.Copertura(new Vector2(1.4f, 0.5f)), Tolleranza);
            Assert.AreEqual(1f, nebbia.Copertura(new Vector2(-0.2f, 0.5f)), Tolleranza);
        }

        [Test]
        public void Nebbia_DaScoperte_RivelaSoloLeTorriOsservate()
        {
            var proiezione = new ProiezioneMappa(Citta, 0f);
            var punti = new[] { Punto("Asinelli", 0f, 0f), Punto("Azzoguidi", 300f, 0f) };
            var raggi = new Dictionary<string, float> { ["Asinelli"] = 60f, ["Azzoguidi"] = 60f };
            var scoperte = new ScoperteCitta();
            scoperte.Osserva(new CimaTorre { Nome = "Asinelli", Centro = Vector2.zero, Raggio = 60f }, punti);

            var nebbia = NebbiaMappa.DaScoperte(proiezione, 100, 5f, scoperte, punti, raggi);
            Assert.AreEqual(0f, nebbia.Copertura(proiezione.InUv(Vector2.zero)), Tolleranza, "la torre osservata scopre la sua zona");
            Assert.AreEqual(0f, nebbia.Copertura(proiezione.InUv(new Vector2(40f, 0f))), Tolleranza, "e il punto che ha visto");
            Assert.AreEqual(1f, nebbia.Copertura(proiezione.InUv(new Vector2(300f, 0f))), Tolleranza,
                "la torre mai osservata resta sotto la nebbia");
            Assert.AreEqual(1f, nebbia.Copertura(proiezione.InUv(new Vector2(-300f, 0f))), Tolleranza);
        }

        [Test]
        public void Nebbia_DaScoperte_SenzaTorriOsservate_RestaTuttaCoperta()
        {
            var proiezione = new ProiezioneMappa(Citta, 0f);
            var punti = new[] { Punto("Asinelli", 0f, 0f) };
            var raggi = new Dictionary<string, float> { ["Asinelli"] = 60f };
            var nebbia = NebbiaMappa.DaScoperte(proiezione, 20, 5f, new ScoperteCitta(), punti, raggi);
            Assert.AreEqual(1f, nebbia.Copertura(proiezione.InUv(Vector2.zero)), Tolleranza);
        }

        [Test]
        public void Nebbia_LatoSbagliato_Errore()
        {
            var proiezione = new ProiezioneMappa(Citta, 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => new NebbiaMappa(proiezione, 0, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NebbiaMappa(proiezione, 10, -1f));
        }
    }
}
