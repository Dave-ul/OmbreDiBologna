using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Contorno di un isolato con il nome della via di ogni lato: Nomi[i] va da Punti[i] a Punti[i + 1].</summary>
    public sealed class ContornoConNomi
    {
        public List<Vector2> Punti = new();
        public List<string> Nomi = new();
    }

    /// <summary>Contorno regolato perché il rientro non si capovolga, e il poligono rientrato con gli stessi lati.</summary>
    public sealed class Rientro
    {
        public ContornoConNomi Contorno;
        public List<Vector2> Rientrato;
    }

    /// <summary>
    /// Operazioni sui poligoni degli isolati: semplificazione, rientro dei lati, triangoli e sovrapposizioni.
    /// I poligoni non ripetono il primo punto; quelli in senso antiorario hanno l'interno a sinistra dei lati.
    /// </summary>
    public static class Facciate
    {
        const float Parallele = 1e-6f;
        const int LatiMinimi = 3;
        /// <summary>Oltre questa distanza dal lato corto, l'incrocio dei lati vicini è una punta da non seguire.</summary>
        const float PortataIncrocio = 2f;
        /// <summary>
        /// Seno di circa 10 gradi: sotto, due lati quasi allineati spostati di distanze diverse si incrocerebbero lontano,
        /// e l'angolo si mette a metà strada tra i due.
        /// </summary>
        const float SenoSvoltaMinima = 0.17f;
        /// <summary>Lo smusso di uno spigolo acuto prende questa parte del più corto dei due lati.</summary>
        const float QuotaSmusso = 0.45f;

        /// <summary>
        /// Toglie i punti che si scostano dalla retta dei vicini meno della tolleranza (il lato unito prende il nome del
        /// più lungo) e i lati più corti del minimo, rimettendo l'angolo dove si incrociano i lati accanto.
        /// </summary>
        public static ContornoConNomi Semplifica(IReadOnlyList<Vector2> contorno, IReadOnlyList<string> nomi, float tolleranza, float latoMinimo)
        {
            if (contorno.Count != nomi.Count) throw new ArgumentException($"{contorno.Count} punti e {nomi.Count} nomi di lato.");
            var esito = new ContornoConNomi { Punti = contorno.ToList(), Nomi = nomi.ToList() };
            while (esito.Punti.Count > LatiMinimi && TogliPunta(esito, tolleranza)) { }
            while (esito.Punti.Count > LatiMinimi && TogliPuntoAllineato(esito, tolleranza)) { }
            while (esito.Punti.Count > LatiMinimi && TogliLatoCorto(esito, latoMinimo)) { }
            return esito;
        }

        /// <summary>
        /// Toglie un vicolo cieco: un punto i cui vicini coincidono, perché il contorno ci entra e ne riesce dalla stessa
        /// parte. Restano il punto prima e il lato dopo il ritorno.
        /// </summary>
        static bool TogliPunta(ContornoConNomi c, float tolleranza)
        {
            var n = c.Punti.Count;
            for (var i = 0; i < n; i++)
            {
                var prima = (i + n - 1) % n;
                var dopo = (i + 1) % n;
                if (Vector2.Distance(c.Punti[prima], c.Punti[dopo]) >= tolleranza) continue;
                // Via la punta e il punto del ritorno: il lato da prima prosegue con il nome del lato dopo il ritorno.
                c.Nomi[prima] = c.Nomi[dopo];
                foreach (var indice in new[] { i, dopo }.OrderByDescending(k => k))
                {
                    c.Punti.RemoveAt(indice);
                    c.Nomi.RemoveAt(indice);
                }
                return true;
            }
            return false;
        }

        static bool TogliPuntoAllineato(ContornoConNomi c, float tolleranza)
        {
            var n = c.Punti.Count;
            var scelto = -1;
            var minimo = tolleranza;
            for (var i = 0; i < n; i++)
            {
                Geometria2D.Proiezione(c.Punti[(i + n - 1) % n], c.Punti[(i + 1) % n], c.Punti[i], out var scarto);
                if (scarto >= minimo) continue;
                minimo = scarto;
                scelto = i;
            }
            if (scelto < 0) return false;
            var prima = (scelto + n - 1) % n;
            var lungaPrima = Vector2.Distance(c.Punti[prima], c.Punti[scelto]) >= Vector2.Distance(c.Punti[scelto], c.Punti[(scelto + 1) % n]);
            c.Nomi[prima] = lungaPrima ? c.Nomi[prima] : c.Nomi[scelto];
            c.Punti.RemoveAt(scelto);
            c.Nomi.RemoveAt(scelto);
            return true;
        }

        static bool TogliLatoCorto(ContornoConNomi c, float latoMinimo)
        {
            var n = c.Punti.Count;
            var corto = -1;
            var minimo = latoMinimo;
            for (var i = 0; i < n; i++)
            {
                var lunghezza = Vector2.Distance(c.Punti[i], c.Punti[(i + 1) % n]);
                if (lunghezza >= minimo) continue;
                minimo = lunghezza;
                corto = i;
            }
            if (corto < 0) return false;
            Chiudi(c.Punti, c.Nomi, null, corto, latoMinimo);
            return true;
        }

        /// <summary>
        /// Toglie il lato <paramref name="lato"/> e rimette l'angolo dove si incrociano i lati accanto, se l'incrocio è entro
        /// due volte la portata dal suo centro; altrimenti nel centro. Le liste parallele perdono la voce del lato.
        /// </summary>
        static void Chiudi(List<Vector2> punti, List<string> nomi, List<float> distanze, int lato, float portata)
        {
            var n = punti.Count;
            if (lato == n - 1)
            {
                // L'ultimo lato chiude sul primo punto: si ruota il contorno perché il lato non scavalchi la fine.
                Ruota(punti);
                Ruota(nomi);
                if (distanze != null) Ruota(distanze);
                lato--;
            }
            var dopo = lato + 1;
            var a = punti[lato];
            var b = punti[dopo];
            var medio = (a + b) * 0.5f;
            var angolo = IncrocioRette(punti[(lato + n - 1) % n], a, b, punti[(dopo + 1) % n], out var x) &&
                         Vector2.Distance(x, medio) <= portata * PortataIncrocio
                ? x
                : medio;
            punti[lato] = angolo;
            punti.RemoveAt(dopo);
            nomi.RemoveAt(lato);
            distanze?.RemoveAt(lato);
        }

        /// <summary>
        /// Prepara un contorno al rientro: taglia gli spigoli sporgenti che svoltano più del massimo e chiude, uno alla volta,
        /// i lati che rientrando si capovolgerebbero. Null se il contorno sparisce o il rientro resta impossibile.
        /// </summary>
        public static Rientro Regola(IReadOnlyList<Vector2> contorno, IReadOnlyList<string> nomi, IReadOnlyList<float> distanze,
            float svoltaMassimaGradi)
        {
            var punti = contorno.ToList();
            var nomiLati = nomi.ToList();
            var spostamenti = distanze.ToList();
            var verso = Mathf.Sign(Geometria2D.AreaConSegno(punti));
            Smussa(punti, nomiLati, spostamenti, svoltaMassimaGradi, verso);
            for (var giro = contorno.Count * 2; giro > 0 && punti.Count >= LatiMinimi; giro--)
            {
                var capovolto = PiuCapovolto(punti, spostamenti, Spostati(punti, spostamenti, verso), verso);
                if (capovolto < 0) break;
                Chiudi(punti, nomiLati, spostamenti, capovolto, Mathf.Max(spostamenti[capovolto], Vector2.Distance(punti[capovolto], punti[(capovolto + 1) % punti.Count])));
            }
            if (punti.Count < LatiMinimi) return null;
            var rientrato = Rientra(punti, spostamenti);
            return rientrato == null ? null : new Rientro { Contorno = new ContornoConNomi { Punti = punti, Nomi = nomiLati }, Rientrato = rientrato };
        }

        /// <summary>Al posto di ogni spigolo sporgente troppo acuto, un lato corto tra due punti sui lati accanto.</summary>
        static void Smussa(List<Vector2> punti, List<string> nomi, List<float> distanze, float svoltaMassimaGradi, float verso)
        {
            for (var v = 0; v < punti.Count && punti.Count >= LatiMinimi; v++)
            {
                var n = punti.Count;
                var prima = (v + n - 1) % n;
                var verso1 = punti[v] - punti[prima];
                var verso2 = punti[(v + 1) % n] - punti[v];
                var croce = Geometria2D.Croce(verso1.normalized, verso2.normalized) * verso;
                var svolta = Mathf.Atan2(Mathf.Abs(croce), Vector2.Dot(verso1.normalized, verso2.normalized)) * Mathf.Rad2Deg;
                if (svolta <= svoltaMassimaGradi) continue;
                if (croce < 0f)
                {
                    // Tacca rientrante acuta: il fondo si toglie e la tacca si riempie fino alla via.
                    nomi[prima] = verso1.magnitude >= verso2.magnitude ? nomi[prima] : nomi[v];
                    punti.RemoveAt(v);
                    nomi.RemoveAt(v);
                    distanze[prima] = Mathf.Max(distanze[prima], distanze[v]);
                    distanze.RemoveAt(v);
                    v = -1;
                    continue;
                }
                var taglio = QuotaSmusso * Mathf.Min(verso1.magnitude, verso2.magnitude);
                var vertice = punti[v];
                var nome = verso1.magnitude >= verso2.magnitude ? nomi[prima] : nomi[v];
                punti[v] = vertice - verso1.normalized * taglio;
                punti.Insert(v + 1, vertice + verso2.normalized * taglio);
                nomi.Insert(v, nome);
                distanze.Insert(v, Mathf.Max(distanze[prima], distanze[v]));
                v++;
            }
        }

        /// <summary>
        /// Il lato messo peggio: quello che rientrando si capovolge di più o, se nessuno si capovolge, quello più corto delle
        /// ugnature dei suoi spigoli sporgenti (profondità x tan(svolta / 2)); -1 se tutti reggono.
        /// </summary>
        static int PiuCapovolto(List<Vector2> prima, List<float> distanze, List<Vector2> dopo, float verso)
        {
            var n = prima.Count;
            var peggiore = -1;
            var minimo = 0f;
            for (var i = 0; i < n; i++)
            {
                var originale = prima[(i + 1) % n] - prima[i];
                var lunghezza2 = Mathf.Max(originale.sqrMagnitude, Parallele);
                var rientrato = Vector2.Dot(originale, dopo[(i + 1) % n] - dopo[i]) / lunghezza2;
                var ugnature = Ugnatura(prima, i, distanze[i], verso) + Ugnatura(prima, (i + 1) % n, distanze[i], verso);
                var avanzo = (Mathf.Sqrt(lunghezza2) - ugnature) / Mathf.Sqrt(lunghezza2);
                var quota = Mathf.Min(rientrato, avanzo);
                if (quota >= minimo) continue;
                minimo = quota;
                peggiore = i;
            }
            return peggiore;
        }

        static float Ugnatura(List<Vector2> punti, int vertice, float profondita, float verso)
        {
            var n = punti.Count;
            var a = (punti[vertice] - punti[(vertice + n - 1) % n]).normalized;
            var b = (punti[(vertice + 1) % n] - punti[vertice]).normalized;
            var croce = Geometria2D.Croce(a, b) * verso;
            return croce > 0f ? profondita * Mathf.Tan(Mathf.Atan2(croce, Vector2.Dot(a, b)) * 0.5f) : 0f;
        }

        static List<Vector2> Spostati(IReadOnlyList<Vector2> contorno, IReadOnlyList<float> distanze, float verso)
        {
            var n = contorno.Count;
            var risultato = new List<Vector2>(n);
            for (var i = 0; i < n; i++)
            {
                var prima = (i + n - 1) % n;
                var (a0, a1) = LatoSpostato(contorno, prima, distanze[prima], verso);
                var (b0, b1) = LatoSpostato(contorno, i, distanze[i], verso);
                var svolta = Mathf.Abs(Geometria2D.Croce((a1 - a0).normalized, (b1 - b0).normalized));
                risultato.Add(svolta >= SenoSvoltaMinima && IncrocioRette(a0, a1, b0, b1, out var x) ? x : (a1 + b0) * 0.5f);
            }
            return risultato;
        }

        static void Ruota<T>(List<T> lista)
        {
            lista.Add(lista[0]);
            lista.RemoveAt(0);
        }

        /// <summary>
        /// Sposta ogni lato verso l'interno della sua distanza e rimette gli angoli dove le rette spostate si incrociano.
        /// Null se un lato si capovolge, se il poligono si incrocia o se cambia verso: il rientro è troppo profondo.
        /// </summary>
        public static List<Vector2> Rientra(IReadOnlyList<Vector2> contorno, IReadOnlyList<float> distanze)
        {
            if (contorno.Count < LatiMinimi || distanze.Count != contorno.Count) return null;
            var verso = Mathf.Sign(Geometria2D.AreaConSegno(contorno));
            var risultato = Spostati(contorno, distanze, verso);
            return Valido(contorno, risultato, verso) ? risultato : null;
        }

        static (Vector2, Vector2) LatoSpostato(IReadOnlyList<Vector2> contorno, int lato, float distanza, float verso)
        {
            var a = contorno[lato];
            var b = contorno[(lato + 1) % contorno.Count];
            var dentro = Sinistra((b - a).normalized) * (distanza * verso);
            return (a + dentro, b + dentro);
        }

        static bool Valido(IReadOnlyList<Vector2> prima, List<Vector2> dopo, float verso)
        {
            var n = prima.Count;
            for (var i = 0; i < n; i++)
                if (Vector2.Dot(prima[(i + 1) % n] - prima[i], dopo[(i + 1) % n] - dopo[i]) <= 0f) return false;
            return Mathf.Sign(Geometria2D.AreaConSegno(dopo)) == verso && Semplice(dopo);
        }

        /// <summary>Vero se nessun lato ne incrocia un altro non contiguo.</summary>
        public static bool Semplice(IReadOnlyList<Vector2> poligono)
        {
            var n = poligono.Count;
            for (var i = 0; i < n; i++)
            for (var j = i + 2; j < n; j++)
            {
                if (i == 0 && j == n - 1) continue;
                if (Geometria2D.Incrocio(poligono[i], poligono[(i + 1) % n], poligono[j], poligono[(j + 1) % n], out _, out _))
                    return false;
            }
            return true;
        }

        /// <summary>Triangoli di un poligono semplice, a orecchie: indici nel poligono, tre per triangolo, in senso antiorario.</summary>
        public static List<int> Triangola(IReadOnlyList<Vector2> poligono)
        {
            var restanti = Enumerable.Range(0, poligono.Count).ToList();
            if (Geometria2D.AreaConSegno(poligono) < 0f) restanti.Reverse();
            var triangoli = new List<int>(Mathf.Max(0, poligono.Count - 2) * 3);
            while (restanti.Count > LatiMinimi)
            {
                var k = TrovaOrecchio(poligono, restanti);
                if (k < 0) break;
                var n = restanti.Count;
                triangoli.AddRange(new[] { restanti[(k + n - 1) % n], restanti[k], restanti[(k + 1) % n] });
                restanti.RemoveAt(k);
            }
            if (restanti.Count == LatiMinimi) triangoli.AddRange(restanti);
            return triangoli;
        }

        static int TrovaOrecchio(IReadOnlyList<Vector2> p, List<int> restanti)
        {
            var n = restanti.Count;
            for (var k = 0; k < n; k++)
            {
                var a = p[restanti[(k + n - 1) % n]];
                var b = p[restanti[k]];
                var c = p[restanti[(k + 1) % n]];
                if (Geometria2D.Croce(b - a, c - b) <= Parallele) continue;
                var vuoto = true;
                for (var j = 0; j < n && vuoto; j++)
                {
                    if (j == k || j == (k + 1) % n || j == (k + n - 1) % n) continue;
                    vuoto = !NelTriangolo(p[restanti[j]], a, b, c);
                }
                if (vuoto) return k;
            }
            return -1;
        }

        static bool NelTriangolo(Vector2 q, Vector2 a, Vector2 b, Vector2 c) =>
            Geometria2D.Croce(b - a, q - a) >= 0f && Geometria2D.Croce(c - b, q - b) >= 0f && Geometria2D.Croce(a - c, q - c) >= 0f;

        /// <summary>Vero se i due poligoni hanno lati che si incrociano o se uno sta dentro l'altro.</summary>
        public static bool SiSovrappongono(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
        {
            for (var i = 0; i < a.Count; i++)
            for (var j = 0; j < b.Count; j++)
                if (Geometria2D.Incrocio(a[i], a[(i + 1) % a.Count], b[j], b[(j + 1) % b.Count], out _, out _))
                    return true;
            return Geometria2D.Contiene(a, b[0]) || Geometria2D.Contiene(b, a[0]);
        }

        /// <summary>Distanza del segmento ab dal poligono pieno: zero se lo tocca o ci sta dentro.</summary>
        public static float Distanza(IReadOnlyList<Vector2> poligono, Vector2 a, Vector2 b)
        {
            if (Geometria2D.Contiene(poligono, a) || Geometria2D.Contiene(poligono, b)) return 0f;
            var minima = float.MaxValue;
            for (var i = 0; i < poligono.Count; i++)
                minima = Mathf.Min(minima, DistanzaSegmenti(a, b, poligono[i], poligono[(i + 1) % poligono.Count]));
            return minima;
        }

        /// <summary>Distanza del punto dal bordo del poligono, dentro o fuori che sia.</summary>
        public static float DistanzaDalBordo(IReadOnlyList<Vector2> poligono, Vector2 punto)
        {
            var minima = float.MaxValue;
            for (var i = 0; i < poligono.Count; i++)
            {
                Geometria2D.Proiezione(poligono[i], poligono[(i + 1) % poligono.Count], punto, out var distanza);
                minima = Mathf.Min(minima, distanza);
            }
            return minima;
        }

        static float DistanzaSegmenti(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            if (Geometria2D.Incrocio(a, b, c, d, out _, out _)) return 0f;
            Geometria2D.Proiezione(c, d, a, out var da);
            Geometria2D.Proiezione(c, d, b, out var db);
            Geometria2D.Proiezione(a, b, c, out var dc);
            Geometria2D.Proiezione(a, b, d, out var dd);
            return Mathf.Min(Mathf.Min(da, db), Mathf.Min(dc, dd));
        }

        /// <summary>Incrocio della retta per a0 e a1 con quella per b0 e b1; falso se sono parallele.</summary>
        public static bool IncrocioRette(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1, out Vector2 incrocio)
        {
            var r = a1 - a0;
            var s = b1 - b0;
            var denominatore = Geometria2D.Croce(r, s);
            incrocio = a1;
            if (Mathf.Abs(denominatore) < Parallele * r.magnitude * s.magnitude) return false;
            incrocio = a0 + r * (Geometria2D.Croce(b0 - a0, s) / denominatore);
            return true;
        }

        /// <summary>Normale a sinistra della direzione: per un contorno antiorario punta dentro.</summary>
        public static Vector2 Sinistra(Vector2 direzione) => new(-direzione.y, direzione.x);
    }
}
