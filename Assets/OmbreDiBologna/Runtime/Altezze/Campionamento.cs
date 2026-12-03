using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Un punto campionato lungo una polilinea, con la direzione del tratto e l'ascissa percorsa.</summary>
    public readonly struct CampioneLinea
    {
        public readonly Vector2 Punto;
        public readonly Vector2 Direzione;
        public readonly float Ascissa;

        public CampioneLinea(Vector2 punto, Vector2 direzione, float ascissa)
        {
            Punto = punto;
            Direzione = direzione;
            Ascissa = ascissa;
        }
    }

    /// <summary>Campionamento a passo costante di una polilinea in pianta, con le perpendicolari per misurare la strada.</summary>
    public static class Campionamento
    {
        const float LunghezzaTrascurabile = 1e-5f;
        const float PassoMinimo = 0.01f;
        const float TolleranzaDoppione = 0.01f;

        /// <summary>
        /// I punti a ogni <paramref name="passo"/> metri di cammino, più i vertici della polilinea e la fine: una piega
        /// non salta. La direzione è quella del tratto che esce dal campione (all'ultimo punto, quella d'arrivo).
        /// </summary>
        public static List<CampioneLinea> Lungo(IReadOnlyList<Vector2> punti, float passo)
        {
            var campioni = new List<CampioneLinea>();
            if (punti == null || punti.Count < 2) return campioni;
            passo = Mathf.Max(PassoMinimo, passo);
            var lunghezze = new List<float>(punti.Count - 1);
            var totale = 0f;
            for (var i = 0; i + 1 < punti.Count; i++)
            {
                var lunghezza = Vector2.Distance(punti[i], punti[i + 1]);
                lunghezze.Add(lunghezza);
                totale += lunghezza;
            }
            if (totale < LunghezzaTrascurabile) return campioni;

            var ascisse = new List<float>();
            for (var ascissa = 0f; ascissa < totale - TolleranzaDoppione; ascissa += passo) ascisse.Add(ascissa);
            var vertice = 0f;
            for (var i = 0; i + 1 < lunghezze.Count; i++)
            {
                vertice += lunghezze[i];
                ascisse.Add(vertice);
            }
            ascisse.Add(totale);
            ascisse.Sort();
            foreach (var ascissa in ascisse)
            {
                if (campioni.Count > 0 && ascissa - campioni[^1].Ascissa < TolleranzaDoppione) continue;
                Aggiungi(campioni, punti, lunghezze, Mathf.Min(ascissa, totale));
            }
            return campioni;
        }

        static void Aggiungi(List<CampioneLinea> campioni, IReadOnlyList<Vector2> punti, List<float> lunghezze, float ascissa)
        {
            var percorso = 0f;
            for (var i = 0; i < lunghezze.Count; i++)
            {
                var lunghezza = lunghezze[i];
                var fine = percorso + lunghezza;
                var ultimoTratto = i == lunghezze.Count - 1;
                if (!ultimoTratto && ascissa >= fine - LunghezzaTrascurabile)
                {
                    percorso = fine;
                    continue;
                }
                var t = lunghezza > LunghezzaTrascurabile ? Mathf.Clamp01((ascissa - percorso) / lunghezza) : 0f;
                var punto = Vector2.Lerp(punti[i], punti[i + 1], t);
                var direzione = lunghezza > LunghezzaTrascurabile ? (punti[i + 1] - punti[i]) / lunghezza : Vector2.right;
                campioni.Add(new CampioneLinea(punto, direzione, ascissa));
                return;
            }
        }

        /// <summary>La perpendicolare a sinistra del cammino (x est, y nord).</summary>
        public static Vector2 Sinistra(Vector2 direzione) => new(-direzione.y, direzione.x);

        /// <summary>La perpendicolare a destra del cammino (x est, y nord).</summary>
        public static Vector2 Destra(Vector2 direzione) => new(direzione.y, -direzione.x);
    }
}
