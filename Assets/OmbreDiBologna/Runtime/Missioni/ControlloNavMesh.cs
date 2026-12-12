using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Un agente della missione da controllare: nome, dove sta e quanto è alto (metà altezza è il limite).</summary>
    public readonly struct AgenteDaControllare
    {
        public AgenteDaControllare(string nome, Vector3 posizione, float altezza)
        {
            Nome = nome;
            Posizione = posizione;
            Altezza = altezza;
        }

        public string Nome { get; }
        public Vector3 Posizione { get; }
        public float Altezza { get; }
    }

    /// <summary>Un collider senza renderer: nome e dove sta. Sopra un metro, in quota, è un pavimento che non si vede.</summary>
    public readonly struct ColliderDaControllare
    {
        public ColliderDaControllare(string nome, Vector3 posizione)
        {
            Nome = nome;
            Posizione = posizione;
        }

        public string Nome { get; }
        public Vector3 Posizione { get; }
    }

    /// <summary>
    /// Il controllo che il builder fa dopo aver cotto la NavMesh: un agente sta fuori dal reticolo quando il punto più
    /// vicino è più lontano di <see cref="FattoreLimite"/> volte la sua altezza. Nella build Web un agente fuori dal
    /// reticolo dà "Failed to create agent because it is not close enough to the NavMesh" e resta fermo
    /// (vedi <see cref="AgenteNavMesh"/>): meglio fermare la costruzione che consegnare una scena così.
    /// </summary>
    public static class ControlloNavMesh
    {
        /// <summary>Il limite è metà altezza: oltre, l'agente nativo non nasce sulla NavMesh.</summary>
        public const float FattoreLimite = 0.5f;

        /// <summary>Vero se il punto più vicino della NavMesh sta più lontano del limite dell'agente.</summary>
        public static bool Fuori(Vector3 posizione, float altezza, float distanza) =>
            float.IsPositiveInfinity(distanza) || distanza > Mathf.Max(0f, altezza) * FattoreLimite;

        /// <summary>Una riga per ogni agente fuori dal reticolo, con posizione, distanza e limite. Vuoto se stanno tutti dentro.</summary>
        public static List<string> FuoriNavMesh(IEnumerable<AgenteDaControllare> agenti,
            Func<Vector3, float> distanzaDallaNavMesh)
        {
            if (agenti == null) throw new ArgumentNullException(nameof(agenti));
            if (distanzaDallaNavMesh == null) throw new ArgumentNullException(nameof(distanzaDallaNavMesh));
            var fuori = new List<string>();
            foreach (var agente in agenti)
            {
                var distanza = distanzaDallaNavMesh(agente.Posizione);
                if (!Fuori(agente.Posizione, agente.Altezza, distanza)) continue;
                var limite = Mathf.Max(0f, agente.Altezza) * FattoreLimite;
                var dove = string.Format(CultureInfo.InvariantCulture, "({0:0.#}, {1:0.#}, {2:0.#})",
                    agente.Posizione.x, agente.Posizione.y, agente.Posizione.z);
                fuori.Add(float.IsPositiveInfinity(distanza)
                    ? string.Format(CultureInfo.InvariantCulture,
                        "{0} a {1}: nessun punto della NavMesh nel raggio della ricerca.", agente.Nome, dove)
                    : string.Format(CultureInfo.InvariantCulture,
                        "{0} a {1}: {2:0.#} m dalla NavMesh, oltre il limite di {3:0.##} m (metà altezza).",
                        agente.Nome, dove, distanza, limite));
            }
            return fuori;
        }

        /// <summary>
        /// Una riga per ogni <c>NavMeshAgent</c> rimasto in un allestimento che non ha NavMesh: lì l'agente nativo non nasce
        /// ("Failed to create agent because there is no valid NavMesh") e la figura resta ferma a ogni accensione. L'epilogo,
        /// per scelta senza NavMesh, deve dare una lista vuota: le figure ferme non vogliono l'agente.
        /// </summary>
        public static List<string> AgentiSenzaNavMesh(IEnumerable<AgenteDaControllare> agenti)
        {
            if (agenti == null) throw new ArgumentNullException(nameof(agenti));
            var rimasti = new List<string>();
            foreach (var agente in agenti)
                rimasti.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0} a ({1:0.#}, {2:0.#}, {3:0.#}): NavMeshAgent in un allestimento senza NavMesh.",
                    agente.Nome, agente.Posizione.x, agente.Posizione.y, agente.Posizione.z));
            return rimasti;
        }

        /// <summary>Oltre questa quota un collider senza renderer non va lascito: è un pavimento invisibile.</summary>
        public const float AltezzaMassimaColliderInvisibile = 1f;

        /// <summary>
        /// Una riga per ogni collider invisibile che sta sopra <see cref="AltezzaMassimaColliderInvisibile"/>: le aree da cui si
        /// cota la NavMesh vanno tolte dopo la cottura, se no restano in scena come piani che Lucio tocca e non vede.
        /// </summary>
        public static List<string> ColliderInvisibili(IEnumerable<ColliderDaControllare> collider)
        {
            if (collider == null) throw new ArgumentNullException(nameof(collider));
            var nascosti = new List<string>();
            foreach (var pezzo in collider)
            {
                if (pezzo.Posizione.y <= AltezzaMassimaColliderInvisibile) continue;
                nascosti.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0} a ({1:0.#}, {2:0.#}, {3:0.#}): collider senza renderer a {2:0.#} m, oltre {4:0.#} m.",
                    pezzo.Nome, pezzo.Posizione.x, pezzo.Posizione.y, pezzo.Posizione.z,
                    AltezzaMassimaColliderInvisibile));
            }
            return nascosti;
        }
    }
}
