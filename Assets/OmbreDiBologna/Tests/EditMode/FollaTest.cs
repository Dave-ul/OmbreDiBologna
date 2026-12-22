using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Gruppi di popolani: posti in cerchio attorno alla guida, passo della guida e dei membri, cammino sulla polilinea della NavMesh
    /// e andatura (braccia, gambe e sobbalzo).
    /// </summary>
    public class FollaTest
    {
        const float Tolleranza = 1e-3f;
        const float Passo = 1f / 60f;

        ConfigFolla config;
        ConfigOccultamento occultamento;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigFolla>();
            occultamento = ScriptableObject.CreateInstance<ConfigOccultamento>();
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(occultamento);
        }

        static void Vicino(Vector3 atteso, Vector3 reale, string messaggio = "") =>
            Assert.That(Vector3.Distance(atteso, reale), Is.LessThan(Tolleranza), $"{messaggio}: atteso {atteso}, reale {reale}");

        Vector2[] Posti(int numero) => Enumerable.Range(0, numero).Select(i => FormazioneGruppo.Posto(i, numero, config)).ToArray();

        [Test]
        public void Formazione_DaSoloStaSullaGuida() => Assert.AreEqual(Vector2.zero, FormazioneGruppo.Posto(0, 1, config));

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void Formazione_InCerchioSenzaToccarsi(int numero)
        {
            var posti = Posti(numero);
            foreach (var posto in posti) Assert.AreEqual(config.RaggioCrocchio, posto.magnitude, Tolleranza, "sul cerchio");
            for (var i = 0; i < numero; i++)
            for (var j = i + 1; j < numero; j++)
                Assert.Greater(Vector2.Distance(posti[i], posti[j]), 2f * config.Raggio, $"posti {i} e {j}");
        }

        [Test]
        public void Formazione_DuePopolaniAffiancati()
        {
            var posti = Posti(2);
            Assert.AreEqual(0f, posti[0].y, Tolleranza);
            Assert.AreEqual(0f, posti[1].y, Tolleranza);
            Assert.AreEqual(-posti[0].x, posti[1].x, Tolleranza);
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void Formazione_LucioAlCentroEntraELiContaTutti(int numero)
        {
            var movimento = ScriptableObject.CreateInstance<ConfigMovimento>();
            try
            {
                Assert.Greater(config.RaggioCrocchio, movimento.Raggio + config.Raggio, "al centro c'è posto per Lucio");
                var guida = new Vector3(4f, 0f, -7f);
                var membri = Posti(numero).Select(p => FormazioneGruppo.InMondo(guida, 37f, p)).ToArray();
                Assert.AreEqual(numero, RegoleOccultamento.ContaVicini(guida, membri, occultamento), "dal centro li vede vicini tutti");
            }
            finally
            {
                Object.DestroyImmediate(movimento);
            }
        }

        [Test]
        public void Formazione_InMondoSegueLaDirezioneDelGruppo()
        {
            var guida = new Vector3(10f, 0.5f, -3f);
            Vicino(guida + Vector3.forward, FormazioneGruppo.InMondo(guida, 0f, new Vector2(0f, 1f)), "verso nord il davanti è +Z");
            Vicino(guida + Vector3.right, FormazioneGruppo.InMondo(guida, 90f, new Vector2(0f, 1f)), "verso est il davanti è +X");
            Vicino(guida + Vector3.back, FormazioneGruppo.InMondo(guida, 90f, new Vector2(1f, 0f)), "e la destra è -Z");
        }

        [Test]
        public void Guida_VaAlPassoEAspettaChiRestaIndietro()
        {
            const float passo = 1.2f;
            Assert.AreEqual(passo, FormazioneGruppo.VelocitaGuida(0f, passo, config), Tolleranza);
            Assert.AreEqual(passo, FormazioneGruppo.VelocitaGuida(config.RitardoTollerato, passo, config), Tolleranza);
            var aMeta = (config.RitardoTollerato + config.RitardoMassimo) * 0.5f;
            Assert.AreEqual(passo * 0.5f, FormazioneGruppo.VelocitaGuida(aMeta, passo, config), Tolleranza);
            Assert.AreEqual(0f, FormazioneGruppo.VelocitaGuida(config.RitardoMassimo, passo, config), Tolleranza);
            Assert.AreEqual(0f, FormazioneGruppo.VelocitaGuida(config.RitardoMassimo + 5f, passo, config), Tolleranza);
        }

        [Test]
        public void Membro_RincorreIlPostoSenzaSuperareLaRincorsa()
        {
            const float passo = 1.2f;
            Assert.AreEqual(passo, FormazioneGruppo.VelocitaMembro(0f, passo, config), Tolleranza, "al posto va al passo del gruppo");
            var prima = passo;
            for (var distanza = 0.1f; distanza < 5f; distanza += 0.1f)
            {
                var velocita = FormazioneGruppo.VelocitaMembro(distanza, passo, config);
                Assert.GreaterOrEqual(velocita, prima, $"a {distanza} m non rallenta");
                Assert.LessOrEqual(velocita, config.VelocitaRincorsa + Tolleranza);
                prima = velocita;
            }
            Assert.AreEqual(config.VelocitaRincorsa, FormazioneGruppo.VelocitaMembro(10f, passo, config), Tolleranza);
        }

        [Test]
        public void Configurazione_LucioPuoTenereIlPassoDeiGruppi()
        {
            Assert.LessOrEqual(config.VelocitaGruppi + config.VariazioneVelocita, occultamento.VelocitaMassimaConfuso,
                "al passo del gruppo più svelto Lucio resta confuso");
            Assert.Greater(config.VelocitaRincorsa, config.VelocitaGruppi + config.VariazioneVelocita, "chi resta indietro recupera");
            Assert.Greater(config.RitardoMassimo, config.RitardoTollerato);
        }

        [Test]
        public void Percorso_SegueITrattiAllaDistanzaData()
        {
            var percorso = new PercorsoGruppo(Vector3.zero);
            percorso.Imposta(new[] { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(2f, 0f, 3f) });
            percorso.Avanza(1f);
            Vicino(new Vector3(1f, 0f, 0f), percorso.Posizione, "a metà del primo tratto");
            Vicino(Vector3.right, percorso.Direzione, "verso est");
            Assert.IsFalse(percorso.Finito);
            percorso.Avanza(2f);
            Vicino(new Vector3(2f, 0f, 1f), percorso.Posizione, "girato l'angolo");
            Vicino(Vector3.forward, percorso.Direzione, "verso nord");
            percorso.Avanza(10f);
            Vicino(new Vector3(2f, 0f, 3f), percorso.Posizione, "in fondo");
            Assert.IsTrue(percorso.Finito);
            percorso.Avanza(1f);
            Vicino(new Vector3(2f, 0f, 3f), percorso.Posizione, "a fine cammino resta");
            Vicino(Vector3.forward, percorso.Direzione, "e guarda dove andava");
        }

        [Test]
        public void Percorso_RipartaDaDoveSiTrova()
        {
            var percorso = new PercorsoGruppo(new Vector3(1f, 0f, 1f));
            Assert.IsTrue(percorso.Finito, "senza cammino è già arrivato");
            percorso.Imposta(new[] { new Vector3(1f, 0f, 3f) });
            percorso.Avanza(1f);
            Vicino(new Vector3(1f, 0f, 2f), percorso.Posizione);
            percorso.Imposta(new[] { new Vector3(1f, 0f, 2f), new Vector3(-1f, 0f, 2f) });
            percorso.Avanza(0.5f);
            Vicino(new Vector3(0.5f, 0f, 2f), percorso.Posizione, "il nuovo cammino sostituisce il vecchio");
            Vicino(Vector3.left, percorso.Direzione);
        }

        [Test]
        public void Percorso_TrattoVerticaleNonCambiaDirezione()
        {
            var percorso = new PercorsoGruppo(Vector3.zero);
            percorso.Imposta(new[] { new Vector3(1f, 0f, 0f), new Vector3(1f, 0.2f, 0f) });
            percorso.Avanza(5f);
            Vicino(Vector3.right, percorso.Direzione);
        }

        [Test]
        public void Popolano_ProgressoChinarsi_SegueLAbbassamento()
        {
            var oggetto = new GameObject("popolano");
            var distrazioni = ScriptableObject.CreateInstance<ConfigDistrazioni>();
            try
            {
                var popolano = oggetto.AddComponent<Popolano>();
                Assert.AreEqual(0f, popolano.ProgressoChinarsi, Tolleranza);

                const BindingFlags bandiera = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Popolano).GetField("configMonete", bandiera).SetValue(popolano, distrazioni);
                typeof(Popolano).GetField("abbassamento", bandiera).SetValue(popolano, distrazioni.AbbassamentoRaccolta * 0.5f);
                Assert.AreEqual(0.5f, popolano.ProgressoChinarsi, Tolleranza);
                typeof(Popolano).GetField("abbassamento", bandiera).SetValue(popolano, distrazioni.AbbassamentoRaccolta * 2f);
                Assert.AreEqual(1f, popolano.ProgressoChinarsi, Tolleranza, "resta tra 0 e 1");
            }
            finally
            {
                Object.DestroyImmediate(oggetto);
                Object.DestroyImmediate(distrazioni);
            }
        }
    }
}
