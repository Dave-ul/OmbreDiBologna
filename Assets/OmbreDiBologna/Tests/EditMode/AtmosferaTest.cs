using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Luce e atmosfera: calendario giuliano e stagioni, posizione del sole su Bologna, orologio di gioco, luce e nebbia
    /// secondo l'ora, tremolio delle fiamme, posti di lumi e fiaccole, override dei Volume.
    /// </summary>
    public class AtmosferaTest
    {
        const float Latitudine = 44.49375f;
        const float Obliquita = 23.49f;
        const float TolleranzaGradi = 1f;
        const float Tolleranza = 1e-3f;

        ConfigAtmosfera config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigAtmosfera>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static void AssertColore(Color atteso, Color effettivo)
        {
            var differenza = (Vector4)atteso - (Vector4)effettivo;
            Assert.Less(differenza.magnitude, Tolleranza, $"atteso {atteso}, ottenuto {effettivo}");
        }

        static PosizioneSole Sole(int giorno, float ora) => PosizioneSole.Calcola(giorno, ora, Latitudine, Obliquita);

        // --- Calendario e stagioni ---

        [Test]
        public void Calendario_GiulianoDieciGiorniIndietro()
        {
            Assert.AreEqual(80, CalendarioSolare.GiornoDellAnno(new DataStorica(1506, 3, 11)), "l'11 marzo giuliano è il 21 marzo");
            Assert.AreEqual(11, CalendarioSolare.GiornoDellAnno(new DataStorica(1507, 1, 1)));
            Assert.AreEqual(1, CalendarioSolare.GiornoDellAnno(new DataStorica(1506, 12, 22)), "il 22 dicembre giuliano è già il 1° gennaio");
        }

        [Test]
        public void Calendario_StagioniDelleMissioni()
        {
            Assert.AreEqual(Stagione.Autunno, CalendarioSolare.StagioneDi(Missioni.Di(1).Data), "il bando, ottobre 1506");
            Assert.AreEqual(Stagione.Autunno, CalendarioSolare.StagioneDi(Missioni.Di(3).Data), "l'ingresso del papa, novembre 1506");
            Assert.AreEqual(Stagione.Inverno, CalendarioSolare.StagioneDi(Missioni.Di(4).Data), "il lume dell'Asinelli, gennaio 1507");
            Assert.AreEqual(Stagione.Primavera, CalendarioSolare.StagioneDi(Missioni.Di(5).Data), "il Guasto, maggio 1507");
            Assert.AreEqual(Stagione.Estate, CalendarioSolare.StagioneDi(Missioni.Di(6).Data), "il 15 giugno giuliano è il 25: estate");
            Assert.AreEqual(Stagione.Primavera, CalendarioSolare.StagioneDi(Missioni.Di(7).Data), "il ritorno, 27 maggio 1511");
        }

        [Test]
        public void Calendario_DataVuotaRifiutata() =>
            Assert.Throws<ArgumentException>(() => CalendarioSolare.GiornoDellAnno(DataStorica.Nessuna));

        // --- Sole ---

        [Test]
        public void Sole_MezzogiornoAgliEquinoziEAiSolstizi()
        {
            var equinozio = Sole(80, 12f);
            Assert.AreEqual(90f - Latitudine, equinozio.Elevazione, TolleranzaGradi);
            Assert.AreEqual(180f, equinozio.Azimut, TolleranzaGradi, "a mezzogiorno il sole è a sud");
            Assert.AreEqual(90f - Latitudine + Obliquita, Sole(172, 12f).Elevazione, TolleranzaGradi, "solstizio d'estate");
            Assert.AreEqual(90f - Latitudine - Obliquita, Sole(355, 12f).Elevazione, TolleranzaGradi, "solstizio d'inverno");
        }

        [Test]
        public void Sole_SorgeAEstEdTramontaAOvestAgliEquinozi()
        {
            var alba = Sole(80, 6f);
            Assert.AreEqual(0f, alba.Elevazione, TolleranzaGradi);
            Assert.AreEqual(90f, alba.Azimut, 2f);
            var tramonto = Sole(80, 18f);
            Assert.AreEqual(0f, tramonto.Elevazione, TolleranzaGradi);
            Assert.AreEqual(270f, tramonto.Azimut, 2f);
        }

        [Test]
        public void Sole_MezzanotteSottoLOrizzonteEMattinoAdEst()
        {
            Assert.Less(Sole(300, 0f).Elevazione, -30f);
            var mattino = Sole(300, 9f);
            Assert.Greater(mattino.Elevazione, 0f);
            Assert.That(mattino.Azimut, Is.InRange(90f, 180f), "di mattina il sole sta tra est e sud");
            Assert.That(Sole(300, 15f).Azimut, Is.InRange(180f, 270f), "di pomeriggio tra sud e ovest");
        }

        [Test]
        public void Sole_DirezioneVersoIlSole()
        {
            var direzione = new PosizioneSole(0f, 90f).Direzione;
            Assert.AreEqual(1f, direzione.x, Tolleranza, "all'orizzonte a est");
            Assert.AreEqual(0f, direzione.y, Tolleranza);
            Assert.AreEqual(1f, new PosizioneSole(90f, 0f).Direzione.y, Tolleranza, "allo zenit");
            Assert.AreEqual(-1f, new PosizioneSole(0f, 180f).Direzione.z, Tolleranza, "a sud");
        }

        // --- Orologio ---

        [Test]
        public void Orologio_AvanzaEPassaLaMezzanotte()
        {
            var orologio = new OrologioGiorno(23f);
            orologio.Avanza(30f, 2f);
            Assert.AreEqual(0f, orologio.Ora, Tolleranza, "30 s a 2 minuti l'uno fanno un'ora");
            Assert.AreEqual(1, orologio.GiorniPassati);
            orologio.Avanza(90f * 60f, 1f);
            Assert.AreEqual(18f, orologio.Ora, Tolleranza, "90 minuti reali a 1 minuto l'uno sono 90 ore di gioco");
            Assert.AreEqual(4, orologio.GiorniPassati, "tre giorni e 18 ore dopo la mezzanotte");
        }

        [Test]
        public void Orologio_RifiutaOreETempiFuoriMisura()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new OrologioGiorno(24f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new OrologioGiorno(-1f));
            var orologio = new OrologioGiorno(8f);
            Assert.Throws<ArgumentOutOfRangeException>(() => orologio.Avanza(-1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => orologio.Imposta(25f));
            orologio.Imposta(21.5f);
            Assert.AreEqual(21.5f, orologio.Ora, Tolleranza);
        }

        // --- Atmosfera ---

        StatoAtmosfera Stato(float elevazione, float ora, Stagione stagione = Stagione.Autunno) =>
            CalcoloAtmosfera.Calcola(new PosizioneSole(elevazione, 180f), ora, stagione, config);

        [Test]
        public void Atmosfera_DiGiornoSolePienoELumiSpenti()
        {
            var stato = Stato(35f, 12f);
            Assert.AreEqual(config.IntensitaSole, stato.IntensitaSole, Tolleranza);
            Assert.AreEqual(0f, stato.IntensitaLuna, Tolleranza);
            Assert.AreEqual(0f, stato.LuciNotturne, Tolleranza);
            Assert.AreEqual(0f, stato.PesoNotte, Tolleranza);
            Assert.AreEqual(0f, stato.PesoAlba, Tolleranza);
            Assert.AreEqual(config.NebbiaGiorno, stato.DensitaNebbia, Tolleranza);
            AssertColore(config.ColoreSoleAlto, stato.ColoreSole);
            AssertColore(config.CieloGiorno, stato.AmbienteCielo);
        }

        [Test]
        public void Atmosfera_DiNotteLunaLumiEColoriDellaNotte()
        {
            var stato = Stato(-30f, 0f);
            Assert.AreEqual(0f, stato.IntensitaSole, Tolleranza);
            Assert.AreEqual(config.IntensitaLuna, stato.IntensitaLuna, Tolleranza);
            Assert.AreEqual(1f, stato.LuciNotturne, Tolleranza);
            Assert.AreEqual(1f, stato.PesoNotte, Tolleranza);
            Assert.AreEqual(config.NebbiaNotte, stato.DensitaNebbia, Tolleranza);
            AssertColore(config.CieloNotte, stato.AmbienteCielo);
            AssertColore(config.NebbiaColoreNotte, stato.ColoreNebbia);
        }

        [Test]
        public void Atmosfera_AlTramontoSoleCaldoECrepuscolo()
        {
            var basso = Stato(0.5f, 17.5f);
            Assert.Greater(basso.IntensitaSole, 0f);
            Assert.Less(basso.IntensitaSole, config.IntensitaSole * 0.2f, "appena sopra l'orizzonte il sole è debole");
            Assert.Less(basso.ColoreSole.b, config.ColoreSoleAlto.b - 0.3f, "e arancione");
            Assert.AreEqual(0f, Stato(-0.5f, 17.5f).IntensitaSole, Tolleranza, "sotto l'orizzonte non fa luce");
            var crepuscolo = Stato(0f, 18f);
            AssertColore(config.CieloCrepuscolo, crepuscolo.AmbienteCielo);
            Assert.AreEqual(0f, crepuscolo.PesoAlba, Tolleranza, "di sera la nebbia del mattino non c'è");
        }

        [Test]
        public void Atmosfera_NebbiaDelMattinoSecondoLaStagione()
        {
            var autunno = Stato(config.AlbaPiena, 6.5f);
            Assert.AreEqual(1f, CalcoloAtmosfera.Alba(new PosizioneSole(config.AlbaPiena, 90f), 6.5f, config), Tolleranza);
            Assert.AreEqual(config.NebbiaPerStagione.w, autunno.PesoAlba, Tolleranza);
            var estate = Stato(config.AlbaPiena, 6.5f, Stagione.Estate);
            Assert.Less(estate.DensitaNebbia, autunno.DensitaNebbia, "d'estate all'alba c'è meno nebbia");
            Assert.Greater(Stato(config.AlbaPiena, 6.5f, Stagione.Inverno).DensitaNebbia, config.NebbiaNotte);
            Assert.AreEqual(0f, Stato(config.AlbaFine + 1f, 8f).PesoAlba, Tolleranza, "a metà mattina si è sciolta");
            Assert.AreEqual(0f, Stato(config.AlbaInizio - 1f, 5f).PesoAlba, Tolleranza, "a notte fonda non è ancora salita");
        }

        [Test]
        public void Atmosfera_LumiSiAccendonoAlCrepuscolo()
        {
            Assert.AreEqual(0f, Stato(config.ElevazioneAccensione + 0.1f, 17f).LuciNotturne, Tolleranza);
            var meta = Stato((config.ElevazioneAccensione + config.ElevazioneLuciPiene) * 0.5f, 18f).LuciNotturne;
            Assert.That(meta, Is.InRange(0.3f, 0.7f));
            Assert.AreEqual(1f, Stato(config.ElevazioneLuciPiene - 0.1f, 18.5f).LuciNotturne, Tolleranza);
        }

        [Test]
        public void Atmosfera_CambiaConContinuitaNellArcoDelGiorno()
        {
            var precedente = Stato(-40f, 0f);
            for (var elevazione = -40f; elevazione <= 60f; elevazione += 0.25f)
            {
                var stato = Stato(elevazione, 9f);
                Assert.AreEqual(precedente.IntensitaSole, stato.IntensitaSole, 0.1f, $"salto del sole a {elevazione}°");
                Assert.AreEqual(precedente.DensitaNebbia, stato.DensitaNebbia, 0.001f, $"salto della nebbia a {elevazione}°");
                Assert.AreEqual(precedente.LuciNotturne, stato.LuciNotturne, 0.1f, $"salto dei lumi a {elevazione}°");
                precedente = stato;
            }
        }

        // --- Tremolio ---

        [Test]
        public void Tremolio_RestaNeiLimitiEVaria()
        {
            var valori = Enumerable.Range(0, 400).Select(i => Tremolio.Fattore(i * 0.037f, 3.1f, 0.2f)).ToList();
            Assert.That(valori.Min(), Is.GreaterThanOrEqualTo(0.8f - Tolleranza));
            Assert.That(valori.Max(), Is.LessThanOrEqualTo(1.2f + Tolleranza));
            Assert.Greater(valori.Max() - valori.Min(), 0.1f, "la fiamma si muove");
            Assert.AreNotEqual(Tremolio.Fattore(1f, 0f, 0.2f), Tremolio.Fattore(1f, 5f, 0.2f), "due fiamme non tremano insieme");
            Assert.AreEqual(1f, Tremolio.Fattore(2.5f, 1f, 0f), Tolleranza, "senza ampiezza la luce è ferma");
        }

        // --- Posti delle luci ---

        static Casa Casa(Vector3 origine, Vector3 avanti, bool portico, bool angolo = false) => new()
        {
            Origine = origine, Avanti = avanti, Larghezza = 10f, Profondita = 12f, Portico = portico, PrimaDelFronte = angolo,
        };

        [Test]
        public void Lume_SottoIlPorticoOSullaFacciata()
        {
            const float profonditaPortico = 3.5f;
            var sotto = PostiLuci.Lume(Casa(new Vector3(100f, 0f, 50f), Vector3.forward, true), profonditaPortico, config);
            Assert.AreEqual(TipoLuce.Lume, sotto.Tipo);
            Assert.AreEqual(config.AltezzaLume, sotto.Posizione.y, Tolleranza);
            Assert.AreEqual(50f - profonditaPortico + config.SporgenzaLume, sotto.Posizione.z, Tolleranza, "sul muro di fondo del portico");
            Assert.AreEqual(3f, Mathf.Abs(sotto.Posizione.x - 100f), Tolleranza, "spostato di 0,3 della larghezza dalla porta");
            Assert.AreEqual(Vector3.forward, sotto.Avanti);
            var fuori = PostiLuci.Lume(Casa(Vector3.zero, Vector3.right, false), profonditaPortico, config);
            Assert.AreEqual(config.SporgenzaLume, fuori.Posizione.x, Tolleranza, "senza portico sta sulla facciata");
        }

        [Test]
        public void Lumi_DistantiPrimaGliAngoliEAlMassimo()
        {
            var case_ = Enumerable.Range(0, 40).Select(i => Casa(new Vector3(i * 10f, 0f, 0f), Vector3.forward, false, i % 7 == 0)).ToList();
            config.DistanzaLumi = 25f;
            var lumi = PostiLuci.Lumi(case_, 3.5f, config);
            for (var i = 0; i < lumi.Count; i++)
            for (var j = i + 1; j < lumi.Count; j++)
                Assert.GreaterOrEqual(Vector3.Distance(lumi[i].Posizione, lumi[j].Posizione), config.DistanzaLumi);
            var angoli = case_.Where(c => c.PrimaDelFronte).Select(c => PostiLuci.Lume(c, 3.5f, config).Posizione).ToList();
            Assert.IsTrue(angoli.All(a => lumi.Any(l => l.Posizione == a)), "le case d'angolo hanno la precedenza");
            config.MassimoLumi = 3;
            Assert.AreEqual(3, PostiLuci.Lumi(case_, 3.5f, config).Count);
        }

        [Test]
        public void Fiaccole_AiLatiDelVarcoVersoLaCitta()
        {
            var porta = new PortaPosata { Nome = "P", Tipo = TipoPorta.Porta, Centro = new Vector2(0f, 100f), Avanti = Vector2.up, Larghezza = 9f };
            var fiaccole = PostiLuci.Fiaccole(porta, 2f, 3.6f, config);
            Assert.AreEqual(2, fiaccole.Count);
            foreach (var f in fiaccole)
            {
                Assert.AreEqual(TipoLuce.Fiaccola, f.Tipo);
                Assert.AreEqual(100f - 2f - config.SporgenzaFiaccola, f.Posizione.z, Tolleranza, "davanti alla faccia verso la città");
                Assert.AreEqual(1.8f + config.ScostamentoDalVarco, Mathf.Abs(f.Posizione.x), Tolleranza);
                Assert.AreEqual(config.AltezzaFiaccola, f.Posizione.y, Tolleranza);
                Assert.AreEqual(Vector3.back, f.Avanti, "guardano dentro la città");
            }
            Assert.AreNotEqual(fiaccole[0].Posizione.x, fiaccole[1].Posizione.x);
            porta.Tipo = TipoPorta.Murata;
            Assert.IsEmpty(PostiLuci.Fiaccole(porta, 2f, 3.6f, config), "la porta murata non ha la guardia");
        }

        [Test]
        public void Fiaccole_SullaFacciataDelPalazzo()
        {
            var palazzo = new ImprontaLuogo(new Vector2(10f, 0f), 90f, 30f, 20f);
            var fiaccole = PostiLuci.Fiaccole(palazzo, config);
            Assert.AreEqual(2, fiaccole.Count);
            foreach (var f in fiaccole)
            {
                Assert.AreEqual(10f + 10f + config.SporgenzaFiaccola, f.Posizione.x, Tolleranza, "davanti alla facciata, che guarda a est");
                Assert.AreEqual(config.ScostamentoDalPortone, Mathf.Abs(f.Posizione.z), Tolleranza, "ai lati del portone, al centro della facciata");
                Assert.Less(Vector3.Distance(Vector3.right, f.Avanti), Tolleranza);
            }
        }

        // --- Volume ---

        [Test]
        public void Volume_OverrideAttiviConIValoriDellaConfig()
        {
            var base_ = ScriptableObject.CreateInstance<VolumeProfile>();
            var notte = ScriptableObject.CreateInstance<VolumeProfile>();
            var alba = ScriptableObject.CreateInstance<VolumeProfile>();
            try
            {
                ProfiliVolume.ComponiBase(base_, config);
                ProfiliVolume.ComponiNotte(notte, config);
                ProfiliVolume.ComponiAlba(alba, config);
                Assert.IsTrue(base_.TryGet<Tonemapping>(out var tonemapping) && tonemapping.mode.overrideState);
                Assert.AreEqual(TonemappingMode.Neutral, tonemapping.mode.value, "ACES satura troppo il mattone");
                Assert.IsTrue(base_.TryGet<Bloom>(out var bloom) && bloom.intensity.overrideState);
                Assert.AreEqual(config.IntensitaBloom, bloom.intensity.value, Tolleranza);
                Assert.IsTrue(base_.TryGet<ColorAdjustments>(out var colore) && colore.colorFilter.overrideState);
                Assert.IsTrue(base_.TryGet<Vignette>(out _));
                Assert.IsTrue(notte.TryGet<WhiteBalance>(out var biancoNotte) && biancoNotte.temperature.overrideState);
                Assert.AreEqual(config.TemperaturaNotte, biancoNotte.temperature.value, Tolleranza);
                Assert.IsTrue(notte.TryGet<ColorAdjustments>(out var coloreNotte) && coloreNotte.postExposure.overrideState);
                Assert.IsFalse(coloreNotte.colorFilter.overrideState, "la notte non tocca il filtro della base");
                Assert.IsTrue(alba.TryGet<WhiteBalance>(out var biancoAlba));
                Assert.AreEqual(config.TemperaturaAlba, biancoAlba.temperature.value, Tolleranza);
            }
            finally
            {
                foreach (var profilo in new[] { base_, notte, alba })
                {
                    foreach (var componente in profilo.components) Object.DestroyImmediate(componente);
                    Object.DestroyImmediate(profilo);
                }
            }
        }
    }
}
