using UnityEngine;
using static OmbreDiBologna.Editor.PezziLuoghi;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I luoghi di Piazza Maggiore come nel 1506 (Docs/storia-1506.md): San Petronio, il Palazzo comunale con la torre
    /// dell'Orologio, il Palazzo del Podestà con il portico e la torre dell'Arengo sul voltone, il Palazzo Re Enzo. Ogni ricetta
    /// lavora nello spazio locale del luogo, con la facciata in Z = profondità / 2.
    /// </summary>
    public static class RicettePiazza
    {
        public const string Edificio = "Edificio";
        const float SpessoreBasamento = 0.6f;
        const float SporgenzaCornicePorta = 0.4f;
        const float LatoCornicePorta = 0.9f;
        const float RientroPorta = 0.05f;
        const float LarghezzaNicchia = 3f;
        const float ProfonditaNicchia = 0.5f;
        const float LatoQuadrante = 3.2f;
        const float SottoLaCima = 6f;
        const float LarghezzaPortone = 3.2f;
        const float AltezzaPortone = 5f;
        const float SpessoreCoperturaPiatta = 0.03f;
        /// <summary>Alzata di 3 cm sul filo del tetto: a quota zero la faccia sotto sarebbe complanare e sfarfallerebbe.</summary>
        const float AlzataCoperturaPiatta = 0.03f;

        /// <summary>
        /// Solo le campate finite: navata centrale in mattone grezzo con il tetto provvisorio a capanna, navatelle e cappelle
        /// più basse con le terrazze, basamento in marmo e Porta Magna di Jacopo della Quercia con la lunetta vuota. La statua di
        /// Giulio II nella nicchia sopra la porta e il Sant'Ambrogio nella lunetta sono varianti.
        /// </summary>
        public static void SanPetronio(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var c = p.Config;
            var edificio = Gruppo(Edificio, luogo);
            var w = im.Larghezza;
            var pr = im.Profondita;
            var navata = w * c.QuotaNavata;
            var laterale = (w - navata) * 0.25f;
            var fronte = pr * 0.5f;
            // L'altezza della riga è quella della facciata: il colmo del tetto provvisorio della navata arriva lì.
            var muri = AltezzeLuoghi.MuriSottoIlColmo(d.Altezza, navata, p.Citta.Gronda, p.Citta.PendenzaFalde);
            var centrale = p.Corpo("Navata centrale", edificio, Vector3.zero, navata, pr, muri, p.Mat.MattoneGrezzo, false);
            p.Facciata(centrale, Vector3.forward * fronte, Vector3.forward, navata, c.AltezzaBasamento, muri);
            p.Capanna("Tetto della navata", edificio, Vector3.up * muri, pr, navata, p.Mat.Coppi);
            foreach (var lato in new[] { -1f, 1f })
            {
                var x = navata * 0.5f + laterale * 0.5f;
                var navatella = p.Corpo(lato < 0f ? "Navatella sinistra" : "Navatella destra", edificio, Vector3.right * (lato * x), laterale, pr,
                    muri * c.AltezzaNavatelle, p.Mat.MattoneGrezzo, false);
                p.Facciata(navatella, Vector3.forward * fronte, Vector3.forward, laterale, c.AltezzaBasamento, muri * c.AltezzaNavatelle);
                // Il tetto basso della navatella è di coppi, a filo del corpo: così prende anche la neve.
                p.Blocco($"Copertura della {(lato < 0f ? "navatella sinistra" : "navatella destra")}", edificio,
                    new Vector3(lato * x, muri * c.AltezzaNavatelle + AlzataCoperturaPiatta - SpessoreCoperturaPiatta * 0.5f, 0f),
                    new Vector3(laterale, SpessoreCoperturaPiatta, pr), p.Mat.Coppi, false);
                var cappelle = p.Corpo(lato < 0f ? "Cappelle a sinistra" : "Cappelle a destra", edificio, Vector3.right * (lato * (x + laterale * 1.5f)),
                    laterale * 2f, pr, muri * c.AltezzaCappelle, p.Mat.MattoneGrezzo, false);
                p.Facciata(cappelle, Vector3.forward * fronte, Vector3.forward, laterale * 2f, c.AltezzaBasamento, muri * c.AltezzaCappelle);
                p.Blocco($"Copertura delle {(lato < 0f ? "cappelle a sinistra" : "cappelle a destra")}", edificio,
                    new Vector3(lato * (x + laterale * 1.5f), muri * c.AltezzaCappelle + AlzataCoperturaPiatta - SpessoreCoperturaPiatta * 0.5f, 0f),
                    new Vector3(laterale * 2f, SpessoreCoperturaPiatta, pr), p.Mat.Coppi, false);
            }
            var basamento = p.Blocco("Basamento", edificio, new Vector3(0f, 0f, fronte + SpessoreBasamento * 0.5f),
                new Vector3(w, c.AltezzaBasamento, SpessoreBasamento), p.Mat.Marmo);
            p.Facciata(edificio, new Vector3(0f, 0f, fronte + SpessoreBasamento), Vector3.forward, w, 0f, c.AltezzaBasamento);
            PortaMagna(edificio, fronte + SpessoreBasamento, p);
            Statua(Gruppo(RicetteLuoghi.Statua, luogo), fronte, p);
            SantAmbrogio(Gruppo(RicetteLuoghi.SantAmbrogio, luogo), fronte + SpessoreBasamento, p);
            basamento.name = "Basamento in marmo";
            p.AggiungiDettagli(edificio, DettagliSanPetronio.Crea(im, new ParametriSanPetronio
            {
                Larghezza = w, Profondita = pr, Muri = muri, AltezzaBasamento = c.AltezzaBasamento,
                LarghezzaPortaMagna = c.LarghezzaPortaMagna, AltezzaPortaMagna = c.AltezzaPortaMagna,
                SpessoreBasamento = SpessoreBasamento, QuotaNavata = c.QuotaNavata, AltezzaNavatelle = c.AltezzaNavatelle,
                AltezzaCappelle = c.AltezzaCappelle, CampataReale = c.CampataReale, CampateFinite = (int)c.CampateCostruite,
            }, p.Dettagli));
        }

        /// <summary>Il portale: vano buio, stipiti e architrave in marmo che sporgono, lunetta senza figura.</summary>
        static void PortaMagna(Transform edificio, float filo, PezziLuoghi p)
        {
            var c = p.Config;
            p.AggiungiDettagli(edificio, new[]
            {
                Pannello("Porta Magna", AtlanteEdifici.Portone, c.LarghezzaPortaMagna, c.AltezzaPortaMagna,
                    filo + RientroPorta + 0.1f),
            });
            // Due battenti di legno: il riquadro Portone dell'atlante e la costa verticale che li divide.
            p.Blocco("Costa dei battenti", edificio, new Vector3(0f, 0f, filo + RientroPorta + 0.13f),
                new Vector3(0.05f, c.AltezzaPortaMagna, 0.04f), p.Mat.Bronzo, false);
            foreach (var lato in new[] { -1f, 1f })
                p.Blocco("Maniglia", edificio, new Vector3(lato * 0.45f, 1.3f, filo + RientroPorta + 0.13f),
                    new Vector3(0.12f, 0.3f, 0.06f), p.Mat.Bronzo, false);
            var x = (c.LarghezzaPortaMagna + LatoCornicePorta) * 0.5f;
            foreach (var lato in new[] { -1f, 1f })
                p.Blocco("Stipite", edificio, new Vector3(lato * x, 0f, filo + SporgenzaCornicePorta * 0.5f),
                    new Vector3(LatoCornicePorta, c.AltezzaPortaMagna + LatoCornicePorta, SporgenzaCornicePorta), p.Mat.Marmo);
            p.Blocco("Architrave", edificio, new Vector3(0f, c.AltezzaPortaMagna, filo + SporgenzaCornicePorta * 0.5f),
                new Vector3(c.LarghezzaPortaMagna + LatoCornicePorta * 2f, LatoCornicePorta, SporgenzaCornicePorta), p.Mat.Marmo);
            p.Presa("Architrave", edificio, new Vector3(0f, 0f, filo + SporgenzaCornicePorta), Vector3.forward, c.AltezzaPortaMagna + LatoCornicePorta,
                c.LarghezzaPortaMagna + LatoCornicePorta * 2f, true);
        }

        /// <summary>Giulio II seduto nella nicchia sopra la Porta Magna (1508-1511): basamento, corpo e testa in bronzo.</summary>
        static void Statua(Transform statua, float fronte, PezziLuoghi p)
        {
            var c = p.Config;
            var h = c.AltezzaStatua;
            var nicchia = new DettaglioMesh
            {
                Nome = "Nicchia", Ruolo = RuoloMateriale.Atlante, Riquadro = AtlanteEdifici.Scuri, Dettaglio = false,
            };
            GeometriaDettagli.PannelloAtlante(nicchia.Dati, -LarghezzaNicchia * 0.5f, LarghezzaNicchia * 0.5f,
                c.QuotaStatua, c.QuotaStatua + h * 1.3f, fronte + RientroPorta + ProfonditaNicchia * 0.5f);
            p.AggiungiDettagli(statua, new[] { nicchia });
            var avanti = fronte + ProfonditaNicchia;
            p.Blocco("Seggio", statua, new Vector3(0f, c.QuotaStatua, avanti), new Vector3(h * 0.55f, h * 0.35f, h * 0.45f), p.Mat.Bronzo);
            p.Blocco("Corpo", statua, new Vector3(0f, c.QuotaStatua + h * 0.35f, avanti), new Vector3(h * 0.42f, h * 0.45f, h * 0.32f), p.Mat.Bronzo);
            p.Blocco("Testa", statua, new Vector3(0f, c.QuotaStatua + h * 0.8f, avanti), new Vector3(h * 0.18f, h * 0.2f, h * 0.18f), p.Mat.Bronzo);
            p.Blocco("Braccio benedicente", statua, new Vector3(h * 0.25f, c.QuotaStatua + h * 0.6f, avanti + h * 0.12f),
                new Vector3(h * 0.08f, h * 0.3f, h * 0.08f), p.Mat.Bronzo, false);
        }

        /// <summary>Il Sant'Ambrogio del 1510 nella lunetta sopra l'architrave.</summary>
        static void SantAmbrogio(Transform santo, float filo, PezziLuoghi p)
        {
            var c = p.Config;
            var quota = c.AltezzaPortaMagna + 1f;
            p.Blocco("Figura", santo, new Vector3(0f, quota, filo + SporgenzaCornicePorta * 0.5f), new Vector3(0.9f, 2.2f, 0.5f), p.Mat.Marmo, false);
            p.Blocco("Mitra", santo, new Vector3(0f, quota + 2.2f, filo + SporgenzaCornicePorta * 0.5f), new Vector3(0.4f, 0.5f, 0.4f), p.Mat.Marmo, false);
        }

        /// <summary>Palazzo d'Accursio merlato, con la facciata sulla piazza scalabile e il portone.</summary>
        public static void PalazzoComunale(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p) =>
            PalazzoMerlato(luogo, im, d, p, p.Mat.Mattone, true);

        public static void ReEnzo(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p) =>
            PalazzoMerlato(luogo, im, d, p, p.Mat.Mattone, false);

        static void PalazzoMerlato(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p, Material materiale, bool comunale)
        {
            var edificio = Gruppo(Edificio, luogo);
            var corpo = p.Corpo("Palazzo", edificio, Vector3.zero, im.Larghezza, im.Profondita, d.Altezza, materiale, false);
            p.Facciata(corpo, new Vector3(0f, 0f, im.Profondita * 0.5f), Vector3.forward, im.Larghezza, 0f, d.Altezza);
            p.Merlatura(edificio, Vector3.up * d.Altezza, im.Larghezza, im.Profondita);
            Copertura(edificio, im.Larghezza, im.Profondita, d.Altezza, p);
            p.AggiungiDettagli(edificio, new[]
            {
                Pannello("Portone", AtlanteEdifici.Portone, LarghezzaPortone, AltezzaPortone,
                    im.Profondita * 0.5f + RientroPorta + 0.1f),
            });
            p.AggiungiDettagli(edificio, DettagliPiazza.PalazzoMerlato(im, d.Altezza, p.Dettagli, comunale));
        }

        /// <summary>Torre di Accursio con il quadrante dell'orologio sulla piazza e i merli in cima.</summary>
        public static void TorreOrologio(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var edificio = Gruppo(Edificio, luogo);
            p.Torre("Torre", edificio, Vector3.zero, im.Larghezza, im.Profondita, d.Altezza, p.Mat.Mattone);
            p.Blocco("Quadrante", edificio, new Vector3(0f, d.Altezza - SottoLaCima, im.Profondita * 0.5f + 0.1f), new Vector3(LatoQuadrante, LatoQuadrante, 0.2f),
                p.Mat.Marmo, false);
            p.Merlatura(edificio, Vector3.up * d.Altezza, im.Larghezza, im.Profondita);
            p.AggiungiDettagli(edificio, DettagliPiazza.TorreOrologio(im, d.Altezza, LatoQuadrante, SottoLaCima, p.Dettagli));
        }

        /// <summary>
        /// Facciata rinascimentale incompiuta (senza cornicione) con il portico del 1484 sulla piazza: il piano terra arretra
        /// dietro i pilastri, i piani sopra coprono il portico; sopra il portico si sale dai capitelli dei pilastri.
        /// </summary>
        public static void Podesta(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var c = p.Config;
            var edificio = Gruppo(Edificio, luogo);
            var w = im.Larghezza;
            var pr = im.Profondita;
            var portico = Mathf.Min(c.ProfonditaPortico, pr * 0.4f);
            p.Corpo("Piano terra", edificio, Vector3.back * (portico * 0.5f), w, pr - portico, c.AltezzaPortico, p.Mat.Intonaco, false, false);
            var sopra = p.Corpo("Piani alti", edificio, Vector3.up * c.AltezzaPortico, w, pr, d.Altezza - c.AltezzaPortico, p.Mat.Intonaco, false);
            p.Facciata(sopra, new Vector3(0f, 0f, pr * 0.5f), Vector3.forward, w, 0f, d.Altezza - c.AltezzaPortico);
            Pilastri(edificio, w, pr * 0.5f - c.LatoPilastro * 0.5f, c.AltezzaPortico, p);
            Copertura(edificio, w, pr, d.Altezza, p);
            p.AggiungiDettagli(edificio, DettagliPiazza.Podesta(im, d.Altezza, c.AltezzaPortico, c.PassoArchi, c.LatoPilastro, p.Dettagli));
            var stemma = DettagliOpere.Stemma(GeneratoreTexture.StemmaOrdine, p.Dettagli.LarghezzaStemma, p.Dettagli.AltezzaStemma,
                p.Dettagli, "Stemma dell'Ordine sopra il portone");
            p.AggiungiDettagli(edificio, new[]
            {
                GeometriaDettagli.SuFaccia(stemma, new Vector3(0f, c.AltezzaPortico + 0.8f, pr * 0.5f), Vector3.forward),
            });
        }

        /// <summary>Piano visivo di coppi a filo del tetto piatto, senza collider né cambio di quota.</summary>
        static void Copertura(Transform edificio, float larghezza, float profondita, float altezza, PezziLuoghi p)
        {
            p.Blocco("Copertura di coppi", edificio, new Vector3(0f, altezza + AlzataCoperturaPiatta - SpessoreCoperturaPiatta, 0f),
                new Vector3(larghezza, SpessoreCoperturaPiatta, profondita), p.Mat.Coppi, false);
        }

        static void Pilastri(Transform genitore, float lunghezza, float z, float altezza, PezziLuoghi p)
        {
            var c = p.Config;
            var archi = Mathf.Max(1, Mathf.RoundToInt(lunghezza / c.PassoArchi));
            var passo = lunghezza / archi;
            for (var i = 0; i <= archi; i++)
            {
                var x = -lunghezza * 0.5f + i * passo;
                x = Mathf.Clamp(x, -lunghezza * 0.5f + c.LatoPilastro * 0.5f, lunghezza * 0.5f - c.LatoPilastro * 0.5f);
                p.Blocco($"Pilastro {i}", genitore, new Vector3(x, 0f, z), new Vector3(c.LatoPilastro, altezza, c.LatoPilastro), p.Mat.Pietra);
            }
        }

        /// <summary>Torre dell'Arengo sul voltone: quattro pilastri d'angolo, la volta, poi il fusto scalabile fino alla cima.</summary>
        public static void Arengo(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var c = p.Config;
            var edificio = Gruppo(Edificio, luogo);
            var lato = c.LatoPilastro * 2f;
            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
                p.Blocco("Pilastro del voltone", edificio, new Vector3(x * (im.Larghezza - lato) * 0.5f, 0f, z * (im.Profondita - lato) * 0.5f),
                    new Vector3(lato, c.AltezzaVoltone, lato), p.Mat.Mattone);
            p.Torre("Torre", edificio, Vector3.zero, im.Larghezza, im.Profondita, d.Altezza, p.Mat.Mattone, c.AltezzaVoltone);
            p.AggiungiDettagli(edificio, DettagliPiazza.Arengo(im, d.Altezza, c.AltezzaVoltone, p.Dettagli));
        }
    }
}
