using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Gli effetti del 9.5 senza scena: la nube che si gonfia e svanisce, la corda che oscilla e si tende, gli schizzi
    /// proporzionali alla velocità, la polvere sopra i due metri e il punto fra le due lame. Le costanti vengono da
    /// <see cref="ConfigEffetti"/>, come in gioco.
    /// </summary>
    public class EffettiTest
    {
        [Test]
        public void Particelle_FondoNeroOpaco_DiventaTrasparenzaSuBianco()
        {
            var pixel = new[] { new Color32(0, 0, 0, 255), new Color32(200, 200, 200, 255) };
            Assert.IsTrue(Editor.TrasparenzaParticelle.Converti(pixel));
            Assert.AreEqual(new Color32(255, 255, 255, 0), pixel[0]);
            Assert.AreEqual(new Color32(255, 255, 255, 200), pixel[1]);
        }

        [Test]
        public void Particelle_GiaTrasparenti_RestanoComeSono()
        {
            var pixel = new[] { new Color32(10, 20, 30, 0), new Color32(200, 200, 200, 255) };
            Assert.IsFalse(Editor.TrasparenzaParticelle.Converti(pixel));
            Assert.AreEqual(new Color32(10, 20, 30, 0), pixel[0]);
        }

        const float Tolleranza = 1e-3f;
        readonly List<Object> daDistruggere = new();
        ConfigEffetti config;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigEffetti>();
            daDistruggere.Add(config);
        }

        [TearDown]
        public void Pulisci()
        {
            foreach (var risorsa in daDistruggere)
                if (risorsa != null) Object.DestroyImmediate(risorsa);
            daDistruggere.Clear();
        }

        [Test]
        public void LaNube_SiGonfiaPoiRestaAlRaggioPieno()
        {
            const float durata = 4f;
            var inizio = CrescitaNube.Scala(0f, durata, config.CrescitaNube);
            var gonfia = CrescitaNube.Scala(config.CrescitaNube, durata, config.CrescitaNube);
            var tardi = CrescitaNube.Scala(durata, durata, config.CrescitaNube);

            Assert.That(inizio, Is.LessThan(0.3f), "appena nata la nube è piccola");
            Assert.AreEqual(1f, gonfia, Tolleranza, "in mezzo secondo arriva al raggio pieno");
            Assert.AreEqual(1f, tardi, Tolleranza, "poi non si sgonfia");
            var meta = CrescitaNube.Scala(config.CrescitaNube * 0.5f, durata, config.CrescitaNube);
            Assert.That(meta, Is.InRange(inizio, gonfia), "la crescita è continua");
        }

        [Test]
        public void LaNube_SvanisceNellUltimaParte()
        {
            const float durata = 4f;
            Assert.AreEqual(1f, CrescitaNube.Alfa(0f, durata, config.DissolvenzaNube), Tolleranza);
            Assert.AreEqual(1f, CrescitaNube.Alfa(durata * (1f - config.DissolvenzaNube) * 0.5f, durata,
                config.DissolvenzaNube), Tolleranza);
            var aMetà = CrescitaNube.Alfa(durata * (1f - config.DissolvenzaNube * 0.5f), durata, config.DissolvenzaNube);
            Assert.That(aMetà, Is.InRange(0.1f, 0.9f), "a metà dissolvenza è ancora visibile ma sbiadita");
            Assert.AreEqual(0f, CrescitaNube.Alfa(durata, durata, config.DissolvenzaNube), Tolleranza);
        }

        [Test]
        public void LaCorda_HaICapiEsattiEPendeSenzaTensione()
        {
            var punti = new Vector3[config.PuntiCorda];
            var mano = new Vector3(1f, 2f, 3f);
            var presa = new Vector3(1f, 2f, 8f);

            CordaOscillante.Riempi(punti, mano, presa, 0f, 0f, config.PanciaCorda,
                config.AmpiezzaOndaCorda, config.FrequenzaOndaCorda, config.SmorzamentoCorda);

            Assert.AreEqual(mano, punti[0], "il capo sulla mano è esatto");
            Assert.AreEqual(presa, punti[^1], "il capo sull'appiglio è esatto");
            var centro = punti[punti.Length / 2];
            Assert.That(centro.y, Is.LessThan(mano.y - config.PanciaCorda * 0.5f), "senza tensione la corda pende");
        }

        [Test]
        public void LaCorda_SiTendeE_LondaSiSmorza()
        {
            var punti = new Vector3[config.PuntiCorda];
            var mano = Vector3.zero;
            var presa = new Vector3(0f, 0f, 5f);

            CordaOscillante.Riempi(punti, mano, presa, 0f, 1f, config.PanciaCorda,
                config.AmpiezzaOndaCorda, config.FrequenzaOndaCorda, config.SmorzamentoCorda);
            Assert.AreEqual(0f, punti[punti.Length / 2].y, Tolleranza, "tesa, la corda è dritta");

            CordaOscillante.Riempi(punti, mano, presa, 0.25f, 0f, 0f, 1f, 1f, 0f);
            var subito = Mathf.Abs(punti[punti.Length / 2].x);
            CordaOscillante.Riempi(punti, mano, presa, 2.25f, 0f, 0f, 1f, 1f, 1f);
            var dopo = Mathf.Abs(punti[punti.Length / 2].x);
            Assert.That(subito, Is.GreaterThan(0.9f), "all'inizio l'onda è piena");
            Assert.That(dopo, Is.LessThan(subito * 0.2f), "l'onda si smorza nel tempo");
        }

        [Test]
        public void LaTensione_CalaConLaDistanza()
        {
            Assert.AreEqual(1f, CordaOscillante.Tensione(0f, 10f), Tolleranza);
            Assert.AreEqual(0f, CordaOscillante.Tensione(10f, 10f), Tolleranza);
            Assert.That(CordaOscillante.Tensione(5f, 10f), Is.InRange(0.4f, 0.6f));
        }

        [Test]
        public void GliSchizzi_CresconoConLaVelocita()
        {
            var piano = Schizzi.Particelle(0f, config);
            var pieno = Schizzi.Particelle(config.VelocitaSchizzoPiena * 2f, config);
            var mezzo = Schizzi.Particelle(config.VelocitaSchizzoPiena * 0.5f, config);

            Assert.AreEqual(config.ParticelleSchizzoMinimo, piano);
            Assert.AreEqual(config.ParticelleSchizzoMassimo, pieno, "oltre la velocità piena non cresce");
            Assert.That(mezzo, Is.InRange(piano, pieno));
            Assert.That(Schizzi.RaggioCerchio(config.VelocitaSchizzoPiena, config),
                Is.GreaterThan(Schizzi.RaggioCerchio(0f, config)));
        }

        [Test]
        public void LaPolvere_CominciaSopraIDueMetri()
        {
            Assert.IsFalse(PolvereCaduta.SopraSoglia(config.AltezzaMinimaPolvere - 0.1f, config));
            Assert.IsFalse(PolvereCaduta.SopraSoglia(config.AltezzaMinimaPolvere, config), "il bordo non conta");
            Assert.IsTrue(PolvereCaduta.SopraSoglia(config.AltezzaMinimaPolvere + 0.1f, config));
            Assert.AreEqual(0, PolvereCaduta.Particelle(1f, config));
            Assert.That(PolvereCaduta.Particelle(config.AltezzaPolverePiena, config),
                Is.GreaterThan(PolvereCaduta.Particelle(config.AltezzaMinimaPolvere + 0.5f, config)));
            Assert.AreEqual(config.ParticellePolvereCaduta, PolvereCaduta.Particelle(config.AltezzaPolverePiena * 2f, config));
        }

        [Test]
        public void LeScintille_NasconoTralLeDueLame()
        {
            var punto = PuntoParata.Tra(Vector3.zero, new Vector3(2f, 0f, 0f), config.AltezzaLame);
            Assert.AreEqual(1f, punto.x, Tolleranza);
            Assert.AreEqual(config.AltezzaLame, punto.y, Tolleranza);
        }

        [Test]
        public void IlVolumeDellaStatua_CampionaTutteELeQuattroScatole()
        {
            var pezzi = VolumeStatua.Pezzi(3.2f);
            Assert.AreEqual(4, pezzi.Length);
            var punti = new List<Vector3>();
            VolumeStatua.Campiona(new PosaStatua(Vector3.zero, Quaternion.identity), 3.2f, punti, 2);
            Assert.AreEqual(4 * 27, punti.Count, "3 passi per lato, estremi compresi");
            Assert.IsTrue(punti.Exists(p => Mathf.Abs(p.x - 3.2f * 0.24f) < 0.5f), "il braccio è a destra");
        }
    }
}
