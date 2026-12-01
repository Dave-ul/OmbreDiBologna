using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Il pulsante Esci ha senso solo dove l'applicazione può chiudersi: nel browser no.</summary>
    public class PiattaformaTest
    {
        [TestCase(RuntimePlatform.WebGLPlayer, false)]
        [TestCase(RuntimePlatform.LinuxPlayer, true)]
        [TestCase(RuntimePlatform.WindowsPlayer, true)]
        [TestCase(RuntimePlatform.OSXPlayer, true)]
        public void EsciDisponibile_SoloFuoriDalBrowser(RuntimePlatform piattaforma, bool atteso)
        {
            Assert.AreEqual(atteso, Piattaforma.EsciDisponibile(piattaforma));
        }
    }
}
