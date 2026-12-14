using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Una fascia orizzontale del trim sheet: nome della superficie e intervallo di V nella texture.</summary>
    [Serializable]
    public struct FasciaTrim
    {
        public string Nome;
        [Range(0f, 1f)] public float VMin;
        [Range(0f, 1f)] public float VMax;

        public FasciaTrim(string nome, float vMin, float vMax)
        {
            Nome = nome;
            VMin = vMin;
            VMax = vMax;
        }
    }

    /// <summary>
    /// Coordinate di texture per i pezzi lunghi e sottili del trim sheet (cornici, marcapiani, davanzali,
    /// architravi): u lungo il lato orizzontale più lungo in metri, v dentro la fascia secondo l'altezza sul pezzo.
    /// Le facce sopra e sotto prendono il centro della fascia.
    /// </summary>
    public static class TrimSheet
    {
        /// <summary>Sotto questo dislivello il pezzo è piatto e non c'è un'altezza da cui ricavare v.</summary>
        const float AltezzaMinima = 1e-4f;

        public static FasciaTrim Trova(IReadOnlyList<FasciaTrim> fasce, string nome)
        {
            if (fasce == null) throw new ArgumentException("Servono le fasce del trim sheet.", nameof(fasce));
            foreach (var fascia in fasce)
                if (fascia.Nome == nome) return fascia;
            throw new ArgumentException($"Fascia sconosciuta: {nome}.", nameof(nome));
        }

        public static Vector2[] Fascia(FasciaTrim fascia, Vector3[] vertici, Vector3[] normali, float metriPerRipetizione)
        {
            Controlla(vertici, normali, metriPerRipetizione);
            var (minimo, massimo) = Estremi(vertici);
            var lungoX = massimo.x - minimo.x >= massimo.z - minimo.z;
            var altezza = massimo.y - minimo.y;
            var centro = (fascia.VMin + fascia.VMax) * 0.5f;
            var uv = new Vector2[vertici.Length];
            var minimoU = float.MaxValue;
            for (var i = 0; i < vertici.Length; i++)
            {
                var punto = vertici[i];
                var u = (lungoX ? punto.x : punto.z) / metriPerRipetizione;
                uv[i] = new Vector2(u, Verso(fascia, normali[i], punto.y, minimo.y, altezza, centro));
                minimoU = Mathf.Min(minimoU, u);
            }
            var spostamento = Mathf.Floor(minimoU);
            for (var i = 0; i < uv.Length; i++) uv[i].x -= spostamento;
            return uv;
        }

        /// <summary>Facce orizzontali al centro della fascia, le altre secondo l'altezza sul pezzo.</summary>
        static float Verso(FasciaTrim fascia, Vector3 normale, float y, float minimoY, float altezza, float centro)
        {
            if (Mathf.Abs(normale.y) >= 0.7f || altezza < AltezzaMinima) return centro;
            return Mathf.Lerp(fascia.VMin, fascia.VMax, (y - minimoY) / altezza);
        }

        static (Vector3 minimo, Vector3 massimo) Estremi(Vector3[] vertici)
        {
            var minimo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var massimo = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            foreach (var vertice in vertici)
            {
                minimo = Vector3.Min(minimo, vertice);
                massimo = Vector3.Max(massimo, vertice);
            }
            return (minimo, massimo);
        }

        static void Controlla(Vector3[] vertici, Vector3[] normali, float metriPerRipetizione)
        {
            if (vertici == null) throw new ArgumentException("Servono i vertici.", nameof(vertici));
            if (normali == null) throw new ArgumentException("Servono le normali.", nameof(normali));
            if (normali.Length != vertici.Length)
                throw new ArgumentException($"{normali.Length} normali per {vertici.Length} vertici.", nameof(normali));
            if (metriPerRipetizione <= 0f)
                throw new ArgumentException($"Metri per ripetizione non positivi: {metriPerRipetizione}.", nameof(metriPerRipetizione));
        }
    }
}
