using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Mette in posa la figura di Lucio o di una guardia secondo il <see cref="PoseCombattimento"/>: ruota il braccio che
    /// tiene l'arma, inclina il corpo all'indietro, sdraia chi è abbattuto e su Lucio accende solo l'arma in mano.
    /// Non tocca localScale: lo usa <see cref="ControlloreLucio"/> per l'accovacciata.
    /// </summary>
    public sealed class AspettoCombattimento : MonoBehaviour
    {
        /// <summary>Chi sta sulla schiena è coricato all'indietro di novanta gradi (gradi).</summary>
        const float SdraiatoBeccheggio = -90f;
        /// <summary>Chi è prono è coricato in avanti di novanta gradi (gradi).</summary>
        const float PronoBeccheggio = 90f;

        [SerializeField] CombattimentoLucio lucio;
        [SerializeField] Guardia guardia;
        [SerializeField] Transform braccio;
        [SerializeField] GameObject pugnale;
        [SerializeField] GameObject spada;
        [Tooltip("Di quanto sale la figura coricata sulla schiena, perché non affondi nel selciato (m).")]
        [SerializeField] float altezzaDaSdraiata;

        Arma? armaMostrata;

        public void ImpostaLucio(CombattimentoLucio lucio, Transform braccio, GameObject pugnale, GameObject spada)
        {
            this.lucio = lucio;
            this.braccio = braccio;
            this.pugnale = pugnale;
            this.spada = spada;
        }

        public void ImpostaGuardia(Guardia guardia, Transform braccio, float altezzaDaSdraiata)
        {
            this.guardia = guardia;
            this.braccio = braccio;
            this.altezzaDaSdraiata = altezzaDaSdraiata;
        }

        void LateUpdate()
        {
            var combattenteLucio = lucio != null ? lucio.Combattente : null;
            var combattenteGuardia = guardia != null ? guardia.Combattente : null;
            if (combattenteLucio == null && combattenteGuardia == null) return;
            var posa = combattenteLucio != null ? PosaDiLucio(combattenteLucio) : PosaDellaGuardia(combattenteGuardia);
            if (combattenteGuardia != null && guardia.InCombattimento && posa.Riposo)
            {
                posa.Riposo = false;
                posa.Braccio = PoseCombattimento.InGuardia;
            }
            if (braccio != null) braccio.localRotation = PoseCombattimento.RotazionePerno(posa);
            ApplicaCorpo(posa);
            if (combattenteLucio != null) MostraArma(combattenteLucio.Arma);
        }

        /// <summary>Durante un attacco silenzioso la posa della sequenza vince su quella del combattimento.</summary>
        PosaCorpo PosaDiLucio(CombattenteLucio combattente)
        {
            var sequenza = lucio.Sequenza;
            return sequenza != null
                ? PoseCombattimento.DiLucioFurtivo(sequenza.ProgressoColpo, FrazioneColpo(lucio.Config))
                : PoseCombattimento.DiLucio(combattente.Fase, combattente.Progresso);
        }

        /// <summary>La vittima dell'attacco silenzioso si piega e finisce prona anche quando la posa direbbe abbattuta.</summary>
        PosaCorpo PosaDellaGuardia(CombattenteGuardia combattente)
        {
            var sequenza = guardia.SequenzaSubita;
            return sequenza != null
                ? PoseCombattimento.DellaVittimaFurtiva(sequenza.ProgressoColpo, FrazioneColpo(combattente.Config))
                : PoseCombattimento.DellaGuardia(combattente.Fase, combattente.Progresso);
        }

        /// <summary>Dove cade il colpo dentro l'animazione, da 0 a 1.</summary>
        static float FrazioneColpo(ConfigCombattimento config) =>
            config != null && config.DurataFurtivo > 0f ? config.MomentoColpoFurtivo / config.DurataFurtivo : 0f;

        void ApplicaCorpo(in PosaCorpo posa)
        {
            if (posa.Sdraiato || posa.Prono)
            {
                transform.localRotation = Quaternion.Euler(posa.Prono ? PronoBeccheggio : SdraiatoBeccheggio, 0f, 0f);
                transform.localPosition = Vector3.up * altezzaDaSdraiata;
                return;
            }
            transform.localRotation = Quaternion.Euler(-posa.Inclinazione, 0f, 0f);
            transform.localPosition = Vector3.zero;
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
