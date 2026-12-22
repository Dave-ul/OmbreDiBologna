using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I bersagli delle missioni in scena: i luoghi con il loro id, il registro che li trova, il personaggio che cammina sulle
    /// tappe a passo d'uomo e si ferma quando lo abbatti.
    /// </summary>
    public class BersagliMissioneTest
    {
        const float Tolleranza = 1e-3f;

        readonly List<GameObject> creati = new();
        ConfigMissioni config;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigMissioni>();
            config.Passo = 10f;
            config.DistanzaArrivo = 0.1f;
        }

        [TearDown]
        public void Pulisci()
        {
            RegistroBersagli.Svuota();
            foreach (var oggetto in creati)
                if (oggetto != null)
                    Object.DestroyImmediate(oggetto);
            creati.Clear();
            if (config != null) Object.DestroyImmediate(config);
        }

        GameObject Nuovo(string nome)
        {
            var oggetto = new GameObject(nome);
            creati.Add(oggetto);
            return oggetto;
        }

        // --- Luogo ---

        [Test]
        public void Luogo_HaLIdEIlRaggioESiTrova()
        {
            var oggetto = Nuovo("bandi");
            var luogo = oggetto.AddComponent<LuogoMissione>();
            luogo.Imposta("bandi-piazza-maggiore", 6f);

            Assert.AreEqual("bandi-piazza-maggiore", luogo.Id);
            Assert.AreEqual(6f, luogo.Raggio, Tolleranza);
            Assert.IsTrue(luogo.Vivo);
            Assert.IsTrue(luogo.Arrivato);
            Assert.IsFalse(luogo.VedeLucio);
            Assert.AreSame(luogo, RegistroBersagli.Trova("bandi-piazza-maggiore"));
        }

        [Test]
        public void Luogo_PrendeLaPosizioneDallOggetto()
        {
            var oggetto = Nuovo("nerina");
            oggetto.transform.position = new Vector3(3f, 1f, 7f);
            var luogo = oggetto.AddComponent<LuogoMissione>();
            luogo.Imposta("nerina", 2.5f);
            Assert.AreEqual(new Vector3(3f, 1f, 7f), luogo.Posizione);
        }

        // --- Registro ---

        [Test]
        public void Registro_TrovaPerIdENonPerAltro()
        {
            RegistroBersagli.Registra(new FintoBersaglio { Id = "ser-anselmo" });
            RegistroBersagli.Registra(new FintoBersaglio { Id = "nerina" });

            Assert.AreEqual("nerina", RegistroBersagli.Trova("nerina").Id);
            Assert.IsNull(RegistroBersagli.Trova("nessuno"));
            Assert.IsNull(RegistroBersagli.Trova(""));
            Assert.IsNull(RegistroBersagli.Trova(null));
        }

        [Test]
        public void Registro_NonDuplicaEDimentica()
        {
            var bersaglio = new FintoBersaglio { Id = "nerina" };
            RegistroBersagli.Registra(bersaglio);
            RegistroBersagli.Registra(bersaglio);
            Assert.AreEqual(1, RegistroBersagli.Tutti.Count);

            RegistroBersagli.Dimentica(bersaglio);
            Assert.IsNull(RegistroBersagli.Trova("nerina"));
            Assert.IsEmpty(RegistroBersagli.Tutti);
        }

        [Test]
        public void Registro_SaSeQualcunoVedeLucio()
        {
            var luogo = new FintoBersaglio { Id = "luogo" };
            RegistroBersagli.Registra(luogo);
            Assert.IsFalse(RegistroBersagli.QualcunoVedeLucio());

            RegistroBersagli.Registra(new FintoBersaglio { Id = "notaio", VedeLucio = true });
            Assert.IsTrue(RegistroBersagli.QualcunoVedeLucio());
        }

        // --- Personaggio ---

        [Test]
        public void Personaggio_CamminaSulleTappeFinoAllArrivo()
        {
            var oggetto = Nuovo("ser Anselmo");
            var prima = Nuovo("tappa 1").transform;
            var seconda = Nuovo("tappa 2").transform;
            prima.position = new Vector3(5f, 0f, 0f);
            seconda.position = new Vector3(5f, 0f, 5f);

            var personaggio = oggetto.AddComponent<PersonaggioMissione>();
            personaggio.Imposta("ser-anselmo-guarnaschi", config, new[] { prima, seconda });

            Assert.AreEqual("ser-anselmo-guarnaschi", personaggio.Id);
            Assert.IsFalse(personaggio.Arrivato);
            Assert.AreSame(personaggio, RegistroBersagli.Trova("ser-anselmo-guarnaschi"));

            personaggio.Passo(0.5f);
            Assert.IsFalse(personaggio.Arrivato);
            Assert.That(oggetto.transform.position.x, Is.GreaterThan(0f), "si è mosso verso la prima tappa");

            for (var i = 0; i < 100 && !personaggio.Arrivato; i++) personaggio.Passo(0.1f);
            Assert.IsTrue(personaggio.Arrivato);
            Assert.AreEqual(5f, oggetto.transform.position.x, 0.01f);
            Assert.AreEqual(5f, oggetto.transform.position.z, 0.01f);
        }

        [Test]
        public void Personaggio_AbbattutoNonCamminaPiu()
        {
            var oggetto = Nuovo("ser Anselmo");
            var tappa = Nuovo("tappa").transform;
            tappa.position = new Vector3(20f, 0f, 0f);
            var personaggio = oggetto.AddComponent<PersonaggioMissione>();
            personaggio.Imposta("ser-anselmo-guarnaschi", config, new[] { tappa });

            personaggio.Abbatti();
            Assert.IsFalse(personaggio.Vivo);

            var prima = oggetto.transform.position;
            personaggio.Passo(1f);
            Assert.AreEqual(prima, oggetto.transform.position);
            Assert.IsFalse(personaggio.Arrivato, "chi è a terra non arriva da nessuna parte");
        }

        [Test]
        public void Personaggio_ConPassoLento_AvanzaMeno()
        {
            var oggetto = Nuovo("Figura del corteo");
            var tappa = Nuovo("tappa").transform;
            tappa.position = new Vector3(20f, 0f, 0f);
            var personaggio = oggetto.AddComponent<PersonaggioMissione>();
            personaggio.Imposta("corteo", config, new[] { tappa });
            personaggio.ImpostaPasso(0.5f);

            personaggio.Passo(1f);

            Assert.AreEqual(0.5f, oggetto.transform.position.x, 0.01f, "il corteo va al passo dato, non a quello d'uomo");
        }

        [Test]
        public void Personaggio_SenzaTappe_EArrivatoSubito()
        {
            var oggetto = Nuovo("fermo");
            var personaggio = oggetto.AddComponent<PersonaggioMissione>();
            personaggio.Imposta("fermo", config, new Transform[0]);
            Assert.IsTrue(personaggio.Arrivato);
            Assert.AreEqual(Vector3.zero, personaggio.Velocita);
        }

        [Test]
        public void Personaggio_VelocitaEOrizzontale()
        {
            var oggetto = Nuovo("Figura del corteo");
            var tappa = Nuovo("tappa").transform;
            tappa.position = new Vector3(0f, 3f, 10f);
            var personaggio = oggetto.AddComponent<PersonaggioMissione>();
            personaggio.Imposta("corteo", config, new[] { tappa });
            personaggio.ImpostaPasso(2f);

            personaggio.Passo(0.5f);
            Assert.AreEqual(new Vector3(0f, 0f, 2f), personaggio.Velocita);

            personaggio.Abbatti();
            Assert.AreEqual(Vector3.zero, personaggio.Velocita);
        }

        sealed class FintoBersaglio : IBersaglioMissione
        {
            public string Id { get; set; }
            public Vector3 Posizione { get; set; }
            public bool Vivo { get; set; } = true;
            public bool Arrivato { get; set; }
            public bool VedeLucio { get; set; }
        }
    }
}
