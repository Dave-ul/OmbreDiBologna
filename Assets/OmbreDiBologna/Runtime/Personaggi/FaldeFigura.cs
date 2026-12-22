using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Misure della figura ricavate dallo scheletro e dalla posa di riposo (in metri, spazio radice).</summary>
    public struct MisureFigura
    {
        public Vector3 TestaCentro;
        public float RaggioTesta;
        public float YOcchi;
        public float YGomito;
        public float YPolso;
        public float AltezzaTesta;
        public float YCollo;
        public float YSpalle;
        public float YPetto;
        public float YBacino;
        public float YGinocchio;
        public float YCaviglia;
        public float LarghezzaSpalle;
        public float LarghezzaBacino;
        public float ProfonditaBacino;
        public float RaggioCollo;
        public float RaggioVita;
        /// <summary>+1 se l'osso _l sta a x positivo, -1 altrimenti.</summary>
        public float SegnoSinistra;

        public float Altezza => AltezzaTesta;

        /// <summary>Misure di prova per i test puri: figura alta 1,75 m, spalle 0,42 m.</summary>
        public static MisureFigura DiProva() => new MisureFigura
        {
            TestaCentro = new Vector3(0f, 1.64f, 0f),
            RaggioTesta = 0.105f,
            YOcchi = 1.64f,
            YGomito = 1.14f,
            YPolso = 0.90f,
            AltezzaTesta = 1.75f,
            YCollo = 1.48f,
            YSpalle = 1.42f,
            YPetto = 1.28f,
            YBacino = 0.98f,
            YGinocchio = 0.50f,
            YCaviglia = 0.08f,
            LarghezzaSpalle = 0.42f,
            LarghezzaBacino = 0.32f,
            ProfonditaBacino = 0.22f,
            RaggioCollo = 0.062f,
            RaggioVita = 0.145f,
            SegnoSinistra = 1f,
        };
    }

    /// <summary>Un vertice di un capo da codice: posizione, zona di colore e pesi per nome d'osso.</summary>
    public sealed class VerticeCapo
    {
        public Vector3 Posizione;
        public Vector3 Normale;
        public ZonaFigura Zona;
        public PesoOsso[] Pesi = Array.Empty<PesoOsso>();
        public Vector2 Uv;
        /// <summary>Quanto è chiaro il colore dipinto: 1 pieno, meno nelle pieghe e sotto gli orli.</summary>
        public float Tono = 1f;
    }

    /// <summary>La geometria pura di un capo: vertici e triangoli, senza toccare Unity.</summary>
    public sealed class DatiCapo
    {
        public readonly List<VerticeCapo> Vertici = new List<VerticeCapo>();
        public readonly List<int> Triangoli = new List<int>();

        public int Aggiungi(Vector3 posizione, ZonaFigura zona, PesoOsso[] pesi)
        {
            Vertici.Add(new VerticeCapo { Posizione = posizione, Zona = zona, Pesi = pesi });
            return Vertici.Count - 1;
        }

        public void Triangolo(int a, int b, int c)
        {
            if (a == b || b == c || a == c) return;
            Triangoli.Add(a);
            Triangoli.Add(b);
            Triangoli.Add(c);
        }

        /// <summary>Triangolo con faccia contraria, per i panni sottili visibili da entrambi i lati.</summary>
        public void TriangoloDoppio(int a, int b, int c)
        {
            Triangolo(a, b, c);
            Triangolo(a, c, b);
        }

        /// <summary>Normali per vertice pesate sull'area delle facce adiacenti.</summary>
        public void CalcolaNormali()
        {
            for (var i = 0; i < Vertici.Count; i++) Vertici[i].Normale = Vector3.zero;
            for (var t = 0; t + 2 < Triangoli.Count; t += 3)
            {
                var a = Vertici[Triangoli[t]];
                var b = Vertici[Triangoli[t + 1]];
                var c = Vertici[Triangoli[t + 2]];
                var n = Vector3.Cross(b.Posizione - a.Posizione, c.Posizione - a.Posizione);
                a.Normale += n;
                b.Normale += n;
                c.Normale += n;
            }
            for (var i = 0; i < Vertici.Count; i++)
            {
                var n = Vertici[i].Normale;
                Vertici[i].Normale = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
            }
        }

        public static PesoOsso[] Normalizza(PesoOsso[] pesi)
        {
            var somma = 0f;
            for (var i = 0; i < pesi.Length; i++) somma += Mathf.Max(0f, pesi[i].Peso);
            if (somma <= 1e-6f) return new[] { new PesoOsso("pelvis", 1f) };
            for (var i = 0; i < pesi.Length; i++) pesi[i].Peso = Mathf.Max(0f, pesi[i].Peso) / somma;
            return pesi;
        }
    }

    /// <summary>Forme di base dei capi: falde, domi, pannelli con pesi sfumati fra bacino, cosce e polpacci.</summary>
    public static class FaldeFigura
    {
        public const int LatiFalda = 14;

        public static string Lato(MisureFigura m, float x) => x * m.SegnoSinistra >= 0f ? "_l" : "_r";

        /// <summary>Pesi di una gonna o di una veste lunga: bacino in alto, cosce a metà, polpacci in basso.</summary>
        public static PesoOsso[] PesiGonna(MisureFigura m, float y, float x)
        {
            var alto = m.YBacino;
            var basso = Mathf.Max(0.02f, m.YCaviglia);
            var t = Mathf.Clamp01((y - basso) / Mathf.Max(0.01f, alto - basso));
            var sinistra = Mathf.Clamp01(0.5f + x * m.SegnoSinistra / Mathf.Max(0.05f, m.LarghezzaBacino));
            // La gonna segue quasi tutta il bacino e solo in parte le cosce; i polpacci appena, in basso:
            // piegandosi o correndo la stoffa non si stira né si buca.
            float pelvi, coscia, polpaccio;
            if (t > 0.65f)
            {
                pelvi = 1f;
                coscia = 0f;
                polpaccio = 0f;
            }
            else if (t > 0.3f)
            {
                var mezzo = Mathf.InverseLerp(0.3f, 0.65f, t);
                pelvi = Mathf.Lerp(0.6f, 1f, mezzo);
                coscia = 1f - pelvi;
                polpaccio = 0f;
            }
            else
            {
                var basso2 = Mathf.Clamp01(t / 0.3f);
                pelvi = Mathf.Lerp(0.4f, 0.6f, basso2);
                coscia = Mathf.Lerp(0.35f, 0.4f, basso2);
                polpaccio = Mathf.Lerp(0.25f, 0f, basso2);
            }
            var pesi = new List<PesoOsso>(4);
            if (pelvi > 0.001f) pesi.Add(new PesoOsso("pelvis", pelvi));
            if (coscia > 0.001f)
            {
                pesi.Add(new PesoOsso("thigh_l", coscia * sinistra));
                pesi.Add(new PesoOsso("thigh_r", coscia * (1f - sinistra)));
            }
            if (polpaccio > 0.001f)
            {
                pesi.Add(new PesoOsso("calf_l", polpaccio * sinistra));
                pesi.Add(new PesoOsso("calf_r", polpaccio * (1f - sinistra)));
            }
            if (pesi.Count == 0) pesi.Add(new PesoOsso("pelvis", 1f));
            return DatiCapo.Normalizza(Sorteggia(pesi));
        }

        /// <summary>Pesi di una veste lunga: spalle e petto in alto, bacino in vita, gambe sotto.</summary>
        public static PesoOsso[] PesiVeste(MisureFigura m, float y, float x)
        {
            if (y >= m.YPetto)
            {
                var t = Mathf.InverseLerp(m.YPetto, m.YSpalle + 0.04f, y);
                return DatiCapo.Normalizza(new[]
                {
                    new PesoOsso("spine_02", 1f - t * 0.6f),
                    new PesoOsso("spine_03", t * 0.6f),
                });
            }
            if (y >= m.YBacino)
            {
                var t = Mathf.InverseLerp(m.YBacino, m.YPetto, y);
                return DatiCapo.Normalizza(new[]
                {
                    new PesoOsso("spine_01", 1f - t),
                    new PesoOsso("spine_02", t),
                });
            }
            return PesiGonna(m, y, x);
        }

        static PesoOsso[] Sorteggia(List<PesoOsso> pesi)
        {
            pesi.Sort((a, b) => b.Peso.CompareTo(a.Peso));
            return pesi.GetRange(0, Mathf.Min(4, pesi.Count)).ToArray();
        }

        /// <summary>Un anello ellittico attorno all'asse Y, con orlo leggermente irregolare.</summary>
        public static Vector3[] Anello(Vector3 centro, float raggioX, float raggioZ, float y, int lati,
            float irregolarita, int seme)
        {
            var punti = new Vector3[lati];
            for (var i = 0; i < lati; i++)
            {
                var angolo = i * Mathf.PI * 2f / lati;
                var variazione = 1f + Irregolare(irregolarita, seme, i);
                punti[i] = new Vector3(centro.x + Mathf.Sin(angolo) * raggioX * variazione, y,
                    centro.z + Mathf.Cos(angolo) * raggioZ * variazione);
            }
            return punti;
        }

        public static float Irregolare(float ampiezza, int seme, int indice)
        {
            if (ampiezza <= 0f) return 0f;
            var n = Mathf.Sin((seme * 17.13f + indice * 5.71f)) * 43758.5453f;
            return (n - Mathf.Floor(n) - 0.5f) * 2f * ampiezza;
        }

        /// <summary>Falda fra due quote con più anelli intermedi; pesi dal delegato in base a quota e x.</summary>
        public static void Falda(DatiCapo capo, MisureFigura m, Vector3 centro, float yAlto, float yBasso,
            float rxAlto, float rzAlto, float rxBasso, float rzBasso, int lati, ZonaFigura zona,
            Func<MisureFigura, float, float, PesoOsso[]> pesi, int anelli, float irregolarita, int seme,
            bool doppiaFaccia = false)
        {
            anelli = Mathf.Max(2, anelli);
            var indici = new int[anelli, lati];
            for (var r = 0; r < anelli; r++)
            {
                var t = r / (float)(anelli - 1);
                var y = Mathf.Lerp(yBasso, yAlto, t);
                var rx = Mathf.Lerp(rxBasso, rxAlto, t);
                var rz = Mathf.Lerp(rzBasso, rzAlto, t);
                var punti = Anello(centro, rx, rz, y, lati, irregolarita, seme + r * 3);
                for (var i = 0; i < lati; i++)
                    indici[r, i] = capo.Aggiungi(punti[i], zona, pesi(m, y, punti[i].x));
            }
            for (var r = 0; r + 1 < anelli; r++)
            for (var i = 0; i < lati; i++)
            {
                var j = (i + 1) % lati;
                var a = indici[r, i];
                var b = indici[r, j];
                var c = indici[r + 1, j];
                var d = indici[r + 1, i];
                if (doppiaFaccia)
                {
                    capo.TriangoloDoppio(a, b, c);
                    capo.TriangoloDoppio(a, c, d);
                }
                else
                {
                    capo.Triangolo(a, b, c);
                    capo.Triangolo(a, c, d);
                }
            }
        }

        /// <summary>Domo (calotta) sopra la testa: anelli che chiudono in cima.</summary>
        public static void Domo(DatiCapo capo, Vector3 centro, float yBase, float raggioX, float raggioZ,
            float altezza, int lati, int anelli, ZonaFigura zona, string osso, float irregolarita, int seme,
            bool cimaPiatta = true)
        {
            var indici = new int[anelli + 1][];
            for (var r = 0; r <= anelli; r++)
            {
                var t = r / (float)anelli;
                var y = yBase + altezza * t;
                var raggio = cimaPiatta && r == anelli ? raggioX * 0.15f : raggioX * Mathf.Cos(t * Mathf.PI * 0.46f);
                var rx = raggio;
                var rz = raggioZ * (raggio / Mathf.Max(1e-4f, raggioX));
                var punti = Anello(centro, rx, rz, y, lati, irregolarita, seme + r * 5);
                indici[r] = new int[lati];
                for (var i = 0; i < lati; i++)
                    indici[r][i] = capo.Aggiungi(punti[i], zona, new[] { new PesoOsso(osso, 1f) });
            }
            for (var r = 0; r < anelli; r++)
            for (var i = 0; i < lati; i++)
            {
                var j = (i + 1) % lati;
                capo.Triangolo(indici[r][i], indici[r + 1][i], indici[r + 1][j]);
                capo.Triangolo(indici[r][i], indici[r + 1][j], indici[r][j]);
            }
            var cima = capo.Aggiungi(new Vector3(centro.x, yBase + altezza + (cimaPiatta ? 0.004f : 0f), centro.z),
                zona, new[] { new PesoOsso(osso, 1f) });
            for (var i = 0; i < lati; i++)
                capo.Triangolo(indici[anelli][i], cima, indici[anelli][(i + 1) % lati]);
        }

        /// <summary>Fascia orizzontale (cilindro corto) attorno al corpo, con bordo superiore e inferiore chiusi a vista.</summary>
        public static void FasciaAttorno(DatiCapo capo, MisureFigura m, Vector3 centro, float y, float altezza,
            float rx, float rz, int lati, ZonaFigura zona, Func<MisureFigura, float, float, PesoOsso[]> pesi,
            float irregolarita, int seme)
        {
            var indiciSu = new int[lati];
            var indiciGiu = new int[lati];
            for (var i = 0; i < lati; i++)
            {
                var angolo = i * Mathf.PI * 2f / lati;
                var v = 1f + Irregolare(irregolarita, seme, i);
                var p = new Vector3(centro.x + Mathf.Sin(angolo) * rx * v, 0f, centro.z + Mathf.Cos(angolo) * rz * v);
                var su = p + Vector3.up * (y + altezza * 0.5f);
                var giu = p + Vector3.up * (y - altezza * 0.5f);
                indiciSu[i] = capo.Aggiungi(su, zona, pesi(m, su.y, su.x));
                indiciGiu[i] = capo.Aggiungi(giu, zona, pesi(m, giu.y, giu.x));
            }
            for (var i = 0; i < lati; i++)
            {
                var j = (i + 1) % lati;
                capo.Triangolo(indiciGiu[i], indiciSu[i], indiciSu[j]);
                capo.Triangolo(indiciGiu[i], indiciSu[j], indiciGiu[j]);
            }
        }

        /// <summary>Pannello piano (o leggermente curvo) doppia faccia fra griglia di punti.</summary>
        public static void Pannello(DatiCapo capo, Vector3[,] punti, ZonaFigura[,] zone, PesoOsso[,][] pesi,
            bool doppiaFaccia, int seme, float irregolarita = 0f)
        {
            var righe = punti.GetLength(0);
            var colonne = punti.GetLength(1);
            var indici = new int[righe, colonne];
            for (var r = 0; r < righe; r++)
            for (var c = 0; c < colonne; c++)
            {
                var p = punti[r, c];
                if (irregolarita > 0f)
                {
                    p.x += Irregolare(irregolarita, seme, r * 31 + c) * 0.015f;
                    p.z += Irregolare(irregolarita, seme + 7, r * 31 + c) * 0.01f;
                }
                indici[r, c] = capo.Aggiungi(p, zone[r, c], pesi[r, c] ?? new[] { new PesoOsso("pelvis", 1f) });
            }
            for (var r = 0; r + 1 < righe; r++)
            for (var c = 0; c + 1 < colonne; c++)
            {
                var a = indici[r, c];
                var b = indici[r, c + 1];
                var cc = indici[r + 1, c + 1];
                var d = indici[r + 1, c];
                if (doppiaFaccia)
                {
                    capo.TriangoloDoppio(a, b, cc);
                    capo.TriangoloDoppio(a, cc, d);
                }
                else
                {
                    capo.Triangolo(a, b, cc);
                    capo.Triangolo(a, cc, d);
                }
            }
        }
    }
}
