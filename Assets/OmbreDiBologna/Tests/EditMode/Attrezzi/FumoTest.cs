using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>La nube di fumo: volume, scadenza, chi guarda dentro e i raggi che la attraversano; e l'accecamento che resta.</summary>
    public class FumoTest
    {
        const float Nata = 10f;
        const float Durata = 8f;
        ConfigAttrezzi config;
        NubeFumo nube;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigAttrezzi>();
            nube = new NubeFumo { Centro = Vector3.zero, Raggio = 4f, Nata = Nata, Durata = Durata };
            NubiFumo.Svuota();
        }

        [TearDown]
        public void Pulisci()
        {
            NubiFumo.Svuota();
            UnityEngine.Object.DestroyImmediate(config);
        }

        [Test]
        public void Nube_AttivaSoloNellaSuaVita()
        {
            Assert.IsFalse(nube.Attiva(Nata - 0.1f), "prima non c'è");
            Assert.IsTrue(nube.Attiva(Nata), "nasce al suo istante");
            Assert.IsTrue(nube.Attiva(Nata + Durata - 0.1f));
            Assert.IsFalse(nube.Attiva(Nata + Durata), "scaduta alla fine della durata");
        }

        [Test]
        public void Nube_ContieneDentroEBordo()
        {
            Assert.IsTrue(nube.Contiene(Vector3.zero, Nata + 1f));
            Assert.IsTrue(nube.Contiene(new Vector3(4f, 0f, 0f), Nata + 1f), "sul bordo conta dentro");
            Assert.IsFalse(nube.Contiene(new Vector3(4.01f, 0f, 0f), Nata + 1f));
            Assert.IsFalse(nube.Contiene(Vector3.zero, Nata + Durata), "scaduta non contiene più");
        }

        [Test]
        public void Nube_TagliaUnSegmentoCheLaAttraversa()
        {
            Assert.IsTrue(nube.Taglia(new Vector3(-10f, 0f, 0f), new Vector3(10f, 0f, 0f), Nata + 1f),
                "i capi stanno fuori ma il segmento passa dentro");
        }

        [Test]
        public void Nube_IlSegmentoTangenteLaTaglia()
        {
            Assert.IsTrue(nube.Taglia(new Vector3(-10f, 4f, 0f), new Vector3(10f, 4f, 0f), Nata + 1f));
            Assert.IsFalse(nube.Taglia(new Vector3(-10f, 4.01f, 0f), new Vector3(10f, 4.01f, 0f), Nata + 1f));
        }

        [Test]
        public void Nube_IlSegmentoFuoriONonAncoraNataNonLaTaglia()
        {
            Assert.IsFalse(nube.Taglia(new Vector3(-10f, 8f, 0f), new Vector3(10f, 8f, 0f), Nata + 1f));
            Assert.IsFalse(nube.Taglia(new Vector3(-10f, 0f, 0f), new Vector3(10f, 0f, 0f), Nata - 1f), "prima di nascere");
        }

        [Test]
        public void Nube_UnPuntoFermoDentroTagliaUnPuntoFermoFuoriNo()
        {
            Assert.IsTrue(nube.Taglia(Vector3.zero, Vector3.zero, Nata + 1f));
            Assert.IsFalse(nube.Taglia(new Vector3(9f, 0f, 0f), new Vector3(9f, 0f, 0f), Nata + 1f));
        }

        [Test]
        public void Registro_AccecaChiStaDentro()
        {
            NubiFumo.Aggiungi(nube);
            Assert.IsTrue(NubiFumo.AccecaChiGuarda(new Vector3(0f, 1f, 0f), Nata + 1f), "occhi nella nube");
            Assert.IsFalse(NubiFumo.AccecaChiGuarda(new Vector3(9f, 1f, 0f), Nata + 1f));
            Assert.IsFalse(NubiFumo.AccecaChiGuarda(Vector3.zero, Nata + Durata), "nube scaduta");
        }

        [Test]
        public void Registro_CopreIlSegmentoAncheSeGliOcchiSonoFuori()
        {
            NubiFumo.Aggiungi(nube);
            Assert.IsTrue(NubiFumo.CopreSegmento(new Vector3(-10f, 0f, 0f), new Vector3(10f, 0f, 0f), Nata + 1f));
            Assert.IsFalse(NubiFumo.CopreSegmento(new Vector3(-10f, 8f, 0f), new Vector3(10f, 8f, 0f), Nata + 1f));
            Assert.IsFalse(NubiFumo.CopreSegmento(new Vector3(-10f, 0f, 0f), new Vector3(10f, 0f, 0f), Nata + Durata));
        }

        [Test]
        public void Registro_PulisciToglieSoloLeScadute()
        {
            NubiFumo.Aggiungi(nube);
            NubiFumo.Aggiungi(new NubeFumo { Centro = new Vector3(20f, 0f, 0f), Raggio = 4f, Nata = Nata, Durata = 1f });
            NubiFumo.Pulisci(Nata + 0.5f);
            Assert.AreEqual(2, NubiFumo.Nubi.Count, "tutte e due ancora attive");
            NubiFumo.Pulisci(Nata + 1f);
            Assert.AreEqual(1, NubiFumo.Nubi.Count, "la corta è scaduta, la lunga resta");
            NubiFumo.Pulisci(Nata + Durata);
            Assert.AreEqual(0, NubiFumo.Nubi.Count);
        }

        [Test]
        public void Accecamento_DuraFincheStaDentroEPoiIlResiduo()
        {
            var stato = new StatoAccecamento();
            Assert.IsFalse(stato.Accecata(0f), "all'inizio ci vede");
            stato.Aggiorna(true, 10f, config);
            Assert.IsTrue(stato.Accecata(10f));
            var residuo = config.Nube.AccecamentoResiduo;
            Assert.IsTrue(stato.Accecata(10f + residuo - 0.01f), "uscito, il residuo lo tiene cieco");
            Assert.IsFalse(stato.Accecata(10f + residuo), "passato il residuo ci rivede");
        }

        [Test]
        public void Accecamento_StareDentroAllungaIlResiduo()
        {
            var stato = new StatoAccecamento();
            var residuo = config.Nube.AccecamentoResiduo;
            stato.Aggiorna(true, 10f, config);
            stato.Aggiorna(true, 10f + residuo * 0.5f, config);
            Assert.IsTrue(stato.Accecata(10f + residuo));
            Assert.IsFalse(stato.Accecata(10f + residuo * 1.5f));
        }

        [Test]
        public void Accecamento_FuoriDallaNubeNonSiRinnova()
        {
            var stato = new StatoAccecamento();
            stato.Aggiorna(false, 10f, config);
            Assert.IsFalse(stato.Accecata(10f));
            Assert.IsFalse(stato.Accecata(100f));
        }
    }
}
