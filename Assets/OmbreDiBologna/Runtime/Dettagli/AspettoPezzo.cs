using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Marca un pezzo visibile prima dell'unione dell'isolato: <see cref="Dettaglio"/> lo manda nelle mesh dei
    /// dettagli (visibili solo da vicino), <see cref="Riquadro"/> sceglie il riquadro dell'atlante di quel pezzo
    /// invece di quello del seme dell'isolato. <see cref="UnioneIsolato"/> lo legge e lo toglie.
    /// </summary>
    public sealed class AspettoPezzo : MonoBehaviour
    {
        public string Riquadro = string.Empty;
        /// <summary>Fascia del trim sheet per i ruoli che condividono il materiale delle cornici (legno, macigno, cotto).</summary>
        public string Fascia = string.Empty;
        public bool Dettaglio;
    }
}
