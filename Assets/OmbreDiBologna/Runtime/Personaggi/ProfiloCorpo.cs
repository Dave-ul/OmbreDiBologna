using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Gli insiemi del profilo: il tronco con le gambe (senza braccia), la testa con i capelli, il braccio.</summary>
    public enum InsiemeProfilo { TroncoGambe, Testa, Braccio, Tutto }

    /// <summary>Un vertice del corpo in posa di riposo, con l'insieme a cui appartiene.</summary>
    public readonly struct PuntoProfilo
    {
        public readonly Vector3 Posizione;
        public readonly InsiemeProfilo Insieme;

        public PuntoProfilo(Vector3 posizione, InsiemeProfilo insieme)
        {
            Posizione = posizione;
            Insieme = insieme;
        }
    }

    /// <summary>
    /// Il profilo esterno del corpo in posa di riposo (logica pura, test in ProfiloCorpoTest): per insieme, quota e
    /// angolo dà il raggio più esterno dei vertici. I capi da codice si costruiscono come anelli su questo profilo
    /// più uno spessore, così nessun capo sta dentro il corpo o sospeso sopra di lui.
    /// </summary>
    public sealed class ProfiloCorpo
    {
        /// <summary>Passo delle quote del registro (m).</summary>
        public const float PassoQuota = 0.02f;

        /// <summary>Settori angolari del registro.</summary>
        public const int Lati = 24;

        const int Insiemi = 3;

        readonly float[] _raggi;
        readonly float _quotaBase;
        readonly int _quote;
        readonly float[] _minima = new float[Insiemi];
        readonly float[] _massima = new float[Insiemi];

        ProfiloCorpo(float quotaBase, int quote)
        {
            _quotaBase = quotaBase;
            _quote = quote;
            _raggi = new float[Insiemi * quote * Lati];
            for (var i = 0; i < Insiemi; i++)
            {
                _minima[i] = float.MaxValue;
                _massima[i] = float.MinValue;
            }
        }

        /// <summary>Costruisce il profilo dai vertici in posa di riposo.</summary>
        public static ProfiloCorpo DaVertici(IEnumerable<PuntoProfilo> punti)
        {
            if (punti == null) return new ProfiloCorpo(0f, 1);
            var elenco = new List<PuntoProfilo>(punti);
            if (elenco.Count == 0) return new ProfiloCorpo(0f, 1);
            var minimo = elenco[0].Posizione.y;
            var massimo = minimo;
            foreach (var p in elenco)
            {
                minimo = Mathf.Min(minimo, p.Posizione.y);
                massimo = Mathf.Max(massimo, p.Posizione.y);
            }
            var quote = Mathf.Max(1, Mathf.CeilToInt((massimo - minimo) / PassoQuota) + 1);
            var profilo = new ProfiloCorpo(minimo, quote);
            foreach (var p in elenco)
            {
                var insieme = (int)p.Insieme;
                if (insieme < 0 || insieme >= Insiemi) continue;
                var q = Mathf.Clamp(Mathf.FloorToInt((p.Posizione.y - minimo) / PassoQuota), 0, quote - 1);
                var raggio = Mathf.Sqrt(p.Posizione.x * p.Posizione.x + p.Posizione.z * p.Posizione.z);
                var settore = Settore(Mathf.Atan2(p.Posizione.x, p.Posizione.z));
                var indice = (insieme * quote + q) * Lati + settore;
                if (raggio > profilo._raggi[indice]) profilo._raggi[indice] = raggio;
                profilo._minima[insieme] = Mathf.Min(profilo._minima[insieme], p.Posizione.y);
                profilo._massima[insieme] = Mathf.Max(profilo._massima[insieme], p.Posizione.y);
            }
            return profilo;
        }

        static int Settore(float angolo)
        {
            var a = angolo % (Mathf.PI * 2f);
            if (a < 0f) a += Mathf.PI * 2f;
            return Mathf.Clamp(Mathf.FloorToInt(a / (Mathf.PI * 2f / Lati)), 0, Lati - 1);
        }

        /// <summary>Raggio esterno dell'insieme alla quota e all'angolo (0 se quel punto non ha vertici).</summary>
        public float Raggio(InsiemeProfilo insieme, float quota, float angolo)
        {
            if (insieme == InsiemeProfilo.Tutto)
                return Mathf.Max(Raggio(InsiemeProfilo.TroncoGambe, quota, angolo),
                    Mathf.Max(Raggio(InsiemeProfilo.Testa, quota, angolo), Raggio(InsiemeProfilo.Braccio, quota, angolo)));
            var i = (int)insieme;
            if (i < 0 || i >= Insiemi) return 0f;
            var q = (quota - _quotaBase) / PassoQuota;
            var q0 = Mathf.FloorToInt(q);
            var t = Mathf.Clamp01(q - q0);
            var settore = Settore(angolo);
            var a = Cella(i, q0, settore);
            var b = Cella(i, q0 + 1, settore);
            if (a <= 0f) return b;
            if (b <= 0f) return a;
            return Mathf.Lerp(a, b, t);
        }

        /// <summary>Raggio esterno di tutto il corpo (il massimo degli insiemi).</summary>
        public float RaggioTutto(float quota, float angolo) => Raggio(InsiemeProfilo.Tutto, quota, angolo);

        /// <summary>Raggio esterno alla posizione di un vertice, nell'insieme dato.</summary>
        public float RaggioDi(Vector3 posizione, InsiemeProfilo insieme) =>
            Raggio(insieme, posizione.y, Mathf.Atan2(posizione.x, posizione.z));

        public float QuotaMassima(InsiemeProfilo insieme)
        {
            if (insieme != InsiemeProfilo.Tutto) return _massima[Mathf.Clamp((int)insieme, 0, Insiemi - 1)];
            var massimo = float.MinValue;
            for (var i = 0; i < Insiemi; i++) massimo = Mathf.Max(massimo, _massima[i]);
            return massimo;
        }

        public float QuotaMinima(InsiemeProfilo insieme)
        {
            if (insieme != InsiemeProfilo.Tutto) return _minima[Mathf.Clamp((int)insieme, 0, Insiemi - 1)];
            var minimo = float.MaxValue;
            for (var i = 0; i < Insiemi; i++) minimo = Mathf.Min(minimo, _minima[i]);
            return minimo;
        }

        /// <summary>
        /// Un anello attorno al corpo alla quota data, sul profilo più lo spessore. È la base dei capi da codice e
        /// degli orli: ogni punto sta almeno <paramref name="spessore"/> fuori dal corpo.
        /// </summary>
        public Vector3[] Anello(InsiemeProfilo insieme, float quota, float spessore, int lati)
        {
            lati = Mathf.Max(3, lati);
            var punti = new Vector3[lati];
            for (var i = 0; i < lati; i++)
            {
                var angolo = i * Mathf.PI * 2f / lati;
                var raggio = RaggioTutto(quota, angolo) + spessore;
                punti[i] = new Vector3(Mathf.Sin(angolo) * raggio, quota, Mathf.Cos(angolo) * raggio);
            }
            return punti;
        }

        /// <summary>Valore della cella: il massimo sui settori vicini, cercando la quota più vicina con dati.</summary>
        float Cella(int insieme, int quota, int settore, int ricorsione = 0)
        {
            if (quota >= 0 && quota < _quote)
            {
                var massimo = 0f;
                for (var d = -1; d <= 1; d++)
                {
                    var s = settore + d;
                    if (s < 0) s += Lati;
                    if (s >= Lati) s -= Lati;
                    massimo = Mathf.Max(massimo, _raggi[(insieme * _quote + quota) * Lati + s]);
                }
                if (massimo > 0f) return massimo;
            }
            if (ricorsione >= 3) return 0f;
            var su = Cella(insieme, quota + 1, settore, ricorsione + 1);
            var giu = Cella(insieme, quota - 1, settore, ricorsione + 1);
            return Mathf.Max(su, giu);
        }
    }
}
