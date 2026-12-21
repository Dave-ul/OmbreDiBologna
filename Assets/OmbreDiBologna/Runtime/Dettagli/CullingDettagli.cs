using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Mette la distanza di culling del livello Dettagli sulla telecamera di gioco.</summary>
    public sealed class CullingDettagli : MonoBehaviour
    {
        [SerializeField] int livello = 11;
        [SerializeField] float distanza = 70f;

        public void Imposta(int livello, float distanza)
        {
            this.livello = livello;
            this.distanza = distanza;
            Applica();
        }

        void Awake() => Applica();

        void Applica()
        {
            var camera = GetComponent<Camera>();
            if (camera == null || distanza <= 0f || livello < 0 || livello >= DistanzeCulling.Livelli) return;
            camera.layerCullDistances = DistanzeCulling.ConLivello(camera.layerCullDistances, livello, distanza);
            camera.layerCullSpherical = true;
        }
    }
}
