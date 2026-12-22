using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Muro sul piano z = 0 che guarda verso -Z: Lucio sta a z negativo e guarda +Z.</summary>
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

        IngressoArrampicata Appeso(Vector2 direzione = default, bool salto = false, bool lascia = false) => new()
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
            Ripeti(Appeso(), config.DurataAggancio + Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato, "Lucio doveva essere aggrappato");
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
            Ripeti(Appeso(), config.DurataAggancio + Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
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
        public void Aggrappato_GuardaIlMuro()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, macchina.Imbardata), Tolleranza);
        }

        [Test]
        public void Aggrappato_SenzaComandi_RestaFerma()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            var prima = macchina.PosizioneCorpo;
            Ripeti(Appeso(), 1f);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.AreEqual(0f, Vector3.Distance(prima, macchina.PosizioneCorpo), Tolleranza);
        }

        [Test]
        public void Su_PassaAllAppiglioSopra()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + 1.2f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appeso(Vector2.up), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
            Ripeti(Appeso(), 1f);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Giu_PassaAllAppiglioSotto()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo));
            AggrappaA(Presa(1, 0f, QuotaPrimo + 1.2f));
            Ripeti(Appeso(Vector2.down), Passo);
            Ripeti(Appeso(), 1f);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Su_SenzaAppigliSopra_RestaFerma()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Ripeti(Appeso(Vector2.up), 1f);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.AreEqual(1, macchina.Presa.Id);
        }

        [Test]
        public void Lato_SuUnaCornice_ScivolaLungoLaCornice()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo, larghezza: 4f));
            const float secondi = 0.5f;
            var prima = macchina.PosizioneCorpo.x;
            Ripeti(Appeso(Vector2.right), secondi);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.AreEqual(prima + config.VelocitaLaterale * secondi, macchina.PosizioneCorpo.x, config.VelocitaLaterale * Passo);
        }

        [Test]
        public void Lato_AllaFineDellaCornice_PassaAllaVicina()
        {
            appigli.Add(Presa(2, 1f, QuotaPrimo));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Ripeti(Appeso(Vector2.right), Passo);
            Ripeti(Appeso(), 1f);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Passo_OltreLaPortata_NonParte()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + config.PassoMassimo + 0.5f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Ripeti(Appeso(Vector2.up), 1f);
            Assert.AreEqual(1, macchina.Presa.Id);
        }

        [Test]
        public void Salto_RaggiungeUnAppiglioLontano()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + config.PassoMassimo + 0.5f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appeso(Vector2.up, salto: true), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
            Ripeti(Appeso(), config.DurataSalto + Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Salto_SenzaDirezione_VaVersoLAlto()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + 2f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appeso(salto: true), Passo);
            Ripeti(Appeso(), config.DurataSalto + Passo);
            Assert.AreEqual(2, macchina.Presa.Id);
        }

        [Test]
        public void Salto_OltreLaPortata_ResteAggrappato()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + config.RaggioSalto + 0.5f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appeso(Vector2.up, salto: true), Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.AreEqual(1, macchina.Presa.Id);
        }

        [Test]
        public void SaltoAllIndietro_SiStaccaDalMuro()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appeso(Vector2.down, salto: true), Passo);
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
            macchina.Aggiorna(Appeso(lascia: true), Passo);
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
            macchina.Aggiorna(Appeso(lascia: true), Passo);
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
            macchina.Aggiorna(Appeso(Vector2.down, salto: true), Passo);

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
            macchina.Aggiorna(Appeso(Vector2.up), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);

            var liberata = false;
            for (var t = 0f; !liberata && t < config.DurataScavalco + Passo; t += Passo)
            {
                macchina.Aggiorna(Appeso(), Passo);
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
            Ripeti(Appeso(Vector2.up), 1f);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
        }

        [Test]
        public void InSalita_IgnoraIComandi()
        {
            appigli.Add(Presa(2, 0f, QuotaPrimo + 1.2f));
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            macchina.Aggiorna(Appeso(Vector2.up), Passo);
            macchina.Aggiorna(Appeso(lascia: true), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
        }

        [Test]
        public void Appeso_EVeroSoloAggrappatoOInSalita()
        {
            Assert.IsFalse(macchina.Appeso);
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            Assert.IsTrue(macchina.Appeso);
        }

        [Test]
        public void Progresso_AggrappatoEZeroESaleLungoIlTragitto()
        {
            AggrappaConPresaSopra(out var presa2);
            Assert.AreEqual(0f, macchina.Progresso);

            var arrivo = presa2.Punto(0f) + presa2.Normale * config.DistanzaDalMuro - Vector3.up * config.AltezzaMani;
            var durata = Mathf.Max(Vector3.Distance(macchina.PosizioneCorpo, arrivo) / config.VelocitaArrampicata, config.DurataMinimaPasso);
            macchina.Aggiorna(Appeso(Vector2.up), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
            Assert.AreEqual(0f, macchina.Progresso, Tolleranza);

            macchina.Aggiorna(Appeso(), durata * 0.5f);
            Assert.AreEqual(0.5f, macchina.Progresso, Tolleranza);

            macchina.Aggiorna(Appeso(), durata * 0.5f + Passo);
            Assert.AreEqual(StatoArrampicata.Aggrappato, macchina.Stato);
            Assert.AreEqual(0f, macchina.Progresso, Tolleranza, "da aggrappato il tragitto è finito");
        }

        void AggrappaConPresaSopra(out PresaAppiglio presa2)
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo));
            presa2 = Presa(2, 0f, QuotaPrimo + 1.2f);
            appigli.Add(presa2);
        }

        [Test]
        public void VersoSommita_SoloDuranteLoScavalco()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo, larghezza: 4f, sommita: true));
            Assert.IsFalse(macchina.VersoSommita);

            macchina.Aggiorna(Appeso(Vector2.up), Passo);
            Assert.AreEqual(StatoArrampicata.InSalita, macchina.Stato);
            Assert.IsTrue(macchina.VersoSommita);

            macchina.Aggiorna(Appeso(), config.DurataScavalco * 0.5f);
            Assert.IsTrue(macchina.VersoSommita);
            Assert.AreEqual(0.5f, macchina.Progresso, Tolleranza);

            macchina.Aggiorna(Appeso(), config.DurataScavalco * 0.5f + Passo);
            Assert.AreEqual(StatoArrampicata.ATerra, macchina.Stato);
            Assert.IsFalse(macchina.VersoSommita, "finito lo scavalco non c'è più un'ascesa in corso");
            Assert.AreEqual(0f, macchina.Progresso, Tolleranza);
        }

        [Test]
        public void DirezioneSpostamento_SegueIlLatoLungoIlMuroETornaAZero()
        {
            AggrappaA(Presa(1, 0f, QuotaPrimo, larghezza: 4f));
            Assert.AreEqual(0, macchina.DirezioneSpostamento);

            macchina.Aggiorna(Appeso(Vector2.right), Passo);
            Assert.AreEqual(1, macchina.DirezioneSpostamento);
            macchina.Aggiorna(Appeso(Vector2.left), Passo);
            Assert.AreEqual(-1, macchina.DirezioneSpostamento);
            macchina.Aggiorna(Appeso(), Passo);
            Assert.AreEqual(0, macchina.DirezioneSpostamento);

            appigli.Add(Presa(2, 0f, QuotaPrimo + 1.2f));
            macchina.Aggiorna(Appeso(Vector2.up), Passo);
            Assert.AreEqual(0, macchina.DirezioneSpostamento, "salendo in verticale non ci si sposta di lato");
        }
    }
}
