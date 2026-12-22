using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Gualdrappa, sella e redini di una cavalcatura, cucite come le vesti sull'involucro del corpo: l'asse del cavallo (Z) fa da verticale,
    /// quindi gli angoli girano attorno al dorso (0 in alto, un quarto di giro verso il fianco +X).
    /// </summary>
    public sealed class SellaCavallo
    {
        const float Fascia = 0.12f;
        const float FuoriGualdrappa = 0.035f;
        const float FuoriSella = 0.06f;
        const float ArcioneAlto = 0.09f;
        const string OssoCorpo = "Body";

        readonly SagomaCorpo sagoma;
        readonly Vector2 centro;

        /// <param name="tronco">I punti del tronco del cavallo, in metri: piedi a zero, muso verso +Z.</param>
        public SellaCavallo(IEnumerable<Vector3> tronco)
        {
            var punti = new List<(Vector3, ParteCorpo)>();
            foreach (var p in tronco) punti.Add((Scambia(p), ParteCorpo.Tronco));
            sagoma = new SagomaCorpo(punti);
            centro = new Vector2(0f, sagoma.Centro(ParteCorpo.Tronco, -1f, 1f).y);
        }

        /// <summary>Il punto del dorso, con la sella, a una distanza lungo il cavallo.</summary>
        public Vector3 Seduta(float z) => new Vector3(0f, centro.y + Raggio(z, 0f) + FuoriSella, z);

        public DatiCapo Cuci(float zSella, Vector3 morso, bool fine)
        {
            var d = new DatiCapo();
            Panno(d, zSella + 0.34f, zSella - 0.48f, fine ? 6 : 3, 112f, fine ? 13 : 5, (r, angolo) => FuoriGualdrappa, ZonaFigura.Mantello, 0.06f);
            Panno(d, zSella + 0.2f, zSella - 0.24f, fine ? 5 : 3, 58f, fine ? 7 : 3,
                (r, angolo) => FuoriSella + ArcioneAlto * Mathf.Pow(Mathf.Abs(r * 2f - 1f), 3f) * Mathf.Max(0f, Mathf.Cos(angolo * 1.6f)), ZonaFigura.Cuoio, 0f);
            if (fine) Redini(d, morso, Seduta(zSella + 0.24f));
            Raddrizza(d);
            return d;
        }

        float Raggio(float z, float angolo) => sagoma.Raggio(ParteCorpo.Tronco, centro, z, Fascia, angolo);

        void Panno(DatiCapo d, float davanti, float dietro, int righe, float mezzo, int colonne, System.Func<float, float, float> fuori, ZonaFigura zona, float cade)
        {
            var p = new Vector3[righe, colonne];
            for (var r = 0; r < righe; r++)
            for (var c = 0; c < colonne; c++)
            {
                var t = r / (float)(righe - 1);
                var angolo = Mathf.Lerp(-mezzo, mezzo, c / (float)(colonne - 1)) * Mathf.Deg2Rad;
                var z = Mathf.Lerp(davanti, dietro, t);
                var orlo = cade * Mathf.Abs(Mathf.Sin(angolo)) * (c % 2 == 0 ? 1f : 0.6f);
                p[r, c] = SuperficieFigura.Punto(centro, Raggio(z, angolo) + fuori(t, angolo) + orlo * 0.3f, z, angolo);
            }
            StoffaFigura.Griglia(d, p, (r, c) => c == 0 || c == colonne - 1 ? 0.8f : c % 2 == 0 ? 1f : 0.92f, (r, c) => zona,
                _ => new[] { new PesoOsso(OssoCorpo, 1f) }, false, true);
        }

        /// <summary>Due strisce di cuoio dal morso al pomo della sella, con un po' di lasco.</summary>
        static void Redini(DatiCapo d, Vector3 morso, Vector3 pomo)
        {
            const int passi = 5;
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var linea = new Vector3[passi];
                for (var i = 0; i < passi; i++)
                {
                    var t = i / (float)(passi - 1);
                    var p = Vector3.Lerp(morso, pomo, t);
                    p.x = lato * Mathf.Lerp(Mathf.Abs(morso.x), 0.05f, t) + lato * 0.13f * Mathf.Sin(t * Mathf.PI);
                    p.y -= 0.1f * Mathf.Sin(t * Mathf.PI);
                    linea[i] = Scambia(p);
                }
                StoffaFigura.Nastro(d, linea, _ => Scambia(Vector3.up * 0.012f), ZonaFigura.Cuoio,
                    p => new[] { new PesoOsso(p.y > Mathf.Lerp(pomo.z, morso.z, 0.6f) ? "Head" : OssoCorpo, 1f) }, true);
            }
        }

        static Vector3 Scambia(Vector3 p) => new Vector3(p.x, p.z, p.y);

        /// <summary>Dallo spazio in cui il dorso è verticale a quello del cavallo: lo scambio degli assi è uno specchio, quindi le facce si girano.</summary>
        static void Raddrizza(DatiCapo d)
        {
            foreach (var v in d.Vertici) (v.Posizione, v.Normale) = (Scambia(v.Posizione), Scambia(v.Normale));
            for (var t = 0; t + 2 < d.Triangoli.Count; t += 3) (d.Triangoli[t + 1], d.Triangoli[t + 2]) = (d.Triangoli[t + 2], d.Triangoli[t + 1]);
        }
    }
}
