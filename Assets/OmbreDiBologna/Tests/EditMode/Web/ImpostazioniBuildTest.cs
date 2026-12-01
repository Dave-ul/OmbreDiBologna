using System;
using NUnit.Framework;
using OmbreDiBologna.Editor;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le scelte della build Web: dove sta la cartella, come si chiama lo ZIP e come si chiama ogni file dentro lo ZIP,
    /// con l'indice in cima e le cartelle di Unity al loro posto (itch.io vuole index.html alla radice).
    /// </summary>
    public class ImpostazioniBuildTest
    {
        [Test]
        public void IndiceWeb_FinisceAllaRadiceDelloZip()
        {
            Assert.AreEqual("index.html",
                ImpostazioniBuild.PercorsoNelloZip(ImpostazioniBuild.CartellaWeb, ImpostazioniBuild.IndiceWeb));
        }

        [Test]
        public void CartelleInterne_RestanoAlLoroPosto()
        {
            Assert.AreEqual("Build/x.wasm.gz",
                ImpostazioniBuild.PercorsoNelloZip(ImpostazioniBuild.CartellaWeb,
                    ImpostazioniBuild.CartellaWeb + "/Build/x.wasm.gz"));
        }

        [Test]
        public void BarraFinaleDellaRadice_NonLasciaIlNomeVuoto()
        {
            Assert.AreEqual("index.html", ImpostazioniBuild.PercorsoNelloZip("Build/Web/", "Build/Web/index.html"));
        }

        [Test]
        public void FileFuoriDallaRadice_Rifiutato()
        {
            Assert.Throws<ArgumentException>(() =>
                ImpostazioniBuild.PercorsoNelloZip(ImpostazioniBuild.CartellaWeb, "Build/Linux/OmbreDiBologna.x86_64"));
        }

        [Test]
        public void PercorsoZip_StaInBuild()
        {
            Assert.AreEqual("Build", ImpostazioniBuild.CartellaBuild);
            Assert.AreEqual("Build/OmbreDiBologna-Web.zip", ImpostazioniBuild.PercorsoZip);
        }

        [Test]
        public void CartellaLinux_NonSiSovrapponeAQuellaWeb()
        {
            StringAssert.DoesNotStartWith(ImpostazioniBuild.CartellaWeb, ImpostazioniBuild.CartellaLinux);
            StringAssert.DoesNotStartWith(ImpostazioniBuild.CartellaLinux, ImpostazioniBuild.CartellaWeb);
        }
    }
}
