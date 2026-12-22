using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I controlli sul profilo del corpo in posa di riposo (prompt 9.4, punto 4 del giro A3). I capi da codice si
    /// costruiscono su questo profilo: i loro test arrivano col giro che li rifà.
    /// </summary>
    public class ProfiloCorpoTest
    {
        static MisureFigura Misure => MisureFigura.DiProva();

        /// <summary>Profilo di prova: tronco e gambe, testa con capelli, braccia.</summary>
        public static ProfiloCorpo ProfiloDiProva(MisureFigura m)
        {
            var punti = new List<PuntoProfilo>();
            void Aggiungi(float x, float y, float z, InsiemeProfilo insieme) =>
                punti.Add(new PuntoProfilo(new Vector3(x, y, z), insieme));

            for (var y = 0.90f; y <= 1.48f; y += 0.02f)
            {
                var t = Mathf.InverseLerp(0.90f, 1.48f, y);
                var rx = Mathf.Lerp(m.LarghezzaBacino * 0.50f, m.LarghezzaSpalle * 0.50f, t);
                var rz = Mathf.Lerp(m.ProfonditaBacino * 0.50f, m.ProfonditaBacino * 0.60f, t);
                for (var i = 0; i < 24; i++)
                {
                    var a = i * Mathf.PI * 2f / 24f;
                    Aggiungi(Mathf.Sin(a) * rx, y, Mathf.Cos(a) * rz, InsiemeProfilo.TroncoGambe);
                }
            }
            for (var y = 0.02f; y <= 0.98f; y += 0.02f)
            for (var lato = -1; lato <= 1; lato += 2)
            for (var i = 0; i < 12; i++)
            {
                var a = i * Mathf.PI * 2f / 12f;
                Aggiungi(lato * 0.11f + Mathf.Sin(a) * 0.065f, y, 0.02f + Mathf.Cos(a) * 0.065f, InsiemeProfilo.TroncoGambe);
            }
            for (var y = 0.01f; y <= 0.08f; y += 0.02f)
            for (var lato = -1; lato <= 1; lato += 2)
            for (var i = 0; i < 8; i++)
            {
                var a = i * Mathf.PI * 2f / 8f;
                Aggiungi(lato * 0.11f + Mathf.Sin(a) * 0.05f, y, 0.06f + Mathf.Cos(a) * 0.11f, InsiemeProfilo.TroncoGambe);
            }
            for (var y = 1.44f; y <= 1.55f; y += 0.02f)
            for (var i = 0; i < 16; i++)
            {
                var a = i * Mathf.PI * 2f / 16f;
                Aggiungi(Mathf.Sin(a) * 0.06f, y, Mathf.Cos(a) * 0.06f, InsiemeProfilo.TroncoGambe);
                Aggiungi(Mathf.Sin(a) * 0.06f, y, Mathf.Cos(a) * 0.06f, InsiemeProfilo.Testa);
            }
            for (var i = 0; i <= 30; i++)
            {
                var lat = Mathf.Lerp(-80f, 80f, i / 30f) * Mathf.Deg2Rad;
                var raggio = Mathf.Cos(lat) * m.RaggioTesta * 1.08f;
                var y = m.TestaCentro.y + Mathf.Sin(lat) * m.RaggioTesta * 1.18f;
                for (var k = 0; k < 24; k++)
                {
                    var a = k * Mathf.PI * 2f / 24f;
                    Aggiungi(Mathf.Sin(a) * raggio, y, Mathf.Cos(a) * raggio, InsiemeProfilo.Testa);
                }
            }
            for (var y = 0.86f; y <= 1.44f; y += 0.02f)
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var cx = lato * (m.LarghezzaSpalle * 0.5f + 0.03f);
                for (var i = 0; i < 12; i++)
                {
                    var a = i * Mathf.PI * 2f / 12f;
                    Aggiungi(cx + Mathf.Sin(a) * 0.05f, y, 0.02f + Mathf.Cos(a) * 0.05f, InsiemeProfilo.Braccio);
                }
            }
            return ProfiloCorpo.DaVertici(punti);
        }

        [Test]
        public void Profilo_DistingueTroncoTestaEBraccio()
        {
            var m = Misure;
            var profilo = ProfiloDiProva(m);
            var tronco = profilo.Raggio(InsiemeProfilo.TroncoGambe, 1.20f, 0f);
            var braccio = profilo.Raggio(InsiemeProfilo.Braccio, 1.20f, Mathf.PI * 0.5f);
            var testa = profilo.Raggio(InsiemeProfilo.Testa, m.TestaCentro.y, 0f);
            Assert.That(tronco, Is.GreaterThan(0.08f), "tronco");
            Assert.That(braccio, Is.GreaterThan(0.03f), "braccio");
            Assert.That(testa, Is.GreaterThan(m.RaggioTesta), "testa con capelli");
            Assert.AreNotEqual(tronco, braccio, "gli insiemi devono essere separati");
            Assert.That(profilo.QuotaMassima(InsiemeProfilo.Testa), Is.GreaterThan(m.TestaCentro.y + m.RaggioTesta));
        }

        [Test]
        public void Profilo_FuoriDaiDatiNonInventaRaggi()
        {
            var profilo = ProfiloDiProva(Misure);
            Assert.That(profilo.Raggio(InsiemeProfilo.Testa, 0.30f, 0f), Is.EqualTo(0f), "testa sotto i piedi");
            Assert.That(profilo.Raggio(InsiemeProfilo.Braccio, 1.70f, 0f), Is.EqualTo(0f), "braccio sopra la testa");
            Assert.That(profilo.QuotaMinima(InsiemeProfilo.TroncoGambe), Is.LessThanOrEqualTo(0.02f));
        }

        [Test]
        public void Anello_StaFuoriDalProfiloDiAlmeno5Mm()
        {
            var profilo = ProfiloDiProva(Misure);
            const float spessore = 0.02f;
            for (var quota = 0.95f; quota <= 1.45f; quota += 0.05f)
            {
                var anello = profilo.Anello(InsiemeProfilo.TroncoGambe, quota, spessore, ProfiloCorpo.Lati);
                Assert.AreEqual(ProfiloCorpo.Lati, anello.Length);
                for (var i = 0; i < anello.Length; i++)
                {
                    var punto = anello[i];
                    // L'angolo è quello con cui l'anello è stato costruito: atan2 sul punto cambia la cella per un
                    // errore di virgola mobile sul settore e il confronto non sarebbe sulla stessa cella.
                    var angolo = i * Mathf.PI * 2f / anello.Length;
                    var raggio = Mathf.Sqrt(punto.x * punto.x + punto.z * punto.z);
                    var profiloRaggio = profilo.RaggioTutto(quota, angolo);
                    Assert.That(raggio - profiloRaggio, Is.GreaterThanOrEqualTo(0.005f),
                        $"quota {quota:0.00}: anello dentro il corpo ({raggio - profiloRaggio:0.0000})");
                    Assert.That(raggio - profiloRaggio, Is.LessThanOrEqualTo(spessore + 0.005f),
                        $"quota {quota:0.00}: anello troppo lontano ({raggio - profiloRaggio:0.0000})");
                }
            }
        }
    }
}
