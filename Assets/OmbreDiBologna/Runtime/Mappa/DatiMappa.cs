using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>La pianta della città come asset: la texture dipinta dal builder e il rettangolo di mondo che ricopre.</summary>
    [CreateAssetMenu(menuName = "Ombre/Dati mappa", fileName = "DatiMappa")]
    public sealed class DatiMappa : ScriptableObject
    {
        [SerializeField] Texture2D pianta;
        [SerializeField] Rect mondo;
        [SerializeField] float margine;

        public Texture2D Pianta => pianta;

        /// <summary>Il rettangolo di mondo che finisce nella texture, margine compreso.</summary>
        public Rect Mondo => mondo;

        public float Margine => margine;

        public ProiezioneMappa Proiezione => new(mondo, margine);

        public void Imposta(Texture2D pianta, Rect mondo, float margine)
        {
            this.pianta = pianta;
            this.mondo = mondo;
            this.margine = margine;
        }
    }
}
