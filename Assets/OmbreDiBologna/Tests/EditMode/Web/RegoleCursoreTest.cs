using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il puntatore nel browser: Esc lo toglie senza che il gioco veda il tasto, quindi se il blocco cade da solo mentre
    /// si gioca la pausa si apre; se l'ha tolto il gioco (pausa, uscita) no, e sul desktop non cambia niente.
    /// </summary>
    public class RegoleCursoreTest
    {
        [Test]
        public void Browser_BloccoPersoGiocando_ApreLaPausa()
        {
            Assert.IsTrue(RegoleCursore.ApriPausa(CursorLockMode.Locked, CursorLockMode.None,
                toltoDaNoi: false, schermataAperta: false, browser: true));
        }

        [Test]
        public void Desktop_BloccoPerso_NonApreNiente()
        {
            Assert.IsFalse(RegoleCursore.ApriPausa(CursorLockMode.Locked, CursorLockMode.None,
                toltoDaNoi: false, schermataAperta: false, browser: false));
        }

        [Test]
        public void ToltoDaNoi_NonApreLaPausa()
        {
            Assert.IsFalse(RegoleCursore.ApriPausa(CursorLockMode.Locked, CursorLockMode.None,
                toltoDaNoi: true, schermataAperta: false, browser: true));
        }

        [Test]
        public void SchermataGiaAperta_NonRiApreLaPausa()
        {
            Assert.IsFalse(RegoleCursore.ApriPausa(CursorLockMode.Locked, CursorLockMode.None,
                toltoDaNoi: false, schermataAperta: true, browser: true));
        }

        [Test]
        public void CursoreGiaLibero_NonEUnCambio()
        {
            Assert.IsFalse(RegoleCursore.ApriPausa(CursorLockMode.None, CursorLockMode.None,
                toltoDaNoi: false, schermataAperta: false, browser: true));
        }

        [Test]
        public void CursoreRicatturato_NonApreLaPausa()
        {
            Assert.IsFalse(RegoleCursore.ApriPausa(CursorLockMode.None, CursorLockMode.Locked,
                toltoDaNoi: false, schermataAperta: false, browser: true));
        }

        [Test]
        public void ConfinatoNelBrowser_ApreLaPausaComeLibero()
        {
            Assert.IsTrue(RegoleCursore.ApriPausa(CursorLockMode.Locked, CursorLockMode.Confined,
                toltoDaNoi: false, schermataAperta: false, browser: true));
        }
    }
}
