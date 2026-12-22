using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Una mesh con attributi della figura: vertici, normale, colore, UV e pesi d'osso.</summary>
    public sealed class DatiMeshFigura
    {
        public List<Vector3> Posizioni = new List<Vector3>();
        public List<Vector3> Normali = new List<Vector3>();
        public List<Color32> Colori = new List<Color32>();
        public List<Vector2> Uv = new List<Vector2>();
        public List<BoneWeight> Pesi = new List<BoneWeight>();
        public List<int> Triangoli = new List<int>();

        public int TriangoliConteggio => Triangoli.Count / 3;

        public DatiMeshFigura Clona() => new DatiMeshFigura
        {
            Posizioni = new List<Vector3>(Posizioni),
            Normali = new List<Vector3>(Normali),
            Colori = new List<Color32>(Colori),
            Uv = new List<Vector2>(Uv),
            Pesi = new List<BoneWeight>(Pesi),
            Triangoli = new List<int>(Triangoli),
        };

        public Bounds Ingombro()
        {
            if (Posizioni.Count == 0) return new Bounds();
            var b = new Bounds(Posizioni[0], Vector3.zero);
            for (var i = 1; i < Posizioni.Count; i++) b.Encapsulate(Posizioni[i]);
            return b;
        }

        /// <summary>Normali per vertice pesate sull'area delle facce.</summary>
        public void CalcolaNormali()
        {
            Normali = new List<Vector3>(new Vector3[Posizioni.Count]);
            for (var t = 0; t + 2 < Triangoli.Count; t += 3)
            {
                var ia = Triangoli[t];
                var ib = Triangoli[t + 1];
                var ic = Triangoli[t + 2];
                var n = Vector3.Cross(Posizioni[ib] - Posizioni[ia], Posizioni[ic] - Posizioni[ia]);
                Normali[ia] += n;
                Normali[ib] += n;
                Normali[ic] += n;
            }
            for (var i = 0; i < Normali.Count; i++)
            {
                var n = Normali[i];
                Normali[i] = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
            }
        }
    }

    /// <summary>
    /// Riduzione QEM a collasso di spigoli verso un vertice esistente (half-edge): vertici saldati per posizione
    /// (e colore) così pezzi diversi e cuciture UV non bloccano il calo, pesi, colori e UV conservati, bordi di
    /// colore e bordi aperti penalizzati. Dato un numero di triangoli lo raggiunge.
    /// </summary>
    public static class SemplificaMesh
    {
        public static DatiMeshFigura Riduci(DatiMeshFigura originale, int triangoliBersaglio,
            float penalitaColore = 25f, float penalitaBordo = 60f)
        {
            if (originale.TriangoliConteggio <= triangoliBersaglio) return originale.Clona();
            var lavorativa = Salda(originale);
            if (lavorativa.TriangoliConteggio <= triangoliBersaglio) return lavorativa;

            var vertici = lavorativa.Posizioni.Count;
            var q = new double[vertici][];
            for (var i = 0; i < vertici; i++) q[i] = new double[10];
            var facce = new List<Faccia>(lavorativa.TriangoliConteggio);
            var facceDi = new List<HashSet<int>>(vertici);
            for (var i = 0; i < vertici; i++) facceDi.Add(new HashSet<int>());
            for (var t = 0; t + 2 < lavorativa.Triangoli.Count; t += 3)
            {
                var a = lavorativa.Triangoli[t];
                var b = lavorativa.Triangoli[t + 1];
                var c = lavorativa.Triangoli[t + 2];
                var n = Vector3.Cross(lavorativa.Posizioni[b] - lavorativa.Posizioni[a],
                    lavorativa.Posizioni[c] - lavorativa.Posizioni[a]);
                if (n.sqrMagnitude < 1e-12f) continue;
                var normale = n.normalized;
                var area = n.magnitude * 0.5f;
                var indice = facce.Count;
                facce.Add(new Faccia { A = a, B = b, C = c, Normale = normale, Viva = true });
                facceDi[a].Add(indice);
                facceDi[b].Add(indice);
                facceDi[c].Add(indice);
                AggiungiQuadrica(q[a], normale, -Vector3.Dot(normale, lavorativa.Posizioni[a]), area);
                AggiungiQuadrica(q[b], normale, -Vector3.Dot(normale, lavorativa.Posizioni[b]), area);
                AggiungiQuadrica(q[c], normale, -Vector3.Dot(normale, lavorativa.Posizioni[c]), area);
            }

            var vicini = new List<HashSet<int>>(vertici);
            for (var i = 0; i < vertici; i++) vicini.Add(new HashSet<int>());
            var contaSpigoli = new Dictionary<long, int>();
            for (var t = 0; t < facce.Count; t++)
            {
                var f = facce[t];
                AggiungiSpigolo(vicini, contaSpigoli, f.A, f.B);
                AggiungiSpigolo(vicini, contaSpigoli, f.B, f.C);
                AggiungiSpigolo(vicini, contaSpigoli, f.C, f.A);
            }

            foreach (var coppia in contaSpigoli)
            {
                var a = (int)(coppia.Key >> 32);
                var b = (int)(coppia.Key & 0xffffffffL);
                var coloreDiverso = DistanzaColore(lavorativa.Colori[a], lavorativa.Colori[b]) > 0.06f;
                if (coppia.Value != 1 && !coloreDiverso) continue;
                var faccia = PrimaFaccia(facce, facceDi[a], a, b);
                if (faccia < 0) continue;
                var dir = lavorativa.Posizioni[b] - lavorativa.Posizioni[a];
                var lungo = dir.magnitude;
                if (lungo < 1e-6f) continue;
                var perpendicolare = Vector3.Cross(dir / lungo, facce[faccia].Normale);
                if (perpendicolare.sqrMagnitude < 1e-8f) continue;
                perpendicolare.Normalize();
                var peso = (coppia.Value == 1 ? penalitaBordo : penalitaColore) * lungo;
                AggiungiQuadrica(q[a], perpendicolare, -Vector3.Dot(perpendicolare, lavorativa.Posizioni[a]), peso);
                AggiungiQuadrica(q[b], perpendicolare, -Vector3.Dot(perpendicolare, lavorativa.Posizioni[b]), peso);
            }

            var fissi = new bool[vertici];
            SegnaEstremi(lavorativa.Posizioni, fissi);
            // I vertici su uno spigolo aperto sono il bordo di una superficie: si possono accorciare lungo il
            // bordo, ma un vertice di bordo non collassa dentro la superficie (aprirebbe un buco).
            var bordo = new bool[vertici];
            foreach (var coppia in contaSpigoli)
            {
                if (coppia.Value != 1) continue;
                bordo[(int)(coppia.Key >> 32)] = true;
                bordo[(int)(coppia.Key & 0xffffffffL)] = true;
            }

            var versioni = new Dictionary<long, int>();
            var stima = new ListaPriorita();
            long contatore = 0;
            for (var a = 0; a < vertici; a++)
            foreach (var b in vicini[a])
            {
                if (a >= b) continue;
                var voce = ValutaSpigolo(lavorativa, q, a, b, fissi, bordo, penalitaColore, contatore++);
                if (voce.HasValue) stima.Aggiungi(voce.Value);
            }

            var triangoli = facce.Count;
            var vivi = new bool[vertici];
            for (var i = 0; i < vertici; i++) vivi[i] = true;
            var iterazioni = 0;
            var massimo = facce.Count * 8 + 2000;
            while (triangoli > triangoliBersaglio && stima.Conteggio > 0 && iterazioni++ < massimo)
            {
                var voce = stima.Estrai();
                if (!vivi[voce.Da] || !vivi[voce.A]) continue;
                if (voce.Versione != Versione(versioni, voce.Chiave)) continue;
                if (!vicini[voce.A].Contains(voce.Da)) continue;
                // Prima si accetta solo un collasso che non piega le facce; se non ne restano, si collassa anche con
                // la sola condizione di link (nessun buco né spigolo non-manifold) per raggiungere il tetto.
                if (!PuoiCollassare(lavorativa, facce, facceDi, vicini, voce.Da, voce.A, true) &&
                    !PuoiCollassare(lavorativa, facce, facceDi, vicini, voce.Da, voce.A, false)) continue;

                var rimossi = ApplicaCollasso(lavorativa, q, facce, facceDi, vicini, vivi, voce.Da, voce.A);
                triangoli -= rimossi;
                var toccati = new List<int>(vicini[voce.A]);
                foreach (var w in toccati)
                {
                    var chiave = Chiave(voce.A, w);
                    var versione = Versione(versioni, chiave) + 1;
                    versioni[chiave] = versione;
                    var nuova = ValutaSpigolo(lavorativa, q, voce.A, w, fissi, bordo, penalitaColore, contatore++);
                    if (!nuova.HasValue) continue;
                    var v = nuova.Value;
                    v.Versione = versione;
                    stima.Aggiungi(v);
                }
            }

            return Compatta(lavorativa, facce, vivi);
        }

        /// <summary>
        /// Salda i vertici con la stessa posizione (quantizzata a 0,1 mm), ricuce i triangoli. Salda per posizione e
        /// non per colore: i vertici con tinta diversa sulla stessa cucitura sono la stessa superficie, e lasciarli
        /// separati apriva buchi a ogni collasso lungo il confine fra zone.
        /// </summary>
        public static DatiMeshFigura Salda(DatiMeshFigura originale)
        {
            var mappa = new Dictionary<string, int>(originale.Posizioni.Count);
            var risultato = new DatiMeshFigura();
            var rimappa = new int[originale.Posizioni.Count];
            for (var i = 0; i < originale.Posizioni.Count; i++)
            {
                var p = originale.Posizioni[i];
                var c = i < originale.Colori.Count ? originale.Colori[i] : new Color32(255, 255, 255, 255);
                var chiave = $"{Mathf.RoundToInt(p.x * 10000f)}:{Mathf.RoundToInt(p.y * 10000f)}:{Mathf.RoundToInt(p.z * 10000f)}";
                if (!mappa.TryGetValue(chiave, out var nuovo))
                {
                    nuovo = risultato.Posizioni.Count;
                    mappa[chiave] = nuovo;
                    risultato.Posizioni.Add(p);
                    risultato.Normali.Add(i < originale.Normali.Count ? originale.Normali[i] : Vector3.up);
                    risultato.Colori.Add(c);
                    risultato.Uv.Add(i < originale.Uv.Count ? originale.Uv[i] : Vector2.zero);
                    risultato.Pesi.Add(i < originale.Pesi.Count ? originale.Pesi[i] : new BoneWeight());
                }
                rimappa[i] = nuovo;
            }
            for (var t = 0; t + 2 < originale.Triangoli.Count; t += 3)
            {
                var a = rimappa[originale.Triangoli[t]];
                var b = rimappa[originale.Triangoli[t + 1]];
                var c = rimappa[originale.Triangoli[t + 2]];
                if (a == b || b == c || a == c) continue;
                risultato.Triangoli.Add(a);
                risultato.Triangoli.Add(b);
                risultato.Triangoli.Add(c);
            }
            risultato.CalcolaNormali();
            return risultato;
        }

        struct Faccia
        {
            public int A, B, C;
            public Vector3 Normale;
            public bool Viva;
        }

        struct Voce
        {
            public float Costo;
            public long Ordine;
            public int Da;
            public int A;
            public long Chiave;
            public int Versione;
        }

        /// <summary>Heap binario minimo semplice; le voci vecchie si scartano al controllo della versione.</summary>
        sealed class ListaPriorita
        {
            readonly List<Voce> voci = new List<Voce>();
            public int Conteggio => voci.Count;

            public void Aggiungi(Voce voce)
            {
                voci.Add(voce);
                var i = voci.Count - 1;
                while (i > 0)
                {
                    var p = (i - 1) / 2;
                    if (Confronta(voci[p], voci[i]) <= 0) break;
                    (voci[p], voci[i]) = (voci[i], voci[p]);
                    i = p;
                }
            }

            public Voce Estrai()
            {
                var cima = voci[0];
                var ultima = voci[voci.Count - 1];
                voci.RemoveAt(voci.Count - 1);
                if (voci.Count == 0) return cima;
                voci[0] = ultima;
                var i = 0;
                while (true)
                {
                    var l = i * 2 + 1;
                    var r = l + 1;
                    var m = i;
                    if (l < voci.Count && Confronta(voci[l], voci[m]) < 0) m = l;
                    if (r < voci.Count && Confronta(voci[r], voci[m]) < 0) m = r;
                    if (m == i) break;
                    (voci[i], voci[m]) = (voci[m], voci[i]);
                    i = m;
                }
                return cima;
            }

            static int Confronta(Voce a, Voce b)
            {
                var c = a.Costo.CompareTo(b.Costo);
                return c != 0 ? c : a.Ordine.CompareTo(b.Ordine);
            }
        }

        static void AggiungiQuadrica(double[] m, Vector3 n, double d, double w)
        {
            var a = (double)n.x; var b = (double)n.y; var c = (double)n.z;
            m[0] += w * a * a; m[1] += w * a * b; m[2] += w * a * c; m[3] += w * a * d;
            m[4] += w * b * b; m[5] += w * b * c; m[6] += w * b * d;
            m[7] += w * c * c; m[8] += w * c * d; m[9] += w * d * d;
        }

        static double Errore(double[] m, Vector3 p)
        {
            return m[0] * p.x * p.x + 2 * m[1] * p.x * p.y + 2 * m[2] * p.x * p.z + 2 * m[3] * p.x +
                   m[4] * p.y * p.y + 2 * m[5] * p.y * p.z + 2 * m[6] * p.y +
                   m[7] * p.z * p.z + 2 * m[8] * p.z + m[9];
        }

        static Voce? ValutaSpigolo(DatiMeshFigura mesh, double[][] q, int a, int b, bool[] fissi, bool[] bordo,
            float penalitaColore, long ordine)
        {
            var tieniA = fissi[a] || (bordo[a] && !bordo[b]);
            var tieniB = fissi[b] || (bordo[b] && !bordo[a]);
            if (tieniA && tieniB) return null;
            var colore = DistanzaColore(mesh.Colori[a], mesh.Colori[b]) * penalitaColore;
            var costoA = Errore(q[a], mesh.Posizioni[a]) + Errore(q[b], mesh.Posizioni[a]) + colore;
            var costoB = Errore(q[a], mesh.Posizioni[b]) + Errore(q[b], mesh.Posizioni[b]) + colore;
            int da, verso;
            float costo;
            if (tieniA)
            {
                da = b; verso = a; costo = (float)costoA;
            }
            else if (tieniB)
            {
                da = a; verso = b; costo = (float)costoB;
            }
            else if (costoA <= costoB)
            {
                da = b; verso = a; costo = (float)costoA;
            }
            else
            {
                da = a; verso = b; costo = (float)costoB;
            }
            return new Voce { Costo = Mathf.Max(0f, costo), Ordine = ordine, Da = da, A = verso, Chiave = Chiave(a, b) };
        }

        static bool PuoiCollassare(DatiMeshFigura mesh, List<Faccia> facce, List<HashSet<int>> facceDi,
            List<HashSet<int>> vicini, int da, int verso, bool controllaNormale)
        {
            // Condizione di link: i vicini comuni a da e verso devono essere esattamente gli spigoli opposti delle
            // facce comuni. Senza, un collasso salda due pezzi vicini e apre un buco o uno spigolo non-manifold.
            var comuni = 0;
            foreach (var w in vicini[da]) if (vicini[verso].Contains(w)) comuni++;
            var opposti = new HashSet<int>();
            foreach (var indice in facceDi[da])
            {
                var f = facce[indice];
                if (!f.Viva) continue;
                if (f.A != verso && f.B != verso && f.C != verso) continue;
                if (f.A == da) opposti.Add(f.B);
                if (f.B == da) opposti.Add(f.C);
                if (f.C == da) opposti.Add(f.A);
                if (f.A == verso || f.B == verso) { }
                var terzo = f.A != da && f.A != verso ? f.A : f.B != da && f.B != verso ? f.B : f.C;
                opposti.Remove(da);
                opposti.Remove(verso);
                if (terzo != da && terzo != verso) opposti.Add(terzo);
            }
            if (comuni != opposti.Count) return false;
            foreach (var indice in facceDi[da])
            {
                var f = facce[indice];
                if (!f.Viva) continue;
                if (f.A == verso || f.B == verso || f.C == verso) continue;
                var a = f.A == da ? verso : f.A;
                var b = f.B == da ? verso : f.B;
                var c = f.C == da ? verso : f.C;
                var nuova = Vector3.Cross(mesh.Posizioni[b] - mesh.Posizioni[a], mesh.Posizioni[c] - mesh.Posizioni[a]);
                if (nuova.sqrMagnitude < 1e-12f) return false;
                if (controllaNormale && Vector3.Dot(nuova.normalized, f.Normale) < 0.12f) return false;
            }
            return true;
        }

        static int ApplicaCollasso(DatiMeshFigura mesh, double[][] q, List<Faccia> facce,
            List<HashSet<int>> facceDi, List<HashSet<int>> vicini, bool[] vivi, int da, int verso)
        {
            var rimossi = 0;
            foreach (var indice in new List<int>(facceDi[da]))
            {
                var f = facce[indice];
                if (!f.Viva) continue;
                var contieneVerso = f.A == verso || f.B == verso || f.C == verso;
                if (contieneVerso)
                {
                    f.Viva = false;
                    facce[indice] = f;
                    facceDi[f.A].Remove(indice);
                    facceDi[f.B].Remove(indice);
                    facceDi[f.C].Remove(indice);
                    rimossi++;
                    continue;
                }
                if (f.A == da) f.A = verso;
                if (f.B == da) f.B = verso;
                if (f.C == da) f.C = verso;
                var nuova = Vector3.Cross(mesh.Posizioni[f.B] - mesh.Posizioni[f.A],
                    mesh.Posizioni[f.C] - mesh.Posizioni[f.A]);
                f.Normale = nuova.normalized;
                facce[indice] = f;
                facceDi[verso].Add(indice);
            }
            facceDi[da].Clear();
            for (var k = 0; k < 10; k++) q[verso][k] += q[da][k];
            foreach (var w in new List<int>(vicini[da]))
            {
                vicini[w].Remove(da);
                if (w == verso) continue;
                vicini[w].Add(verso);
                vicini[verso].Add(w);
            }
            vicini[verso].Remove(da);
            vicini[da].Clear();
            vivi[da] = false;
            return rimossi;
        }

        static DatiMeshFigura Compatta(DatiMeshFigura mesh, List<Faccia> facce, bool[] vivi)
        {
            var mappa = new int[mesh.Posizioni.Count];
            for (var i = 0; i < mappa.Length; i++) mappa[i] = -1;
            var risultato = new DatiMeshFigura();
            for (var t = 0; t < facce.Count; t++)
            {
                var f = facce[t];
                if (!f.Viva) continue;
                if (!vivi[f.A] || !vivi[f.B] || !vivi[f.C]) continue;
                var a = Copia(mesh, mappa, risultato, f.A);
                var b = Copia(mesh, mappa, risultato, f.B);
                var c = Copia(mesh, mappa, risultato, f.C);
                if (a == b || b == c || a == c) continue;
                var n = Vector3.Cross(risultato.Posizioni[b] - risultato.Posizioni[a],
                    risultato.Posizioni[c] - risultato.Posizioni[a]);
                if (n.sqrMagnitude < 1e-12f) continue;
                risultato.Triangoli.Add(a);
                risultato.Triangoli.Add(b);
                risultato.Triangoli.Add(c);
            }
            risultato.CalcolaNormali();
            return risultato;
        }

        static int Copia(DatiMeshFigura mesh, int[] mappa, DatiMeshFigura risultato, int indice)
        {
            if (mappa[indice] >= 0) return mappa[indice];
            var nuovo = risultato.Posizioni.Count;
            mappa[indice] = nuovo;
            risultato.Posizioni.Add(mesh.Posizioni[indice]);
            risultato.Normali.Add(indice < mesh.Normali.Count ? mesh.Normali[indice] : Vector3.up);
            risultato.Colori.Add(indice < mesh.Colori.Count ? mesh.Colori[indice] : new Color32(255, 255, 255, 255));
            risultato.Uv.Add(indice < mesh.Uv.Count ? mesh.Uv[indice] : Vector2.zero);
            risultato.Pesi.Add(indice < mesh.Pesi.Count ? mesh.Pesi[indice] : new BoneWeight());
            return nuovo;
        }

        static void SegnaEstremi(List<Vector3> posizioni, bool[] fissi)
        {
            if (posizioni.Count == 0) return;
            var min = posizioni[0];
            var max = posizioni[0];
            foreach (var p in posizioni)
            {
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
            for (var i = 0; i < posizioni.Count; i++)
            {
                var p = posizioni[i];
                if (Mathf.Abs(p.x - min.x) < 1e-6f || Mathf.Abs(p.x - max.x) < 1e-6f ||
                    Mathf.Abs(p.y - min.y) < 1e-6f || Mathf.Abs(p.y - max.y) < 1e-6f ||
                    Mathf.Abs(p.z - min.z) < 1e-6f || Mathf.Abs(p.z - max.z) < 1e-6f) fissi[i] = true;
            }
        }

        static void AggiungiSpigolo(List<HashSet<int>> vicini, Dictionary<long, int> conta, int a, int b)
        {
            vicini[a].Add(b);
            vicini[b].Add(a);
            var chiave = Chiave(a, b);
            conta.TryGetValue(chiave, out var n);
            conta[chiave] = n + 1;
        }

        static int PrimaFaccia(List<Faccia> facce, HashSet<int> candidate, int a, int b)
        {
            foreach (var i in candidate)
            {
                var f = facce[i];
                if (!f.Viva) continue;
                var haA = f.A == a || f.B == a || f.C == a;
                var haB = f.A == b || f.B == b || f.C == b;
                if (haA && haB) return i;
            }
            return -1;
        }

        static long Chiave(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
        static int Versione(Dictionary<long, int> versioni, long chiave) =>
            versioni.TryGetValue(chiave, out var v) ? v : 0;

        static float DistanzaColore(Color32 a, Color32 b)
        {
            var dr = (a.r - b.r) / 255f;
            var dg = (a.g - b.g) / 255f;
            var db = (a.b - b.b) / 255f;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }
    }
}
