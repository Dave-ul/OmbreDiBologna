using UnityEngine;
using UnityEngine.SceneManagement;

namespace OmbreDiBologna
{
    /// <summary>Nella scena comune: all'avvio apre in modo additivo le scene dei quartieri non ancora aperte.</summary>
    public sealed class CaricatoreQuartieri : MonoBehaviour
    {
        [Tooltip("Nomi delle scene dei quartieri, come nella lista della build.")]
        [SerializeField] string[] scene = System.Array.Empty<string>();

        public void Imposta(string[] nomi) => scene = nomi;

        void Awake()
        {
            var aperte = new string[SceneManager.sceneCount];
            for (var i = 0; i < aperte.Length; i++) aperte[i] = SceneManager.GetSceneAt(i).name;
            foreach (var nome in PianoCaricamento.DaCaricare(scene, aperte))
                SceneManager.LoadScene(nome, LoadSceneMode.Additive);
        }
    }
}
