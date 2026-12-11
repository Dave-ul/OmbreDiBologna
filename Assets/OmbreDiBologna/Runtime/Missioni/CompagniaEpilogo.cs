using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quello che si vede all'epilogo dipende dal conto di Nerina salvato: la Compagnia del Portico solo con un conto alto,
    /// due cavalli alla porta se il giudizio è alto, uno solo se è pari o basso. Legge il salvataggio all'avvio, senza
    /// fermare la missione se il file manca.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompagniaEpilogo : MonoBehaviour
    {
        [SerializeField] GameObject compagnia;
        [SerializeField] GameObject[] cavalli = new GameObject[0];
        [SerializeField] ConfigConto configConto;
        [SerializeField] ConfigAttrezzi configAttrezzi;

        public void Imposta(GameObject compagnia, GameObject[] cavalli, ConfigConto configConto, ConfigAttrezzi configAttrezzi)
        {
            this.compagnia = compagnia;
            this.cavalli = cavalli ?? new GameObject[0];
            this.configConto = configConto;
            this.configAttrezzi = configAttrezzi;
        }

        void Start()
        {
            var gestore = FindAnyObjectByType<GestoreMissione>();
            Applica(gestore != null ? gestore.GiudizioDelConto() : GiudizioSalvato());
        }

        /// <summary>Accende le figure e i cavalli del giudizio; lo leggono anche le prove.</summary>
        public void Applica(Giudizio giudizio)
        {
            if (compagnia != null) compagnia.SetActive(RegoleEpilogo.MostraLaCompagnia(giudizio));
            var quanti = RegoleEpilogo.CavalliAllaPorta(giudizio);
            for (var i = 0; i < cavalli.Length; i++)
                if (cavalli[i] != null) cavalli[i].SetActive(i < quanti);
        }

        Giudizio GiudizioSalvato()
        {
            if (configConto == null || configAttrezzi == null) return Giudizio.Basso;
            var salvataggio = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, configAttrezzi);
            if (!salvataggio.Carica(out var dati) || dati == null) return Giudizio.Basso;
            return ContoNerina.Giudizio(ContoNerina.Totale(dati), configConto);
        }
    }
}
