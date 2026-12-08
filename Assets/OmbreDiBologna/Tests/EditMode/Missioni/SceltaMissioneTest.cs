using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>La missione che parte: riga di comando e menu prima, poi il salvataggio, altrimenti la prima dell'elenco.</summary>
    public class SceltaMissioneTest
    {
        [Test]
        public void SenzaRichieste_ParteLaPrima()
        {
            Assert.AreEqual(MissioniDelGioco.IdIlBando,
                SceltaMissione.Scegli(null, null, MissioniDelGioco.Ordine));
        }

        [Test]
        public void SalvataggioValido_RiprendeQuellaMissione()
        {
            Assert.AreEqual(MissioniDelGioco.IdLaNotteDellaFuga,
                SceltaMissione.Scegli(null, MissioniDelGioco.IdLaNotteDellaFuga, MissioniDelGioco.Ordine));
        }

        [Test]
        public void SalvataggioSconosciuto_RiparteDallaPrima()
        {
            Assert.AreEqual(MissioniDelGioco.IdIlBando,
                SceltaMissione.Scegli(null, "missione-inventata", MissioniDelGioco.Ordine));
        }

        [Test]
        public void RichiestaValida_VinceSulSalvataggio()
        {
            Assert.AreEqual(MissioniDelGioco.IdLaNotteDellaFuga,
                SceltaMissione.Scegli(MissioniDelGioco.IdLaNotteDellaFuga, MissioniDelGioco.IdIlBando, MissioniDelGioco.Ordine));
        }

        [Test]
        public void RichiestaSconosciuta_UsaIlSalvataggio()
        {
            Assert.AreEqual(MissioniDelGioco.IdLaNotteDellaFuga,
                SceltaMissione.Scegli("missione-inventata", MissioniDelGioco.IdLaNotteDellaFuga, MissioniDelGioco.Ordine));
        }

        [Test]
        public void SuccessivaDopoLaPrima_EQuellaDellaFuga()
        {
            Assert.AreEqual(MissioniDelGioco.IdLaNotteDellaFuga, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlBando));
            Assert.AreEqual(MissioniDelGioco.IdLIngressoDelPapa, MissioniDelGioco.Successiva(MissioniDelGioco.IdLaNotteDellaFuga));
            Assert.AreEqual(MissioniDelGioco.IdIlLumeDellAsinelli, MissioniDelGioco.Successiva(MissioniDelGioco.IdLIngressoDelPapa));
            Assert.AreEqual(MissioniDelGioco.IdIlGuasto, MissioniDelGioco.Successiva(MissioniDelGioco.IdIlLumeDellAsinelli));
        }

        [Test]
        public void LaFugaRiuscita_PassaAllIngressoDelPapa()
        {
            Assert.AreEqual(MissioniDelGioco.IdLIngressoDelPapa,
                SceltaMissione.Scegli(null, MissioniDelGioco.IdLIngressoDelPapa, MissioniDelGioco.Ordine));
            Assert.AreEqual(MissioniDelGioco.IdLIngressoDelPapa,
                SceltaMissione.Scegli(MissioniDelGioco.IdLIngressoDelPapa, MissioniDelGioco.IdIlBando, MissioniDelGioco.Ordine));
        }
    }
}
