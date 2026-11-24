using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Muro sul piano z = 0 che guarda verso -Z: Nerina sta a z negativo e guarda +Z.</summary>
    public class MacchinaArrampicataTest
    {
        const float Tolleranza = 1e-3f;
        const float Passo = 1f / 60f;
        const float QuotaPrimo = 2f;

        ConfigArrampicata config;
        MacchinaArrampicata macchina;
        List<PresaAppiglio> appigli;

        [SetUp]
        public void Prepara()
        {
            config = ScriptableObject.CreateInstance<ConfigArrampicata>();
            macchina = new MacchinaArrampicata(config);
            appigli = new List<PresaAppiglio>();
        }

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static PresaAppiglio Presa(int id, float x, float y, float larghezza = 0f, bool sommita = false) =>
            new(id, new Vector3(x, y, 0f), Vector3.back, larghezza, sommita);

        Vector3 PiediConLeManiSu(Vector3 punto) =>
            punto + Vector3.back * config.DistanzaDalMuro - Vector3.up * config.AltezzaMani;

        IngressoArrampicata Libero(Vector3 piedi, bool aTerra = false, Vector3? avanti = null) => new()
        {
            ATerra = aTerra,
            Piedi = piedi,
            Avanti = avanti ?? Vector3.forward,
            Vicini = appigli,
        };

        IngressoArrampicata Appesa(Vector2 direzione = default, bool salto = false, bool lascia = false) => new()
        {
            Direzione = direzione,
            SaltoPremuto = salto,
            LasciaPremuto = lascia,
            Vicini = appigli,
        };

        void Ripeti(IngressoArrampicata ingresso, float secondi)
        {
            for (var t = 0f; t < secondi; t += Passo) macchina.Aggiorna(ingresso, Passo);
        }

        void AggrappaA(PresaAppiglio presa)
        {
            appigli.Add(presa);
            macchina.Aggiorna(Libero(PiediConLeManiSu(presa.Centro)), Passo);
            Ripeti(Appesa(), config.DurataAggancio + Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato, "Nerina doveva essere aggrappata");
        }

        [Test]
        public void ATerra_NonSiAggrappa()
        {
            appigli.Add(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Libero(PiediConLeManiSu(appigli[0].Centro), aTerra: true), Passo);
            Assert.AreEqual(StatoArrampicata.ATerra, macchina.Stato);
        }

        [Test]
        public void InAria_SenzaAppigli_EInCaduta()
        {
            macchina.Aggiorna(Libero(Vector3.up * 3f), Passo);
            Assert.AreEqual(StatoArrampicata.InCaduta, macchina.Stato);
        }

        [Test]
        public void InAria_VicinoAUnAppiglio_SiAggancia()
        {
            appigli.Add(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Libero(PiediConLeManiSu(appigli[0].Centro) + Vector3.down * 0.3f), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
            Ripeti(Appesa(), config.DurataAggancio + Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato);
            Assert.AreEqual(1, macchina.Presa.Id);
            Assert.AreEqual(0f, Vector3.Distance(PiediConLeManiSu(appigli[0].Centro), macchina.PosizioneCorpo), Tolleranza);
        }

        [Test]
        public void InAria_DiSpalleAlMuro_NonSiAggrappa()
        {
            appigli.Add(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Libero(PiediConLeManiSu(appigli[0].Centro), avanti: Vector3.back), Passo);
            Assert.AreEqual(StatoArrampicata.InCaduta, macchina.Stato);
        }

        [Test]
        public void InAria_LontanoDagliAppigli_NonSiAggrappa()
        {
            appigli.Add(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Libero(PiediConLeManiSu(appigli[0].Centro) + Vector3.back * 2f), Passo);
            Assert.AreEqual(StatoArrampicata.InCaduta, macchina.Stato);
        }

        [Test]
        public void Aggrappata_GuardaIlMuro()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, macchina.Imbardata), Tolleranza);
        }

        [Test]
        public void Aggrappata_SenzaComandi_RestaFerma()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            var prima = macchina.PosizioneCorpo;
            Ripeti(Appesa(), 1f);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato);
            Assert.AreEqual(0f, Vector3.Distance(prima, macchina.PosizioneCorpo), Tolleranza);
        }

        [Test]
        public void Su_PassaAllAppiglioSopra()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + 1.2f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appesa(Vector2.up), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
            Ripeti(Appesa(), 1f);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Giu_PassaAllAppiglioSotto()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo));
            AggrappaA(Presa(1, 0f, QuotaPrimo + 1.2f));
            Ripeti(Appesa(Vector2.down), Passo);
            Ripeti(Appesa(), 1f);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Su_SenzaAppigliSopra_RestaFerma()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Ripeti(Appesa(Vector2.up), 1f);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato);
            Assert.AreEqual(1, macchina.Presa.Id);
        }

        [Test]
        public void Lato_SuUnaCornice_ScivolaLungoLaCornice()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo, larghezza: 4f));
            const float secondi = 0.5f;
            var prima = macchina.PosizioneCorpo.x;
            Ripeti(Appesa(Vector2.right), secondi);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato);
            Assert.AreEqual(prima + config.VelocitaLaterale * secondi, macchina.PosizioneCorpo.x, config.VelocitaLaterale * Passo);
        }

        [Test]
        public void Lato_AllaFineDellaCornice_PassaAllaVicina()
        {
            appigli.Add(Presa(2, 1f, QuotaPrimo));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Ripeti(Appesa(Vector2.right), Passo);
            Ripeti(Appesa(), 1f);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Passo_OltreLaPortata_NonParte()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + config.PassoMassimo + 0.5f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Ripeti(Appesa(Vector2.up), 1f);
            Assert.AreEqual(1, macchina.Presa.Id);
        }

        [Test]
        public void Salto_RaggiungeUnAppiglioLontano()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + config.PassoMassimo + 0.5f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appesa(Vector2.up, salto: true), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
            Ripeti(Appesa(), config.DurataSalto + Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Salto_SenzaDirezione_VaVersoLAlto()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + 2f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appesa(salto: true), Passo);
            Ripeti(Appesa(), config.DurataSalto + Passo);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Salto_OltreLaPortata_ResteAggrappata()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + config.RaggioSalto + 0.5f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appesa(Vector2.up, salto: true), Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato);
            Assert.AreEqual(1, macchina.Presa.Id);
        }

        [Test]
        public void SaltoAllIndietro_SiStaccaDalMuro()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appesa(Vector2.down, salto: true), Passo);
            Assert.AreEqual(StatoArrampicata.InCaduta, macchina.Stato);
            Assert.IsTrue(macchina.AppenaLiberata);
            Assert.AreEqual(-config.SpintaIndietro, macchina.VelocitaRilascio.z, Tolleranza);
            Assert.AreEqual(config.SpintaSu, macchina.VelocitaRilascio.y, Tolleranza);
            Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(0f, macchina.Imbardata)), Tolleranza);
        }

        [Test]
        public void Lascia_NonSiRiaggrappaFinoATerra()
        {
            var presa = Presa(1, 0f, QuotaPrimo);
            AggrappaA(presa);
            macchina.Aggiorna(Appesa(lascia: true), Passo);
            Assert.AreEqual(StatoArrampicata.InCaduta, macchina.Stato);
            Assert.IsTrue(macchina.AppenaLiberata);

            Ripeti(Libero(PiediConLeManiSu(presa.Centro)), config.PausaDopoRilascio * 2f);
            Assert.AreEqual(StatoArrampicata.InCaduta, macchina.Stato);
            Assert.IsFalse(macchina.AppenaLiberata);

            macchina.Aggiorna(Libero(Vector3.zero, aTerra: true), Passo);
            macchina.Aggiorna(Libero(PiediConLeManiSu(presa.Centro)), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
        }

        [Test]
        public void Lascia_InAcqua_PermettiPresa_SiRiaggrappa()
        {
            var presa = Presa(1, 0f, QuotaPrimo);
            AggrappaA(presa);
            macchina.Aggiorna(Appesa(lascia: true), Passo);
            Ripeti(Libero(Vector3.down * 3f), config.PausaDopoRilascio * 2f);

            macchina.PermettiPresa();
            macchina.Aggiorna(Libero(PiediConLeManiSu(presa.Centro)), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
        }

        [Test]
        public void SaltoAllIndietro_DopoLaPausaSiPuoRiaggrappare()
        {
            var presa = Presa(1, 0f, QuotaPrimo);
            AggrappaA(presa);
            macchina.Aggiorna(Appesa(Vector2.down, salto: true), Passo);

            macchina.Aggiorna(Libero(PiediConLeManiSu(presa.Centro)), Passo);
            Assert.AreEqual(StatoArrampicata.InCaduta, macchina.Stato);

            Ripeti(Libero(PiediConLeManiSu(presa.Centro)), config.PausaDopoRilascio + Passo);
            Assert.AreNotEqual(StatoArrampicata.InCaduta, macchina.Stato);
        }

        [Test]
        public void Sommita_Su_ScavalcaEFinisceATerraSopraIlMuro()
        {
            var bordo = Presa(1, 0f, QuotaPrimo, larghezza: 4f, sommita: true);
            AggrappaA(bordo);
            macchina.Aggiorna(Appesa(Vector2.up), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);

            var liberata = false;
            for (var t = 0f; !liberata && t < config.DurataScavalco + Passo; t += Passo)
            {
                macchina.Aggiorna(Appesa(), Passo);
                liberata |= macchina.AppenaLiberata;
            }
            Assert.AreEqual(StatoArrampicata.ATerra, macchina.Stato);
            Assert.IsTrue(liberata);
            Assert.AreEqual(Vector3.zero, macchina.VelocitaRilascio);
            Assert.AreEqual(QuotaPrimo, macchina.PosizioneCorpo.y, Tolleranza);
            Assert.AreEqual(config.ProfonditaScavalco, macchina.PosizioneCorpo.z, Tolleranza);
        }

        [Test]
        public void SenzaSommita_Su_NonScavalca()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo, larghezza: 4f));
            Ripeti(Appesa(Vector2.up), 1f);
            Assert.AreEqual(StatoArrampicata.Aggrappata, macchina.Stato);
        }

        [Test]
        public void InSalita_IgnoraIComandi()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + 1.2f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appesa(Vector2.up), Passo);
            macchina.Aggiorna(Appesa(lascia: true), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
        }

        [Test]
        public void Appesa_EVeraSoloAggrappataOInSalita()
        {
            Assert.IsFalse(macchina.Appesa);
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Assert.IsTrue(macchina.Appesa);
        }
    }
}
