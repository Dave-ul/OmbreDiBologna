using System.Linq;
using NUnit.Framework;
using OmbreDiBologna.Editor;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class FigureFermeTest
    {
        const string NomeProva = "TestFollaFerma";
        GameObject radice;

        [SetUp] public void Prepara() => radice = new GameObject("prova");

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(radice);
            foreach (var guid in AssetDatabase.FindAssets(NomeProva, new[] { FollaFerma.Cartella }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
        }

        /// <summary>Il builder della città svuota la cartella delle mesh unite: le folle salvate lì sparivano dalla scena.</summary>
        [Test]
        public void LeMeshDelleFolleStannoFuoriDallaCartellaCheIlBuilderSvuota() =>
            StringAssert.DoesNotStartWith(ArchivioMeshUnite.Cartella, FollaFerma.Cartella);

        [Test]
        public void LaFollaFermaTienePopolaniEDueLivelliPerBlocco()
        {
            var folla = new FollaFerma(radice.transform, AssetGenerati.Configurazione<ConfigFolla>("ConfigFolla"), 0);
            for (var i = 0; i < 6; i++) folla.Aggiungi(new Vector3(i * 4f, 0f, 0f), 0f, 1.6f, RuoloFigura.Popolano, 0, PosaFigura.Parla);
            var (blocchi, vertici) = folla.Unisci(NomeProva);
            Assert.AreEqual(6, radice.GetComponentsInChildren<Popolano>().Length);
            Assert.AreEqual(3, blocchi);
            Assert.Greater(vertici, 0);
            Assert.AreEqual(0, radice.GetComponentsInChildren<Collider>().Length);
            foreach (var gruppo in radice.GetComponentsInChildren<LODGroup>())
            {
                var livelli = gruppo.GetLODs();
                Assert.AreEqual(2, livelli.Length);
                Assert.Greater(livelli[0].screenRelativeTransitionHeight, livelli[1].screenRelativeTransitionHeight);
                var mesh = livelli.Select(l => l.renderers[0].GetComponent<MeshFilter>().sharedMesh).ToArray();
                Assert.Greater(mesh[0].GetIndexCount(0), mesh[1].GetIndexCount(0) * 3);
                Assert.AreEqual(24, mesh[0].GetVertexBufferStride(0));
            }
        }

        [Test]
        public void FollaVuotaSiRifiuta() => Assert.Throws<System.InvalidOperationException>(() =>
            new FollaFerma(radice.transform, AssetGenerati.Configurazione<ConfigFolla>("ConfigFolla"), 0).Unisci(NomeProva));

        [TestCase(TipoCavallo.Cavallo)]
        [TestCase(TipoCavallo.Mula)]
        public void LaCavalcaturaHaZoccoliATerraEMaterialeComune(TipoCavallo tipo)
        {
            var cavallo = CostruttoreCavalli.Metti(radice.transform, tipo);
            var pelli = cavallo.GetComponentsInChildren<SkinnedMeshRenderer>();
            Assert.AreEqual(2, pelli.Length);
            Assert.AreEqual(1, pelli.Select(p => p.sharedMaterial).Distinct().Count());
            Assert.AreEqual(0f, pelli[0].sharedMesh.bounds.min.y, 0.02f);
            Assert.Less(pelli[0].sharedMesh.GetIndexCount(0) / 3, 1500);
            Assert.Less(pelli[1].sharedMesh.GetIndexCount(0) / 3, CostruttoreFigure.Config().TriangoliLod1);
            Assert.Greater(cavallo.GetComponent<SedutaCavallo>().Punto.y, 1f);
        }

        [Test]
        public void IlPapaSiedeSullaMula()
        {
            var mula = CostruttoreCavalli.MettiMulaDelPapa(radice.transform);
            var livelli = mula.GetComponent<LODGroup>().GetLODs();
            var seduta = mula.GetComponent<SedutaCavallo>().Punto;
            foreach (var livello in livelli)
            {
                Assert.AreEqual(2, livello.renderers.Length);
                var papa = livello.renderers[1].GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.Greater(papa.max.y, seduta.y + 0.6f);
                Assert.Greater(papa.size.x, 0.5f);
            }
        }
    }
}
