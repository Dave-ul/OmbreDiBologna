using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le schermate del gioco e il ritorno indietro di un livello: gioco, pausa, opzioni e mappa, con tempo e cursore da
    /// rimettere com'erano quando si torna al gioco.
    /// </summary>
    public class StatoSchermateTest
    {
        [Test]
        public void AppenaCreata_SiGioca()
        {
            var stato = new StatoSchermate();
            Assert.AreEqual(SchermataGioco.Gioco, stato.Schermata);
            Assert.IsTrue(stato.InGioco);
            Assert.IsFalse(stato.Aperta);
            Assert.IsFalse(stato.Indietro(out _));
        }

        [Test]
        public void Apri_RicordaTempoECursore()
        {
            var stato = new StatoSchermate();
            Assert.IsTrue(stato.Apri(SchermataGioco.Pausa, 0.5f, CursorLockMode.Locked, false));
            Assert.AreEqual(SchermataGioco.Pausa, stato.Schermata);
            Assert.IsTrue(stato.Aperta);
            Assert.AreEqual(0.5f, stato.TimeScaleDaRipristinare, 1e-6f);
            Assert.AreEqual(CursorLockMode.Locked, stato.CursoreDaRipristinare);
            Assert.IsFalse(stato.CursoreVisibileDaRipristinare);
        }

        [Test]
        public void ApriDueVolte_NonRiprendeIDatiDellaSeconda()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Pausa, 1f, CursorLockMode.Locked, false);
            Assert.IsFalse(stato.Apri(SchermataGioco.Mappa, 0.2f, CursorLockMode.None, true));
            Assert.AreEqual(SchermataGioco.Pausa, stato.Schermata);
            Assert.AreEqual(1f, stato.TimeScaleDaRipristinare, 1e-6f);
        }

        [Test]
        public void VaiA_RicordaDaDoveSiArriva()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Pausa, 1f, CursorLockMode.Locked, false);
            Assert.IsTrue(stato.VaiA(SchermataGioco.Opzioni));
            Assert.AreEqual(SchermataGioco.Opzioni, stato.Schermata);
            Assert.AreEqual(SchermataGioco.Pausa, stato.Precedente);
            Assert.AreEqual(1f, stato.TimeScaleDaRipristinare, 1e-6f, "cambiare schermata non tocca il ripristino");
        }

        [Test]
        public void IndietroDaOpzioni_TornaAllaPausa()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Pausa, 1f, CursorLockMode.Locked, false);
            stato.VaiA(SchermataGioco.Opzioni);
            Assert.IsTrue(stato.Indietro(out var adesso));
            Assert.AreEqual(SchermataGioco.Pausa, adesso);
            Assert.IsTrue(stato.Aperta);
        }

        [Test]
        public void IndietroDaMappaApertaConM_TornaAlGioco()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Mappa, 1f, CursorLockMode.Locked, false);
            Assert.IsTrue(stato.Indietro(out var adesso));
            Assert.AreEqual(SchermataGioco.Gioco, adesso);
            Assert.IsTrue(stato.InGioco);
        }

        [Test]
        public void IndietroDaMappaApertaDallaPausa_TornaAllaPausa()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Pausa, 1f, CursorLockMode.Locked, false);
            stato.VaiA(SchermataGioco.Mappa);
            Assert.IsTrue(stato.Indietro(out _));
            Assert.AreEqual(SchermataGioco.Pausa, stato.Schermata);
        }

        [Test]
        public void IndietroDaiComandi_TornaAllaPausa()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Pausa, 1f, CursorLockMode.Locked, false);
            Assert.IsTrue(stato.VaiA(SchermataGioco.Comandi));
            Assert.AreEqual(SchermataGioco.Comandi, stato.Schermata);

            Assert.IsTrue(stato.Indietro(out var adesso));
            Assert.AreEqual(SchermataGioco.Pausa, adesso);
            Assert.AreEqual(1f, stato.TimeScaleDaRipristinare, 1e-6f, "i comandi non cambiano il ripristino");
        }

        [Test]
        public void IndietroDaPausa_TornaAlGiocoConIlRipristino()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Pausa, 0.75f, CursorLockMode.Confined, true);
            Assert.IsTrue(stato.Indietro(out var adesso));
            Assert.AreEqual(SchermataGioco.Gioco, adesso);
            Assert.AreEqual(0.75f, stato.TimeScaleDaRipristinare, 1e-6f);
            Assert.AreEqual(CursorLockMode.Confined, stato.CursoreDaRipristinare);
            Assert.IsTrue(stato.CursoreVisibileDaRipristinare);
        }

        [Test]
        public void Chiudi_RidàIlRipristinoUnaVoltaSola()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Pausa, 1f, CursorLockMode.Locked, false);
            Assert.IsTrue(stato.Chiudi(out var ripristino));
            Assert.AreEqual(1f, ripristino.TimeScale, 1e-6f);
            Assert.AreEqual(CursorLockMode.Locked, ripristino.Cursore);
            Assert.IsFalse(stato.Aperta);
            Assert.IsFalse(stato.Chiudi(out _));
        }

        [Test]
        public void VaiA_TornandoInGioco_ServeChiudere()
        {
            var stato = new StatoSchermate();
            stato.Apri(SchermataGioco.Pausa, 1f, CursorLockMode.Locked, false);
            Assert.IsTrue(stato.VaiA(SchermataGioco.Opzioni));
            Assert.IsFalse(stato.VaiA(SchermataGioco.Opzioni), "era già lì");
        }
    }
}
