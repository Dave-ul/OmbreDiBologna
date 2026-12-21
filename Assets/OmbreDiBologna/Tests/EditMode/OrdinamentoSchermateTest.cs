using NUnit.Framework;
using OmbreDiBologna.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Ogni schermata ha il suo ordinamento: a pari valore con l'HUD, i titoli di coda gli finivano sotto o sopra
    /// secondo l'ordine degli oggetti nella scena, diverso a ogni ricostruzione.
    /// </summary>
    public class OrdinamentoSchermateTest
    {
        [Test]
        public void TitoliDiCoda_SopraLHudEISuoiPannelli()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var hud = CostruttoreHud.Costruisci(null).GetComponent<UIDocument>();
            var titoli = CostruttoreTitoli.Costruisci(new GameObject("Radice").transform, new TextAsset("# Crediti"))
                .GetComponent<UIDocument>();
            Assert.Greater(titoli.sortingOrder, hud.sortingOrder);
            Assert.Greater(titoli.sortingOrder, (float)CostruttoreSchermate.OrdinamentoComandi);
            Assert.Less(titoli.sortingOrder, (float)SchermataCaricamento.OrdinamentoDisegno);
        }

        [Test]
        public void SchermateDiGioco_InOrdineSopraLHud()
        {
            var ordine = new[]
            {
                0, CostruttoreSchermate.OrdinamentoMappa, CostruttoreSchermate.OrdinamentoPausa, CostruttoreSchermate.OrdinamentoOpzioni,
                CostruttoreSchermate.OrdinamentoTaccuino, CostruttoreSchermate.OrdinamentoComandi, CostruttoreSchermate.OrdinamentoTitoli,
                SchermataCaricamento.OrdinamentoDisegno,
            };
            Assert.That(ordine, Is.Ordered.Ascending);
            Assert.That(ordine, Is.Unique);
        }
    }
}
