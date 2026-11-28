using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class VariantiLuogoTest
    {
        GameObject luogo;

        [SetUp]
        public void Prepara()
        {
            luogo = new GameObject("Palazzo Bentivoglio");
            new GameObject(RicetteLuoghi.Palazzo).transform.SetParent(luogo.transform);
            new GameObject(RicetteLuoghi.Guasto).transform.SetParent(luogo.transform);
            new GameObject("Torre").transform.SetParent(luogo.transform);
            luogo.AddComponent<VariantiLuogo>().Imposta(new[]
            {
                new VariantiLuogo.Variante { Figlio = RicetteLuoghi.Palazzo, Periodo = new Periodo(DataStorica.Nessuna, new DataStorica(1507, 5, 5)) },
                new VariantiLuogo.Variante { Figlio = RicetteLuoghi.Guasto, Periodo = new Periodo(new DataStorica(1507, 5, 6), DataStorica.Nessuna) },
            });
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(luogo);

        bool Acceso(string figlio) => luogo.transform.Find(figlio).gameObject.activeSelf;

        [Test]
        public void Applica_AccendeSoloLaVarianteDellaData_IlRestoNonSiTocca()
        {
            var varianti = luogo.GetComponent<VariantiLuogo>();
            varianti.Applica(Missioni.Di(2).Data);
            Assert.IsTrue(Acceso(RicetteLuoghi.Palazzo));
            Assert.IsFalse(Acceso(RicetteLuoghi.Guasto));
            varianti.Applica(Missioni.Di(6).Data);
            Assert.IsFalse(Acceso(RicetteLuoghi.Palazzo));
            Assert.IsTrue(Acceso(RicetteLuoghi.Guasto));
            Assert.IsTrue(Acceso("Torre"), "la torre sopravvive: non è una variante");
        }

        [Test]
        public void Applica_FiglioMancante_Errore()
        {
            Object.DestroyImmediate(luogo.transform.Find(RicetteLuoghi.Guasto).gameObject);
            Assert.Throws<MissingReferenceException>(() => luogo.GetComponent<VariantiLuogo>().Applica(Missioni.Di(1).Data));
        }
    }
}
