using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    public readonly struct RettangoloSuolo
    {
        public readonly Vector2 Minimo;
        public readonly Vector2 Massimo;

        public RettangoloSuolo(Vector2 minimo, Vector2 massimo)
        {
            Minimo = minimo;
            Massimo = massimo;
        }
    }

    /// <summary>
    /// Il suolo a celle quadrate: ogni cella è campagna, città o scavo (canali, fossato, vasche). Le celle uguali vicine si
    /// uniscono in rettangoli, da cui il builder fa la mesh del selciato con i buchi dove passa l'acqua.
    /// </summary>
    public sealed class RasterSuolo
    {
        public const byte Campagna = 0;
        public const byte Citta = 1;
        public const byte Scavo = 2;

        public readonly Vector2 Minimo;
        public readonly float Cella;
        public readonly int Colonne;
        public readonly int Righe;
        readonly byte[] celle;

        public RasterSuolo(Vector2 minimo, Vector2 massimo, float cella)
        {
            if (cella <= 0f) throw new ArgumentOutOfRangeException(nameof(cella), cella, "la cella deve essere positiva");
            if (massimo.x <= minimo.x || massimo.y <= minimo.y) throw new ArgumentException("il rettangolo del suolo è vuoto");
            Minimo = minimo;
            Cella = cella;
            Colonne = Mathf.CeilToInt((massimo.x - minimo.x) / cella - 1e-4f);
            Righe = Mathf.CeilToInt((massimo.y - minimo.y) / cella - 1e-4f);
            celle = new byte[Colonne * Righe];
        }

        public byte this[int colonna, int riga] => celle[riga * Colonne + colonna];

        public Vector2 Centro(int colonna, int riga) => Minimo + new Vector2((colonna + 0.5f) * Cella, (riga + 0.5f) * Cella);

        /// <summary>Le celle con il centro dentro il poligono, riga per riga con la regola pari-dispari.</summary>
        public void Riempi(IReadOnlyList<Vector2> poligono, byte codice)
        {
            var incroci = new List<float>();
            for (var r = 0; r < Righe; r++)
            {
                var y = Centro(0, r).y;
                incroci.Clear();
                for (int i = 0, j = poligono.Count - 1; i < poligono.Count; j = i++)
                {
                    var a = poligono[j];
                    var b = poligono[i];
                    if ((a.y > y) == (b.y > y)) continue;
                    incroci.Add(a.x + (y - a.y) / (b.y - a.y) * (b.x - a.x));
                }
                incroci.Sort();
                for (var k = 0; k + 1 < incroci.Count; k += 2) RiempiRiga(r, incroci[k], incroci[k + 1], codice);
            }
        }

        /// <summary>Come <see cref="Riempi"/>, ma salta le celle che nell'altro raster sono di scavo: il piano non copre l'acqua.</summary>
        public void RiempiTogliendo(IReadOnlyList<Vector2> poligono, byte codice, RasterSuolo scavo)
        {
            if (scavo == null) throw new ArgumentNullException(nameof(scavo));
            if (scavo.Colonne != Colonne || scavo.Righe != Righe) throw new ArgumentException("raster di misura diversa", nameof(scavo));
            for (var r = 0; r < Righe; r++)
            {
                var y = Centro(0, r).y;
                var incroci = new List<float>();
                for (int i = 0, j = poligono.Count - 1; i < poligono.Count; j = i++)
                {
                    var a = poligono[j];
                    var b = poligono[i];
                    if ((a.y > y) == (b.y > y)) continue;
                    incroci.Add(a.x + (y - a.y) / (b.y - a.y) * (b.x - a.x));
                }
                incroci.Sort();
                for (var k = 0; k + 1 < incroci.Count; k += 2)
                {
                    var prima = Mathf.Max(0, Mathf.CeilToInt((incroci[k] - Minimo.x) / Cella - 0.5f));
                    var ultima = Mathf.Min(Colonne - 1, Mathf.FloorToInt((incroci[k + 1] - Minimo.x) / Cella - 0.5f));
                    for (var c = prima; c <= ultima; c++)
                        if (scavo[c, r] != Scavo) celle[r * Colonne + c] = codice;
                }
            }
        }

        /// <summary>Le celle della riga con il centro tra x0 e x1.</summary>
        void RiempiRiga(int riga, float x0, float x1, byte codice)
        {
            var prima = Mathf.Max(0, Mathf.CeilToInt((x0 - Minimo.x) / Cella - 0.5f));
            var ultima = Mathf.Min(Colonne - 1, Mathf.FloorToInt((x1 - Minimo.x) / Cella - 0.5f));
            for (var c = prima; c <= ultima; c++) celle[riga * Colonne + c] = codice;
        }

        /// <summary>Le celle con il centro a meno di <paramref name="raggio"/> dal segmento ab.</summary>
        public void Capsula(Vector2 a, Vector2 b, float raggio, byte codice)
        {
            var minimo = Vector2.Min(a, b) - Vector2.one * raggio;
            var massimo = Vector2.Max(a, b) + Vector2.one * raggio;
            var (c0, r0) = Indici(minimo);
            var (c1, r1) = Indici(massimo);
            for (var r = Mathf.Max(0, r0); r <= Mathf.Min(Righe - 1, r1); r++)
            for (var c = Mathf.Max(0, c0); c <= Mathf.Min(Colonne - 1, c1); c++)
            {
                Geometria2D.Proiezione(a, b, Centro(c, r), out var distanza);
                if (distanza < raggio) celle[r * Colonne + c] = codice;
            }
        }

        (int, int) Indici(Vector2 punto) =>
            (Mathf.FloorToInt((punto.x - Minimo.x) / Cella), Mathf.FloorToInt((punto.y - Minimo.y) / Cella));

        public int Conta(byte codice)
        {
            var quante = 0;
            foreach (var cella in celle)
                if (cella == codice) quante++;
            return quante;
        }

        /// <summary>
        /// Rettangoli disgiunti che coprono esattamente le celle con quel codice: da ogni cella libera si prende la fila più
        /// lunga nella riga e la si allunga verso l'alto finché le righe sopra hanno la stessa fila tutta uguale.
        /// </summary>
        public List<RettangoloSuolo> Rettangoli(byte codice)
        {
            var presi = new bool[celle.Length];
            var rettangoli = new List<RettangoloSuolo>();
            for (var r = 0; r < Righe; r++)
            for (var c = 0; c < Colonne; c++)
            {
                if (!Libera(c, r, codice, presi)) continue;
                var fine = c;
                while (fine + 1 < Colonne && Libera(fine + 1, r, codice, presi)) fine++;
                var alto = r;
                while (alto + 1 < Righe && FilaLibera(c, fine, alto + 1, codice, presi)) alto++;
                for (var rr = r; rr <= alto; rr++)
                for (var cc = c; cc <= fine; cc++)
                    presi[rr * Colonne + cc] = true;
                rettangoli.Add(new RettangoloSuolo(Minimo + new Vector2(c, r) * Cella, Minimo + new Vector2(fine + 1, alto + 1) * Cella));
            }
            return rettangoli;
        }

        bool Libera(int c, int r, byte codice, bool[] presi) => celle[r * Colonne + c] == codice && !presi[r * Colonne + c];

        bool FilaLibera(int c0, int c1, int r, byte codice, bool[] presi)
        {
            for (var c = c0; c <= c1; c++)
                if (!Libera(c, r, codice, presi)) return false;
            return true;
        }
    }
}
