using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Confine della città lungo il lato interno dei viali, che corrono dove stavano le mura. Attorno al centro lo
    /// spazio si divide in settori: in ognuno il confine passa per il punto dei viali più vicino; i settori senza
    /// punti prendono un raggio interpolato tra i vicini. Funziona perché la cerchia è stellata attorno al centro.
    /// </summary>
    public static class ConfineCitta
    {
        public static List<Vector2> Stellato(Vector2 centro, IEnumerable<IReadOnlyList<Vector2>> linee, int settori, float passo)
        {
            if (settori < 3) throw new ArgumentOutOfRangeException(nameof(settori), settori, "servono almeno tre settori");
            if (passo <= 0f) throw new ArgumentOutOfRangeException(nameof(passo), passo, "il passo deve essere positivo");
            var piuVicini = new Vector2?[settori];
            foreach (var linea in linee)
                foreach (var punto in Campioni(linea, passo))
                    Registra(piuVicini, centro, punto);
            if (Array.TrueForAll(piuVicini, p => p == null))
                throw new ArgumentException("nessun punto dei viali: il confine non si può tracciare", nameof(linee));
            return Contorno(piuVicini, centro);
        }

        static IEnumerable<Vector2> Campioni(IReadOnlyList<Vector2> linea, float passo)
        {
            if (linea.Count == 1) yield return linea[0];
            for (var i = 0; i + 1 < linea.Count; i++)
            {
                var passi = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(linea[i], linea[i + 1]) / passo));
                for (var k = 0; k < passi; k++) yield return Vector2.Lerp(linea[i], linea[i + 1], k / (float)passi);
            }
            if (linea.Count > 1) yield return linea[^1];
        }

        static int Settore(Vector2 relativo, int settori)
        {
            var frazione = (Mathf.Atan2(relativo.y, relativo.x) + Mathf.PI) / (2f * Mathf.PI);
            return Mathf.Clamp((int)(frazione * settori), 0, settori - 1);
        }

        static float AngoloCentrale(int settore, int settori) => (settore + 0.5f) / settori * 2f * Mathf.PI - Mathf.PI;

        static void Registra(Vector2?[] piuVicini, Vector2 centro, Vector2 punto)
        {
            var relativo = punto - centro;
            if (relativo.sqrMagnitude < 1e-6f) return;
            var s = Settore(relativo, piuVicini.Length);
            if (piuVicini[s] is not { } attuale || relativo.sqrMagnitude < (attuale - centro).sqrMagnitude)
                piuVicini[s] = punto;
        }

        static List<Vector2> Contorno(Vector2?[] piuVicini, Vector2 centro)
        {
            var n = piuVicini.Length;
            var contorno = new List<Vector2>(n);
            for (var s = 0; s < n; s++)
            {
                if (piuVicini[s] is { } punto)
                {
                    contorno.Add(punto);
                    continue;
                }
                var prima = Vicino(piuVicini, s, -1, out var passiPrima);
                var dopo = Vicino(piuVicini, s, +1, out var passiDopo);
                var raggio = Mathf.Lerp((prima - centro).magnitude, (dopo - centro).magnitude,
                    passiPrima / (float)(passiPrima + passiDopo));
                var angolo = AngoloCentrale(s, n);
                contorno.Add(centro + new Vector2(Mathf.Cos(angolo), Mathf.Sin(angolo)) * raggio);
            }
            return contorno;
        }

        static Vector2 Vicino(Vector2?[] piuVicini, int da, int verso, out int passi)
        {
            var n = piuVicini.Length;
            for (passi = 1; passi <= n; passi++)
                if (piuVicini[((da + verso * passi) % n + n) % n] is { } punto)
                    return punto;
            throw new InvalidOperationException("nessun settore pieno");
        }
    }
}
