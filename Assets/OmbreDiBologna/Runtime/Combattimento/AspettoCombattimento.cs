using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Accende l'arma che Lucio ha in mano. Prima del passo B metteva anche in posa braccio, inclinazione e corpo
    /// sdraiato: adesso lo fanno le clip, e qui resta solo la scelta fra pugnale e spada.
    /// </summary>
    public sealed class AspettoCombattimento : MonoBehaviour
    {
        [SerializeField] CombattimentoLucio lucio;
        [SerializeField] GameObject pugnale;
        [SerializeField] GameObject spada;

        Arma? armaMostrata;

        public void ImpostaLucio(CombattimentoLucio lucio, GameObject pugnale, GameObject spada)
        {
            this.lucio = lucio;
            this.pugnale = pugnale;
            this.spada = spada;
        }

        void LateUpdate()
        {
            if (lucio == null || lucio.Combattente == null) return;
            MostraArma(lucio.Combattente.Arma);
        }

        /// <summary>Accende solo l'arma in mano, e cambia solo quando l'arma cambia.</summary>
        void MostraArma(Arma arma)
        {
            if (pugnale == null || spada == null || armaMostrata == arma) return;
            armaMostrata = arma;
            pugnale.SetActive(arma == Arma.Pugnale);
            spada.SetActive(arma == Arma.Spada);
        }
    }
}
