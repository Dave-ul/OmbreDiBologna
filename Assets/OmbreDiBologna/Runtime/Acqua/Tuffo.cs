using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Punto alto da cui ci si tuffa: dove stanno i piedi, verso dove si salta e dove si entra in acqua.</summary>
    public readonly struct DatiTuffo
    {
        public DatiTuffo(Vector3 partenza, Vector3 avanti, Vector3 bersaglio)
        {
            Partenza = partenza;
            Avanti = Vector3.ProjectOnPlane(avanti, Vector3.up).normalized;
            Bersaglio = bersaglio;
        }

        public Vector3 Partenza { get; }
        public Vector3 Avanti { get; }
        public Vector3 Bersaglio { get; }
    }

    /// <summary>Sceglie il punto di tuffo e calcola il lancio che porta nell'acqua.</summary>
    public static class Tuffo
    {
        /// <summary>Vero se Nerina sta sul punto, alla sua quota, e guarda dalla parte del tuffo.</summary>
        public static bool Valido(Vector3 piedi, Vector3 avanti, in DatiTuffo punto, ConfigAcqua config)
        {
            var scarto = piedi - punto.Partenza;
            if (Mathf.Abs(scarto.y) > config.DislivelloTuffo) return false;
            if (new Vector2(scarto.x, scarto.z).magnitude > config.RaggioTuffo) return false;
            var guardo = Vector3.ProjectOnPlane(avanti, Vector3.up);
            return Vector3.Angle(guardo, punto.Avanti) <= config.AngoloTuffo;
        }

        /// <summary>Il punto valido più vicino ai piedi; falso se non ce n'è.</summary>
        public static bool Scegli(Vector3 piedi, Vector3 avanti, IReadOnlyList<DatiTuffo> punti, ConfigAcqua config,
            out DatiTuffo scelto)
        {
            scelto = default;
            var migliore = float.MaxValue;
            foreach (var punto in punti)
            {
                if (!Valido(piedi, avanti, punto, config)) continue;
                var distanza = (piedi - punto.Partenza).sqrMagnitude;
                if (distanza >= migliore) continue;
                migliore = distanza;
                scelto = punto;
            }
            return migliore < float.MaxValue;
        }

        /// <summary>
        /// Velocità che sale di <paramref name="altezza"/> e poi scende fino al <paramref name="bersaglio"/>;
        /// falso se il bersaglio è più in alto del colmo.
        /// </summary>
        public static bool Lancio(Vector3 piedi, Vector3 bersaglio, float altezza, float gravita,
            out Vector3 velocita, out float durata)
        {
            velocita = Vector3.zero;
            var vy = Traiettoria.VelocitaPerAltezza(altezza, gravita);
            if (bersaglio.y - piedi.y > altezza) { durata = 0f; return false; }
            if (!Traiettoria.TempoDiDiscesa(vy, gravita, bersaglio.y - piedi.y, out durata)) return false;
            var orizzontale = new Vector3(bersaglio.x - piedi.x, 0f, bersaglio.z - piedi.z) / durata;
            velocita = orizzontale + Vector3.up * vy;
            return true;
        }
    }
}
