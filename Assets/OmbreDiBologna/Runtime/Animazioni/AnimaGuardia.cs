using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'animazione di una guardia: fase del combattimento, vittima furtiva, accecamento e passo. Solo lettura delle
    /// macchine pure, che restano le stesse di prima.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnimaGuardia : MonoBehaviour
    {
        [SerializeField] Guardia guardia;
        [SerializeField] AnimatoreFigura animatore;

        public void Imposta(Guardia guardia, AnimatoreFigura animatore)
        {
            this.guardia = guardia;
            this.animatore = animatore;
        }

        void Awake()
        {
            if (guardia == null) guardia = GetComponentInParent<Guardia>();
        }

        void LateUpdate()
        {
            if (guardia == null || animatore == null) return;
            var config = animatore.Config;
            if (config == null) return;
            var combattente = guardia.Combattente;
            var vittima = guardia.SequenzaSubita;
            var velocita = new Vector3(guardia.VelocitaOrizzontale.x, 0f, guardia.VelocitaOrizzontale.z);
            var stato = new StatoFiguraGuardia
            {
                Fase = combattente != null ? combattente.Fase : FaseCombattimento.Attesa,
                ProgressoFase = combattente != null ? combattente.Progresso : 0f,
                InGuardia = guardia.InCombattimento && combattente != null && combattente.Fase == FaseCombattimento.Attesa,
                VittimaFurtiva = vittima != null,
                ProgressoVittima = vittima != null ? vittima.ProgressoColpo : 0f,
                Accecata = guardia.Accecata,
                Ferma = velocita.magnitude <= config.SogliaFermo,
                VelocitaOrizzontale = velocita.magnitude,
            };
            animatore.Mostra(SceltaAnimazioneGuardia.Di(stato));
        }
    }
}
