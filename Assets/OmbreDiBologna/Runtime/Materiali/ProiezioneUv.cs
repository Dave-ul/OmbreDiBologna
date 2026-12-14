using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Proiezione a scatola delle coordinate di texture: ogni faccia usa il piano dell'asse dominante della sua
    /// normale, con le coordinate in metri. Le isole (triangoli legati da vertici condivisi) si spostano di un
    /// numero intero di ripetizioni, così i UV restano piccoli (stanno in Float16) ma le facce accostate
    /// continuano i corsi del mattone.
    /// </summary>
    public static class ProiezioneUv
    {
        const int VerticiPerTriangolo = 3;

        /// <summary>Coordinate per vertice nello spazio dell'isolato, già divise per <paramref name="metriPerRipetizione"/>.</summary>
        public static Vector2[] Scatola(Vector3[] vertici, Vector3[] normali, int[] triangoli, float metriPerRipetizione)
        {
            Controlla(vertici, normali, triangoli, metriPerRipetizione);
            var uv = new Vector2[vertici.Length];
            for (var i = 0; i < vertici.Length; i++) uv[i] = Proietta(normali[i], vertici[i]) / metriPerRipetizione;
            foreach (var isola in Isole(triangoli, vertici.Length))
            {
                var minimo = new Vector2(float.MaxValue, float.MaxValue);
                foreach (var indice in isola) minimo = Vector2.Min(minimo, uv[indice]);
                var spostamento = new Vector2(Mathf.Floor(minimo.x), Mathf.Floor(minimo.y));
                foreach (var indice in isola) uv[indice] -= spostamento;
            }
            return uv;
        }

        /// <summary>
        /// Asse dominante della normale: il piano prende gli altri due assi. Il segno si gira sulle facce opposte,
        /// così la texture non è specchiata, e "su" resta +y sui muri.
        /// </summary>
        static Vector2 Proietta(Vector3 normale, Vector3 punto)
        {
            var (x, y, z) = (Mathf.Abs(normale.x), Mathf.Abs(normale.y), Mathf.Abs(normale.z));
            if (x >= y && x >= z) return new Vector2(normale.x >= 0f ? -punto.z : punto.z, punto.y);
            if (y >= z) return new Vector2(punto.x, normale.y >= 0f ? punto.z : -punto.z);
            return new Vector2(normale.z >= 0f ? punto.x : -punto.x, punto.y);
        }

        /// <summary>Gruppi di vertici legati dai triangoli: ogni isola è una faccia o una striscia continua.</summary>
        public static List<List<int>> Isole(int[] triangoli, int quanti)
        {
            var padre = new int[quanti];
            for (var i = 0; i < quanti; i++) padre[i] = i;
            for (var t = 0; t < triangoli.Length; t += VerticiPerTriangolo)
            {
                Unisci(padre, triangoli[t], triangoli[t + 1]);
                Unisci(padre, triangoli[t + 1], triangoli[t + 2]);
            }
            var perRadice = new Dictionary<int, List<int>>();
            for (var i = 0; i < quanti; i++)
            {
                var radice = Radice(padre, i);
                if (!perRadice.TryGetValue(radice, out var isola)) perRadice[radice] = isola = new List<int>();
                isola.Add(i);
            }
            return new List<List<int>>(perRadice.Values);
        }

        static int Radice(int[] padre, int i)
        {
            while (padre[i] != i)
            {
                padre[i] = padre[padre[i]];
                i = padre[i];
            }
            return i;
        }

        static void Unisci(int[] padre, int a, int b)
        {
            var (ra, rb) = (Radice(padre, a), Radice(padre, b));
            if (ra != rb) padre[ra] = rb;
        }

        static void Controlla(Vector3[] vertici, Vector3[] normali, int[] triangoli, float metriPerRipetizione)
        {
            if (vertici == null) throw new ArgumentException("Servono i vertici.", nameof(vertici));
            if (normali == null) throw new ArgumentException("Servono le normali.", nameof(normali));
            if (triangoli == null) throw new ArgumentException("Servono i triangoli.", nameof(triangoli));
            if (normali.Length != vertici.Length)
                throw new ArgumentException($"{normali.Length} normali per {vertici.Length} vertici.", nameof(normali));
            if (metriPerRipetizione <= 0f)
                throw new ArgumentException($"Metri per ripetizione non positivi: {metriPerRipetizione}.", nameof(metriPerRipetizione));
            if (triangoli.Length % VerticiPerTriangolo != 0)
                throw new ArgumentException($"{triangoli.Length} indici non fanno triangoli interi.", nameof(triangoli));
            foreach (var indice in triangoli)
                if (indice < 0 || indice >= vertici.Length)
                    throw new ArgumentException($"Indice {indice} fuori dai {vertici.Length} vertici.", nameof(triangoli));
        }
    }
}
