using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class MotoreMovimentoTest
    {
        const float Tolleranza = 1e-3f;
        const float Passo = 1f / 60f;
        const int SecondiDiRegime = 3;

        ConfigMovimento config;
        MotoreMovimento motore;

        static readonly Contatti ATerra = new() { ATerra = true, SpazioSopra = true };
        static readonly Contatti InAria = new() { ATerra = false, SpazioSopra = true };
        static readonly Contatti SottoUnSoffitto = new() { ATerra = true, SpazioSopra = false };

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigMovimento>();
            motore = new MotoreMovimento(config);
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static IngressoMovimento Avanti(bool corsa = false) =>
            new() { Direzione = Vector3.forward, Corsa = corsa };

        void Ripeti(IngressoMovimento ingresso, Contatti contatti, float secondi)
        {
            for (var t = 0f; t < secondi; t += Passo) motore.Aggiorna(ingresso, contatti, Passo);
        }

        static float Orizzontale(Vector3 v) => new Vector3(v.x, 0f, v.z).magnitude;

        [Test]
        public void SenzaComandi_ATerra_RestaFermo()
        {
            Ripeti(default, ATerra, 1f);
            Assert.AreEqual(StatoMovimento.Fermo, motore.Stato);
            Assert.AreEqual(0f, Orizzontale(motore.Velocita), Tolleranza);
        }

        [Test]
        public void Camminata_RaggiungeLaVelocitaDiCamminata()
        {
            Ripeti(Avanti(), ATerra, SecondiDiRegime);
            Assert.AreEqual(StatoMovimento.Camminata, motore.Stato);
            Assert.AreEqual(config.VelocitaCamminata, Orizzontale(motore.Velocita), Tolleranza);
        }

        [Test]
        public void Corsa_RaggiungeLaVelocitaDiCorsa()
        {
            Ripeti(Avanti(corsa: true), ATerra, SecondiDiRegime);
            Assert.AreEqual(StatoMovimento.Corsa, motore.Stato);
            Assert.AreEqual(config.VelocitaCorsa, Orizzontale(motore.Velocita), Tolleranza);
        }

        [Test]
        public void Accelerazione_NonEIstantanea()
        {
            motore.Aggiorna(Avanti(corsa: true), ATerra, Passo);
            Assert.Less(Orizzontale(motore.Velocita), config.VelocitaCorsa);
            Assert.Greater(Orizzontale(motore.Velocita), 0f);
        }

        [Test]
        public void StickAMeta_DimezzaLaVelocita()
        {
            var meta = new IngressoMovimento { Direzione = Vector3.forward * 0.5f };
            Ripeti(meta, ATerra, SecondiDiRegime);
            Assert.AreEqual(config.VelocitaCamminata * 0.5f, Orizzontale(motore.Velocita), Tolleranza);
        }

        [Test]
        public void Camminata_ConUnLimiteVaAlPassoDato()
        {
            var tenuto = Avanti();
            tenuto.LimiteCamminata = 1.2f;
            Ripeti(tenuto, ATerra, SecondiDiRegime);
            Assert.AreEqual(1.2f, Orizzontale(motore.Velocita), Tolleranza, "tra i popolani Lucio va al loro passo");
            Assert.AreEqual(StatoMovimento.Camminata, motore.Stato);
        }

        [Test]
        public void Camminata_UnLimiteAltoNonAccelera()
        {
            var tenuto = Avanti();
            tenuto.LimiteCamminata = config.VelocitaCamminata + 1f;
            Ripeti(tenuto, ATerra, SecondiDiRegime);
            Assert.AreEqual(config.VelocitaCamminata, Orizzontale(motore.Velocita), Tolleranza);
        }

        [Test]
        public void Corsa_IgnoraIlLimiteDellaCamminata()
        {
            var corsa = Avanti(corsa: true);
            corsa.LimiteCamminata = 1.2f;
            Ripeti(corsa, ATerra, SecondiDiRegime);
            Assert.AreEqual(config.VelocitaCorsa, Orizzontale(motore.Velocita), Tolleranza, "correndo esce dal gruppo");
        }

        [Test]
        public void RilasciandoIComandi_SiFerma()
        {
            Ripeti(Avanti(corsa: true), ATerra, SecondiDiRegime);
            Ripeti(default, ATerra, SecondiDiRegime);
            Assert.AreEqual(0f, Orizzontale(motore.Velocita), Tolleranza);
            Assert.AreEqual(StatoMovimento.Fermo, motore.Stato);
        }

        [Test]
        public void Accovacciata_SiAttivaConUnaPressioneERallenta()
        {
            motore.Aggiorna(new IngressoMovimento { AccovacciataPremuta = true }, ATerra, Passo);
            Ripeti(Avanti(), ATerra, SecondiDiRegime);
            Assert.AreEqual(StatoMovimento.Accovacciata, motore.Stato);
            Assert.AreEqual(config.VelocitaAccovacciata, Orizzontale(motore.Velocita), Tolleranza);
            Assert.AreEqual(config.AltezzaAccovacciata, motore.AltezzaCorpo, Tolleranza);
        }

        [Test]
        public void Accovacciata_SecondaPressione_SiRialza()
        {
            var premi = new IngressoMovimento { AccovacciataPremuta = true };
            motore.Aggiorna(premi, ATerra, Passo);
            motore.Aggiorna(premi, ATerra, Passo);
            Assert.IsFalse(motore.Accovacciata);
            Assert.AreEqual(config.AltezzaInPiedi, motore.AltezzaCorpo, Tolleranza);
        }

        [Test]
        public void Accovacciata_SottoUnSoffitto_NonSiRialza()
        {
            var premi = new IngressoMovimento { AccovacciataPremuta = true };
            motore.Aggiorna(premi, ATerra, Passo);
            motore.Aggiorna(premi, SottoUnSoffitto, Passo);
            Assert.IsTrue(motore.Accovacciata);
        }

        [Test]
        public void Accovacciata_CorrendoSiRialza()
        {
            motore.Aggiorna(new IngressoMovimento { AccovacciataPremuta = true }, ATerra, Passo);
            motore.Aggiorna(Avanti(corsa: true), ATerra, Passo);
            Assert.IsFalse(motore.Accovacciata);
        }

        [Test]
        public void Salto_DaVelocitaPerLAltezzaConfigurata()
        {
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, ATerra, Passo);
            var attesa = Mathf.Sqrt(2f * config.Gravita * config.AltezzaSalto);
            Assert.AreEqual(attesa, motore.Velocita.y, Tolleranza);
        }

        [Test]
        public void Salto_InAria_NonRiparte()
        {
            Ripeti(default, InAria, 1f);
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, InAria, Passo);
            Assert.Less(motore.Velocita.y, 0f);
        }

        [Test]
        public void Salto_AppenaCadutoDalBordo_ValeAncora()
        {
            motore.Aggiorna(default, ATerra, Passo);
            motore.Aggiorna(default, InAria, config.TolleranzaBordo * 0.5f);
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, InAria, Passo);
            Assert.Greater(motore.Velocita.y, 0f);
        }

        [Test]
        public void Salto_PremutoPocoPrimaDiAtterrare_ParteAllAtterraggio()
        {
            Ripeti(default, InAria, 1f);
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, InAria, Passo);
            motore.Aggiorna(default, ATerra, Passo);
            Assert.Greater(motore.Velocita.y, 0f);
        }

        [Test]
        public void Salto_UnaPressione_UnSoloSalto()
        {
            const float DurataVolo = 0.8f;
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, ATerra, Passo);
            Ripeti(default, InAria, DurataVolo);
            motore.Aggiorna(default, ATerra, Passo);
            Assert.AreEqual(-config.Aderenza, motore.Velocita.y, Tolleranza);
            Assert.AreEqual(StatoMovimento.Fermo, motore.Stato);
        }

        [Test]
        public void Salto_AppenaPartito_StatoInAria()
        {
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, ATerra, Passo);
            Assert.AreEqual(StatoMovimento.InAria, motore.Stato);
        }

        [Test]
        public void Soffitto_InterrompeLaSalita()
        {
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, ATerra, Passo);
            motore.Aggiorna(default, new Contatti { ToccaSoffitto = true, SpazioSopra = true }, Passo);
            Assert.LessOrEqual(motore.Velocita.y, 0f);
        }

        [Test]
        public void Gravita_AccumulaFinoAllaVelocitaMassimaDiCaduta()
        {
            Ripeti(default, InAria, 30f);
            Assert.AreEqual(StatoMovimento.InAria, motore.Stato);
            Assert.AreEqual(-config.VelocitaCadutaMassima, motore.Velocita.y, Tolleranza);
        }

        [Test]
        public void ATerra_SpingeLeggermenteVersoIlSuolo()
        {
            Ripeti(default, ATerra, 1f);
            Assert.AreEqual(-config.Aderenza, motore.Velocita.y, Tolleranza);
        }

        [Test]
        public void InAria_IlControlloERidotto()
        {
            var aTerra = new MotoreMovimento(config);
            aTerra.Aggiorna(Avanti(), ATerra, Passo);
            motore.Aggiorna(Avanti(), InAria, Passo);
            Assert.Less(Orizzontale(motore.Velocita), Orizzontale(aTerra.Velocita));
        }

        [Test]
        public void Orientamento_SiGiraVersoLaDirezioneDiMarcia()
        {
            var destra = new IngressoMovimento { Direzione = Vector3.right };
            Ripeti(destra, ATerra, SecondiDiRegime);
            Assert.AreEqual(90f, motore.Imbardata, Tolleranza);
        }

        [Test]
        public void Orientamento_RuotaAVelocitaLimitata()
        {
            motore.Aggiorna(new IngressoMovimento { Direzione = Vector3.back }, ATerra, Passo);
            Assert.AreEqual(config.VelocitaRotazione * Passo, Mathf.Abs(motore.Imbardata), Tolleranza);
        }

        [Test]
        public void Orientamento_DaFermoResta()
        {
            Ripeti(new IngressoMovimento { Direzione = Vector3.right }, ATerra, SecondiDiRegime);
            Ripeti(default, ATerra, SecondiDiRegime);
            Assert.AreEqual(90f, motore.Imbardata, Tolleranza);
        }

        [Test]
        public void Riprendi_UsaVelocitaEOrientamentoDati()
        {
            var lancio = new Vector3(0f, 4f, -3f);
            motore.Riprendi(lancio, 180f);
            Assert.AreEqual(0f, Vector3.Distance(lancio, motore.Velocita), Tolleranza);
            Assert.AreEqual(180f, Mathf.Abs(motore.Imbardata), Tolleranza);
        }

        [Test]
        public void Riprendi_VersoLAlto_ResteInAriaAncheSeToccaTerra()
        {
            motore.Riprendi(Vector3.up * 4f, 0f);
            motore.Aggiorna(default, ATerra, Passo);
            Assert.AreEqual(StatoMovimento.InAria, motore.Stato);
            Assert.Greater(motore.Velocita.y, 0f);
        }

        [Test]
        public void Riprendi_NonConcedeUnSaltoDalBordo()
        {
            motore.Riprendi(Vector3.zero, 0f);
            motore.Aggiorna(new IngressoMovimento { SaltoPremuto = true }, InAria, Passo);
            Assert.LessOrEqual(motore.Velocita.y, 0f);
        }
    }
}
