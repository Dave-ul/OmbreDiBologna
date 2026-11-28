using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Su Lucio: con E fa l'<see cref="Interazione"/> più vicina che raggiunge, solo con i piedi a terra e libero di muoversi.</summary>
    [RequireComponent(typeof(ControlloreLucio))]
    public sealed class InterazioniLucio : MonoBehaviour
    {
        [SerializeField] ComandiGiocatore comandi;

        readonly List<float> distanze = new();
        ControlloreLucio lucio;

        /// <summary>Quante interazioni ha fatto, e il nome dell'ultima, per le prove.</summary>
        public int Fatte { get; private set; }
        public string Ultima { get; private set; } = "";

        public void Imposta(ComandiGiocatore comandi) => this.comandi = comandi;

        void Awake() => lucio = GetComponent<ControlloreLucio>();

        void Update()
        {
            if (!comandi.ConsumaInterazione() || !lucio.ATerra || lucio.Fermo) return;
            var tutte = Interazione.Disponibili;
            distanze.Clear();
            foreach (var cosa in tutte) distanze.Add(cosa.Distanza(transform.position));
            var scelta = SceltaInterazione.PiuVicina(distanze);
            if (scelta < 0) return;
            var interazione = tutte[scelta];
            if (!interazione.Esegui(gameObject)) return;
            Fatte++;
            Ultima = interazione.name;
        }
    }
}
