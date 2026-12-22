using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Maniche e calze: tubi puliti attorno agli arti, al posto della muscolatura del corpo base.</summary>
    public static class ArtiFigura
    {
        const float DuePi = Mathf.PI * 2f;
        const float Fascia = 0.03f;
        const float Sfumatura = 0.05f;
        /// <summary>Il collo del piede: fin dove arriva sopra la caviglia e quanto è grosso.</summary>
        const float AltezzaCollo = 0.10f;
        const float RaggioCollo = 0.055f;

        /// <summary>Sotto questa quota resta il piede del corpo, con la scarpa.</summary>
        public static float YScarpa(MisureFigura m) => m.YCaviglia + 0.035f;

        public static float YMano(MisureFigura m) => m.YPolso + 0.015f;

        public static void Maniche(DatiCapo d, DescrizioneFigura descrizione, MisureFigura m, SagomaCorpo sagoma, bool fine)
        {
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var nome = FaldeFigura.Lato(m, lato);
                var robe = descrizione.HaCapo(CapoFigura.ManichePendenti);
                var seconda = robe || descrizione.HaCapo(CapoFigura.TabarroPartito) && nome == "_l";
                var stoffa = seconda ? ZonaFigura.VesteSecondaria : ZonaFigura.Veste;
                var yAlto = m.YSpalle + 0.035f;
                float Verso(float t) => Mathf.Lerp(m.YSpalle, m.YGomito, t);
                float Giu(float t) => Mathf.Lerp(m.YGomito, YMano(m), t);
                // Quota e agio: sbuffo in alto, stretta sopra il gomito, morbida sull'avambraccio, polsino bianco.
                var anelli = fine
                    ? new[] { (yAlto, 0f), (yAlto - 0.02f, 0.004f), (Verso(0.12f), 0.018f), (Verso(0.4f), 0.022f), (Verso(0.75f), 0.012f), (Verso(1f), 0.018f), (Giu(0.35f), 0.018f), (Giu(0.75f), 0.012f), (Giu(0.86f), 0.008f), (Giu(1f), 0.012f) }
                    : new[] { (yAlto, 0f), (Verso(0.15f), 0.02f), (Verso(1f), 0.016f), (Giu(0.8f), 0.01f), (Giu(1f), 0.012f) };
                var polsino = anelli.Length - 2;
                var sbuffo = fine ? 4 : 1;
                Tubo(d, sagoma, ParteCorpo.BraccioAlto | ParteCorpo.Avambraccio, lato, anelli, fine ? 9 : 5, true,
                    r => r == polsino || robe && r == sbuffo ? ZonaFigura.Bianco : robe && r < sbuffo ? ZonaFigura.Mantello : stoffa,
                    p => Pesi(p.y, m.YGomito, "upperarm" + nome, "lowerarm" + nome));
            }
        }

        public static void Calze(DatiCapo d, MisureFigura m, SagomaCorpo sagoma, float yAlto, bool fine)
        {
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var nome = FaldeFigura.Lato(m, lato);
                var quote = fine ? new[] { 0f, 0.2f, 0.38f, 0.5f, 0.62f, 0.75f, 0.9f, 1f } : new[] { 0f, 0.4f, 0.65f, 1f };
                var anelli = new (float, float)[quote.Length];
                for (var i = 0; i < quote.Length; i++) anelli[i] = (Mathf.Lerp(yAlto, YScarpa(m) + 0.02f, quote[i]), 0.003f);
                var zona = nome == "_r" ? ZonaFigura.CalzeSecondaria : ZonaFigura.Calze;
                var stinco = Stinco(m, sagoma, lato);
                Tubo(d, sagoma, ParteCorpo.Gambe, lato, anelli, fine ? 9 : 5, false, _ => zona,
                    p => p.y > m.YGinocchio - Sfumatura ? Pesi(p.y, m.YGinocchio, "thigh" + nome, "calf" + nome) : PesiCaviglia(p, m, stinco, nome),
                    raggioMassimo: y => y < m.YCaviglia + AltezzaCollo ? RaggioCollo : float.MaxValue);
            }
        }

        /// <summary>Scarpe basse di cuoio sull'involucro del piede: dalla caviglia alla suola, chiuse sotto.</summary>
        public static void Scarpe(DatiCapo d, MisureFigura m, SagomaCorpo sagoma, bool fine)
        {
            var yAlto = YScarpa(m) + 0.03f;
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var nome = FaldeFigura.Lato(m, lato);
                var anelli = fine
                    ? new[] { (yAlto, 0.014f), (m.YCaviglia + 0.01f, 0.01f), (0.06f, 0.008f), (0.03f, 0.009f), (0.004f, 0.008f), (0.001f, -1f) }
                    : new[] { (yAlto, 0.012f), (0.05f, 0.008f), (0.002f, 0.008f) };
                var stinco = Stinco(m, sagoma, lato);
                Tubo(d, sagoma, ParteCorpo.Gambe, lato, anelli, fine ? 12 : 6, false, _ => ZonaFigura.Scarpe,
                    p => PesiCaviglia(p, m, stinco, nome), 0.018f);
            }
        }

        /// <summary>Mani chiuse per il livello medio: le dita del corpo base costerebbero i triangoli del viso.</summary>
        public static void Mani(DatiCapo d, DescrizioneFigura descrizione, MisureFigura m, SagomaCorpo sagoma)
        {
            var zona = descrizione.ManiTinte ? ZonaFigura.ManiTinte : ZonaFigura.Pelle;
            var anelli = new[] { (YMano(m) + 0.01f, 0f), (m.YPolso - 0.07f, 0f), (m.YPolso - 0.13f, 0f), (m.YPolso - 0.17f, -1f) };
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var osso = new[] { new PesoOsso("hand" + FaldeFigura.Lato(m, lato), 1f) };
                Tubo(d, sagoma, ParteCorpo.Avambraccio, lato, anelli, 5, false, _ => zona, _ => osso, 0.02f);
            }
        }

        /// <summary>L'asse della gamba sopra la caviglia, in pianta.</summary>
        static Vector2 Stinco(MisureFigura m, SagomaCorpo sagoma, int lato) =>
            sagoma.Centro(ParteCorpo.Gambe, m.YCaviglia + AltezzaCollo, m.YCaviglia + AltezzaCollo + 2f * Fascia, lato);

        /// <summary>
        /// Alla caviglia conta anche quanto un punto sta davanti: la tomaia e il collo del piede vanno col piede a ogni quota.
        /// Con la sola quota la punta seguiva il polpaccio e a piede flesso usciva una spina.
        /// </summary>
        static PesoOsso[] PesiCaviglia(Vector3 p, MisureFigura m, Vector2 stinco, string nome)
        {
            var basso = 1f - Mathf.InverseLerp(m.YCaviglia + 0.03f - Sfumatura, m.YCaviglia + 0.03f + Sfumatura, p.y);
            var davanti = Mathf.InverseLerp(RaggioCollo, RaggioCollo + 0.04f, Vector2.Distance(new Vector2(p.x, p.z), stinco))
                * (1f - Mathf.InverseLerp(m.YCaviglia + AltezzaCollo, m.YCaviglia + 2f * AltezzaCollo, p.y));
            var piede = Mathf.Max(basso, davanti);
            return DatiCapo.Normalizza(new[] { new PesoOsso("calf" + nome, 1f - piede), new PesoOsso("foot" + nome, piede) });
        }

        static PesoOsso[] Pesi(float y, float yGiunto, string sopra, string sotto)
        {
            var alto = Mathf.InverseLerp(yGiunto - Sfumatura, yGiunto + Sfumatura, y);
            return DatiCapo.Normalizza(new[] { new PesoOsso(sopra, alto), new PesoOsso(sotto, 1f - alto) });
        }

        static void Tubo(DatiCapo d, SagomaCorpo sagoma, ParteCorpo parte, int lato, IReadOnlyList<(float Y, float Agio)> anelli, int lati,
            bool chiudiInAlto, Func<int, ZonaFigura> zona, Func<Vector3, PesoOsso[]> pesi, float fascia = Fascia,
            Func<float, float> raggioMassimo = null)
        {
            var p = new Vector3[anelli.Count, lati];
            for (var r = 0; r < anelli.Count; r++)
            {
                var y = anelli[r].Y;
                var misura = r == 0 && chiudiInAlto ? anelli[1].Y - 0.02f : y;
                var centro = sagoma.Centro(parte, misura - fascia, misura + fascia, lato);
                for (var c = 0; c < lati; c++)
                {
                    var a = c * DuePi / lati;
                    var chiuso = r == 0 && chiudiInAlto || anelli[r].Agio < 0f;
                    var raggio = chiuso ? 0f : Mathf.Max(0.028f, sagoma.Raggio(parte, centro, y, fascia, a, lato)) + anelli[r].Agio;
                    if (raggioMassimo != null) raggio = Mathf.Min(raggio, raggioMassimo(y));
                    p[r, c] = SuperficieFigura.Punto(centro, raggio, y, a);
                }
            }
            StoffaFigura.Griglia(d, p, (r, c) => (c % 2 == 0 ? 1f : 0.93f) * (r == anelli.Count - 1 ? 0.85f : 1f), (r, c) => zona(r), pesi, true);
        }
    }
}
