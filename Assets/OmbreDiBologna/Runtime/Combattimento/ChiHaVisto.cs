using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Chi può vedere un attacco silenzioso: dai suoi occhi, verso dove guarda, se è in attenzione e quanta parte del
    /// corpo di Lucio e della vittima è scoperta (le due "Scoperta" le calcola chi lancia i raggi).
    /// </summary>
    public struct Osservatore
    {
        public Vector3 Occhi;
        public Vector3 Avanti;
        public bool Attenta;
        public float ScopertaLucio;
        public float ScopertaVittima;
    }

    /// <summary>
    /// Chi ha visto un attacco silenzioso: conta la visibilità migliore fra quella di Lucio (nulla se è nascosto) e
    /// quella della vittima, e chi arriva almeno alla soglia è un testimone. La vittima non va messa tra gli osservatori:
    /// la passa a parte chi chiama, perché è lei che cade.
    /// </summary>
    public static class ChiHaVisto
    {
        /// <summary>Quanto vede questo osservatore l'attacco, da 0 a 1.</summary>
        public static float Visibilita(in Osservatore osservatore, Vector3 lucioBusto, bool lucioAccovacciato, bool lucioNascosto,
            Vector3 vittimaBusto, ConfigGuardie config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var diLucio = lucioNascosto
                ? 0f
                : CampoVisivo.Visibilita(osservatore.Occhi, osservatore.Avanti, lucioBusto, osservatore.ScopertaLucio,
                    lucioAccovacciato, osservatore.Attenta, config);
            var dellaVittima = CampoVisivo.Visibilita(osservatore.Occhi, osservatore.Avanti, vittimaBusto,
                osservatore.ScopertaVittima, false, osservatore.Attenta, config);
            return Mathf.Max(diLucio, dellaVittima);
        }

        /// <summary>Gli indici di chi vede almeno fino alla soglia: riempie <paramref name="testimoni"/> e ne dice quanti sono.</summary>
        public static int Testimoni(IReadOnlyList<Osservatore> osservatori, Vector3 lucioBusto, bool lucioAccovacciato,
            bool lucioNascosto, Vector3 vittimaBusto, float soglia, List<int> testimoni, ConfigGuardie config)
        {
            if (testimoni == null) throw new ArgumentNullException(nameof(testimoni));
            testimoni.Clear();
            if (osservatori == null) return 0;
            for (var i = 0; i < osservatori.Count; i++)
            {
                var osservatore = osservatori[i];
                if (Visibilita(osservatore, lucioBusto, lucioAccovacciato, lucioNascosto, vittimaBusto, config) >= soglia)
                    testimoni.Add(i);
            }
            return testimoni.Count;
        }
    }
}
