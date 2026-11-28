using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Chi corre alle monete gettate: i popolani entro <see cref="ConfigDistrazioni.RaggioRichiamo"/> in pianta e alla stessa quota,
    /// dal più vicino, fino a <see cref="ConfigDistrazioni.MassimoRichiamati"/>; si chinano in cerchio attorno alle monete.
    /// </summary>
    public static class RichiamoMonete
    {
        const float GiroCompleto = 360f;

        /// <returns>Gli indici in <paramref name="posizioni"/> di chi accorre, dal più vicino.</returns>
        public static int[] Scegli(IReadOnlyList<Vector3> posizioni, Vector3 monete, ConfigDistrazioni config)
        {
            var raggio2 = config.RaggioRichiamo * config.RaggioRichiamo;
            return Enumerable.Range(0, posizioni.Count)
                .Where(i => Mathf.Abs(posizioni[i].y - monete.y) <= config.DislivelloRichiamo)
                .Select(i => (Indice: i, Distanza2: DistanzaPiana2(posizioni[i], monete)))
                .Where(c => c.Distanza2 <= raggio2)
                .OrderBy(c => c.Distanza2)
                .Take(config.MassimoRichiamati)
                .Select(c => c.Indice)
                .ToArray();
        }

        /// <summary>Il posto del popolano <paramref name="indice"/> su <paramref name="numero"/> attorno alle monete.</summary>
        public static Vector3 Posto(int indice, int numero, Vector3 monete, ConfigDistrazioni config)
        {
            var angolo = GiroCompleto * indice / Mathf.Max(1, numero) * Mathf.Deg2Rad;
            return monete + new Vector3(Mathf.Sin(angolo), 0f, Mathf.Cos(angolo)) * config.RaggioRaccolta;
        }

        static float DistanzaPiana2(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }

    public enum FaseRaccolta { Accorre, Raccoglie, Finita }

    /// <summary>
    /// Un popolano attratto dalle monete: corre al suo posto, raccoglie per <see cref="ConfigDistrazioni.DurataRaccolta"/> e poi ha
    /// finito; se non arriva entro <see cref="ConfigDistrazioni.TempoMassimoArrivo"/> rinuncia.
    /// </summary>
    public sealed class RaccoltaMonete
    {
        readonly ConfigDistrazioni config;
        float tempo;

        public RaccoltaMonete(ConfigDistrazioni config) => this.config = config;

        public FaseRaccolta Fase { get; private set; }

        /// <param name="distanzaDalPosto">Distanza in pianta dal suo posto attorno alle monete (m).</param>
        public FaseRaccolta Aggiorna(float distanzaDalPosto, float dt)
        {
            tempo += dt;
            switch (Fase)
            {
                case FaseRaccolta.Accorre when distanzaDalPosto <= config.DistanzaArrivo:
                    Fase = FaseRaccolta.Raccoglie;
                    tempo = 0f;
                    break;
                case FaseRaccolta.Accorre when tempo > config.TempoMassimoArrivo:
                case FaseRaccolta.Raccoglie when tempo >= config.DurataRaccolta:
                    Fase = FaseRaccolta.Finita;
                    break;
            }
            return Fase;
        }
    }
}
