using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Su Lucio: passa il suo movimento ai <see cref="RumoriPassi"/> e manda i rumori sul <see cref="CanaleRumori"/>.</summary>
    [RequireComponent(typeof(ControlloreLucio))]
    public sealed class RumoriLucio : MonoBehaviour
    {
        [SerializeField] ConfigGuardie config;

        ControlloreLucio lucio;
        RumoriPassi passi;

        /// <summary>L'ultimo rumore fatto, per le prove.</summary>
        public Rumore Ultimo { get; private set; }
        public int Fatti { get; private set; }

        public void Imposta(ConfigGuardie config) => this.config = config;

        void Awake()
        {
            lucio = GetComponent<ControlloreLucio>();
            passi = new RumoriPassi(config);
        }

        void Update()
        {
            var appeso = lucio.StatoArrampicata is StatoArrampicata.Aggrappato or StatoArrampicata.InSalita;
            var inVolo = !lucio.ATerra && !appeso && !lucio.InAcqua && lucio.StatoParkour == StatoParkour.Libera;
            var raggio = passi.Aggiorna(lucio.Stato, lucio.ATerra, inVolo, Time.deltaTime);
            if (raggio <= 0f) return;
            Ultimo = new Rumore { Posizione = transform.position, Raggio = raggio };
            Fatti++;
            CanaleRumori.Emetti(Ultimo);
        }
    }
}
