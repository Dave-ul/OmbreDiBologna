using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I parametri nell'indirizzo della pagina (nel browser la riga di comando non c'è): missione e misura, con i valori
    /// codificati e con più parametri insieme.
    /// </summary>
    public class ParametriUrlTest
    {
        const string Base = "https://ombre.itch.io/ombre-di-bologna/";

        [Test]
        public void SenzaQuery_NonTrovaNiente()
        {
            Assert.IsNull(ParametriUrl.Valore(Base, ParametriUrl.ParametroMissione));
            Assert.IsNull(ParametriUrl.Missione(Base));
        }

        [Test]
        public void UrlVuotaONulla_NonTrovaNiente()
        {
            Assert.IsNull(ParametriUrl.Missione(null));
            Assert.IsNull(ParametriUrl.Missione(""));
            Assert.IsNull(ParametriUrl.Missione("?"));
        }

        [Test]
        public void Missione_NellUrl_Letta()
        {
            Assert.AreEqual("la-notte-della-fuga", ParametriUrl.Missione(Base + "?missione=la-notte-della-fuga"));
        }

        [Test]
        public void PiuParametri_LaMissioneSiTrovaLoStesso()
        {
            Assert.AreEqual("la-notte-della-fuga",
                ParametriUrl.Missione(Base + "?misura=1&missione=la-notte-della-fuga&x=2"));
        }

        [Test]
        public void ValoreCodificato_Decodificato()
        {
            Assert.AreEqual("la notte", ParametriUrl.Missione(Base + "?missione=la%20notte"));
        }

        [Test]
        public void ChiaveDoppia_ValeLaPrima()
        {
            Assert.AreEqual("il-bando", ParametriUrl.Missione(Base + "?missione=il-bando&missione=l-ingresso-del-papa"));
        }

        [Test]
        public void Frammento_DopoLaQuery_Ignorato()
        {
            Assert.AreEqual("il-bando", ParametriUrl.Missione(Base + "?missione=il-bando#gioco"));
        }

        [Test]
        public void Misura_AccesaSoloConUno()
        {
            Assert.IsTrue(ParametriUrl.Misura(Base + "?missione=il-bando&misura=1"));
            Assert.IsFalse(ParametriUrl.Misura(Base + "?missione=il-bando"));
            Assert.IsFalse(ParametriUrl.Misura(Base + "?misura=0"));
        }

        [Test]
        public void ChiaveSoloPrefisso_NonConta()
        {
            Assert.IsNull(ParametriUrl.Valore(Base + "?missione2=il-bando", ParametriUrl.ParametroMissione));
        }
    }
}
