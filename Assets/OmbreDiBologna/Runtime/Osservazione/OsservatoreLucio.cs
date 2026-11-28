using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Su Lucio: quando sta fermo in cima a una torre di osservazione non ancora scoperta lo ferma, fa fare alla telecamera il
    /// giro della città e registra i punti scoperti sulla <see cref="MappaCitta"/>. Senza mappa nella scena non fa niente.
    /// </summary>
    [RequireComponent(typeof(ControlloreLucio))]
    public sealed class OsservatoreLucio : MonoBehaviour
    {
        [SerializeField] ConfigOsservazione config;

        ControlloreLucio lucio;
        MappaCitta mappa;
        SequenzaOsservazione sequenza;

        public bool InCorso => sequenza is { InCorso: true };

        public void Imposta(ConfigOsservazione config) => this.config = config;

        void Start()
        {
            lucio = GetComponent<ControlloreLucio>();
            mappa = FindAnyObjectByType<MappaCitta>();
            if (mappa == null)
            {
                enabled = false;
                return;
            }
            sequenza = new SequenzaOsservazione(config, mappa.Scoperte, mappa.Punti);
        }

        void Update()
        {
            var cima = TorreOsservazione.Sotto(transform.position, config.TolleranzaQuota, config.MargineCima);
            switch (sequenza.Aggiorna(cima, lucio.ATerra, Time.deltaTime))
            {
                case EventoOsservazione.Iniziata:
                    lucio.Ferma(true);
                    lucio.Telecamera.IniziaGiro(config);
                    mappa.Registra(sequenza.Torre, sequenza.Nuovi);
                    Debug.Log($"Osservazione da {sequenza.Torre.Nome}: {sequenza.Nuovi.Count} punti scoperti.");
                    break;
                case EventoOsservazione.Finita:
                    lucio.Ferma(false);
                    break;
            }
        }
    }
}
