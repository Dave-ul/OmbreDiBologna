using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Tratto di facciata sulla strada.</summary>
    public readonly struct TrattoFacciata
    {
        public readonly Vector2 A;
        public readonly Vector2 B;
        public readonly string Strada;

        public TrattoFacciata(Vector2 a, Vector2 b, string strada)
        {
            A = a;
            B = b;
            Strada = strada;
        }
    }

    /// <summary>Fila di case lungo un lato: parte da Inizio e va lungo Direzione per Lunghezza, con la strada a destra.</summary>
    public sealed class FronteAnello
    {
        public int Lato;
        public string Strada = "";
        public Vector2 Inizio;
        public Vector2 Direzione;
        public int Moduli;
        public float Lunghezza;
        public Vector2Int ModuliLotto;
    }

    /// <summary>Corpo d'angolo o di riempimento: poligono convesso in senso antiorario, con i suoi tratti sulla strada.</summary>
    public sealed class PezzoAngolo
    {
        public List<Vector2> Contorno = new();
        public List<TrattoFacciata> SullaStrada = new();
    }

    /// <summary>La fascia costruita di un isolato: le file di case lungo i lati, i pezzi d'angolo e il cortile che resta dentro.</summary>
    public sealed class Anello
    {
        public float Profondita;
        public List<FronteAnello> Fronti = new();
        public List<PezzoAngolo> Angoli = new();
        public List<Vector2> Interno = new();
    }

    /// <summary>
    /// Divide la fascia di un isolato profonda quanto le case: lungo ogni lato una fila di lotti in moduli interi; agli
    /// angoli sporgenti un pezzo che riempie lo spigolo (i lati si accorciano di profondità x tan(svolta / 2)), dietro gli
    /// angoli rientranti un rombo. I centimetri che non fanno un modulo vanno ai pezzi d'angolo. Le case stanno a sinistra
    /// del contorno: per un isolato in senso antiorario dentro, per un chiostro in senso orario fuori dal cortile.
    /// </summary>
    public static class AnelloIsolato
    {
        const float Trascurabile = 1e-3f;
        const float TolleranzaModulo = 1e-3f;

        sealed class Lato
        {
            public Vector2 A;
            public Vector2 Direzione;
            public Vector2 Dentro;
            public float Lunghezza;
            public string Strada;
            /// <summary>Dal punto A all'inizio delle case, e dalla fine delle case al punto B.</summary>
            public float Inizio;
            public float Fine;
        }

        /// <summary>Null se un lato è più corto dei suoi angoli o se la fascia si incrocia: l'isolato è troppo stretto.</summary>
        public static Anello Costruisci(IReadOnlyList<Vector2> facciata, IReadOnlyList<string> nomi, float profondita, float modulo,
            Func<Vector2, Vector2Int> moduliLotto, float svoltaMassimaGradi)
        {
            var n = facciata.Count;
            var verso = Mathf.Sign(Geometria2D.AreaConSegno(facciata));
            var interno = Facciate.Rientra(facciata, Enumerable.Repeat(profondita * verso, n).ToList());
            if (interno == null) return null;
            var lati = Lati(facciata, nomi);
            var svolte = Enumerable.Range(0, n).Select(v => Svolta(lati[(v + n - 1) % n], lati[v])).ToArray();
            var sporgenti = svolte.Select(s => s > Trascurabile).ToArray();
            if (svolte.Any(s => s * Mathf.Rad2Deg > svoltaMassimaGradi)) return null; // spigolo sporgente troppo acuto
            var anello = new Anello { Profondita = profondita, Interno = interno };
            for (var i = 0; i < n; i++)
            {
                var lato = lati[i];
                lato.Inizio = Ugnatura(svolte[i], profondita);
                lato.Fine = Ugnatura(svolte[(i + 1) % n], profondita);
                var fronte = Fronte(i, lato, modulo, moduliLotto, sporgenti[i], sporgenti[(i + 1) % n]);
                if (fronte == null) return null;
                anello.Fronti.Add(fronte);
            }
            for (var v = 0; v < n; v++)
                AggiungiAngoli(anello.Angoli, lati[(v + n - 1) % n], lati[v], facciata[v], interno[v], svolte[v], profondita, svoltaMassimaGradi);
            return anello;
        }

        static List<Lato> Lati(IReadOnlyList<Vector2> facciata, IReadOnlyList<string> nomi)
        {
            var lati = new List<Lato>(facciata.Count);
            for (var i = 0; i < facciata.Count; i++)
            {
                var a = facciata[i];
                var b = facciata[(i + 1) % facciata.Count];
                var direzione = (b - a).normalized;
                lati.Add(new Lato { A = a, Direzione = direzione, Dentro = Facciate.Sinistra(direzione), Lunghezza = Vector2.Distance(a, b), Strada = nomi[i] });
            }
            return lati;
        }

        /// <summary>Angolo di svolta in radianti: positivo verso le case (spigolo sporgente), negativo all'opposto.</summary>
        static float Svolta(Lato prima, Lato dopo) =>
            Mathf.Atan2(Geometria2D.Croce(prima.Direzione, dopo.Direzione), Vector2.Dot(prima.Direzione, dopo.Direzione));

        /// <summary>Quanto si accorcia un lato per lasciare lo spigolo al pezzo d'angolo: zero agli angoli rientranti.</summary>
        static float Ugnatura(float svolta, float profondita) => svolta > Trascurabile ? profondita * Mathf.Tan(svolta * 0.5f) : 0f;

        static FronteAnello Fronte(int indice, Lato lato, float modulo, Func<Vector2, Vector2Int> moduliLotto, bool inizioSporge, bool fineSporge)
        {
            var disponibile = lato.Lunghezza - lato.Inizio - lato.Fine;
            if (disponibile < -Trascurabile) return null;
            var lotti = moduliLotto(lato.A + lato.Direzione * (lato.Lunghezza * 0.5f));
            var moduli = ModuliDivisibili(Mathf.FloorToInt(Mathf.Max(0f, disponibile) / modulo + TolleranzaModulo), lotti);
            var resto = Mathf.Max(0f, disponibile - moduli * modulo);
            if (inizioSporge == fineSporge)
            {
                lato.Inizio += resto * 0.5f;
                lato.Fine += resto * 0.5f;
            }
            else if (inizioSporge) lato.Inizio += resto;
            else lato.Fine += resto;
            return new FronteAnello
            {
                Lato = indice, Strada = lato.Strada, Inizio = lato.A + lato.Direzione * lato.Inizio, Direzione = lato.Direzione,
                Moduli = moduli, Lunghezza = moduli * modulo, ModuliLotto = lotti,
            };
        }

        /// <summary>Il numero di moduli più alto, non oltre il disponibile, che si divide in lotti tra minimo e massimo; zero se nessuno.</summary>
        public static int ModuliDivisibili(int disponibili, Vector2Int lotti)
        {
            for (var moduli = disponibili; moduli >= lotti.x; moduli--)
                if ((moduli + lotti.y - 1) / lotti.y <= moduli / lotti.x) return moduli;
            return 0;
        }

        static void AggiungiAngoli(List<PezzoAngolo> angoli, Lato prima, Lato dopo, Vector2 vertice, Vector2 interno, float svolta,
            float profondita, float svoltaMassimaGradi)
        {
            var finePrima = vertice - prima.Direzione * prima.Fine;
            var inizioDopo = vertice + dopo.Direzione * dopo.Inizio;
            if (svolta > Trascurabile)
            {
                angoli.Add(Pezzo(new[] { finePrima, vertice, inizioDopo, inizioDopo + dopo.Dentro * profondita, interno, finePrima + prima.Dentro * profondita },
                    new TrattoFacciata(finePrima, vertice, prima.Strada), new TrattoFacciata(vertice, inizioDopo, dopo.Strada)));
                return;
            }
            if (prima.Fine > Trascurabile)
                angoli.Add(Pezzo(new[] { finePrima, vertice, vertice + prima.Dentro * profondita, finePrima + prima.Dentro * profondita },
                    new TrattoFacciata(finePrima, vertice, prima.Strada)));
            if (dopo.Inizio > Trascurabile)
                angoli.Add(Pezzo(new[] { vertice, inizioDopo, inizioDopo + dopo.Dentro * profondita, vertice + dopo.Dentro * profondita },
                    new TrattoFacciata(vertice, inizioDopo, dopo.Strada)));
            if (svolta < -Trascurabile && -svolta * Mathf.Rad2Deg <= svoltaMassimaGradi)
                angoli.Add(Pezzo(new[] { vertice, vertice + dopo.Dentro * profondita, interno, vertice + prima.Dentro * profondita }));
        }

        /// <summary>Pezzo in senso antiorario senza punti doppi; i tratti sulla strada troppo corti si scartano.</summary>
        static PezzoAngolo Pezzo(IEnumerable<Vector2> punti, params TrattoFacciata[] sullaStrada)
        {
            var contorno = new List<Vector2>();
            foreach (var p in punti)
                if (contorno.Count == 0 || Vector2.Distance(contorno[^1], p) > Trascurabile) contorno.Add(p);
            if (contorno.Count > 1 && Vector2.Distance(contorno[0], contorno[^1]) <= Trascurabile) contorno.RemoveAt(contorno.Count - 1);
            if (Geometria2D.AreaConSegno(contorno) < 0f) contorno.Reverse();
            return new PezzoAngolo
            {
                Contorno = contorno,
                SullaStrada = sullaStrada.Where(t => Vector2.Distance(t.A, t.B) > Trascurabile).ToList(),
            };
        }
    }
}
