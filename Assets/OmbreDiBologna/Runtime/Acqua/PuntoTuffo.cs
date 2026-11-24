using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Punto alto marcato "Tuffo": la posizione è dove stanno i piedi, l'asse Z locale la direzione del salto e
    /// il bersaglio il punto della superficie dell'acqua dove Nerina entra.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PuntoTuffo : MonoBehaviour
    {
        const float RaggioGizmo = 0.3f;
        const int SegmentiGizmo = 16;
        /// <summary>Colmo dell'arco disegnato nell'Editor; in gioco vale quello di ConfigAcqua.</summary>
        const float ColmoGizmo = 1f;
        static readonly Color ColoreGizmo = new(0.3f, 0.8f, 1f);
        static readonly List<PuntoTuffo> attivi = new();
        static readonly List<DatiTuffo> dati = new();

        [SerializeField] Transform bersaglio;

        public DatiTuffo Dati => new(transform.position, transform.forward, bersaglio != null ? bersaglio.position : transform.position);

        public void Imposta(Transform bersaglio) => this.bersaglio = bersaglio;

        /// <summary>I dati di tutti i punti attivi; la lista è condivisa e si riempie a ogni chiamata.</summary>
        public static IReadOnlyList<DatiTuffo> Tutti()
        {
            dati.Clear();
            foreach (var punto in attivi) dati.Add(punto.Dati);
            return dati;
        }

        void OnEnable() => attivi.Add(this);

        void OnDisable() => attivi.Remove(this);

        void OnDrawGizmos()
        {
            var tuffo = Dati;
            Gizmos.color = ColoreGizmo;
            Gizmos.DrawWireSphere(tuffo.Partenza, RaggioGizmo);
            var precedente = tuffo.Partenza;
            var lancio = Tuffo.Lancio(tuffo.Partenza, tuffo.Bersaglio, ColmoGizmo, Physics.gravity.magnitude, out var v, out var durata);
            if (!lancio) return;
            for (var i = 1; i <= SegmentiGizmo; i++)
            {
                var punto = Traiettoria.Punto(tuffo.Partenza, v, Physics.gravity.magnitude, durata * i / SegmentiGizmo);
                Gizmos.DrawLine(precedente, punto);
                precedente = punto;
            }
        }
    }
}
