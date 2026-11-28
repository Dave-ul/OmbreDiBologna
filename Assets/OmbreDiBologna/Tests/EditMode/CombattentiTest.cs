using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le due macchine del combattimento ravvicinato: Lucio che carica, para, schiva, contrattacca e barcolla, e la guardia
    /// che carica il suo colpo, lo perde se glielo parano, barcolla scoperta e cade sotto un contrattacco.
    /// </summary>
    public class CombattentiTest
    {
        const float Dt = 0.05f;
        const float Tolleranza = 1e-3f;

        ConfigCombattimento config;

        [SetUp]
        public void Prepara() => config = ScriptableObject.CreateInstance<ConfigCombattimento>();

        [TearDown]
        public void Pulisci() => Object.DestroyImmediate(config);

        static IngressoCombattimento Ingresso(bool attacco = false, bool parata = false, bool schivata = false,
            bool cambiaArma = false, bool puoAgire = true) => new()
        {
            Attacco = attacco, Parata = parata, Schivata = schivata, CambiaArma = cambiaArma, PuoAgire = puoAgire,
        };

        /// <summary>Fa avanzare a fotogrammi con lo stesso ingresso e raccoglie i colpi partiti.</summary>
        static List<ColpoLucio> Avanza(CombattenteLucio lucio, in IngressoCombattimento ingresso, float secondi)
        {
            var partiti = new List<ColpoLucio>();
            var passi = Mathf.CeilToInt(secondi / Dt);
            for (var i = 0; i < passi; i++)
            {
                var colpo = lucio.Aggiorna(ingresso, Dt);
                if (colpo.Partito) partiti.Add(colpo);
            }
            return partiti;
        }

        /// <summary>Avanza senza pressioni finché la condizione non è vera; dice se lo è diventata.</summary>
        static bool AvanzaFinChe(CombattenteLucio lucio, float secondi, Func<bool> condizione)
        {
            var passi = Mathf.CeilToInt(secondi / Dt);
            for (var i = 0; i < passi; i++)
            {
                lucio.Aggiorna(Ingresso(), Dt);
                if (condizione()) return true;
            }
            return condizione();
        }

        // --- Lucio: attacco ---

        [Test]
        public void Lucio_IlPugnaleCaricaPoiColpiscePoiRecupera()
        {
            var lucio = new CombattenteLucio(config);
            Assert.AreEqual(FaseLucio.Pronto, lucio.Fase);
            Assert.AreEqual(Arma.Pugnale, lucio.Arma);
            Assert.IsFalse(lucio.Aggiorna(Ingresso(), Dt).Partito);

            Assert.IsFalse(lucio.Aggiorna(Ingresso(attacco: true), Dt).Partito);
            Assert.IsTrue(lucio.AttaccoIniziato);
            Assert.AreEqual(FaseLucio.Anticipo, lucio.Fase);

            var partiti = Avanza(lucio, Ingresso(), config.Pugnale.Anticipo + 2f * Dt);
            Assert.AreEqual(1, partiti.Count, "un colpo solo");
            Assert.AreEqual(config.Pugnale.Danno, partiti[0].Danno, Tolleranza);
            Assert.AreEqual(Arma.Pugnale, partiti[0].Arma);
            Assert.IsFalse(partiti[0].Contrattacco);
            Assert.AreEqual(FaseLucio.Recupero, lucio.Fase);

            Avanza(lucio, Ingresso(), config.Pugnale.Recupero + 2f * Dt);
            Assert.AreEqual(FaseLucio.Pronto, lucio.Fase);
            Assert.IsFalse(lucio.AttaccoIniziato, "la bandierina vale solo nel fotogramma in cui è partito");
        }

        [Test]
        public void Lucio_LaRicaricaRimandaIlSecondoAttaccoPoiLaMemoriaLoFaPartire()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(attacco: true), Dt);
            Assert.IsTrue(AvanzaFinChe(lucio, 1f, () => lucio.Fase == FaseLucio.Recupero));
            Avanza(lucio, Ingresso(), Dt);

            lucio.Aggiorna(Ingresso(attacco: true), Dt);
            Assert.IsFalse(lucio.AttaccoIniziato, "la ricarica non è ancora passata");
            Assert.AreEqual(FaseLucio.Recupero, lucio.Fase);

            Assert.IsTrue(AvanzaFinChe(lucio, config.Pugnale.Ricarica + Dt, () => lucio.AttaccoIniziato),
                "la pressione aspetta in memoria e l'attacco parte da solo appena passa la ricarica");
        }

        [Test]
        public void Lucio_LaMemoriaSiPerdePrimaDellaFineDelRecuperoLungo()
        {
            var lucio = new CombattenteLucio(config, Arma.Spada);
            lucio.Aggiorna(Ingresso(attacco: true), Dt);
            Assert.IsTrue(AvanzaFinChe(lucio, 1f, () => lucio.Fase == FaseLucio.Recupero));

            lucio.Aggiorna(Ingresso(attacco: true), Dt);
            Assert.IsFalse(lucio.AttaccoIniziato);

            var partiti = Avanza(lucio, Ingresso(), config.MemoriaComando + config.Spada.Recupero + config.Spada.Ricarica);
            Assert.IsEmpty(partiti, "premuto troppo presto: la memoria scade durante il recupero della spada");
            Assert.AreEqual(FaseLucio.Pronto, lucio.Fase);
        }

        [Test]
        public void Lucio_CambiaArmaSoloDaPronto()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(attacco: true), Dt);
            lucio.Aggiorna(Ingresso(cambiaArma: true), Dt);
            Assert.AreEqual(Arma.Pugnale, lucio.Arma, "durante il caricamento resta l'arma di prima");

            Assert.IsTrue(AvanzaFinChe(lucio, 1f, () => lucio.Fase == FaseLucio.Pronto));
            lucio.Aggiorna(Ingresso(cambiaArma: true), Dt);
            Assert.AreEqual(Arma.Spada, lucio.Arma);

            var partiti = Avanza(lucio, Ingresso(attacco: true), config.Spada.Anticipo + 2f * Dt);
            Assert.AreEqual(1, partiti.Count);
            Assert.AreEqual(config.Spada.Danno, partiti[0].Danno, Tolleranza);
        }

        // --- Lucio: parata e contrattacco ---

        [Test]
        public void Lucio_ParataRiuscitaApreIlContrattacco()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(parata: true), Dt);
            Assert.IsTrue(lucio.ParataIniziata);
            Assert.AreEqual(FaseLucio.Parata, lucio.Fase);
            Assert.IsTrue(lucio.Impegnato);

            Assert.AreEqual(EsitoDifesa.Parato, lucio.RiceviColpo());
            Assert.AreEqual(FaseLucio.Pronto, lucio.Fase);
            Assert.IsTrue(lucio.ContrattaccoPronto);

            var partiti = Avanza(lucio, Ingresso(attacco: true), config.Pugnale.Anticipo + 2f * Dt);
            Assert.AreEqual(1, partiti.Count);
            Assert.IsTrue(partiti[0].Contrattacco);
            Assert.AreEqual(config.Pugnale.Danno * config.Pugnale.MoltiplicatoreContrattacco, partiti[0].Danno, Tolleranza);
        }

        [Test]
        public void Lucio_IlContrattaccoScadeDopoLaFinestra()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(parata: true), Dt);
            lucio.RiceviColpo();
            Avanza(lucio, Ingresso(), config.FinestraContrattacco + Dt);
            Assert.IsFalse(lucio.ContrattaccoPronto);

            var partiti = Avanza(lucio, Ingresso(attacco: true), config.Pugnale.Anticipo + 2f * Dt);
            Assert.AreEqual(1, partiti.Count);
            Assert.AreEqual(config.Pugnale.Danno, partiti[0].Danno, Tolleranza);
            Assert.IsFalse(partiti[0].Contrattacco);
        }

        [Test]
        public void Lucio_ParataTardivaNonPara()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(parata: true), Dt);
            Avanza(lucio, Ingresso(), config.Pugnale.FinestraParata + Dt);
            Assert.AreEqual(FaseLucio.RecuperoParata, lucio.Fase);
            Assert.IsTrue(lucio.Impegnato);

            Assert.AreEqual(EsitoDifesa.Colpito, lucio.RiceviColpo());
            Assert.AreEqual(FaseLucio.Barcollo, lucio.Fase);
            Assert.IsFalse(lucio.ContrattaccoPronto);
        }

        [Test]
        public void Lucio_LaParataHaLaSuaRicarica()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(parata: true), Dt);
            lucio.RiceviColpo();

            var passi = Mathf.CeilToInt(0.5f / Dt);
            for (var i = 0; i < passi; i++)
            {
                lucio.Aggiorna(Ingresso(parata: true), Dt);
                Assert.AreEqual(FaseLucio.Pronto, lucio.Fase, "la parata non si riapre prima della ricarica");
            }
            Assert.IsFalse(lucio.ParataIniziata);
        }

        // --- Lucio: schivata ---

        [Test]
        public void Lucio_LaSchivataInvulnerabilePoiNo()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(schivata: true), Dt);
            Assert.IsTrue(lucio.SchivataIniziata);
            Assert.AreEqual(FaseLucio.Schivata, lucio.Fase);
            Assert.IsFalse(lucio.Impegnato, "schivando può già rispondere");
            Assert.IsTrue(lucio.Invulnerabile);
            Assert.AreEqual(EsitoDifesa.Schivato, lucio.RiceviColpo());

            // Un solo salto oltre l'invulnerabilità, ma ancora dentro la schivata: 0,31 s su 0,35.
            lucio.Aggiorna(Ingresso(), config.InvulnerabilitaSchivata + Dt * 0.2f);
            Assert.AreEqual(FaseLucio.Schivata, lucio.Fase);
            Assert.IsFalse(lucio.Invulnerabile, "l'invulnerabilità è finita prima della schivata");
            Assert.AreEqual(EsitoDifesa.Colpito, lucio.RiceviColpo());
        }

        [Test]
        public void Lucio_LaSchivataParteAncheDalRecuperoEMaNonDalRecuperoParata()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(parata: true), Dt);
            lucio.RiceviColpo();
            lucio.Aggiorna(Ingresso(attacco: true), Dt);
            Assert.IsTrue(lucio.InContrattacco);
            Assert.IsTrue(AvanzaFinChe(lucio, 1f, () => lucio.Fase == FaseLucio.Recupero));

            lucio.Aggiorna(Ingresso(schivata: true), Dt);
            Assert.IsTrue(lucio.SchivataIniziata);
            Assert.IsFalse(lucio.InContrattacco, "schivando il contrattacco è perso");

            var altro = new CombattenteLucio(config);
            altro.Aggiorna(Ingresso(parata: true), Dt);
            Avanza(altro, Ingresso(), config.Pugnale.FinestraParata + 2f * Dt);
            Assert.AreEqual(FaseLucio.RecuperoParata, altro.Fase);
            altro.Aggiorna(Ingresso(schivata: true), Dt);
            Assert.IsFalse(altro.SchivataIniziata);
            Assert.AreEqual(FaseLucio.RecuperoParata, altro.Fase);
        }

        [Test]
        public void Lucio_LaSchivataHaLaSuaRicarica()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(schivata: true), Dt);
            Avanza(lucio, Ingresso(), config.DurataSchivata + 2f * Dt);
            Assert.AreEqual(FaseLucio.Pronto, lucio.Fase);

            lucio.Aggiorna(Ingresso(schivata: true), Dt);
            Assert.IsFalse(lucio.SchivataIniziata, "prima della ricarica non riparte");

            Avanza(lucio, Ingresso(), config.RicaricaSchivata);
            lucio.Aggiorna(Ingresso(schivata: true), Dt);
            Assert.IsTrue(lucio.SchivataIniziata);
        }

        // --- Lucio: colpi subiti e comandi ---

        [Test]
        public void Lucio_ColpitoDuranteLAnticipoBarcollaEIlColpoNonPartePiu()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(attacco: true), Dt);
            Assert.AreEqual(FaseLucio.Anticipo, lucio.Fase);

            Assert.AreEqual(EsitoDifesa.Colpito, lucio.RiceviColpo());
            Assert.AreEqual(FaseLucio.Barcollo, lucio.Fase);
            Assert.IsTrue(lucio.Impegnato);

            var partiti = Avanza(lucio, Ingresso(), config.BarcolloLucio + Dt);
            Assert.IsEmpty(partiti, "il caricamento è perso");
            Assert.AreEqual(FaseLucio.Pronto, lucio.Fase);
        }

        [Test]
        public void Lucio_SeNonPuoAgireLePressioniNonRestanoInMemoria()
        {
            var lucio = new CombattenteLucio(config);
            lucio.Aggiorna(Ingresso(attacco: true, puoAgire: false), Dt);
            Assert.IsFalse(lucio.AttaccoIniziato);
            Assert.AreEqual(FaseLucio.Pronto, lucio.Fase);

            lucio.Aggiorna(Ingresso(), Dt);
            Assert.AreEqual(FaseLucio.Pronto, lucio.Fase);

            var partiti = Avanza(lucio, Ingresso(), config.MemoriaComando + config.Pugnale.Anticipo + Dt);
            Assert.IsEmpty(partiti, "la pressione fatta mentre era occupato è persa");
        }

        [Test]
        public void Lucio_ProgressoEMpegnato()
        {
            var lucio = new CombattenteLucio(config, Arma.Spada);
            Assert.IsFalse(lucio.Impegnato, "pronto");
            Assert.AreEqual(0f, lucio.Progresso, Tolleranza);

            lucio.Aggiorna(Ingresso(attacco: true), Dt);
            Assert.IsTrue(lucio.Impegnato, "anticipo");
            Avanza(lucio, Ingresso(), config.Spada.Anticipo * 0.5f);
            Assert.AreEqual(0.5f, lucio.Progresso, Tolleranza);
        }

        // --- Guardia ---

        static List<EventoGuardia> Avanza(CombattenteGuardia guardia, float secondi)
        {
            var eventi = new List<EventoGuardia>();
            var passi = Mathf.CeilToInt(secondi / Dt);
            for (var i = 0; i < passi; i++) eventi.Add(guardia.Aggiorna(Dt));
            return eventi;
        }

        static int Conta(List<EventoGuardia> eventi, EventoGuardia tipo)
        {
            var quanti = 0;
            foreach (var evento in eventi)
                if (evento == tipo) quanti++;
            return quanti;
        }

        [Test]
        public void Guardia_AttaccoCompleto()
        {
            var guardia = new CombattenteGuardia(config);
            Assert.IsTrue(guardia.Pronta);
            Assert.AreEqual(config.SaluteGuardia, guardia.Salute, Tolleranza);
            Assert.IsTrue(guardia.IniziaAttacco());
            Assert.AreEqual(FaseCombattimento.Anticipo, guardia.Fase);
            Assert.IsTrue(guardia.Attacca);
            Assert.IsFalse(guardia.Pronta);
            Assert.IsFalse(guardia.IniziaAttacco(), "un attacco alla volta");

            var eventi = Avanza(guardia, config.ArmaGuardia.Anticipo + 2f * Dt);
            Assert.AreEqual(1, Conta(eventi, EventoGuardia.Colpisce));
            Assert.AreEqual(FaseCombattimento.Recupero, guardia.Fase);

            eventi = Avanza(guardia, config.ArmaGuardia.Recupero + 2f * Dt);
            Assert.AreEqual(1, Conta(eventi, EventoGuardia.AttaccoFinito));
            Assert.IsTrue(guardia.Pronta);
            Assert.IsFalse(guardia.Attacca);
        }

        [Test]
        public void Guardia_ParataDuranteIlColpoLaSbIlancia()
        {
            var guardia = new CombattenteGuardia(config);
            guardia.IniziaAttacco();
            Avanza(guardia, 2f * Dt);
            Assert.IsTrue(guardia.Parata());
            Assert.AreEqual(FaseCombattimento.Sbilanciata, guardia.Fase);

            var eventi = Avanza(guardia, config.SbilanciamentoGuardia + 2f * Dt);
            Assert.AreEqual(0, Conta(eventi, EventoGuardia.Colpisce), "il colpo non parte");
            Assert.AreEqual(0, Conta(eventi, EventoGuardia.AttaccoFinito));
            Assert.IsTrue(guardia.Pronta);
        }

        [Test]
        public void Guardia_ParataDuranteIlRecuperoLaSbIlancia()
        {
            var guardia = new CombattenteGuardia(config);
            guardia.IniziaAttacco();
            Avanza(guardia, config.ArmaGuardia.Anticipo + 2f * Dt);
            Assert.AreEqual(FaseCombattimento.Recupero, guardia.Fase);
            Assert.IsTrue(guardia.Parata());
            Assert.AreEqual(FaseCombattimento.Sbilanciata, guardia.Fase);
        }

        [Test]
        public void Guardia_InAttesaNonHaNienteDaParare()
        {
            var guardia = new CombattenteGuardia(config);
            Assert.IsFalse(guardia.Parata());
            Assert.AreEqual(FaseCombattimento.Attesa, guardia.Fase);
        }

        [Test]
        public void Guardia_DiFacciaBloccaIColpiSemplici()
        {
            var guardia = new CombattenteGuardia(config);
            Assert.AreEqual(EsitoColpo.Bloccato, guardia.RiceviColpo(config.Pugnale.Danno, false, true));
            Assert.AreEqual(config.SaluteGuardia, guardia.Salute, Tolleranza);
            Assert.IsFalse(guardia.GiaFerita);
            Assert.IsTrue(guardia.Pronta);
        }

        [Test]
        public void Guardia_DaDietroBarcolla()
        {
            var guardia = new CombattenteGuardia(config);
            Assert.AreEqual(EsitoColpo.Ferita, guardia.RiceviColpo(config.Pugnale.Danno, false, false));
            Assert.AreEqual(config.SaluteGuardia - config.Pugnale.Danno, guardia.Salute, Tolleranza);
            Assert.IsTrue(guardia.GiaFerita);
            Assert.AreEqual(FaseCombattimento.Barcollo, guardia.Fase);

            Avanza(guardia, config.BarcolloGuardia + 2f * Dt);
            Assert.IsTrue(guardia.Pronta);
        }

        [Test]
        public void Guardia_ChiCaricaNonParaMaIlColpoArrivaLoStesso()
        {
            var guardia = new CombattenteGuardia(config);
            guardia.IniziaAttacco();
            Avanza(guardia, 2f * Dt);

            Assert.AreEqual(EsitoColpo.Ferita, guardia.RiceviColpo(config.Pugnale.Danno, false, true));
            Assert.AreEqual(FaseCombattimento.Anticipo, guardia.Fase, "continua a caricare");

            var eventi = Avanza(guardia, config.ArmaGuardia.Anticipo);
            Assert.AreEqual(1, Conta(eventi, EventoGuardia.Colpisce));
        }

        [Test]
        public void Guardia_UnSecondoColpoNelBarcolloNonLoFaRipartire()
        {
            var guardia = new CombattenteGuardia(config);
            guardia.RiceviColpo(5f, false, false);
            Avanza(guardia, 0.2f);
            guardia.RiceviColpo(5f, false, false);
            Assert.AreEqual(FaseCombattimento.Barcollo, guardia.Fase);

            Avanza(guardia, 0.25f);
            Assert.IsTrue(guardia.Pronta, "il barcollo finisce quando doveva finire il primo");
        }

        [Test]
        public void Guardia_IlContrattaccoDelPugnaleLaAbbatte()
        {
            var guardia = new CombattenteGuardia(config);
            guardia.IniziaAttacco();
            Avanza(guardia, Dt);
            guardia.Parata();

            var danno = config.Pugnale.Danno * config.Pugnale.MoltiplicatoreContrattacco;
            Assert.AreEqual(EsitoColpo.Abbattuta, guardia.RiceviColpo(danno, true, true));
            Assert.AreEqual(0f, guardia.Salute, Tolleranza);
            Assert.IsTrue(guardia.Abbattuta);
            Assert.AreEqual(FaseCombattimento.Abbattuta, guardia.Fase);

            Assert.AreEqual(EventoGuardia.Nessuno, guardia.Aggiorna(Dt));
            Assert.IsFalse(guardia.IniziaAttacco());
            Assert.AreEqual(EsitoColpo.Nessuno, guardia.RiceviColpo(danno, true, true));
        }

        [Test]
        public void Guardia_IlContrattaccoDellaSpadaNonLaAbbatte()
        {
            var guardia = new CombattenteGuardia(config);
            guardia.IniziaAttacco();
            Avanza(guardia, Dt);
            guardia.Parata();

            var danno = config.Spada.Danno * config.Spada.MoltiplicatoreContrattacco;
            Assert.AreEqual(EsitoColpo.Ferita, guardia.RiceviColpo(danno, true, true));
            Assert.AreEqual(config.SaluteGuardia - danno, guardia.Salute, Tolleranza);
            Assert.IsFalse(guardia.Abbattuta);
            Assert.AreEqual(FaseCombattimento.Sbilanciata, guardia.Fase, "era già sbilanciata: resta com'è");
        }
    }
}
