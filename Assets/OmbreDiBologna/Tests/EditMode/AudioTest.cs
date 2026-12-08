using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Audio: scelta dei suoni senza ripetere l'ultimo, rintocchi delle campane sull'ora del ciclo giorno-notte, musica
    /// secondo lo stato peggiore delle guardie e l'ora (con isteresi), pesi degli ambienti (folla, acqua, mulino, grilli).
    /// </summary>
    public class AudioTest
    {
        const float Tolleranza = 1e-4f;

        ConfigAudio config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigAudio>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        // --- ConfigAudio ---

        [Test]
        public void Config_VolumiETempiSensati()
        {
            foreach (var volume in new[]
                     {
                         config.VolumeEffetti, config.VolumeAmbienti, config.VolumeMusica, config.VolumeCampane,
                         config.VolumeMusicaGiorno, config.VolumeMusicaNotte, config.VolumeMusicaCaccia, config.VolumeMusicaMenu,
                     })
                Assert.That(volume, Is.InRange(0f, 1f), "i volumi stanno fra 0 e 1");
            Assert.Greater(config.DissolvenzaMusica, 0f);
            Assert.Greater(config.DissolvenzaAmbienti, 0f);
            Assert.Greater(config.RitardoTraRintocchi, 0f);
            Assert.GreaterOrEqual(config.IsteresiMusica, 0f);
            Assert.Greater(config.RaggioFolla, 0f);
            Assert.Greater(config.PopolaniPieni, 0);
            Assert.Greater(config.RaggioAcqua, 0f);
            Assert.Greater(config.RaggioMulino, 0f);
            Assert.Greater(config.DistanzaPasso, 0f);
        }

        [Test]
        public void Config_VolumeDiOgniBrano()
        {
            config.VolumeMusicaGiorno = 0.2f;
            config.VolumeMusicaNotte = 0.3f;
            config.VolumeMusicaCaccia = 0.6f;
            config.VolumeMusicaMenu = 0.4f;
            Assert.AreEqual(0.2f, config.VolumeDi(BranoMusica.EsplorazioneGiorno), Tolleranza);
            Assert.AreEqual(0.3f, config.VolumeDi(BranoMusica.EsplorazioneNotte), Tolleranza);
            Assert.AreEqual(0.6f, config.VolumeDi(BranoMusica.Caccia), Tolleranza);
            Assert.AreEqual(0.4f, config.VolumeDi(BranoMusica.Menu), Tolleranza);
            Assert.AreEqual(0f, config.VolumeDi(BranoMusica.Nessuno), Tolleranza);
        }

        // --- SceltaClip ---

        [Test]
        public void SceltaClip_NonRipeteMaiLUltimo()
        {
            var scelta = new SceltaClip(7);
            var precedente = scelta.Scegli(6);
            for (var i = 0; i < 300; i++)
            {
                var indice = scelta.Scegli(6);
                Assert.That(indice, Is.InRange(0, 5));
                Assert.AreNotEqual(precedente, indice, "due suoni uguali di fila si sentono");
                precedente = indice;
            }
        }

        [Test]
        public void SceltaClip_StessoSemeStessaSequenza()
        {
            var a = new SceltaClip(42);
            var b = new SceltaClip(42);
            for (var i = 0; i < 50; i++) Assert.AreEqual(a.Scegli(10), b.Scegli(10));
        }

        [Test]
        public void SceltaClip_ConUnSuoloSoloLoRipete()
        {
            var scelta = new SceltaClip(1);
            for (var i = 0; i < 5; i++) Assert.AreEqual(0, scelta.Scegli(1));
        }

        [Test]
        public void SceltaClip_SenzaSuoniNonSceglie()
        {
            var scelta = new SceltaClip(1);
            Assert.AreEqual(-1, scelta.Scegli(0));
        }

        // --- RintocchiCampane ---

        [Test]
        public void Rintocchi_ContanoFinoADodici()
        {
            Assert.AreEqual(12, RintocchiCampane.Rintocchi(0f), "mezzanotte");
            Assert.AreEqual(1, RintocchiCampane.Rintocchi(1f));
            Assert.AreEqual(11, RintocchiCampane.Rintocchi(11f));
            Assert.AreEqual(12, RintocchiCampane.Rintocchi(12f), "mezzogiorno");
            Assert.AreEqual(1, RintocchiCampane.Rintocchi(13f));
            Assert.AreEqual(10, RintocchiCampane.Rintocchi(22.75f), "i rintocchi sono dell'ora in corso");
        }

        [Test]
        public void Rintocchi_SuonanoUnaVoltaPerOra()
        {
            var campane = new RintocchiCampane(9.5f);
            Assert.IsFalse(campane.Aggiorna(9.5f, out _), "all'inizio l'ora è già annunciata");
            Assert.IsFalse(campane.Aggiorna(9.99f, out _));
            Assert.IsTrue(campane.Aggiorna(10f, out var rintocchi));
            Assert.AreEqual(10, rintocchi);
            Assert.IsFalse(campane.Aggiorna(10.4f, out _), "stessa ora: non risuona");
            Assert.IsFalse(campane.Aggiorna(10.99f, out _));
        }

        [Test]
        public void Rintocchi_SaltoDOraSuonaQuellaDArrivoUnaVolta()
        {
            var campane = new RintocchiCampane(9.1f);
            Assert.IsTrue(campane.Aggiorna(11.2f, out var rintocchi), "tempo accelerato: 9 → 11");
            Assert.AreEqual(11, rintocchi);
            Assert.IsFalse(campane.Aggiorna(11.9f, out _), "e una volta sola");
        }

        [Test]
        public void Rintocchi_PassanoLaMezzanotte()
        {
            var campane = new RintocchiCampane(23.5f);
            Assert.IsTrue(campane.Aggiorna(0.2f, out var rintocchi));
            Assert.AreEqual(12, rintocchi);
        }

        // --- MusicaPerStato ---

        [Test]
        public void Musica_SceglieColPeggioreDelleGuardie()
        {
            Assert.AreEqual(BranoMusica.EsplorazioneGiorno, MusicaPerStato.Scegli(StatoGuardia.Tranquilla, false));
            Assert.AreEqual(BranoMusica.EsplorazioneNotte, MusicaPerStato.Scegli(StatoGuardia.Tranquilla, true));
            Assert.AreEqual(BranoMusica.EsplorazioneGiorno, MusicaPerStato.Scegli(StatoGuardia.Sospettosa, false));
            Assert.AreEqual(BranoMusica.Caccia, MusicaPerStato.Scegli(StatoGuardia.InAllerta, false));
            Assert.AreEqual(BranoMusica.Caccia, MusicaPerStato.Scegli(StatoGuardia.InCaccia, true));
            Assert.AreEqual(BranoMusica.EsplorazioneNotte, MusicaPerStato.Scegli(StatoGuardia.Ricerca, true),
                "la ricerca non è ancora caccia");
        }

        [Test]
        public void Musica_CambiaDopoLIsteresi()
        {
            config.IsteresiMusica = 2f;
            var musica = new MusicaPerStato(config, StatoGuardia.Tranquilla, false);
            Assert.AreEqual(BranoMusica.EsplorazioneGiorno, musica.Brano);
            Assert.AreEqual(BranoMusica.EsplorazioneGiorno, musica.Aggiorna(StatoGuardia.InCaccia, false, 1f));
            Assert.AreEqual(BranoMusica.Caccia, musica.Aggiorna(StatoGuardia.InCaccia, false, 1.1f));
            Assert.AreEqual(BranoMusica.Caccia, musica.Aggiorna(StatoGuardia.Tranquilla, false, 1f),
                "tornato tranquillo non salta subito");
            Assert.AreEqual(BranoMusica.EsplorazioneGiorno, musica.Aggiorna(StatoGuardia.Tranquilla, false, 1.1f));
        }

        [Test]
        public void Musica_CandidatoInterrottoNonCambia()
        {
            config.IsteresiMusica = 2f;
            var musica = new MusicaPerStato(config, StatoGuardia.Tranquilla, false);
            Assert.AreEqual(BranoMusica.EsplorazioneGiorno, musica.Aggiorna(StatoGuardia.InCaccia, false, 1.5f));
            Assert.AreEqual(BranoMusica.EsplorazioneGiorno, musica.Aggiorna(StatoGuardia.Tranquilla, false, 1f),
                "tornato tranquillo prima dell'isteresi: il candidato riparte da capo");
            Assert.AreEqual(BranoMusica.EsplorazioneGiorno, musica.Aggiorna(StatoGuardia.Tranquilla, false, 1.1f));
        }

        [Test]
        public void Musica_DiNotteCambiaBrano()
        {
            config.IsteresiMusica = 0f;
            var musica = new MusicaPerStato(config, StatoGuardia.Tranquilla, false);
            Assert.AreEqual(BranoMusica.EsplorazioneNotte, musica.Aggiorna(StatoGuardia.Tranquilla, true, 0.1f));
        }

        // --- MiscelaAmbienti ---

        [Test]
        public void Ambienti_SenzaNienteSonoInSilenzio()
        {
            var pesi = MiscelaAmbienti.Calcola(0, float.PositiveInfinity, float.PositiveInfinity, 0f, config);
            Assert.AreEqual(0f, pesi.Folla, Tolleranza);
            Assert.AreEqual(0f, pesi.Acqua, Tolleranza);
            Assert.AreEqual(0f, pesi.Mulino, Tolleranza);
            Assert.AreEqual(0f, pesi.Grilli, Tolleranza);
        }

        [Test]
        public void Ambienti_LaFollaCresceConIPopolani()
        {
            config.PopolaniPieni = 6;
            var pochi = MiscelaAmbienti.Calcola(1, float.PositiveInfinity, float.PositiveInfinity, 0f, config);
            var meta = MiscelaAmbienti.Calcola(3, float.PositiveInfinity, float.PositiveInfinity, 0f, config);
            var pieni = MiscelaAmbienti.Calcola(6, float.PositiveInfinity, float.PositiveInfinity, 0f, config);
            var troppi = MiscelaAmbienti.Calcola(20, float.PositiveInfinity, float.PositiveInfinity, 0f, config);
            Assert.That(pochi.Folla, Is.InRange(0f, 1f));
            Assert.Greater(meta.Folla, pochi.Folla);
            Assert.AreEqual(1f, pieni.Folla, Tolleranza);
            Assert.AreEqual(1f, troppi.Folla, Tolleranza, "il peso non passa 1");
        }

        [Test]
        public void Ambienti_AcquaEMulinoCalanoConLaDistanza()
        {
            config.RaggioAcqua = 20f;
            config.RaggioMulino = 40f;
            var vicino = MiscelaAmbienti.Calcola(0, 0f, 0f, 0f, config);
            var lontano = MiscelaAmbienti.Calcola(0, 10f, 20f, 0f, config);
            var fuori = MiscelaAmbienti.Calcola(0, 25f, 50f, 0f, config);
            Assert.AreEqual(1f, vicino.Acqua, Tolleranza);
            Assert.AreEqual(1f, vicino.Mulino, Tolleranza);
            Assert.That(lontano.Acqua, Is.InRange(0f, 1f));
            Assert.Less(lontano.Acqua, vicino.Acqua);
            Assert.Less(lontano.Mulino, vicino.Mulino);
            Assert.AreEqual(0f, fuori.Acqua, Tolleranza);
            Assert.AreEqual(0f, fuori.Mulino, Tolleranza);
        }

        [Test]
        public void Ambienti_GrilliSoloDiNotte()
        {
            var giorno = MiscelaAmbienti.Calcola(0, float.PositiveInfinity, float.PositiveInfinity, 0f, config);
            var notte = MiscelaAmbienti.Calcola(0, float.PositiveInfinity, float.PositiveInfinity, 1f, config);
            var crepuscolo = MiscelaAmbienti.Calcola(0, float.PositiveInfinity, float.PositiveInfinity, 0.5f, config);
            Assert.AreEqual(0f, giorno.Grilli, Tolleranza);
            Assert.AreEqual(1f, notte.Grilli, Tolleranza);
            Assert.That(crepuscolo.Grilli, Is.InRange(0f, 1f));
        }

        [Test]
        public void Ambienti_IlPesoSottoLaSogliaNonSiSente()
        {
            config.SogliaUdibile = 0.1f;
            config.RaggioAcqua = 20f;
            var quasi = MiscelaAmbienti.Calcola(0, 19.5f, float.PositiveInfinity, 0.01f, config);
            Assert.AreEqual(0f, quasi.Acqua, Tolleranza);
            Assert.AreEqual(0f, quasi.Grilli, Tolleranza);
        }
    }
}
