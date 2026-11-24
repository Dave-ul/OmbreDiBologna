using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Prese ferme della città in una griglia orizzontale, per cercare quelle vicine senza scorrerle tutte: una presa
    /// sta in ogni cella toccata dal suo bordo. Gli identificativi partono da <see cref="PrimoId"/>, lontano da quelli
    /// degli oggetti di scena.
    /// </summary>
    public sealed class RegistroAppigli
    {
        public const int PrimoId = 1 << 30;

        readonly float latoCella;
        readonly Dictionary<long, List<int>> celle = new();
        readonly Dictionary<int, PresaAppiglio> prese = new();
        readonly HashSet<int> giaViste = new();
        int prossimo = PrimoId;

        public RegistroAppigli(float latoCella)
        {
            if (latoCella <= 0f) throw new ArgumentOutOfRangeException(nameof(latoCella), latoCella, "Il lato della cella dev'essere positivo.");
            this.latoCella = latoCella;
        }

        public int Conteggio => prese.Count;

        public int Aggiungi(Vector3 centro, Vector3 normale, float larghezza, bool sommita)
        {
            var id = prossimo++;
            var presa = new PresaAppiglio(id, centro, normale, larghezza, sommita);
            prese[id] = presa;
            foreach (var chiave in Celle(presa, 0f))
            {
                if (!celle.TryGetValue(chiave, out var lista)) celle[chiave] = lista = new List<int>();
                lista.Add(id);
            }
            return id;
        }

        public void Togli(int id)
        {
            if (!prese.Remove(id, out var presa)) return;
            foreach (var chiave in Celle(presa, 0f))
                if (celle.TryGetValue(chiave, out var lista)) lista.Remove(id);
        }

        /// <summary>Aggiunge a <paramref name="risultato"/> le prese il cui bordo passa entro il raggio dal punto.</summary>
        public void Vicini(Vector3 punto, float raggio, List<PresaAppiglio> risultato)
        {
            giaViste.Clear();
            var raggioQuadro = raggio * raggio;
            var (x0, z0) = Cella(punto.x - raggio, punto.z - raggio);
            var (x1, z1) = Cella(punto.x + raggio, punto.z + raggio);
            for (var x = x0; x <= x1; x++)
            for (var z = z0; z <= z1; z++)
            {
                if (!celle.TryGetValue(Chiave(x, z), out var lista)) continue;
                foreach (var id in lista)
                {
                    if (!giaViste.Add(id)) continue;
                    var presa = prese[id];
                    var vicino = presa.Punto(presa.ScostamentoPiuVicino(punto));
                    if ((vicino - punto).sqrMagnitude <= raggioQuadro) risultato.Add(presa);
                }
            }
        }

        IEnumerable<long> Celle(PresaAppiglio presa, float margine)
        {
            var a = presa.Punto(-presa.SemiLarghezza);
            var b = presa.Punto(presa.SemiLarghezza);
            var (x0, z0) = Cella(Mathf.Min(a.x, b.x) - margine, Mathf.Min(a.z, b.z) - margine);
            var (x1, z1) = Cella(Mathf.Max(a.x, b.x) + margine, Mathf.Max(a.z, b.z) + margine);
            for (var x = x0; x <= x1; x++)
            for (var z = z0; z <= z1; z++)
                yield return Chiave(x, z);
        }

        (int, int) Cella(float x, float z) => (Mathf.FloorToInt(x / latoCella), Mathf.FloorToInt(z / latoCella));

        static long Chiave(int x, int z) => ((long)x << 32) ^ (uint)z;
    }
}
