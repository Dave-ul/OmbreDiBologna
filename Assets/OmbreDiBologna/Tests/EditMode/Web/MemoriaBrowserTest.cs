using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>L'heap wasm esiste solo nel browser: sull'Editor la lettura vale zero e non fa niente.</summary>
    public class MemoriaBrowserTest
    {
        [Test]
        public void FuoriDalBrowser_Zero()
        {
            Assert.AreEqual(0L, MemoriaBrowser.HeapWasm());
        }
    }
}
