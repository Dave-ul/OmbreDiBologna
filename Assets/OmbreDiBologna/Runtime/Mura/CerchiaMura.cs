using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La terza cerchia sulla pianta: il confine lungo i viali, semplificato, è la faccia interna delle mura; verso fuori
    /// vengono la faccia esterna, il fossato e la barriera. Le porte tagliano le mura in cortine. Gli anelli sono in senso
    /// antiorario, quindi la normale verso fuori sta a destra di ogni lato.
    /// </summary>
    public static class CerchiaMura
    {
        const float Trascurabile = 1e-4f;
        /// <summary>Una cortina tra due varchi copre al massimo un giro e poco più dell'anello.</summary>
        const int GiriMassimi = 3;

        public static AnelloMura Traccia(IReadOnlyList<Vector2> confine, ConfigMura config, float scala)
        {
            if (confine.Count < 3) throw new ArgumentException("il confine ha meno di tre punti", nameof(confine));
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("Configurazione delle mura non valida: " + string.Join("; ", errori) + ".");
            var interno = SemplificaAnello(confine, config.TolleranzaTracciato * scala);
            if (Geometria2D.AreaConSegno(interno) < 0f) interno.Reverse();
            interno = SenzaRientranze(interno, config.RientranzaMassima * scala);
            var cinta = config.SpessoreCinta;
            var fossatoDentro = cinta + config.DistanzaFossato * scala;
            var fossatoFuori = fossatoDentro + config.LarghezzaFossato * scala;
            interno = Allargabile(interno, fossatoFuori + config.StrisciaFuori);
            return new AnelloMura
            {
                Interno = interno,
                Esterno = Allarga(interno, cinta, "faccia esterna"),
                FossatoDentro = Allarga(interno, fossatoDentro, "bordo interno del fossato"),
                FossatoFuori = Allarga(interno, fossatoFuori, "bordo esterno del fossato"),
                Barriera = Allarga(interno, fossatoFuori + config.StrisciaFuori, "barriera"),
                LarghezzaFossato = config.LarghezzaFossato * scala,
            };
        }

        /// <summary>
        /// Toglie, dal meno profondo, i vertici rientranti che stanno a meno di <paramref name="profondita"/> dalla retta dei
        /// vicini: le mura passano fuori dalla rientranza, mai verso la città.
        /// </summary>
        static List<Vector2> SenzaRientranze(List<Vector2> anello, float profondita)
        {
            var punti = anello.ToList();
            while (punti.Count > 3)
            {
                var candidati = Enumerable.Range(0, punti.Count).Where(i => Rientrante(punti, i)).ToList();
                if (candidati.Count == 0) break;
                var meno = candidati.OrderBy(i => Scarto(punti, i)).First();
                if (Scarto(punti, meno) >= profondita) break;
                punti.RemoveAt(meno);
            }
            return punti;
        }

        /// <summary>
        /// Toglie i vertici che, allargando l'anello di <paramref name="distanza"/>, farebbero capovolgere un lato corto
        /// (le tacche del confine verso la città). Dei due capi del lato capovolto si toglie quello rientrante, così le mura
        /// si spostano solo verso fuori e mai sulle case; se nessuno rientra, il più vicino alla retta dei suoi vicini. Con
        /// la distanza più grande a posto, le più piccole lo sono anche.
        /// </summary>
        static List<Vector2> Allargabile(List<Vector2> anello, float distanza)
        {
            var punti = anello.ToList();
            while (punti.Count > 3)
            {
                var allargato = Spostati(punti, distanza);
                var capovolto = Enumerable.Range(0, punti.Count).Cast<int?>().FirstOrDefault(i =>
                    Vector2.Dot(punti[(i.Value + 1) % punti.Count] - punti[i.Value], allargato[(i.Value + 1) % punti.Count] - allargato[i.Value]) <= 0f);
                if (capovolto == null) return punti;
                var a = capovolto.Value;
                var b = (a + 1) % punti.Count;
                punti.RemoveAt(DaTogliere(punti, a, b));
            }
            throw new InvalidOperationException("il confine non regge le mura: restano meno di tre lati");
        }

        static int DaTogliere(List<Vector2> punti, int a, int b)
        {
            var rientraA = Rientrante(punti, a);
            var rientraB = Rientrante(punti, b);
            if (rientraA != rientraB) return rientraA ? a : b;
            return Scarto(punti, a) <= Scarto(punti, b) ? a : b;
        }

        /// <summary>In un anello antiorario un vertice rientra se lì si gira a destra.</summary>
        static bool Rientrante(List<Vector2> punti, int i)
        {
            var n = punti.Count;
            return Geometria2D.Croce(punti[i] - punti[(i + n - 1) % n], punti[(i + 1) % n] - punti[i]) < 0f;
        }

        /// <summary>Quanto il vertice si scosta dalla retta dei due vicini.</summary>
        static float Scarto(List<Vector2> punti, int i)
        {
            var n = punti.Count;
            Geometria2D.Proiezione(punti[(i + n - 1) % n], punti[(i + 1) % n], punti[i], out var distanza);
            return distanza;
        }

        /// <summary>Ogni lato spostato verso fuori; i vertici dove si incrociano le rette dei lati vicini.</summary>
        static List<Vector2> Spostati(List<Vector2> punti, float distanza)
        {
            var n = punti.Count;
            var risultato = new List<Vector2>(n);
            for (var i = 0; i < n; i++)
            {
                var prima = punti[(i + n - 1) % n];
                var qui = punti[i];
                var dopo = punti[(i + 1) % n];
                var fuoriPrima = Destra((qui - prima).normalized) * distanza;
                var fuoriDopo = Destra((dopo - qui).normalized) * distanza;
                risultato.Add(Facciate.IncrocioRette(prima + fuoriPrima, qui + fuoriPrima, qui + fuoriDopo, dopo + fuoriDopo, out var vertice)
                    ? vertice
                    : qui + fuoriDopo);
            }
            return risultato;
        }

        static List<Vector2> Allarga(List<Vector2> anello, float distanza, string cosa) =>
            Facciate.Rientra(anello, Enumerable.Repeat(-distanza, anello.Count).ToList())
            ?? throw new InvalidOperationException($"le mura non si allargano fino alla {cosa} ({distanza:0.0} m): il tracciato si incrocia");

        /// <summary>Douglas-Peucker su un anello chiuso, a partire dal primo punto e da quello più lontano.</summary>
        static List<Vector2> SemplificaAnello(IReadOnlyList<Vector2> anello, float tolleranza)
        {
            var n = anello.Count;
            var lontano = Enumerable.Range(0, n).OrderByDescending(i => (anello[i] - anello[0]).sqrMagnitude).First();
            var tenuti = new SortedSet<int> { 0, lontano };
            Semplifica(anello, 0, lontano, tolleranza, tenuti);
            Semplifica(anello, lontano, n, tolleranza, tenuti);
            return tenuti.Select(i => anello[i]).ToList();
        }

        /// <summary>Tiene il punto più lontano dalla corda tra da e a (a può valere n: è il primo punto) se supera la tolleranza.</summary>
        static void Semplifica(IReadOnlyList<Vector2> anello, int da, int a, float tolleranza, SortedSet<int> tenuti)
        {
            var n = anello.Count;
            var inizio = anello[da % n];
            var fine = anello[a % n];
            var peggiore = -1;
            var distanzaPeggiore = tolleranza;
            for (var i = da + 1; i < a; i++)
            {
                Geometria2D.Proiezione(inizio, fine, anello[i], out var distanza);
                if (distanza <= distanzaPeggiore) continue;
                distanzaPeggiore = distanza;
                peggiore = i;
            }
            if (peggiore < 0) return;
            tenuti.Add(peggiore);
            Semplifica(anello, da, peggiore, tolleranza, tenuti);
            Semplifica(anello, peggiore, a, tolleranza, tenuti);
        }

        public static float Perimetro(IReadOnlyList<Vector2> anello)
        {
            var perimetro = 0f;
            for (var i = 0; i < anello.Count; i++) perimetro += Vector2.Distance(anello[i], anello[(i + 1) % anello.Count]);
            return perimetro;
        }

        /// <summary>Ascissa lungo l'anello del punto più vicino, con quel punto e la normale verso fuori.</summary>
        public static float Ascissa(IReadOnlyList<Vector2> anello, Vector2 punto, out Vector2 piede, out Vector2 fuori)
        {
            var migliore = float.MaxValue;
            var ascissa = 0f;
            var percorso = 0f;
            piede = anello[0];
            fuori = Vector2.zero;
            for (var i = 0; i < anello.Count; i++)
            {
                var a = anello[i];
                var b = anello[(i + 1) % anello.Count];
                var lunghezza = Vector2.Distance(a, b);
                var t = Geometria2D.Proiezione(a, b, punto, out var distanza);
                if (distanza < migliore - Trascurabile)
                {
                    migliore = distanza;
                    ascissa = percorso + t * lunghezza;
                    piede = Vector2.Lerp(a, b, t);
                    fuori = Destra((b - a).normalized);
                }
                percorso += lunghezza;
            }
            return ascissa;
        }

        /// <summary>Punto dell'anello all'ascissa data (anche oltre il perimetro o negativa) e direzione del lato.</summary>
        public static Vector2 PuntoA(IReadOnlyList<Vector2> anello, float ascissa, out Vector2 direzione)
        {
            var perimetro = Perimetro(anello);
            var resto = ((ascissa % perimetro) + perimetro) % perimetro;
            for (var i = 0; i < anello.Count; i++)
            {
                var a = anello[i];
                var b = anello[(i + 1) % anello.Count];
                var lunghezza = Vector2.Distance(a, b);
                if (resto <= lunghezza || i == anello.Count - 1)
                {
                    direzione = (b - a).normalized;
                    return Vector2.Lerp(a, b, lunghezza > 0f ? Mathf.Clamp01(resto / lunghezza) : 0f);
                }
                resto -= lunghezza;
            }
            throw new InvalidOperationException("anello vuoto");
        }

        /// <summary>Le cortine tra i varchi, ognuno dato da ascissa e mezza larghezza.</summary>
        public static List<CortinaMura> Cortine(IReadOnlyList<Vector2> anello, IReadOnlyList<(float Ascissa, float Mezza)> varchi)
        {
            var perimetro = Perimetro(anello);
            if (varchi.Count == 0) return new List<CortinaMura> { Cortina(anello, 0f, perimetro) };
            var ordinati = varchi.Select(v => (s: ((v.Ascissa % perimetro) + perimetro) % perimetro, v.Mezza)).OrderBy(v => v.s).ToList();
            var cortine = new List<CortinaMura>();
            for (var i = 0; i < ordinati.Count; i++)
            {
                var da = ordinati[i].s + ordinati[i].Mezza;
                var prossimo = ordinati[(i + 1) % ordinati.Count];
                var a = prossimo.s - prossimo.Mezza + (i + 1 == ordinati.Count ? perimetro : 0f);
                if (a - da > Trascurabile) cortine.Add(Cortina(anello, da, a));
            }
            return cortine;
        }

        /// <summary>I tratti tra le ascisse da e a (a > da, anche oltre il perimetro), spezzati ai vertici dell'anello.</summary>
        static CortinaMura Cortina(IReadOnlyList<Vector2> anello, float da, float a)
        {
            var perimetro = Perimetro(anello);
            var vertici = new List<float> { 0f };
            for (var i = 0; i + 1 < anello.Count; i++) vertici.Add(vertici[^1] + Vector2.Distance(anello[i], anello[i + 1]));
            var tagli = new List<float> { da, a };
            for (var giro = -1; giro < GiriMassimi; giro++)
                tagli.AddRange(vertici.Select(v => v + giro * perimetro).Where(v => v > da + Trascurabile && v < a - Trascurabile));
            tagli.Sort();
            var cortina = new CortinaMura { Da = da, A = a };
            for (var k = 0; k + 1 < tagli.Count; k++)
                cortina.Tratti.Add(new TrattoMura { A = PuntoA(anello, tagli[k], out _), B = PuntoA(anello, tagli[k + 1], out _) });
            return cortina;
        }

        /// <summary>Centri dei merli lungo un tratto lungo <paramref name="lunghezza"/>, a passo fisso e simmetrici.</summary>
        public static List<float> Merli(float lunghezza, float passo, float larghezza)
        {
            var merli = new List<float>();
            if (lunghezza < larghezza) return merli;
            var quanti = Mathf.FloorToInt((lunghezza - larghezza) / passo + Trascurabile) + 1;
            var primo = (lunghezza - (quanti - 1) * passo) * 0.5f;
            for (var i = 0; i < quanti; i++) merli.Add(primo + i * passo);
            return merli;
        }

        /// <summary>Ascisse a passo fisso tra da e a, centrate, almeno a <paramref name="margine"/> dai capi.</summary>
        public static List<float> Ascisse(float da, float a, float passo, float margine)
        {
            var ascisse = new List<float>();
            var libero = a - da - 2f * margine;
            if (libero < 0f) return ascisse;
            var quanti = Mathf.FloorToInt(libero / passo + Trascurabile) + 1;
            var primo = da + (a - da - (quanti - 1) * passo) * 0.5f;
            for (var i = 0; i < quanti; i++) ascisse.Add(primo + i * passo);
            return ascisse;
        }

        /// <summary>Il fossato come tratti d'acqua lungo la sua mezzeria.</summary>
        public static List<TrattoCanale> Fossato(AnelloMura anello)
        {
            var n = anello.FossatoDentro.Count;
            var tratti = new List<TrattoCanale>(n);
            for (var i = 0; i < n; i++)
            {
                var j = (i + 1) % n;
                tratti.Add(new TrattoCanale
                {
                    Nome = "Fossato",
                    A = (anello.FossatoDentro[i] + anello.FossatoFuori[i]) * 0.5f,
                    B = (anello.FossatoDentro[j] + anello.FossatoFuori[j]) * 0.5f,
                    Larghezza = anello.LarghezzaFossato,
                });
            }
            return tratti;
        }

        /// <summary>Normale a destra della direzione: per un anello antiorario punta fuori.</summary>
        public static Vector2 Destra(Vector2 direzione) => new(direzione.y, -direzione.x);
    }
}
