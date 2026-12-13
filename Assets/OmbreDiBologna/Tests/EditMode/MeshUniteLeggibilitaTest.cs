using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using OmbreDiBologna.Editor;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Le mesh unite che si vedono e basta ("Aspetto", folle ferme, piazze) si salvano senza la copia dei vertici in
    /// memoria: in Play mode la CPU non le tiene. Quelle dei MeshCollider (le "_Collisioni") e il suolo devono restare
    /// leggibili, se no la fisica non le cuoce.
    /// </summary>
    public class MeshUniteLeggibilitaTest
    {
        const string NomeVisiva = "ProvaMeshVisiva";
        const string NomeCollisioni = "ProvaMeshCollisioni";

        static string Percorso(string nome) => $"{ArchivioMeshUnite.Cartella}/{nome}.asset";

        [TearDown]
        public void Pulisci()
        {
            AssetDatabase.DeleteAsset(Percorso(NomeVisiva));
            AssetDatabase.DeleteAsset(Percorso(NomeCollisioni));
        }

        static UnioneMesh Triangolo()
        {
            var unione = new UnioneMesh();
            var vertici = new[] { Vector3.zero, Vector3.right, Vector3.up };
            var normali = new[] { Vector3.forward, Vector3.forward, Vector3.forward };
            unione.Aggiungi(0, vertici, normali, new[] { Vector2.zero, Vector2.right, Vector2.up }, new[] { 0, 1, 2 },
                Matrix4x4.identity);
            return unione;
        }

        [Test]
        public void LaMeshVisivaNonSiLegge()
        {
            var archivio = new ArchivioMeshUnite();
            var mesh = archivio.Salva(Triangolo(), NomeVisiva);

            Assert.IsNotNull(mesh, "la mesh non è stata salvata");
            Assert.IsFalse(mesh.isReadable, "la mesh solo visiva deve restare non leggibile");
            StringAssert.Contains("m_IsReadable: 0", File.ReadAllText(Percorso(NomeVisiva)),
                "nell'asset salvato i vertici non devono avere la copia per la CPU");
        }

        [Test]
        public void LaMeshDichiarataLeggibileRestaLeggibile()
        {
            var archivio = new ArchivioMeshUnite();
            var mesh = archivio.Salva(Triangolo(), NomeVisiva, leggibile: true);

            Assert.IsTrue(mesh.isReadable, "il suolo è visibile e collider insieme: deve restare leggibile");
            StringAssert.Contains("m_IsReadable: 1", File.ReadAllText(Percorso(NomeVisiva)));
        }

        [Test]
        public void LeCollisioniSiLeggono()
        {
            var archivio = new ArchivioMeshUnite();
            var collisione = new Mesh { name = NomeCollisioni };
            collisione.SetVertices(new List<Vector3> { Vector3.zero, Vector3.right, Vector3.up });
            collisione.SetTriangles(new[] { 0, 1, 2 }, 0);

            archivio.SalvaCollisioni(new[] { collisione }, NomeCollisioni);

            var salvata = AssetDatabase.LoadAssetAtPath<Mesh>(Percorso(NomeCollisioni));
            Assert.IsNotNull(salvata, "l'asset delle collisioni non c'è");
            Assert.IsTrue(salvata.isReadable, "i MeshCollider leggono i vertici");
        }
    }
}
