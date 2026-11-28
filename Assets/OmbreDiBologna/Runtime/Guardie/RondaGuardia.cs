using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Una tappa della ronda: ci si ferma <see cref="Sosta"/> secondi, girati verso l'imbardata se <see cref="Orienta"/>.</summary>
    [Serializable]
    public struct TappaRonda
    {
        public Vector3 Posizione;
        [Min(0f)] public float Sosta;
        public bool Orienta;
        public float Imbardata;
    }

    /// <summary>
    /// Ronda in cerchio sulle tappe: arrivata a una tappa la guardia sosta, poi va alla successiva. Con una tappa sola resta di
    /// sentinella; con due tappe nello stesso posto e imbardate diverse si gira.
    /// </summary>
    public sealed class RondaGuardia
    {
        readonly IReadOnlyList<TappaRonda> tappe;
        readonly float distanzaArrivo;

        public RondaGuardia(IReadOnlyList<TappaRonda> tappe, float distanzaArrivo)
        {
            if (tappe == null || tappe.Count == 0) throw new ArgumentException("la ronda vuole almeno una tappa", nameof(tappe));
            this.tappe = tappe;
            this.distanzaArrivo = distanzaArrivo;
        }

        public int Indice { get; private set; }
        public TappaRonda Tappa => tappe[Indice];
        public Vector3 Destinazione => Tappa.Posizione;
        public bool InSosta { get; private set; }

        float sosta;

        public void Aggiorna(Vector3 posizione, float dt)
        {
            if (!InSosta)
            {
                if (!Arrivata(posizione, Tappa.Posizione)) return;
                InSosta = true;
                sosta = 0f;
            }
            sosta += dt;
            if (sosta < Tappa.Sosta || tappe.Count == 1) return;
            Indice = (Indice + 1) % tappe.Count;
            InSosta = false;
        }

        /// <summary>Dopo una caccia o una ricerca la ronda riprende dalla tappa più vicina.</summary>
        public void RiprendiDallaPiuVicina(Vector3 posizione)
        {
            var migliore = float.MaxValue;
            for (var i = 0; i < tappe.Count; i++)
            {
                var distanza = DistanzaPiana(posizione, tappe[i].Posizione);
                if (distanza >= migliore) continue;
                migliore = distanza;
                Indice = i;
            }
            InSosta = false;
        }

        bool Arrivata(Vector3 posizione, Vector3 tappa) => DistanzaPiana(posizione, tappa) <= distanzaArrivo;

        static float DistanzaPiana(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
