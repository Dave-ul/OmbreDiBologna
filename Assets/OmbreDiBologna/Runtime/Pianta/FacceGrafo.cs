using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Faccia del grafo delle strade: un isolato o una piazza, con il nome della via di ogni lato.</summary>
    public sealed class FacciaGrafo
    {
        public List<Vector2> Contorno = new();
        /// <summary>NomiLati[i] è il nome del lato da Contorno[i] a Contorno[i + 1].</summary>
        public List<string> NomiLati = new();

        public float QuotaBordo(string nome) => QuotaBordo(n => n == nome);

        public float QuotaBordo(Func<string, bool> condizione)
        {
            float totale = 0f, scelta = 0f;
            for (var i = 0; i < Contorno.Count; i++)
            {
                var lunghezza = Vector2.Distance(Contorno[i], Contorno[(i + 1) % Contorno.Count]);
                totale += lunghezza;
                if (condizione(NomiLati[i])) scelta += lunghezza;
            }
            return totale > 0f ? scelta / totale : 0f;
        }
    }

    public sealed partial class GrafoStrade
    {
        sealed class Vicini
        {
            public readonly List<int> Ordine = new();
            public readonly List<string> Nomi = new();
            public readonly Dictionary<int, int> Posizione = new();
        }

        Dictionary<int, Vicini> Adiacenze(List<Lato> lati)
        {
            var grezzi = new Dictionary<int, List<(int v, string nome)>>();
            foreach (var l in lati)
            {
                Aggiungi(grezzi, l.A, l.B, l.Nome);
                Aggiungi(grezzi, l.B, l.A, l.Nome);
            }
            var adiacenze = new Dictionary<int, Vicini>();
            foreach (var (u, lista) in grezzi.OrderBy(g => g.Key))
            {
                var vicini = new Vicini();
                foreach (var (v, nome) in lista.OrderBy(x => Angolo(u, x.v)))
                {
                    vicini.Posizione[v] = vicini.Ordine.Count;
                    vicini.Ordine.Add(v);
                    vicini.Nomi.Add(nome);
                }
                adiacenze[u] = vicini;
            }
            return adiacenze;
        }

        static void Aggiungi(Dictionary<int, List<(int, string)>> grezzi, int da, int a, string nome)
        {
            if (!grezzi.TryGetValue(da, out var lista)) grezzi[da] = lista = new List<(int, string)>();
            lista.Add((a, nome));
        }

        float Angolo(int da, int a)
        {
            var d = vertici[a] - vertici[da];
            return Mathf.Atan2(d.y, d.x);
        }

        /// <summary>
        /// Percorre ogni semilato una volta: arrivati in v da u si prosegue col vicino che precede u in senso
        /// antiorario, così la faccia resta sempre a sinistra. Le facce limitate hanno area positiva.
        /// </summary>
        List<FacciaGrafo> TracciaFacce(Dictionary<int, Vicini> adiacenze)
        {
            var percorsi = new HashSet<(int, int)>();
            var facce = new List<FacciaGrafo>();
            var limite = adiacenze.Values.Sum(v => v.Ordine.Count) + 1;
            foreach (var (u0, vicini) in adiacenze)
                for (var k = 0; k < vicini.Ordine.Count; k++)
                {
                    if (percorsi.Contains((u0, vicini.Ordine[k]))) continue;
                    var faccia = Faccia(adiacenze, u0, k, percorsi, limite);
                    if (faccia != null && Geometria2D.AreaConSegno(faccia.Contorno) > 0f) facce.Add(faccia);
                }
            return facce;
        }

        FacciaGrafo Faccia(Dictionary<int, Vicini> adiacenze, int u0, int k0, HashSet<(int, int)> percorsi, int limite)
        {
            var faccia = new FacciaGrafo();
            var u = u0;
            var k = k0;
            for (var passi = 0; passi < limite; passi++)
            {
                var vicini = adiacenze[u];
                var v = vicini.Ordine[k];
                if (!percorsi.Add((u, v))) return u == u0 && passi > 0 ? Semplificata(faccia) : null;
                faccia.Contorno.Add(vertici[u]);
                faccia.NomiLati.Add(vicini.Nomi[k]);
                var arrivo = adiacenze[v];
                var n = arrivo.Ordine.Count;
                k = (arrivo.Posizione[u] - 1 + n) % n;
                u = v;
            }
            return null;
        }

        /// <summary>Toglie i vertici quasi allineati tra due lati della stessa via: un vicolo cieco tolto lascia un vertice inutile.</summary>
        FacciaGrafo Semplificata(FacciaGrafo faccia)
        {
            var c = faccia.Contorno;
            var nomi = faccia.NomiLati;
            for (var i = 0; c.Count > 3 && i < c.Count;)
            {
                var prima = (i - 1 + c.Count) % c.Count;
                var dopo = (i + 1) % c.Count;
                Geometria2D.Proiezione(c[prima], c[dopo], c[i], out var scarto);
                if (nomi[prima] == nomi[i] && scarto <= tolleranza)
                {
                    c.RemoveAt(i);
                    nomi.RemoveAt(i);
                }
                else i++;
            }
            return faccia;
        }
    }
}
