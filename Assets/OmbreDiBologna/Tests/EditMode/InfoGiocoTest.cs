using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    public class InfoGiocoTest
    {
        [Test]
        public void LaLogicaStaNellAssemblyRuntime()
        {
            Assert.AreEqual("OmbreDiBologna", typeof(InfoGioco).Assembly.GetName().Name);
        }

        [Test]
        public void IlNomeDelGiocoEImpostato()
        {
            Assert.AreEqual("Ombre di Bologna", InfoGioco.Nome);
        }
    }
}
