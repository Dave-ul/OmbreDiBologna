using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I punti d'interesse della città e quelli già scoperti dalle torri. La mappa del gioco (prompt 5.2) li leggerà da qui; il
    /// salvataggio per ora è <see cref="SalvataggioVuoto"/>, in memoria.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MappaCitta : MonoBehaviour
    {
        [SerializeField] List<PuntoInteresse> punti = new();

        ISalvataggio salvataggio;

        public IReadOnlyList<PuntoInteresse> Punti => punti;
        public ScoperteCitta Scoperte { get; } = new();

        /// <summary>Una torre appena osservata e i punti che ha scoperto.</summary>
        public event Action<CimaTorre, IReadOnlyList<PuntoInteresse>> Osservata;

        public void Imposta(List<PuntoInteresse> punti)
        {
            PuntoInteresse.TuttiDiversi(punti);
            this.punti = punti;
        }

        /// <summary>Cambia dove si salva e ricarica da lì.</summary>
        public void UsaSalvataggio(ISalvataggio nuovo)
        {
            salvataggio = nuovo ?? throw new ArgumentNullException(nameof(nuovo));
            Carica();
        }

        void Awake()
        {
            salvataggio ??= new SalvataggioVuoto();
            Carica();
        }

        // In Start tutte le torri della scena sono già attive.
        void Start() => TorreOsservazione.SegnaTutte(Scoperte);

        void Carica()
        {
            if (salvataggio.Carica(out var dati)) Scoperte.Carica(dati);
            TorreOsservazione.SegnaTutte(Scoperte);
        }

        /// <summary>
        /// Le scoperte arrivando a piedi: salva come un'osservazione, ma non avvisa chi ascolta <see cref="Osservata"/> (niente
        /// giro della telecamera e niente taccuino, che ascolta solo le torri).
        /// </summary>
        public IReadOnlyList<PuntoInteresse> ScopriArrivando(Vector2 posizione, float raggio)
        {
            var nuovi = Scoperte.Arrivo(posizione, punti, raggio);
            if (nuovi.Count == 0) return nuovi;
            salvataggio.Salva(Scoperte.Esporta());
            TorreOsservazione.SegnaTutte(Scoperte);
            return nuovi;
        }

        /// <summary>Dopo un'osservazione: salva, cambia i drappi e avvisa chi ascolta.</summary>
        public void Registra(CimaTorre torre, IReadOnlyList<PuntoInteresse> nuovi)
        {
            salvataggio.Salva(Scoperte.Esporta());
            TorreOsservazione.SegnaTutte(Scoperte);
            Osservata?.Invoke(torre, nuovi);
        }
    }
}
