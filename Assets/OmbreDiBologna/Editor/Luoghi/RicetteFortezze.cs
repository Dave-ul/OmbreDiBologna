using System.Collections.Generic;
using UnityEngine;
using static OmbreDiBologna.Editor.PezziLuoghi;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il palazzo dei Bentivoglio in Strada San Donato (ali attorno ai cortili, giardino sul retro, torre abbassata dopo il
    /// 1505) che dal 6 maggio 1507 diventa le macerie del Guasto, le scuderie di fronte e la rocca di Galliera del 1507-1511
    /// con gli otto torrioni, poi le sue rovine.
    /// </summary>
    public static class RicetteFortezze
    {
        const float AltezzaMuroGiardino = 3f;
        const float SpessoreMuroGiardino = 0.6f;
        const float LatoFontana = 2.5f;
        const float AltezzaFontana = 0.8f;
        const float AltezzaMonconi = 3.5f;
        const float QuotaMonconi = 0.35f;
        const float LarghezzaPortaRocca = 4f;
        const float AltezzaControscarpa = 0.9f;
        const float SpessoreControscarpa = 0.6f;
        const float AltezzaTorrioniRotti = 3f;
        const float LarghezzaPortaScuderie = 3f;
        const float AltezzaPortaScuderie = 3.6f;

        public static void PalazzoBentivoglio(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var c = p.Config;
            var w = im.Larghezza;
            var giardino = im.Profondita * c.QuotaGiardino;
            var lungo = im.Profondita - giardino;
            var centroCorpi = (im.Profondita - lungo) * 0.5f;
            var sempre = Gruppo(RicettePiazza.Edificio, luogo);
            var ala = Mathf.Min(c.SpessoreAli, w * 0.3f);
            p.Torre("Torre dei Bentivoglio", sempre, new Vector3(w * 0.5f - ala - c.LatoTorreBentivoglio * 0.5f, 0f, centroCorpi + lungo * 0.5f - lungo / c.Cortili),
                c.LatoTorreBentivoglio, c.LatoTorreBentivoglio, c.AltezzaTorreBentivoglio, p.Mat.Mattone);

            var palazzo = Gruppo(RicetteLuoghi.Palazzo, luogo);
            foreach (var x in new[] { -1f, 1f })
                p.Corpo(x < 0f ? "Ala sinistra" : "Ala destra", palazzo, new Vector3(x * (w - ala) * 0.5f, 0f, centroCorpi), ala, lungo, d.Altezza,
                    p.Mat.Intonaco, false);
            for (var i = 0; i <= c.Cortili; i++)
            {
                var z = centroCorpi + lungo * 0.5f - ala * 0.5f - i * (lungo - ala) / c.Cortili;
                var corpo = p.Corpo(i == 0 ? "Facciata" : $"Ala trasversale {i}", palazzo, new Vector3(0f, 0f, z), w - ala * 2f, ala, d.Altezza,
                    p.Mat.Intonaco, false);
                if (i == 0) p.Facciata(corpo, new Vector3(0f, 0f, ala * 0.5f), Vector3.forward, w - ala * 2f, 0f, d.Altezza);
            }
            Giardino(palazzo, w, -im.Profondita * 0.5f + giardino * 0.5f, giardino, p);
            var dettagliPalazzo = Gruppo("Dettagli del palazzo", palazzo);
            dettagliPalazzo.localPosition = Vector3.forward * centroCorpi;
            p.AggiungiDettagli(dettagliPalazzo, DettagliOpere.PalazzoBentivoglio(w, lungo, d.Altezza, p.Dettagli));

            var guasto = Gruppo(RicetteLuoghi.Guasto, luogo);
            p.Cumuli(guasto, Vector3.forward * centroCorpi, w, lungo, c.CumuliGuasto, c.AltezzaMacerie, c.SemeMacerie);
            var dettagliGuasto = Gruppo("Dettagli del guasto", guasto);
            dettagliGuasto.localPosition = Vector3.forward * centroCorpi;
            p.AggiungiDettagli(dettagliGuasto, DettagliOpere.Guasto(p.Dettagli));
            foreach (var x in new[] { -1f, 1f })
                p.Blocco("Moncone di muro", guasto, new Vector3(x * (w - ala) * 0.5f, 0f, centroCorpi + lungo * (0.5f - QuotaMonconi)),
                    new Vector3(ala * 0.5f, AltezzaMonconi, lungo * QuotaMonconi), p.Mat.Intonaco);
        }

        /// <summary>Il giardino chiuso da un muro, con la fontana alimentata dalla collina di San Michele in Bosco.</summary>
        static void Giardino(Transform genitore, float larghezza, float z, float profondita, PezziLuoghi p)
        {
            var giardino = Gruppo("Giardino", genitore);
            giardino.localPosition = Vector3.forward * z;
            for (var f = 1; f < 4; f++)
            {
                var (centro, fuori, lato) = Faccia(larghezza, profondita, f);
                var muro = p.Blocco($"Muro del giardino {f}", giardino, centro - fuori * (SpessoreMuroGiardino * 0.5f),
                    new Vector3(lato, AltezzaMuroGiardino, SpessoreMuroGiardino), p.Mat.Intonaco);
                muro.localRotation = Quaternion.LookRotation(fuori, Vector3.up);
                p.Presa("Cima del muro", giardino, centro, fuori, AltezzaMuroGiardino, lato, true);
            }
            p.Blocco("Fontana", giardino, Vector3.zero, new Vector3(LatoFontana, AltezzaFontana, LatoFontana), p.Mat.Marmo);
        }

        public static void Scuderie(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var edificio = Gruppo(RicettePiazza.Edificio, luogo);
            p.Corpo("Scuderie", edificio, Vector3.zero, im.Larghezza, im.Profondita, d.Altezza, p.Mat.Intonaco, false);
            p.Capanna("Tetto", edificio, Vector3.up * d.Altezza, im.Profondita, im.Larghezza, p.Mat.Coppi);
            p.AggiungiDettagli(edificio, DettagliOpere.Chiesa(im.Larghezza, im.Profondita, d.Altezza, false, 0f, 0f, 0f, 0f, p.Dettagli,
                "Scuderie"));
            foreach (var x in new[] { -0.3f, 0f, 0.3f })
                p.Blocco("Porta della stalla", edificio, new Vector3(x * im.Larghezza, 0f, im.Profondita * 0.5f + 0.05f),
                    new Vector3(LarghezzaPortaScuderie, AltezzaPortaScuderie, 0.2f), p.Mat.Legno, false);
        }

        /// <summary>
        /// Cortine merlate dentro il bordo del fossato (segnato dalla controscarpa), otto torrioni scalabili e la porta sul
        /// fronte; dopo il 27 maggio 1511 restano i monconi dei torrioni e le macerie.
        /// </summary>
        public static void Rocca(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var c = p.Config;
            var w = im.Larghezza - c.LarghezzaFossato * 2f;
            var pr = im.Profondita - c.LarghezzaFossato * 2f;
            var torrioni = Fortezza.Torrioni(w, pr);

            var rocca = Gruppo(RicetteLuoghi.Rocca, luogo);
            for (var f = 0; f < 4; f++)
            {
                var (centro, fuori, lato) = Faccia(w, pr, f);
                var lungo = Vector3.Cross(Vector3.up, fuori);
                var tratti = f == 0 ? new[] { (-1f, (lato - LarghezzaPortaRocca) * 0.5f), (1f, (lato - LarghezzaPortaRocca) * 0.5f) } : new[] { (0f, lato) };
                foreach (var (verso, lunghezza) in tratti)
                {
                    var medio = centro - fuori * (c.SpessoreCortina * 0.5f) + lungo * (verso * (LarghezzaPortaRocca + lunghezza) * 0.5f);
                    var cortina = Gruppo($"Cortina {f}", rocca);
                    cortina.SetLocalPositionAndRotation(medio, Quaternion.LookRotation(fuori, Vector3.up));
                    p.Blocco("Muro", cortina, Vector3.zero, new Vector3(lunghezza, d.Altezza, c.SpessoreCortina), p.Mat.Mattone);
                    p.Facciata(cortina, Vector3.forward * (c.SpessoreCortina * 0.5f), Vector3.forward, lunghezza, 0f, d.Altezza);
                    p.Presa("Cammino", cortina, Vector3.back * (c.SpessoreCortina * 0.5f), Vector3.back, d.Altezza, lunghezza, true);
                    var fronte = new Vector3(0f, 0f, c.SpessoreCortina * 0.5f);
                    var dettagli = new List<DettaglioMesh>();
                    foreach (var pezzo in DettagliOpere.RoccaCortina(lunghezza, d.Altezza, p.Dettagli))
                        dettagli.Add(GeometriaDettagli.SuFaccia(pezzo, fronte, Vector3.forward));
                    p.AggiungiDettagli(cortina, dettagli);
                }
            }
            for (var i = 0; i < torrioni.Count; i++)
            {
                var t = torrioni[i];
                p.Torre($"Torrione {i}", rocca, new Vector3(t.x, 0f, t.y), c.LatoTorrioni, c.LatoTorrioni, c.AltezzaTorrioni, p.Mat.Mattone);
                p.Merlatura(rocca, new Vector3(t.x, c.AltezzaTorrioni, t.y), c.LatoTorrioni, c.LatoTorrioni);
            }
            Controscarpa(rocca, im, p);

            var rovine = Gruppo(RicetteLuoghi.Rovine, luogo);
            p.Cumuli(rovine, Vector3.zero, w, pr, c.CumuliRovine, c.AltezzaMacerie, c.SemeMacerie + 1);
            foreach (var t in torrioni)
                p.Blocco("Moncone di torrione", rovine, new Vector3(t.x, 0f, t.y), new Vector3(c.LatoTorrioni, AltezzaTorrioniRotti, c.LatoTorrioni), p.Mat.Mattone);
            Controscarpa(rovine, im, p);
        }

        static void Controscarpa(Transform genitore, ImprontaLuogo im, PezziLuoghi p)
        {
            for (var f = 0; f < 4; f++)
            {
                var (centro, fuori, lato) = Faccia(im.Larghezza, im.Profondita, f);
                var muretto = p.Blocco("Controscarpa", genitore, centro - fuori * (SpessoreControscarpa * 0.5f),
                    new Vector3(lato, AltezzaControscarpa, SpessoreControscarpa), p.Mat.Mattone);
                muretto.localRotation = Quaternion.LookRotation(fuori, Vector3.up);
            }
        }
    }
}
