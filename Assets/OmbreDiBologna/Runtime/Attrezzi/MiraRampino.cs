using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quale bordo prende il rampino: il più alto davanti alla mira, entro la portata e l'angolo della corda, almeno
    /// <see cref="ParametriRampino.AltezzaMinima"/> sopra le mani e con la linea libera da ostacoli. A parità di altezza vince
    /// quello più vicino all'asse di mira, poi il più vicino.
    /// </summary>
    public static class MiraRampino
    {
        const float TolleranzaAltezza = 1e-3f;
        const float TolleranzaAngolo = 1e-3f;
        const float DirezioneMinima = 1e-8f;

        /// <summary>
        /// Riempie <paramref name="scelto"/> con la presa da agganciare e <paramref name="scostamento"/> con il punto del bordo
        /// sotto le mani; <paramref name="lineaLibera"/> dice se il tratto tra le mani e il bordo è sgombro (la fisica la mette chi chiama).
        /// </summary>
        public static bool Scegli(Vector3 mani, Vector3 direzioneMira, IReadOnlyList<PresaAppiglio> candidati,
            ConfigAttrezzi config, Func<Vector3, Vector3, bool> lineaLibera, out PresaAppiglio scelto, out float scostamento)
        {
            scelto = default;
            scostamento = 0f;
            if (candidati == null || direzioneMira.sqrMagnitude < DirezioneMinima) return false;
            var mira = direzioneMira.normalized;
            var corda = config.Corda;
            var trovato = false;
            var migliorePunto = Vector3.zero;
            var miglioreAngolo = float.PositiveInfinity;
            var miglioreDistanza = float.PositiveInfinity;

            for (var i = 0; i < candidati.Count; i++)
            {
                var candidato = candidati[i];
                var s = candidato.ScostamentoPiuVicino(mani);
                var punto = candidato.Punto(s);
                var verso = punto - mani;
                var distanza = verso.magnitude;
                if (distanza > corda.Portata || distanza < DirezioneMinima) continue;
                if (verso.y + TolleranzaAltezza < corda.AltezzaMinima) continue;
                var angolo = Vector3.Angle(mira, verso);
                if (angolo > corda.AngoloMiraMassimo) continue;
                if (lineaLibera != null && !lineaLibera(mani, punto)) continue;
                if (!Migliore(punto, angolo, distanza, trovato, migliorePunto, miglioreAngolo, miglioreDistanza)) continue;
                scelto = candidato;
                scostamento = s;
                migliorePunto = punto;
                miglioreAngolo = angolo;
                miglioreDistanza = distanza;
                trovato = true;
            }
            return trovato;
        }

        static bool Migliore(Vector3 punto, float angolo, float distanza, bool trovato, Vector3 migliorePunto,
            float miglioreAngolo, float miglioreDistanza)
        {
            if (!trovato) return true;
            if (punto.y > migliorePunto.y + TolleranzaAltezza) return true;
            if (Mathf.Abs(punto.y - migliorePunto.y) > TolleranzaAltezza) return false;
            if (angolo < miglioreAngolo - TolleranzaAngolo) return true;
            if (Mathf.Abs(angolo - miglioreAngolo) > TolleranzaAngolo) return false;
            return distanza < miglioreDistanza;
        }
    }
}
