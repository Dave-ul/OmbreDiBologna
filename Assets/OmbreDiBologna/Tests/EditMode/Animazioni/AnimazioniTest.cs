using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Logica pura delle animazioni del 9.5: voce della configurazione, scelta dello stato per Lucio, guardie,
    /// popolani e personaggi, e passo di locomozione legato alla velocità.
    /// </summary>
    public class AnimazioniTest
    {
        ConfigAnimazioni config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigAnimazioni>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        [Test]
        public void Voce_OgniAnimazioneHaUnaVoce()
        {
            foreach (AnimazioneFigura quale in System.Enum.GetValues(typeof(AnimazioneFigura)))
            {
                var voce = config.Voce(quale);
                Assert.IsNotNull(voce, quale + ": manca la voce");
                Assert.AreEqual(voce.NomeStato, quale.ToString(), quale + ": nome dello stato");
            }
        }

        [Test]
        public void Voce_DurataETempoGuidato()
        {
            var voce = new VoceAnimazione { Inizio = 0.2f, Fine = 0.8f, GuidataDalProgresso = true };
            Assert.AreEqual(0.6f, voce.FrazioneClip, 1e-4f);
            Assert.AreEqual(0.2f, voce.TempoDaProgresso(0f, 2f), 1e-4f);
            Assert.AreEqual(0.5f, voce.TempoDaProgresso(0.5f, 2f), 1e-4f);
            Assert.AreEqual(0.8f, voce.TempoDaProgresso(1f, 2f), 1e-4f);
            Assert.AreEqual(0.35f, voce.TempoNormalizzato(0.25f), 1e-4f);
            Assert.AreEqual(0.8f, voce.TempoNormalizzato(2f), 1e-4f);
            Assert.AreEqual(0.2f, voce.TempoNormalizzato(-1f), 1e-4f);
        }

        [Test]
        public void Voce_InCicloEComeDaConfig()
        {
            config = ConfigAnimazioni.DaPredefiniti();
            try
            {
                Assert.IsTrue(config.Voce(AnimazioneFigura.Locomozione).InCiclo);
                Assert.IsTrue(config.Voce(AnimazioneFigura.Appeso).InCiclo);
                Assert.IsFalse(config.Voce(AnimazioneFigura.Salto).InCiclo);
                Assert.IsTrue(config.Voce(AnimazioneFigura.Tuffo).GuidataDalProgresso);
                Assert.IsTrue(config.Voce(AnimazioneFigura.Schivata).GuidataDalProgresso);
                Assert.IsTrue(config.Voce(AnimazioneFigura.Locomozione).InCiclo);
                Assert.Greater(config.DissolvenzaIngresso(AnimazioneFigura.Racconta), 0f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Lucio_PrioritaSconfittaFurtivoCombattimentoAcquaAppesoParkourAria()
        {
            var sconfitto = new StatoFiguraLucio { Sconfitto = true, Fase = FaseLucio.Anticipo, InAria = true };
            Assert.AreEqual(AnimazioneFigura.CadutaIndietro, SceltaAnimazioneLucio.Di(sconfitto).Quale);

            var furtivo = new StatoFiguraLucio { InAttaccoFurtivo = true, FurtivoPiombata = true, ProgressoFurtivo = 0.4f,
                Fase = FaseLucio.Schivata, ProgressoFase = 0.2f };
            var comando = SceltaAnimazioneLucio.Di(furtivo);
            Assert.AreEqual(AnimazioneFigura.FurtivoPiombata, comando.Quale);
            Assert.AreEqual(0.4f, comando.Progresso, 1e-4f);
            var colpo = SceltaAnimazioneLucio.Di(new StatoFiguraLucio { InAttaccoFurtivo = true, ProgressoFurtivo = 0.7f });
            Assert.AreEqual(AnimazioneFigura.FurtivoColpo, colpo.Quale);
            Assert.AreEqual(0.7f, colpo.Progresso, 1e-4f);

            Assert.AreEqual(AnimazioneFigura.Schivata,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Fase = FaseLucio.Schivata, InAcqua = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Parata,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Fase = FaseLucio.Parata, InAcqua = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Colpito,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Fase = FaseLucio.Barcollo }).Quale);
            Assert.AreEqual(AnimazioneFigura.AttaccoPugnale,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Fase = FaseLucio.Anticipo, Arma = Arma.Pugnale }).Quale);
            Assert.AreEqual(AnimazioneFigura.AttaccoSpada,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Fase = FaseLucio.Recupero, Arma = Arma.Spada }).Quale);
            Assert.AreEqual(AnimazioneFigura.InGuardia,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { InGuardia = true, InAcqua = true }).Quale);

            Assert.AreEqual(AnimazioneFigura.Nuoto,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { InAcqua = true, VelocitaAcqua = 1.5f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Galleggia,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { InAcqua = true, VelocitaAcqua = 0f }).Quale);

            Assert.AreEqual(AnimazioneFigura.Corda,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { RampinoInSalita = true,
                    Arrampicata = StatoArrampicata.InSalita }).Quale);
            Assert.AreEqual(AnimazioneFigura.Appeso,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Arrampicata = StatoArrampicata.Aggrappato }).Quale);
            Assert.AreEqual(AnimazioneFigura.SalitaBordo,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Arrampicata = StatoArrampicata.InSalita, VersoSommita = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Pioli,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Arrampicata = StatoArrampicata.InSalita,
                    DirezioneSpostamento = 0 }).Quale);
            Assert.AreEqual(AnimazioneFigura.SpostamentoAppeso,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Arrampicata = StatoArrampicata.InSalita,
                    DirezioneSpostamento = 1 }).Quale);
            Assert.AreEqual(AnimazioneFigura.SpostamentoAppeso,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Arrampicata = StatoArrampicata.Aggrappato,
                    DirezioneSpostamento = -1 }).Quale);
            Assert.AreEqual(AnimazioneFigura.Lancio,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Lancio = true }).Quale);

            Assert.AreEqual(AnimazioneFigura.Scavalco,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Parkour = StatoParkour.Volteggio, InAria = true }).Quale);
        }

        [Test]
        public void Lucio_AriaAccovacciataLocomozioneESpeciali()
        {
            Assert.AreEqual(AnimazioneFigura.Salto,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { InAria = true, VelocitaVerticale = 2f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Volo,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { InAria = true, VelocitaVerticale = -2f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Tuffo,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { InAria = true, InTuffo = true, ProgressoTuffo = 0.5f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Atterraggio,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Atterraggio = true, ProgressoAtterraggio = 0.5f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Scivolata,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Movimento = StatoMovimento.Scivolata,
                    VelocitaOrizzontale = 5f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Accovacciata,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Accovacciata = true, VelocitaOrizzontale = 1.2f }).Quale);
            var corsa = SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Movimento = StatoMovimento.Corsa,
                VelocitaOrizzontale = 6f });
            Assert.AreEqual(AnimazioneFigura.Locomozione, corsa.Quale);
            Assert.AreEqual(6f, corsa.Velocita, 1e-4f);
            Assert.AreEqual(AnimazioneFigura.Chinarsi,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Chinarsi = true, ProgressoChinarsi = 0.5f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Parla,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Parla = true, VelocitaOrizzontale = 0f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Racconta,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Racconta = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Seduto,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { Seduto = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.BracciaConserte,
                SceltaAnimazioneLucio.Di(new StatoFiguraLucio { BracciaConserte = true }).Quale);
        }

        [Test]
        public void Guardia_SconfittaFurtivaAccecataCombattimentoLocomozione()
        {
            Assert.AreEqual(AnimazioneFigura.CadutaIndietro,
                SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { Fase = FaseCombattimento.Abbattuta }).Quale);
            var vittima = SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { VittimaFurtiva = true,
                ProgressoVittima = 0.6f, Fase = FaseCombattimento.Attesa });
            Assert.AreEqual(AnimazioneFigura.FurtivoVittima, vittima.Quale);
            Assert.AreEqual(0.6f, vittima.Progresso, 1e-4f);
            Assert.AreEqual(AnimazioneFigura.FurtivoVittima, SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia {
                VittimaFurtiva = true, ProgressoVittima = 0.9f, Fase = FaseCombattimento.Abbattuta }).Quale, "abbattuta a metà sequenza");
            Assert.AreEqual(AnimazioneFigura.Tosse,
                SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { Accecata = true, Ferma = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Locomozione,
                SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { Accecata = true, Ferma = false,
                    VelocitaOrizzontale = 1.4f }).Quale, "accecata in cammino cammina");
            Assert.AreEqual(AnimazioneFigura.AttaccoSpada,
                SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { Fase = FaseCombattimento.Anticipo, ProgressoFase = 0.3f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Sbilanciata,
                SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { Fase = FaseCombattimento.Sbilanciata }).Quale);
            Assert.AreEqual(AnimazioneFigura.Colpito,
                SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { Fase = FaseCombattimento.Barcollo }).Quale);
            Assert.AreEqual(AnimazioneFigura.InGuardia,
                SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { InGuardia = true }).Quale);
            var passo = SceltaAnimazioneGuardia.Di(new StatoFiguraGuardia { VelocitaOrizzontale = 1.4f });
            Assert.AreEqual(AnimazioneFigura.Locomozione, passo.Quale);
            Assert.AreEqual(1.4f, passo.Velocita, 1e-4f);
        }

        [Test]
        public void PopolanoEPersonaggio_ScelteSemplici()
        {
            Assert.AreEqual(AnimazioneFigura.Racconta,
                SceltaAnimazionePopolano.Di(new StatoFiguraPopolano { Racconta = true, Chinarsi = true }).Quale);
            var china = SceltaAnimazionePopolano.Di(new StatoFiguraPopolano { Chinarsi = true, ProgressoChinarsi = 0.5f });
            Assert.AreEqual(AnimazioneFigura.Chinarsi, china.Quale);
            Assert.AreEqual(0.5f, china.Progresso, 1e-4f);
            Assert.AreEqual(AnimazioneFigura.Tosse,
                SceltaAnimazionePopolano.Di(new StatoFiguraPopolano { Tosse = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Parla,
                SceltaAnimazionePopolano.Di(new StatoFiguraPopolano { Parla = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Seduto,
                SceltaAnimazionePopolano.Di(new StatoFiguraPopolano { Seduto = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.BracciaConserte,
                SceltaAnimazionePopolano.Di(new StatoFiguraPopolano { BracciaConserte = true }).Quale);
            var passo = SceltaAnimazionePopolano.Di(new StatoFiguraPopolano { VelocitaOrizzontale = 1.2f });
            Assert.AreEqual(AnimazioneFigura.Locomozione, passo.Quale);
            Assert.AreEqual(1.2f, passo.Velocita, 1e-4f);

            Assert.AreEqual(AnimazioneFigura.Seduto,
                SceltaAnimazionePersonaggio.Di(new StatoFiguraPersonaggio { Seduto = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Parla,
                SceltaAnimazionePersonaggio.Di(new StatoFiguraPersonaggio { Parla = true }).Quale);
            Assert.AreEqual(AnimazioneFigura.Locomozione,
                SceltaAnimazionePersonaggio.Di(new StatoFiguraPersonaggio { VelocitaOrizzontale = 0.9f }).Quale);
        }

        [Test]
        public void PassoLocomozione_FermoRitmoUnoParametroZero()
        {
            var m = PassoLocomozione.Calcola(config, 0f, 1f);
            Assert.AreEqual(0f, m.Parametro, 1e-4f);
            Assert.AreEqual(1f, m.Ritmo, 1e-4f);
            Assert.AreEqual(0f, m.VelocitaNaturale, 1e-4f);
            var quasi = PassoLocomozione.Calcola(config, 0.05f, 1f);
            Assert.AreEqual(0f, quasi.Parametro, 1e-4f);
            Assert.AreEqual(1f, quasi.Ritmo, 1e-4f);
        }

        [TestCase(0.9f)]
        [TestCase(2.2f)]
        [TestCase(4.5f)]
        [TestCase(6.5f)]
        public void PassoLocomozione_PiedeNonScivola_VelocitaVera(float velocita)
        {
            foreach (var scala in new[] { 0.9f, 1f, 1.3f })
            {
                var m = PassoLocomozione.Calcola(config, velocita, scala);
                Assert.GreaterOrEqual(m.Parametro, 0f);
                Assert.LessOrEqual(m.Parametro, config.Locomozione.Length - 1f + 1e-4f);
                Assert.That(m.Ritmo, Is.InRange(config.RitmoMinimo - 1e-4f, config.RitmoMassimo + 1e-4f));
                if (m.Ritmo > config.RitmoMinimo + 1e-4f && m.Ritmo < config.RitmoMassimo - 1e-4f)
                    Assert.AreEqual(velocita, m.VelocitaNaturale * scala * m.Ritmo, 1e-3f, $"{velocita} a scala {scala}");
            }
        }

        [Test]
        public void PassoLocomozione_ParametroCresceConLaVelocita()
        {
            var prima = -1f;
            for (var v = 0f; v <= 7f; v += 0.25f)
            {
                var m = PassoLocomozione.Calcola(config, v, 1f);
                Assert.GreaterOrEqual(m.Parametro, prima, $"a {v} m/s");
                prima = m.Parametro;
            }
            Assert.AreEqual(0f, config.Locomozione[0].VelocitaNaturale, 1e-4f, "la prima voce è da fermi");
            Assert.Greater(config.Locomozione[1].VelocitaNaturale, 0f);
            Assert.Greater(config.Locomozione[2].VelocitaNaturale, config.Locomozione[1].VelocitaNaturale);
            Assert.Greater(config.Locomozione[3].VelocitaNaturale, config.Locomozione[2].VelocitaNaturale);
        }

        [Test]
        public void Tenuta_TieneIlMovimentoPrimaDiAppeso()
        {
            var tenuta = new TenutaArrampicata();
            var appeso = ComandoAnimazione.Di(AnimazioneFigura.Appeso);
            var pioli = ComandoAnimazione.Di(AnimazioneFigura.Pioli);
            Assert.AreEqual(AnimazioneFigura.Appeso, tenuta.Applica(appeso, 0.15f, 0.016f).Quale);
            Assert.AreEqual(AnimazioneFigura.Pioli, tenuta.Applica(pioli, 0.15f, 0.016f).Quale);
            Assert.AreEqual(AnimazioneFigura.Pioli, tenuta.Applica(appeso, 0.15f, 0.05f).Quale, "tiene nei primi fotogrammi");
            Assert.AreEqual(AnimazioneFigura.Pioli, tenuta.Applica(appeso, 0.15f, 0.05f).Quale);
            Assert.AreEqual(AnimazioneFigura.Appeso, tenuta.Applica(appeso, 0.15f, 0.05f).Quale, "poi passa ad Appeso");
        }

        [Test]
        public void Tenuta_UnAltroStatoChiudeLaTenuta()
        {
            var tenuta = new TenutaArrampicata();
            tenuta.Applica(ComandoAnimazione.Di(AnimazioneFigura.SpostamentoAppeso), 0.15f, 0.016f);
            Assert.AreEqual(AnimazioneFigura.Locomozione,
                tenuta.Applica(ComandoAnimazione.Di(AnimazioneFigura.Locomozione), 0.15f, 0.016f).Quale);
            Assert.AreEqual(AnimazioneFigura.Appeso, tenuta.Applica(ComandoAnimazione.Di(AnimazioneFigura.Appeso), 0.15f, 0.016f).Quale);
        }

        [Test]
        public void Atterraggio_SoloDopoUnMetroENonInMovimento()
        {
            config = ConfigAnimazioni.DaPredefiniti();
            try
            {
                Assert.IsTrue(RegoleAnimazioneFigura.Atterraggio(0.1f, 2f, 0f, config));
                Assert.IsFalse(RegoleAnimazioneFigura.Atterraggio(0.1f, 0.8f, 0f, config), "meno di un metro");
                Assert.IsFalse(RegoleAnimazioneFigura.Atterraggio(0.1f, 2f, 3f, config), "Lucio si muove");
                Assert.IsFalse(RegoleAnimazioneFigura.Atterraggio(1f, 2f, 0f, config), "finita la finestra");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Lancio_SoloNellaFinestraEDaFermoOCammino()
        {
            config = ConfigAnimazioni.DaPredefiniti();
            try
            {
                Assert.IsTrue(RegoleAnimazioneFigura.Lancio(0.1f, 0f, config));
                Assert.IsTrue(RegoleAnimazioneFigura.Lancio(0.1f, 1.8f, config));
                Assert.IsFalse(RegoleAnimazioneFigura.Lancio(0.1f, 5f, config), "di corsa non lancia");
                Assert.IsFalse(RegoleAnimazioneFigura.Lancio(2f, 0f, config), "fuori dalla finestra");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Acqua_ScostamentoSoloDellaFigura()
        {
            config = ConfigAnimazioni.DaPredefiniti();
            try
            {
                Assert.AreEqual(0f, RegoleAnimazioneFigura.ScostamentoAcqua(false, false, 0f, config), 1e-4f);
                Assert.AreEqual(config.ScostamentoGalleggiamento,
                    RegoleAnimazioneFigura.ScostamentoAcqua(true, false, 0f, config), 1e-4f);
                Assert.AreEqual(config.ScostamentoNuoto,
                    RegoleAnimazioneFigura.ScostamentoAcqua(true, false, 2f, config), 1e-4f);
                Assert.AreEqual(config.ScostamentoImmerso,
                    RegoleAnimazioneFigura.ScostamentoAcqua(true, true, 2f, config), 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Acqua_LoZeroDelleClipStaAlPeloDellAcqua()
        {
            config = ConfigAnimazioni.DaPredefiniti();
            var acqua = ScriptableObject.CreateInstance<ConfigAcqua>();
            try
            {
                Assert.AreEqual(acqua.ProfonditaGalleggiamento, config.ScostamentoGalleggiamento, 1e-3f);
                Assert.AreEqual(acqua.ProfonditaGalleggiamento, config.ScostamentoNuoto, 1e-3f);
                Assert.Less(config.ScostamentoImmerso, acqua.ProfonditaImmersione);
            }
            finally
            {
                Object.DestroyImmediate(acqua);
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Polvere_NonNasceDentroIlPavimento()
        {
            Assert.AreEqual(5.45f, PolvereCaduta.SopraIlSuolo(5.1f, 5f, 1f), 1e-4f);
            Assert.AreEqual(7f, PolvereCaduta.SopraIlSuolo(7f, 5f, 1f), 1e-4f);
        }

        [Test]
        public void Personaggio_InDialogoChiAscoltaStaInIdle()
        {
            Assert.AreEqual(AnimazioneFigura.Locomozione,
                SceltaAnimazionePersonaggio.Di(new StatoFiguraPersonaggio { InDialogo = true, Parla = false,
                    VelocitaOrizzontale = 1.2f }).Quale);
            Assert.AreEqual(AnimazioneFigura.Parla,
                SceltaAnimazionePersonaggio.Di(new StatoFiguraPersonaggio { InDialogo = true, Parla = true }).Quale);
        }
    }
}
