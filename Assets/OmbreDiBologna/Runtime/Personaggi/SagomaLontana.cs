using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'ultimo livello di dettaglio (al più 150 triangoli): veste a sei lati, testa, copricapo, braccia e gambe a prismi, sulle stesse misure
    /// e con gli stessi colori delle altre, così da lontano la figura non cambia sagoma.
    /// </summary>
    public static class SagomaLontana
    {
        const float DuePi = Mathf.PI * 2f;

        public static DatiCapo Genera(DescrizioneFigura descrizione, MisureFigura m, SagomaCorpo sagoma, SuperficieFigura veste)
        {
            var d = new DatiCapo();
            Busto(d, descrizione, m, veste);
            Testa(d, descrizione, m, sagoma);
            for (var lato = -1; lato <= 1; lato += 2)
            {
                // Il braccio sinistro sta sotto il mantello.
                if (!descrizione.HaCapo(CapoFigura.MantelloCorto) || FaldeFigura.Lato(m, lato) == "_r") Braccio(d, descrizione, m, sagoma, lato);
                if (!descrizione.VesteLunga) Gamba(d, m, sagoma, veste, lato);
            }
            return d;
        }

        static void Busto(DatiCapo d, DescrizioneFigura descrizione, MisureFigura m, SuperficieFigura veste)
        {
            const int lati = 6;
            var yVita = Mathf.Lerp(m.YBacino, m.YPetto, 0.45f);
            var quote = new[] { veste.Alto, m.YSpalle + 0.02f, yVita, veste.Basso };
            var p = new Vector3[quote.Length, lati];
            for (var r = 0; r < quote.Length; r++)
            for (var c = 0; c < lati; c++)
                p[r, c] = veste.Punto(quote[r], c * DuePi / lati, 0.008f);
            StoffaFigura.Griglia(d, p, (r, c) => r == quote.Length - 1 ? 0.85f : 0.95f, (r, c) =>
            {
                var destra = Mathf.Sin((c + 0.5f) * DuePi / lati) * m.SegnoSinistra < 0f;
                if (descrizione.HaCapo(CapoFigura.TabarroPartito)) return destra ? ZonaFigura.Veste : ZonaFigura.VesteSecondaria;
                if (descrizione.HaCapo(CapoFigura.Mozzetta) && r < 2) return ZonaFigura.Mantello;
                if (descrizione.HaCapo(CapoFigura.MantelloCorto) && (!destra || c == (m.SegnoSinistra < 0f ? 2 : 3))) return ZonaFigura.Mantello;
                if (descrizione.HaCapo(CapoFigura.Grembiule) && r == 2 && (c == 0 || c == 5)) return ZonaFigura.Grembiule;
                return descrizione.HaCapo(CapoFigura.GonnaLunga) && r < 2 ? ZonaFigura.VesteSecondaria : ZonaFigura.Veste;
            }, p0 => FaldeFigura.PesiVeste(m, p0.y, p0.x), true);
        }

        static void Testa(DatiCapo d, DescrizioneFigura descrizione, MisureFigura m, SagomaCorpo sagoma)
        {
            const int lati = 6;
            var centro = sagoma.Centro(ParteCorpo.Testa, m.YOcchi - 0.05f, m.AltezzaTesta);
            var cappello = CopricapiFigura.Bordo(descrizione, m) != null;
            var largo = descrizione.HaCapo(CapoFigura.CappelloPaglia) ? 1.8f : descrizione.HaCapo(CapoFigura.BerrettaTagliere) ? 1.3f : 1.05f;
            var anelli = new (float Y, float Scala)[]
            {
                (m.AltezzaTesta + (cappello ? 0.015f : 0f), 0f), (m.YOcchi + 0.09f, cappello ? largo : 0.95f),
                (m.YOcchi + 0.045f, 1f), (m.YOcchi - 0.07f, 0.9f), (m.YCollo, 0.5f),
            };
            var p = new Vector3[anelli.Length, lati];
            for (var r = 0; r < anelli.Length; r++)
            for (var c = 0; c < lati; c++)
            {
                var a = c * DuePi / lati;
                var raggio = Mathf.Max(0.07f, sagoma.Raggio(ParteCorpo.Testa, centro, Mathf.Clamp(anelli[r].Y, m.YOcchi - 0.06f, m.YOcchi + 0.05f), 0.03f, a));
                p[r, c] = SuperficieFigura.Punto(centro, raggio * anelli[r].Scala, anelli[r].Y, a);
            }
            StoffaFigura.Griglia(d, p, (r, c) => 0.95f, (r, c) =>
            {
                if (r < 2) return cappello ? ZonaFigura.Cappello : ZonaFigura.Capelli;
                var davanti = c == 0 || c == lati - 1;
                if (davanti || r == 3) return ZonaFigura.Pelle;
                return descrizione.HaCapo(CapoFigura.Cuffia) || descrizione.HaCapo(CapoFigura.VeloSpalle) ? ZonaFigura.Cappello : ZonaFigura.Capelli;
            }, _ => new[] { new PesoOsso("Head", 1f) }, true);
        }

        static void Braccio(DatiCapo d, DescrizioneFigura descrizione, MisureFigura m, SagomaCorpo sagoma, int lato)
        {
            var nome = FaldeFigura.Lato(m, lato);
            var yGomito = m.YSpalle - 0.27f;
            var yMano = m.YBacino - 0.12f;
            var alto = sagoma.Centro(ParteCorpo.BraccioAlto, m.YSpalle - 0.1f, m.YSpalle + 0.02f, lato);
            var medio = sagoma.Centro(ParteCorpo.BraccioAlto | ParteCorpo.Avambraccio, yGomito - 0.05f, yGomito + 0.05f, lato);
            var basso = sagoma.Centro(ParteCorpo.Avambraccio, yMano, yMano + 0.12f, lato);
            var manica = descrizione.HaCapo(CapoFigura.TabarroPartito) && nome == "_l" ? ZonaFigura.VesteSecondaria : ZonaFigura.Veste;
            Prisma(d, new[] { (m.YSpalle + 0.02f, alto, 0.055f), (yGomito, medio, 0.052f), (yMano, basso, 0.032f) },
                _ => manica, p => new[] { new PesoOsso((p.y > yGomito + 0.01f ? "upperarm" : "lowerarm") + nome, 1f) });
        }

        static void Gamba(DatiCapo d, MisureFigura m, SagomaCorpo sagoma, SuperficieFigura veste, int lato)
        {
            var nome = FaldeFigura.Lato(m, lato);
            var alto = sagoma.Centro(ParteCorpo.Gambe, veste.Basso - 0.04f, veste.Basso + 0.04f, lato);
            var basso = sagoma.Centro(ParteCorpo.Gambe, 0f, m.YCaviglia + 0.05f, lato);
            Prisma(d, new[] { (veste.Basso + 0.03f, alto, 0.075f), (m.YCaviglia + 0.03f, basso, 0.045f), (0f, basso, 0.075f) },
                r => r == 0 ? ZonaFigura.Calze : ZonaFigura.Scarpe,
                p => new[] { new PesoOsso((p.y > m.YGinocchio ? "thigh" : p.y > 0.04f ? "calf" : "foot") + nome, 1f) });
        }

        static void Prisma(DatiCapo d, (float Y, Vector2 Centro, float Raggio)[] anelli, Func<int, ZonaFigura> zona,
            Func<Vector3, PesoOsso[]> pesi)
        {
            const int lati = 3;
            var p = new Vector3[anelli.Length, lati];
            for (var r = 0; r < anelli.Length; r++)
            for (var c = 0; c < lati; c++)
                p[r, c] = SuperficieFigura.Punto(anelli[r].Centro, anelli[r].Raggio, anelli[r].Y, c * DuePi / lati);
            StoffaFigura.Griglia(d, p, (r, c) => 0.95f, (r, c) => zona(r), pesi, true);
        }
    }
}
