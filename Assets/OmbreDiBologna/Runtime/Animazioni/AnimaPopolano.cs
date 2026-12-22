using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'animazione di un popolano: il passo, il chinarsi a raccogliere le monete e la battuta se parla in un dialogo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnimaPopolano : MonoBehaviour
    {
        [SerializeField] Popolano popolano;
        [SerializeField] AnimatoreFigura animatore;
        [SerializeField] RegistaDialoghi regista;
        [SerializeField] string idPersonaggio = "";

        public void Imposta(Popolano popolano, AnimatoreFigura animatore, RegistaDialoghi regista = null, string idPersonaggio = "")
        {
            this.popolano = popolano;
            this.animatore = animatore;
            this.regista = regista;
            this.idPersonaggio = idPersonaggio ?? "";
        }

        void Awake()
        {
            if (popolano == null) popolano = GetComponentInParent<Popolano>();
        }

        void LateUpdate()
        {
            if (popolano == null || animatore == null) return;
            var velocita = popolano.Velocita;
            var stato = new StatoFiguraPopolano
            {
                VelocitaOrizzontale = new Vector3(velocita.x, 0f, velocita.z).magnitude,
                Chinarsi = popolano.ProgressoChinarsi > 0f,
                ProgressoChinarsi = popolano.ProgressoChinarsi,
                Parla = regista != null && !string.IsNullOrEmpty(idPersonaggio) && regista.Parla(idPersonaggio),
            };
            animatore.Mostra(SceltaAnimazionePopolano.Di(stato));
        }
    }
}
