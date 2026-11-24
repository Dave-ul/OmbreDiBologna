using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Grafo planare delle strade: aggancia i punti vicini, spezza gli incroci, ritaglia lungo le mura e trova le
    /// facce, cioè gli isolati e le piazze. Le facce si percorrono in senso antiorario.
    /// </summary>
    public sealed partial class GrafoStrade
    {
        /// <summary>Lato della cella della griglia che limita i confronti tra segmenti, in multipli della tolleranza.</summary>
        const float CellaInTolleranze = 64f;

        readonly struct Lato
        {
            public readonly int A;
            public readonly int B;
            public readonly string Nome;
            public readonly bool Confine;

            public Lato(int a, int b, string nome, bool confine)
            {
                A = a;
                B = b;
                Nome = nome;
                Confine = confine;
            }
        }

        readonly float tolleranza;
        readonly List<Vector2> vertici = new();
        readonly Dictionary<(int, int), List<int>> celleVertici = new();
        readonly List<Lato> lati = new();
        List<Vector2> confine;

        public GrafoStrade(float tolleranzaAggancio)
        {
            if (tolleranzaAggancio <= 0f)
                throw new ArgumentOutOfRangeException(nameof(tolleranzaAggancio), tolleranzaAggancio, "deve essere positiva");
            tolleranza = tolleranzaAggancio;
        }

        public void AggiungiLinea(IReadOnlyList<Vector2> punti, string nome) => AggiungiLinea(punti, nome, false);

        /// <summary>Tiene solo ciò che sta dentro il confine e ne fa il bordo degli isolati contro le mura.</summary>
        public void Ritaglia(IReadOnlyList<Vector2> poligono, string nome)
        {
            if (poligono.Count < 3) throw new ArgumentException("il confine ha bisogno di almeno tre punti", nameof(poligono));
            confine = poligono.ToList();
            AggiungiLinea(confine.Append(confine[0]).ToList(), nome, true);
        }

        public List<FacciaGrafo> Facce(float areaMinima)
        {
            var planari = Ritagliati(Senzadoppioni(Spezzati()));
            var adiacenze = Adiacenze(SenzaVicoliCiechi(planari));
            return TracciaFacce(adiacenze).Where(f => Geometria2D.AreaConSegno(f.Contorno) >= Mathf.Max(areaMinima, 1e-6f)).ToList();
        }

        void AggiungiLinea(IReadOnlyList<Vector2> punti, string nome, bool diConfine)
        {
            for (var i = 0; i + 1 < punti.Count; i++)
            {
                var a = Aggancia(punti[i]);
                var b = Aggancia(punti[i + 1]);
                if (a != b) lati.Add(new Lato(a, b, nome, diConfine));
            }
        }

        int Aggancia(Vector2 punto)
        {
            var cx = Mathf.FloorToInt(punto.x / tolleranza);
            var cy = Mathf.FloorToInt(punto.y / tolleranza);
            for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                    if (celleVertici.TryGetValue((cx + dx, cy + dy), out var vicini))
                        foreach (var v in vicini)
                            if (Vector2.Distance(vertici[v], punto) <= tolleranza)
                                return v;
            vertici.Add(punto);
            if (!celleVertici.TryGetValue((cx, cy), out var cella)) celleVertici[(cx, cy)] = cella = new List<int>();
            cella.Add(vertici.Count - 1);
            return vertici.Count - 1;
        }

        /// <summary>Spezza ogni lato dove ne incrocia un altro o dove un altro ci finisce sopra.</summary>
        List<Lato> Spezzati()
        {
            var tagli = lati.Select(_ => new List<(float t, int v)>()).ToList();
            var griglia = GrigliaDeiLati();
            var visti = new HashSet<(int, int)>();
            foreach (var cella in griglia.Values)
                for (var x = 0; x < cella.Count; x++)
                    for (var y = x + 1; y < cella.Count; y++)
                    {
                        var i = Mathf.Min(cella[x], cella[y]);
                        var j = Mathf.Max(cella[x], cella[y]);
                        if (visti.Add((i, j))) Confronta(i, j, tagli);
                    }
            var spezzati = new List<Lato>();
            for (var i = 0; i < lati.Count; i++) spezzati.AddRange(Pezzi(lati[i], tagli[i]));
            return spezzati;
        }

        Dictionary<(int, int), List<int>> GrigliaDeiLati()
        {
            var lato = tolleranza * CellaInTolleranze;
            var griglia = new Dictionary<(int, int), List<int>>();
            for (var i = 0; i < lati.Count; i++)
            {
                var a = vertici[lati[i].A];
                var b = vertici[lati[i].B];
                var min = Vector2.Min(a, b) - Vector2.one * tolleranza;
                var max = Vector2.Max(a, b) + Vector2.one * tolleranza;
                for (var cx = Mathf.FloorToInt(min.x / lato); cx <= Mathf.FloorToInt(max.x / lato); cx++)
                    for (var cy = Mathf.FloorToInt(min.y / lato); cy <= Mathf.FloorToInt(max.y / lato); cy++)
                    {
                        if (!griglia.TryGetValue((cx, cy), out var cella)) griglia[(cx, cy)] = cella = new List<int>();
                        cella.Add(i);
                    }
            }
            return griglia;
        }

        void Confronta(int i, int j, List<List<(float t, int v)>> tagli)
        {
            var p = lati[i];
            var q = lati[j];
            AppoggiSulFianco(p, q, tagli[i]);
            AppoggiSulFianco(q, p, tagli[j]);
            if (p.A == q.A || p.A == q.B || p.B == q.A || p.B == q.B) return;
            var a = vertici[p.A];
            var b = vertici[p.B];
            var c = vertici[q.A];
            var d = vertici[q.B];
            if (!Geometria2D.Incrocio(a, b, c, d, out var t, out var u)) return;
            if (!Interno(t, a, b) || !Interno(u, c, d)) return;
            var v = Aggancia(Vector2.Lerp(a, b, t));
            tagli[i].Add((t, v));
            tagli[j].Add((u, v));
        }

        /// <summary>Gli estremi di "altro" che cadono sul fianco di "lato", lontano dai suoi estremi.</summary>
        void AppoggiSulFianco(Lato lato, Lato altro, List<(float t, int v)> tagli)
        {
            var a = vertici[lato.A];
            var b = vertici[lato.B];
            foreach (var v in new[] { altro.A, altro.B })
            {
                if (v == lato.A || v == lato.B) continue;
                var t = Geometria2D.Proiezione(a, b, vertici[v], out var distanza);
                if (distanza <= tolleranza && Interno(t, a, b)) tagli.Add((t, v));
            }
        }

        bool Interno(float t, Vector2 a, Vector2 b)
        {
            var margine = tolleranza / Mathf.Max(Vector2.Distance(a, b), tolleranza);
            return t > margine && t < 1f - margine;
        }

        static IEnumerable<Lato> Pezzi(Lato lato, List<(float t, int v)> tagli)
        {
            var precedente = lato.A;
            foreach (var (_, v) in tagli.OrderBy(taglio => taglio.t))
            {
                if (v == precedente) continue;
                yield return new Lato(precedente, v, lato.Nome, lato.Confine);
                precedente = v;
            }
            if (precedente != lato.B) yield return new Lato(precedente, lato.B, lato.Nome, lato.Confine);
        }

        static List<Lato> Senzadoppioni(List<Lato> lati)
        {
            var visti = new HashSet<(int, int)>();
            return lati.Where(l => l.A != l.B && visti.Add((Mathf.Min(l.A, l.B), Mathf.Max(l.A, l.B)))).ToList();
        }

        List<Lato> Ritagliati(List<Lato> lati)
        {
            if (confine == null) return lati;
            return lati.Where(l => l.Confine || Geometria2D.Contiene(confine, (vertici[l.A] + vertici[l.B]) * 0.5f)).ToList();
        }

        /// <summary>Toglie a ripetizione i lati che finiscono nel vuoto: un vicolo cieco non chiude nessun isolato.</summary>
        static List<Lato> SenzaVicoliCiechi(List<Lato> lati)
        {
            var grado = new Dictionary<int, int>();
            foreach (var l in lati)
            {
                grado[l.A] = grado.GetValueOrDefault(l.A) + 1;
                grado[l.B] = grado.GetValueOrDefault(l.B) + 1;
            }
            var vivi = lati.ToList();
            bool tolti;
            do
            {
                var morti = grado.Where(g => g.Value == 1).Select(g => g.Key).ToHashSet();
                tolti = morti.Count > 0;
                foreach (var l in vivi.Where(l => morti.Contains(l.A) || morti.Contains(l.B)))
                {
                    grado[l.A]--;
                    grado[l.B]--;
                }
                vivi.RemoveAll(l => morti.Contains(l.A) || morti.Contains(l.B));
            } while (tolti);
            return vivi;
        }
    }
}
