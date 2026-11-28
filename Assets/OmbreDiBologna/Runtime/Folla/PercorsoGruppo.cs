using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La guida di un gruppo di popolani: un punto senza corpo che scorre sugli spigoli del percorso della NavMesh alla distanza
    /// data. Ricorda la direzione dell'ultimo tratto orizzontale, che orienta il gruppo.
    /// </summary>
    public sealed class PercorsoGruppo
    {
        /// <summary>Tratti più corti di così non cambiano la direzione (m).</summary>
        const float TrattoMinimo = 1e-4f;

        readonly List<Vector3> punti = new();
        int prossimo;

        public PercorsoGruppo(Vector3 partenza)
        {
            Posizione = partenza;
            Direzione = Vector3.forward;
        }

        public Vector3 Posizione { get; private set; }
        /// <summary>Direzione orizzontale del tratto che sta percorrendo, lunga 1.</summary>
        public Vector3 Direzione { get; private set; }
        /// <summary>Vero quando ha raggiunto l'ultimo punto (o non ha un cammino).</summary>
        public bool Finito => prossimo >= punti.Count;

        /// <summary>Un nuovo cammino da dove si trova attraverso i punti, nell'ordine; sostituisce il precedente.</summary>
        public void Imposta(IReadOnlyList<Vector3> nuovi)
        {
            punti.Clear();
            punti.AddRange(nuovi);
            prossimo = 0;
        }

        public void Avanza(float distanza)
        {
            while (distanza > 0f && !Finito)
            {
                var tratto = punti[prossimo] - Posizione;
                var lunghezza = tratto.magnitude;
                Orienta(tratto);
                if (lunghezza <= distanza)
                {
                    Posizione = punti[prossimo++];
                    distanza -= lunghezza;
                    continue;
                }
                Posizione += tratto * (distanza / lunghezza);
                distanza = 0f;
            }
        }

        void Orienta(Vector3 tratto)
        {
            var piano = new Vector3(tratto.x, 0f, tratto.z);
            if (piano.magnitude > TrattoMinimo) Direzione = piano.normalized;
        }
    }
}
