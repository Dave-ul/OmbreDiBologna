using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Sceglie a quale appiglio passare o aggrapparsi fra quelli vicini.</summary>
    public static class RicercaAppigli
    {
        const float DistanzaTrascurabile = 1e-3f;

        /// <summary>
        /// Appiglio più adatto partendo da <paramref name="mani"/> sull'appiglio attuale verso
        /// <paramref name="direzione"/> (x destra, y su, sul piano del muro): entro la portata,
        /// dentro il cono e su un muro quasi parallelo. Vince il rapporto distanza / allineamento più basso.
        /// </summary>
        public static bool Prossimo(in PresaAppiglio attuale, Vector3 mani, Vector2 direzione,
            IReadOnlyList<PresaAppiglio> candidati, float portata, float conoGradi, float angoloTraMuriGradi,
            out PresaAppiglio scelto, out float scostamento)
        {
            scelto = default;
            scostamento = 0f;
            if (direzione.sqrMagnitude < DistanzaTrascurabile) return false;
            var voluta = direzione.normalized;
            var cosCono = Mathf.Cos(conoGradi * Mathf.Deg2Rad);
            var cosMuri = Mathf.Cos(angoloTraMuriGradi * Mathf.Deg2Rad);
            var migliore = float.MaxValue;
            foreach (var candidato in candidati)
            {
                if (candidato.Id == attuale.Id) continue;
                if (Vector3.Dot(candidato.Normale, attuale.Normale) < cosMuri) continue;
                var s = candidato.ScostamentoPiuVicino(mani);
                var verso = candidato.Punto(s) - mani;
                var distanza = verso.magnitude;
                if (distanza < DistanzaTrascurabile || distanza > portata) continue;
                var sulMuro = new Vector2(Vector3.Dot(verso, attuale.Destra), verso.y);
                if (sulMuro.sqrMagnitude < DistanzaTrascurabile) continue;
                var allineamento = Vector2.Dot(sulMuro.normalized, voluta);
                if (allineamento < cosCono) continue;
                var punteggio = distanza / allineamento;
                if (punteggio >= migliore) continue;
                migliore = punteggio;
                scelto = candidato;
                scostamento = s;
            }
            return migliore < float.MaxValue;
        }

        /// <summary>Appiglio più vicino alle mani entro il raggio, su un muro che Nerina ha davanti.</summary>
        public static bool PiuVicino(Vector3 mani, Vector3 avanti, IReadOnlyList<PresaAppiglio> candidati,
            float raggio, float angoloMassimoGradi, out PresaAppiglio scelto, out float scostamento)
        {
            scelto = default;
            scostamento = 0f;
            var cosAngolo = Mathf.Cos(angoloMassimoGradi * Mathf.Deg2Rad);
            var guardo = Vector3.ProjectOnPlane(avanti, Vector3.up).normalized;
            var migliore = raggio;
            var trovato = false;
            foreach (var candidato in candidati)
            {
                if (Vector3.Dot(guardo, -candidato.Normale) < cosAngolo) continue;
                var s = candidato.ScostamentoPiuVicino(mani);
                var distanza = Vector3.Distance(candidato.Punto(s), mani);
                if (distanza > migliore) continue;
                migliore = distanza;
                scelto = candidato;
                scostamento = s;
                trovato = true;
            }
            return trovato;
        }
    }
}
