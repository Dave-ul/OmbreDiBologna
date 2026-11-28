using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    public struct BancoPosato
    {
        public Vector2 Posizione;
        public Vector2 VersoLaVia;
    }

    /// <summary>Banchi e tende del Mercato di Mezzo lungo la via, contro le case dei due lati e sfalsati di mezzo passo.</summary>
    public static class DisposizioneBanchi
    {
        /// <summary>
        /// A sinistra della via un banco ogni <paramref name="passo"/> dal margine ai due capi, a destra sfalsati di mezzo passo;
        /// il banco tocca le case (mezza via meno mezzo banco dall'asse) e guarda il mezzo della via.
        /// </summary>
        public static List<BancoPosato> Lungo(IReadOnlyList<Vector2> via, float larghezzaVia, float passo, float margineCapi, float profonditaBanco)
        {
            var banchi = new List<BancoPosato>();
            if (via.Count < 2 || passo <= 0f) return banchi;
            var lunghezza = 0f;
            for (var i = 1; i < via.Count; i++) lunghezza += Vector2.Distance(via[i - 1], via[i]);
            var scostamento = larghezzaVia * 0.5f - profonditaBanco * 0.5f;
            const float Tolleranza = 1e-4f;
            foreach (var (lato, inizio) in new[] { (1f, margineCapi), (-1f, margineCapi + passo * 0.5f) })
                for (var s = inizio; s <= lunghezza - margineCapi + Tolleranza; s += passo)
                {
                    var punto = PuntoA(via, s, out var direzione);
                    var sinistra = new Vector2(-direzione.y, direzione.x) * lato;
                    banchi.Add(new BancoPosato { Posizione = punto + sinistra * scostamento, VersoLaVia = -sinistra });
                }
            return banchi;
        }

        static Vector2 PuntoA(IReadOnlyList<Vector2> via, float ascissa, out Vector2 direzione)
        {
            for (var i = 1; i < via.Count; i++)
            {
                var tratto = Vector2.Distance(via[i - 1], via[i]);
                direzione = (via[i] - via[i - 1]) / Mathf.Max(tratto, 1e-6f);
                if (ascissa <= tratto || i == via.Count - 1) return via[i - 1] + direzione * Mathf.Min(ascissa, tratto);
                ascissa -= tratto;
            }
            direzione = Vector2.up;
            return via[0];
        }
    }
}
