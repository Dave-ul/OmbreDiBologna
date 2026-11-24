using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace OmbreDiBologna.Tests
{
    public class PianoCittaTest
    {
        const float Tolleranza = 1e-3f;
        ConfigCitta config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigCitta>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void OttoIsolatiAttornoAllaPiazzaCentrata()
        {
            var pianta = new PianoCitta(config);
            Assert.AreEqual(8, pianta.Isolati.Count);
            Assert.AreEqual(0f, pianta.Piazza.Centro.magnitude, Tolleranza);
            Assert.AreEqual(config.LatoPiazza, pianta.Piazza.LatoX, Tolleranza);
            Assert.AreEqual(config.LatoPiazza, pianta.Piazza.LatoZ, Tolleranza);
        }

        [Test]
        public void IsolatiAgliAngoli_QuadratiDelLatoIsolato()
        {
            var angoli = new PianoCitta(config).Isolati.Where(i => Mathf.Abs(i.Centro.x) > 1f && Mathf.Abs(i.Centro.z) > 1f).ToList();
            Assert.AreEqual(4, angoli.Count);
            foreach (var isolato in angoli)
            {
                Assert.AreEqual(config.LatoIsolato, isolato.LatoX, Tolleranza);
                Assert.AreEqual(config.LatoIsolato, isolato.LatoZ, Tolleranza);
            }
        }

        [Test]
        public void TraIsolatiVicini_UnaStradaLarga()
        {
            var pianta = new PianoCitta(config);
            var nordEst = pianta.Isolati.Single(i => i.Centro.x > 1f && i.Centro.z > 1f);
            var nord = pianta.Isolati.Single(i => Mathf.Abs(i.Centro.x) < 1f && i.Centro.z > 1f);
            Assert.AreEqual(config.LarghezzaStrada, nordEst.MinX - nord.MaxX, Tolleranza);
            Assert.AreEqual(config.LarghezzaStrada, nord.MinZ - pianta.Piazza.MaxZ, Tolleranza);
        }

        [Test]
        public void Isolati_NonSiSovrappongonoEStannoNellaCitta()
        {
            var pianta = new PianoCitta(config);
            var tutti = pianta.Isolati.Append(pianta.Piazza).ToList();
            for (var i = 0; i < tutti.Count; i++)
            for (var j = i + 1; j < tutti.Count; j++)
                Assert.AreEqual(0f, tutti[i].AreaComune(tutti[j]), $"{tutti[i]} e {tutti[j]}");
            var lato = config.LatoIsolato * 2f + config.LatoPiazza + config.LarghezzaStrada * 4f;
            Assert.AreEqual(lato, pianta.Estensione.LatoX, Tolleranza);
            Assert.AreEqual(lato, pianta.Estensione.LatoZ, Tolleranza);
            foreach (var isolato in pianta.Isolati)
                Assert.AreEqual(isolato.LatoX * isolato.LatoZ, pianta.Estensione.AreaComune(isolato), Tolleranza);
        }
    }

    public class DisposizioneCittaTest
    {
        const float Tolleranza = 1e-3f;
        ConfigCitta config;
        PianoCitta pianta;
        List<Casa> case_;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigCitta>();
            pianta = new PianoCitta(config);
            case_ = DisposizioneCitta.Case(config, pianta);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        IEnumerable<IGrouping<(int, int), Casa>> Fronti() => case_.GroupBy(c => (c.Isolato, c.Fronte));

        [Test]
        public void OgniIsolato_HaQuattroFrontiDiCase()
        {
            for (var i = 0; i < pianta.Isolati.Count; i++)
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, case_.Where(c => c.Isolato == i).Select(c => c.Fronte).Distinct());
        }

        [Test]
        public void OgniCasa_StaNelSuoIsolato()
        {
            foreach (var casa in case_)
            {
                var impronta = casa.Impronta;
                var isolato = pianta.Isolati[casa.Isolato];
                Assert.AreEqual(impronta.LatoX * impronta.LatoZ, isolato.AreaComune(impronta), Tolleranza, casa.ToString());
            }
        }

        [Test]
        public void LeCase_NonSiSovrappongono()
        {
            foreach (var isolato in case_.GroupBy(c => c.Isolato))
            {
                var lista = isolato.ToList();
                for (var i = 0; i < lista.Count; i++)
                for (var j = i + 1; j < lista.Count; j++)
                    Assert.AreEqual(0f, lista[i].Impronta.AreaComune(lista[j].Impronta), Tolleranza, $"{lista[i]} e {lista[j]}");
            }
        }

        [Test]
        public void OgniFacciata_StaSulBordoEGuardaLaStrada()
        {
            foreach (var casa in case_)
            {
                var isolato = pianta.Isolati[casa.Isolato];
                Assert.IsTrue(isolato.Contiene(casa.Origine, Tolleranza), casa.ToString());
                Assert.IsFalse(isolato.Contiene(casa.Origine + casa.Avanti * 0.1f, 0f), $"{casa} guarda dentro l'isolato");
                Assert.AreEqual(1f, casa.Avanti.magnitude, Tolleranza);
                Assert.AreEqual(0f, casa.Avanti.y, Tolleranza);
            }
        }

        [Test]
        public void IFrontiNordESud_CopronoTuttoIlLatoDellIsolato()
        {
            foreach (var fronte in Fronti().Where(f => f.Key.Item2 % 2 == 0))
            {
                var isolato = pianta.Isolati[fronte.Key.Item1];
                Assert.AreEqual(isolato.LatoX, fronte.Sum(c => c.Larghezza), Tolleranza);
            }
        }

        [Test]
        public void IFrontiEstEOvest_StannoTraLeCaseDiNordESud()
        {
            foreach (var fronte in Fronti().Where(f => f.Key.Item2 % 2 == 1))
            {
                var isolato = pianta.Isolati[fronte.Key.Item1];
                Assert.AreEqual(isolato.LatoZ - config.ProfonditaCase * 2f, fronte.Sum(c => c.Larghezza), Tolleranza);
            }
        }

        [Test]
        public void LotteEPiani_NeiLimitiDellaConfigurazione()
        {
            foreach (var casa in case_)
            {
                Assert.That(casa.Larghezza, Is.InRange(config.LarghezzaLottoMinima - Tolleranza, config.LarghezzaLottoMassima + Tolleranza));
                Assert.That(casa.Piani, Is.InRange(config.PianiMinimi, config.PianiMassimi));
                Assert.AreEqual(Piani.AltezzaFacciata(casa.Piani, config.AltezzaPortico, config.AltezzaPiano), casa.AltezzaFacciata, Tolleranza);
                Assert.AreEqual(config.ProfonditaCase, casa.Profondita, Tolleranza);
                Assert.That(casa.Tinta, Is.InRange(0, config.Tinte.Length - 1));
            }
        }

        [Test]
        public void CaseVicine_HannoTinteDiverseEPianiVicini()
        {
            foreach (var fronte in Fronti())
            {
                var lista = fronte.OrderBy(c => c.Indice).ToList();
                for (var i = 1; i < lista.Count; i++)
                {
                    Assert.AreNotEqual(lista[i - 1].Tinta, lista[i].Tinta, lista[i].ToString());
                    Assert.LessOrEqual(Math.Abs(lista[i].Piani - lista[i - 1].Piani), config.SaltoPianiMassimo, lista[i].ToString());
                }
            }
        }

        [Test]
        public void OgniFronte_HaUnaPrimaEUnUltimaCasa()
        {
            foreach (var fronte in Fronti())
            {
                var lista = fronte.OrderBy(c => c.Indice).ToList();
                Assert.IsTrue(lista[0].PrimaDelFronte);
                Assert.IsTrue(lista[^1].UltimaDelFronte);
                Assert.AreEqual(1, lista.Count(c => c.PrimaDelFronte));
                Assert.AreEqual(1, lista.Count(c => c.UltimaDelFronte));
            }
        }

        [Test]
        public void CaseLungoIlFronte_UnaDopoLAltraSenzaBuchi()
        {
            foreach (var fronte in Fronti())
            {
                var lista = fronte.OrderBy(c => c.Indice).ToList();
                for (var i = 1; i < lista.Count; i++)
                {
                    var distanza = Vector3.Distance(lista[i - 1].Origine, lista[i].Origine);
                    Assert.AreEqual((lista[i - 1].Larghezza + lista[i].Larghezza) * 0.5f, distanza, Tolleranza, lista[i].ToString());
                }
            }
        }

        [Test]
        public void Altane_SoloSuCaseLargheESenzaComignolo()
        {
            var conAltana = case_.Where(c => c.HaAltana).ToList();
            Assert.IsNotEmpty(conAltana, "con i valori predefiniti qualche altana c'è");
            foreach (var casa in conAltana)
            {
                Assert.GreaterOrEqual(casa.Larghezza, config.LatoAltana + config.MargineAltana * 2f - Tolleranza);
                Assert.IsFalse(casa.HaComignolo);
            }
        }

        [Test]
        public void Comignoli_SulTettoDentroIFianchi()
        {
            var conComignolo = case_.Where(c => c.HaComignolo).ToList();
            Assert.IsNotEmpty(conComignolo);
            foreach (var casa in conComignolo)
            {
                var mezzo = (casa.Larghezza - config.LatoComignolo) * 0.5f;
                Assert.That(casa.Comignolo.x, Is.InRange(-mezzo, mezzo), casa.ToString());
                Assert.That(casa.Comignolo.y, Is.InRange(-casa.Profondita + config.LatoComignolo, -config.LatoComignolo), casa.ToString());
            }
        }

        [Test]
        public void StessoSeme_StessaCitta_SemeDiverso_CittaDiversa()
        {
            string Impronta(List<Casa> lista) => string.Join(";", lista.Select(c => $"{c.Larghezza}/{c.Piani}/{c.Tinta}/{c.HaAltana}"));
            var stessa = DisposizioneCitta.Case(config, pianta);
            Assert.AreEqual(Impronta(case_), Impronta(stessa));
            config.Seme += 1;
            Assert.AreNotEqual(Impronta(case_), Impronta(DisposizioneCitta.Case(config, pianta)));
        }

        [Test]
        public void IsolatiDiversi_DisposizioniDiverse()
        {
            var primo = case_.Where(c => c.Isolato == 0).Select(c => c.Larghezza).ToList();
            var ultimo = case_.Where(c => c.Isolato == pianta.Isolati.Count - 1).Select(c => c.Larghezza).ToList();
            CollectionAssert.AreNotEqual(primo, ultimo);
        }

        [Test]
        public void Valida_ConfigurazionePredefinita_Va()
        {
            Assert.DoesNotThrow(() => DisposizioneCitta.Valida(config));
        }

        [Test]
        public void Valida_ValoriIncoerenti_Errore()
        {
            void Errore(Action<ConfigCitta> guasta)
            {
                var guasta_ = Object.Instantiate(config);
                guasta(guasta_);
                Assert.Throws<ArgumentException>(() => DisposizioneCitta.Valida(guasta_));
                Object.DestroyImmediate(guasta_);
            }

            Errore(c => c.LatoIsolato = 44.3f);
            Errore(c => c.LatoIsolato = c.ProfonditaCase * 2f + c.LarghezzaLottoMinima - c.Modulo);
            Errore(c => c.ProfonditaPortico = c.ProfonditaCase);
            Errore(c => c.PianiMinimi = c.PianiMassimi + 1);
            Errore(c => c.LarghezzaLottoMinima = c.LarghezzaLottoMassima + 1f);
            Errore(c => c.Tinte = new[] { Color.red });
            Errore(c => c.AltezzaPortico = c.PassoArchi * 0.3f);
        }
    }
}
