using System.Linq;
using NUnit.Framework;
using OmbreDiBologna.Editor;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I prefab delle figure (passo B delle animazioni): niente perni o <c>OssaDaPerni</c> rimasti, un solo
    /// <see cref="AnimatoreFigura"/> e il controller delle animazioni assegnato all'Animator.
    /// </summary>
    public class PrefabFigureTest
    {
        [Test]
        public void Prefab_UnaSolaAnimazioneENientePerni()
        {
            var guid = AssetDatabase.FindAssets("t:Prefab", new[] { CostruttoreFigure.Cartella });
            Assert.IsNotEmpty(guid, $"nessun prefab in {CostruttoreFigure.Cartella}");
            var controllati = 0;
            foreach (var g in guid)
            {
                var percorso = AssetDatabase.GUIDToAssetPath(g);
                // I cavalli non hanno animazioni: il controllo vale per le persone.
                if (percorso.StartsWith(CostruttoreFigure.Cartella + "/Cavalli/")) continue;
                var go = PrefabUtility.LoadPrefabContents(percorso);
                try
                {
                    // Le versioni vecchie non sono in nessuna scena: il costruttore le rifà quando servono.
                    if (!go.TryGetComponent<VersioneFigura>(out var versione) || versione.Versione != ConfigFigure.VersioneCorrente) continue;
                    controllati++;
                    var nomi = go.GetComponentsInChildren<Component>(true)
                        .Where(c => c != null)
                        .Select(c => c.GetType().Name)
                        .ToArray();
                    Assert.IsFalse(nomi.Any(n => n == "OssaDaPerni"), $"{percorso}: resta OssaDaPerni");
                    var animatori = go.GetComponentsInChildren<AnimatoreFigura>(true);
                    Assert.AreEqual(1, animatori.Length, $"{percorso}: un solo AnimatoreFigura");
                    var animator = go.GetComponentInChildren<Animator>(true);
                    Assert.IsNotNull(animator, $"{percorso}: manca l'Animator");
                    Assert.IsNotNull(animator.runtimeAnimatorController, $"{percorso}: controller non assegnato");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(go);
                }
            }
            Assert.Greater(controllati, 0, "nessun prefab della versione corrente");
        }
    }
}
