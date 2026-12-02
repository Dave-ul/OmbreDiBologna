using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il piano della missione 4 sui dati veri delle Due Torri: il cortile dietro San Petronio, Nerina dal lato lontano
    /// dalla Garisenda, la scala interna che sale fino alla cima (97,2 m) e i tetti vicini per il rampino.
    /// </summary>
    public class PianoMissioneAsinelliTest
    {
        readonly List<Object> creati = new();

        [TearDown]
        public void Pulisci()
        {
            foreach (var creato in creati)
                if (creato != null)
                    Object.DestroyImmediate(creato);
            creati.Clear();
        }

        ConfigCitta ConfigCitta()
        {
            var config = ScriptableObject.CreateInstance<ConfigCitta>();
            creati.Add(config);
            return config;
        }

        ConfigLuoghi ConfigLuoghi()
        {
            var config = ScriptableObject.CreateInstance<ConfigLuoghi>();
            creati.Add(config);
            return config;
        }

        static ImprontaLuogo SanPetronio() => new(new Vector2(0f, -60f), 0f, 66f, 135f);

        /// <summary>Asinelli con il lato dei dati (8,15 m) e la cima a 97,2 m; Garisenda 19 m a nord.</summary>
        static ImprontaLuogo Asinelli() => new(new Vector2(100f, 0f), 201f, 8.15f, 8.15f);

        static ImprontaLuogo Garisenda() => new(new Vector2(101f, 19f), 91f, 8.9f, 7.4f);

        const float CimaAsinelli = 97.2f;

        /// <summary>Tre case attorno alle Due Torri, basse abbastanza perché il rampino le prenda.</summary>
        static CittaStorica CittaFinta()
        {
            return new CittaStorica
            {
                Isolati = new List<IsolatoCostruito>
                {
                    new()
                    {
                        Case = new List<Casa>
                        {
                            Casa(new Vector3(88f, 0f, 8f), new Vector3(0f, 0f, 1f), 12f, 6f, 12f),
                            Casa(new Vector3(112f, 0f, 5f), new Vector3(0f, 0f, -1f), 18f, 7f, 10f),
                            Casa(new Vector3(100f, 0f, -11f), new Vector3(0f, 0f, 1f), 15f, 8f, 12f),
                        },
                    },
                },
            };
        }

        static Casa Casa(Vector3 origine, Vector3 avanti, float altezza, float larghezza, float profondita) => new()
        {
            Origine = origine,
            Avanti = avanti,
            AltezzaFacciata = altezza,
            Larghezza = larghezza,
            Profondita = profondita,
            Piani = 3,
        };

        PostiMissioneAsinelli Piano()
        {
            return PianoMissioneAsinelli.Calcola(SanPetronio(), Asinelli(), CimaAsinelli, Garisenda(), CittaFinta(),
                ConfigLuoghi(), ConfigCitta());
        }

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);

        [Test]
        public void Cima_StaSullAltezzaDellaTorre()
        {
            var piano = Piano();

            Assert.That(piano.BaseAsinelli.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(piano.CimaGherardo.y, Is.EqualTo(CimaAsinelli).Within(0.01f));
            Assert.That(piano.ScalaInterna[0].y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(piano.ScalaInterna[^1].y, Is.EqualTo(CimaAsinelli).Within(0.01f));
        }

        [Test]
        public void ScalaInterna_DentroLaTorreESaleSenzaScendere()
        {
            var piano = Piano();
            var base_ = InPianta(piano.BaseAsinelli);
            var raggio = Asinelli().Larghezza * 0.5f + 0.01f;
            var precedente = float.NegativeInfinity;

            foreach (var gradino in piano.ScalaInterna)
            {
                Assert.That(Vector2.Distance(InPianta(gradino), base_), Is.LessThanOrEqualTo(raggio),
                    "ogni gradino sta dentro il lato dell'Asinelli");
                Assert.That(gradino.y, Is.GreaterThanOrEqualTo(precedente - 1e-3f), "la scala non scende mai");
                precedente = gradino.y;
            }
        }

        [Test]
        public void Garisenda_EANordENerinaDallaParteOpposta()
        {
            var asinelli = Asinelli();
            var garisenda = Garisenda();
            var distanza = Vector2.Distance(asinelli.Centro, garisenda.Centro);
            Assert.That(distanza, Is.EqualTo(19f).Within(0.2f), "la Garisenda sta 19 m a nord, come in storia-1506.md");

            var piano = Piano();
            Assert.That(piano.Nerina.z, Is.LessThan(piano.BaseAsinelli.z),
                "Nerina sta dal lato lontano dalla Garisenda");
            var fuoriRocchetta = asinelli.Larghezza * 0.5f + ConfigLuoghi().ProfonditaRocchetta;
            Assert.That(Vector2.Distance(InPianta(piano.Nerina), InPianta(piano.BaseAsinelli)),
                Is.GreaterThanOrEqualTo(fuoriRocchetta), "Nerina sta fuori dalla rocchetta");
        }

        [Test]
        public void Base_UsaIlLatoDeiDati()
        {
            var piano = Piano();
            var base_ = InPianta(piano.BaseAsinelli);
            var lato = Asinelli().Larghezza;
            var rocchetta = ConfigLuoghi().ProfonditaRocchetta;

            Assert.That(Vector2.Distance(InPianta(piano.ScalaInterna[0]), base_),
                Is.EqualTo(lato * 0.5f - 0.8f).Within(0.02f), "la scala gira dentro il lato");
            Assert.That(Vector2.Distance(InPianta(piano.Rocchetta), base_),
                Is.EqualTo(lato * 0.5f + rocchetta * 0.5f).Within(0.02f));
            Assert.That(Vector2.Distance(InPianta(piano.Nerina), base_),
                Is.EqualTo(lato * 0.5f + rocchetta + PianoMissioneAsinelli.DistanzaNerinaDallaRocchetta).Within(0.02f));
        }

        [Test]
        public void Michelangelo_ElCortile_StannoDietroSanPetronio()
        {
            var sanPetronio = SanPetronio();
            var piano = Piano();

            foreach (var punto in new[] { piano.PartenzaLucio, piano.Michelangelo })
            {
                var relativo = InPianta(punto) - sanPetronio.Centro;
                Assert.That(Vector2.Dot(relativo, sanPetronio.Avanti), Is.LessThan(-sanPetronio.Profondita * 0.5f),
                    "il cortile della bottega sta dietro la chiesa");
            }
            Assert.That(Vector3.Distance(piano.PartenzaLucio, piano.Michelangelo), Is.LessThanOrEqualTo(8f),
                "Michelangelo si vede e si ascolta dal cortile");
        }

        [Test]
        public void TettiVicini_SonoViciniEInAltezza()
        {
            var piano = Piano();
            var base_ = InPianta(piano.BaseAsinelli);

            Assert.That(piano.TettiVicini.Length, Is.GreaterThan(0));
            foreach (var tetto in piano.TettiVicini)
            {
                Assert.That(Vector2.Distance(InPianta(tetto), base_),
                    Is.LessThanOrEqualTo(PianoMissioneAsinelli.DistanzaMassimaTetti));
                Assert.That(tetto.y, Is.GreaterThanOrEqualTo(PianoMissioneAsinelli.AltezzaMinimaTetto));
                Assert.That(tetto.y, Is.LessThan(piano.CimaGherardo.y));
            }
        }

        [Test]
        public void PuntoDiFuga_VicinoANerina()
        {
            var piano = Piano();

            Assert.That(Vector3.Distance(piano.PuntoDiFuga, piano.Nerina),
                Is.LessThanOrEqualTo(PianoMissioneAsinelli.DistanzaFugaDaNerina + 0.01f),
                "la fuga finisce dove aspetta Nerina");
        }

        [Test]
        public void SenzaAsinelli_IlPianoNonSiFa()
        {
            var configLuoghi = ConfigLuoghi();
            var configCitta = ConfigCitta();

            Assert.Throws<ArgumentNullException>(() =>
                PianoMissioneAsinelli.Calcola(SanPetronio(), null, CimaAsinelli, Garisenda(), CittaFinta(),
                    configLuoghi, configCitta));
        }
    }
}
