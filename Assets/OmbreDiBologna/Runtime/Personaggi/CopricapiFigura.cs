using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Berrette, cappelli, cuffie, veli e pennacchi, misurati sull'involucro di testa e capelli. Il bordo è una linea inclinata:
    /// più alta sulla fronte, più bassa sulla nuca, sempre sopra gli occhi davanti.
    /// </summary>
    public static class CopricapiFigura
    {
        const float DuePi = Mathf.PI * 2f;
        const float Gradi = Mathf.Deg2Rad;
        const float Fascia = 0.014f;
        const float Stoffa = 0.012f;

        static PesoOsso[] Testa(Vector3 _) => new[] { new PesoOsso("Head", 1f) };

        /// <summary>Quota del bordo del copricapo a un angolo; null se la figura è a testa scoperta.</summary>
        public static Func<float, float> Bordo(DescrizioneFigura d, MisureFigura m)
        {
            Func<float, float> Linea(float fronte, float lato, float nuca) => a =>
            {
                var dietro = 0.5f - 0.5f * Mathf.Cos(a);
                var fianco = Mathf.Sin(a) * Mathf.Sin(a);
                return m.YOcchi + Mathf.Lerp(Mathf.Lerp(fronte, nuca, dietro), lato, fianco);
            };
            if (d.HaCapo(CapoFigura.Camauro)) return Linea(0.05f, -0.01f, -0.06f);
            if (d.HaCapo(CapoFigura.Cuffia)) return Linea(0.068f, -0.03f, -0.07f);
            if (d.HaCapo(CapoFigura.VeloSpalle)) return Linea(0.066f, 0.02f, -0.05f);
            if (d.HaCapo(CapoFigura.BerrettaTagliere) || d.HaCapo(CapoFigura.BerrettaMorbida)) return Linea(0.055f, 0.045f, 0.02f);
            if (d.HaCapo(CapoFigura.CappelloPaglia)) return Linea(0.058f, 0.05f, 0.035f);
            return null;
        }

        public static void Cuci(DatiCapo capo, DescrizioneFigura d, MisureFigura m, SagomaCorpo sagoma, bool fine)
        {
            var bordo = Bordo(d, m);
            if (bordo == null) return;
            var forma = new Forma(capo, m, sagoma, bordo, fine ? 14 : 8);
            if (d.HaCapo(CapoFigura.Camauro)) forma.Calotta(ZonaFigura.Cappello, ZonaFigura.Bianco);
            else if (d.HaCapo(CapoFigura.Cuffia)) forma.Calotta(ZonaFigura.Cappello, ZonaFigura.Cappello);
            else if (d.HaCapo(CapoFigura.VeloSpalle)) forma.Velo();
            else if (d.HaCapo(CapoFigura.BerrettaTagliere)) forma.Tagliere();
            else if (d.HaCapo(CapoFigura.BerrettaMorbida)) forma.Morbida();
            else forma.Paglia();
            if (d.HaCapo(CapoFigura.Pennacchio)) forma.Pennacchio();
        }

        sealed class Forma
        {
            readonly DatiCapo capo;
            readonly MisureFigura m;
            readonly SagomaCorpo sagoma;
            readonly Func<float, float> bordo;
            readonly int colonne;
            readonly Vector2 centro;
            readonly float cima;

            public Forma(DatiCapo capo, MisureFigura m, SagomaCorpo sagoma, Func<float, float> bordo, int colonne)
            {
                this.capo = capo;
                this.m = m;
                this.sagoma = sagoma;
                this.bordo = bordo;
                this.colonne = colonne;
                centro = sagoma.Centro(ParteCorpo.Testa, m.YOcchi + 0.02f, m.AltezzaTesta + 0.1f);
                cima = m.AltezzaTesta;
            }

            float Testa(float y, float a) => sagoma.Raggio(ParteCorpo.Testa, centro, y, 0.022f, a);

            /// <summary>Anelli dall'alto in basso: quota e raggio per angolo.</summary>
            Vector3[,] Anelli(params (Func<float, float> Y, Func<float, float> R)[] anelli)
            {
                var p = new Vector3[anelli.Length, colonne];
                for (var r = 0; r < anelli.Length; r++)
                for (var c = 0; c < colonne; c++)
                {
                    var a = c * DuePi / colonne;
                    p[r, c] = SuperficieFigura.Punto(centro, anelli[r].R(a), anelli[r].Y(a), a);
                }
                return p;
            }

            void Posa(Vector3[,] p, Func<int, ZonaFigura> zona, Func<int, float> tono, bool doppia = false) =>
                StoffaFigura.Griglia(capo, p, (r, c) => tono(r), (r, c) => zona(r), CopricapiFigura.Testa, true, doppia);

            float Largo(float a) => Testa(bordo(a) + 0.012f, a) + Fascia;

            /// <summary>Una calotta aderente dal bordo alla cima.</summary>
            public void Calotta(ZonaFigura zona, ZonaFigura orlo)
            {
                Func<float, float> Quota(float t) => a => Mathf.Lerp(bordo(a), cima + Stoffa, t);
                Func<float, float> Raggio(float t) => a =>
                {
                    var y = Mathf.Lerp(bordo(a), cima, t);
                    return Mathf.Max(Testa(y, a), 0.02f) + Stoffa;
                };
                var p = Anelli((_ => cima + Stoffa * 1.5f, _ => 0f), (Quota(0.93f), a => Raggio(0.86f)(a) * 0.72f), (Quota(0.7f), Raggio(0.7f)),
                    (Quota(0.4f), Raggio(0.4f)), (Quota(0.16f), Raggio(0.16f)), (Quota(0f), Raggio(0f)));
                Posa(p, r => r == 4 ? orlo : zona, r => r == 5 ? 0.85f : 1f);
            }

            /// <summary>La berretta a tagliere: fascia sulla fronte e piatto largo e floscio, un poco inclinato sulla destra.</summary>
            public void Tagliere()
            {
                float Inclina(float a) => Mathf.Sin(a) * -0.018f;
                var p = Anelli((_ => cima + 0.018f, _ => 0f), (a => cima + 0.016f + Inclina(a) * 0.5f, a => Largo(a) * 0.62f),
                    (a => Mathf.Lerp(bordo(a) + 0.04f, cima, 0.75f) + Inclina(a), a => Largo(a) * 1.2f),
                    (a => Mathf.Lerp(bordo(a) + 0.04f, cima, 0.42f) + Inclina(a), a => Largo(a) * 1.4f),
                    (a => bordo(a) + 0.036f, a => Largo(a) * 1.02f), (a => bordo(a), Largo));
                Posa(p, _ => ZonaFigura.Cappello, r => r switch { 3 => 0.95f, 4 => 0.62f, 5 => 0.8f, _ => 1f });
            }

            /// <summary>La berretta morbida del popolo: bassa, ricade indietro.</summary>
            public void Morbida()
            {
                float Indietro(float a) => 1f - 0.12f * Mathf.Cos(a);
                var p = Anelli((_ => cima + 0.016f, _ => 0f), (a => cima + 0.012f, a => Largo(a) * 0.6f),
                    (a => Mathf.Lerp(bordo(a), cima, 0.78f), a => Largo(a) * 1.02f * Indietro(a)),
                    (a => Mathf.Lerp(bordo(a), cima, 0.4f), a => Largo(a) * 1.16f * Indietro(a)),
                    (a => bordo(a) + 0.028f, a => Largo(a) * 1.03f), (a => bordo(a), a => Largo(a) * 1.02f));
                Posa(p, _ => ZonaFigura.Cappello, r => r switch { 4 => 0.7f, 5 => 0.88f, _ => 1f });
            }

            public void Paglia()
            {
                var corona = Anelli((_ => cima + 0.03f, _ => 0f), (_ => cima + 0.026f, a => Largo(a) * 0.72f),
                    (a => Mathf.Lerp(bordo(a), cima, 0.6f), a => Largo(a) * 0.98f), (a => bordo(a) + 0.022f, a => Largo(a) * 1.02f),
                    (a => bordo(a), a => Largo(a) * 1.04f));
                Posa(corona, r => r == 3 ? ZonaFigura.Cuoio : ZonaFigura.Cappello, _ => 1f);
                var falda = Anelli((a => bordo(a), a => Largo(a) * 1.02f), (a => bordo(a) - 0.004f, a => Largo(a) * 1.5f),
                    (a => bordo(a) - 0.024f, a => Largo(a) * 1.95f));
                Posa(falda, _ => ZonaFigura.Cappello, r => r == 0 ? 0.8f : 1f, true);
            }

            /// <summary>Il velo: copre i capelli, lascia il viso e scende sulle spalle.</summary>
            public void Velo()
            {
                Calotta(ZonaFigura.Cappello, ZonaFigura.Cappello);
                const int righe = 5;
                var larghe = colonne - 3;
                var p = new Vector3[righe, larghe];
                var ampio = new float[larghe];
                for (var r = 0; r < righe; r++)
                for (var c = 0; c < larghe; c++)
                {
                    var t = r / (float)(righe - 1);
                    var a = Mathf.Lerp(Mathf.Lerp(72f, 52f, t), Mathf.Lerp(288f, 308f, t), c / (float)(larghe - 1)) * Gradi;
                    var y = Mathf.Lerp(m.YOcchi + 0.05f, m.YSpalle + 0.01f, t);
                    var corpo = Mathf.Max(sagoma.Raggio(ParteCorpo.Testa, centro, y, 0.03f, a),
                        y < m.YCollo + 0.04f ? sagoma.Raggio(ParteCorpo.Busto, centro, y, 0.04f, a) : 0f);
                    ampio[c] = Mathf.Max(ampio[c], corpo + 0.016f);
                    p[r, c] = SuperficieFigura.Punto(centro, ampio[c] * (1f + 0.03f * t * (c % 2 == 0 ? 1f : -1f)), y, a);
                }
                StoffaFigura.Griglia(capo, p, (r, c) => c % 2 == 0 ? 1f : 0.84f, (r, c) => ZonaFigura.Cappello, PesiVelo, false, true);
            }

            PesoOsso[] PesiVelo(Vector3 p)
            {
                var testa = Mathf.InverseLerp(m.YSpalle, m.YOcchi, p.y);
                return DatiCapo.Normalizza(new[] { new PesoOsso("Head", testa), new PesoOsso("spine_03", 1f - testa) });
            }

            /// <summary>Due piume larghe che partono dalla fascia sulla destra e ricadono all'indietro.</summary>
            public void Pennacchio()
            {
                var destra = -m.SegnoSinistra;
                for (var piuma = 0; piuma < 2; piuma++)
                {
                    var a = destra * (62f + piuma * 24f) * Gradi;
                    var radice = SuperficieFigura.Punto(centro, Largo(a) * 1.05f, bordo(a) + 0.02f, a);
                    var linea = new List<Vector3>();
                    const int passi = 6;
                    for (var i = 0; i <= passi; i++)
                    {
                        var t = i / (float)passi;
                        linea.Add(radice + new Vector3(destra * 0.05f * Mathf.Sin(t * 2.2f), 0.42f * t - 0.22f * t * t - piuma * 0.03f * t,
                            -0.42f * t * t));
                    }
                    StoffaFigura.Nastro(capo, linea, i =>
                    {
                        var t = i / (float)passi;
                        var larga = 0.06f * Mathf.Sin(Mathf.Lerp(0.35f, 2.9f, t));
                        return new Vector3(destra * 0.35f, 0.55f * t, 1f - 0.6f * t).normalized * larga;
                    }, piuma == 0 ? ZonaFigura.Pennacchio : ZonaFigura.Bianco, CopricapiFigura.Testa, true);
                }
            }
        }
    }
}
