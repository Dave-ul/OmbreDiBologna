using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Dettagli dei palazzi e delle torri di Piazza Maggiore (prompt 9.3-C): beccatelli sotto i merli, bifore,
    /// monofore, crociate, archi del portico del Podestà, quadrante dell'Orologio e cella campanaria dell'Arengo.
    /// I pannelli delle finestre e gli archi stanno nella base, cornici e rilievi nei dettagli.
    /// </summary>
    public static class DettagliPiazza
    {
        /// <summary>Faccia del portone nel Palazzo comunale e in Re Enzo: spessore del blocco del quadrante in ricetta.</summary>
        const float SporgenzaQuadrante = 0.2f;
        const float AngoloLancettaOra = 120f;
        const float AngoloLancettaMinuti = 30f;

        public static List<DettaglioMesh> PalazzoMerlato(ImprontaLuogo im, float altezza, ConfigDettagli config, bool comunale,
            bool conPortone = true)
        {
            Validazione(config);
            if (altezza <= 0f) throw new ArgumentOutOfRangeException(nameof(altezza), altezza, "altezza non positiva");
            var tutti = new List<DettaglioMesh>();
            var facce = Facce(im);
            foreach (var faccia in facce)
            {
                var occupati = FacciaDavanti(faccia, im) && conPortone
                    ? new[] { (-config.LarghezzaPortonePalazzo * 0.5f, config.LarghezzaPortonePalazzo * 0.5f) }
                    : Array.Empty<(float da, float a)>();
                var locali = new List<DettaglioMesh>();
                locali.AddRange(PezziComuni.Beccatelli(faccia.Lato, altezza - config.AltezzaBeccatello, config,
                    $"Beccatello {faccia.Nome}"));
                // Piano nobile: bifore (e crociate sulla metà sinistra della facciata del Comune).
                var centriBifore = FinestreInFila.Centri(faccia.Lato, config.PassoFinestrePalazzo, config.LarghezzaBiforaPalazzo,
                    config.MarginePortaFinestra, occupati);
                for (var i = 0; i < centriBifore.Length; i++)
                {
                    var x = centriBifore[i];
                    if (comunale && FacciaDavanti(faccia, im) && x <= 0f)
                        locali.AddRange(PezziComuni.FinestraCrociata(x, config.QuotaPrimoPianoPalazzo, config.LarghezzaCrociataPalazzo,
                            config.AltezzaCrociataPalazzo, config, $"Crociata {faccia.Nome} 1-{i}"));
                    else
                        locali.AddRange(PezziComuni.Bifora(x, config.QuotaPrimoPianoPalazzo, config.LarghezzaBiforaPalazzo,
                            config.AltezzaBiforaPalazzo, config, $"Bifora {faccia.Nome} 1-{i}"));
                }
                // Piani alti: monofore strette, senza cornice per non pesare.
                var piano = 2;
                for (var y = config.QuotaPrimoPianoPalazzo + config.AltezzaPianoPalazzo;
                     y + config.AltezzaMonoforaPalazzo <= altezza - config.AltezzaBeccatello - config.MarginePortaFinestra;
                     y += config.AltezzaPianoPalazzo, piano++)
                {
                    var centri = FinestreInFila.Centri(faccia.Lato, config.PassoFinestrePalazzo, config.LarghezzaMonoforaPalazzo,
                        config.MarginePortaFinestra, occupati);
                    for (var i = 0; i < centri.Length; i++)
                        locali.AddRange(PezziComuni.Monofora(centri[i], y, config.LarghezzaMonoforaPalazzo, config.AltezzaMonoforaPalazzo,
                            config, true, $"Monofora {faccia.Nome} {piano}-{i}"));
                }
                // Portone con ghiera d'arco sulla facciata davanti.
                if (conPortone && FacciaDavanti(faccia, im))
                {
                    // Cornice di pietra rettangolare: niente arco che spunta dietro il battente.
                    var luce = config.LarghezzaPortonePalazzo;
                    var meta = luce * 0.5f;
                    foreach (var verso in new[] { -1f, 1f })
                    {
                        var stipite = new DettaglioMesh { Nome = "Ghiera portone stipite", Ruolo = RuoloMateriale.Cornice, Dettaglio = true };
                        var x0 = verso < 0f ? -meta - config.LarghezzaGhieraPortone : meta;
                        GeometriaDettagli.Scatola(stipite.Dati, x0, x0 + config.LarghezzaGhieraPortone, 0f,
                            config.AltezzaPortonePalazzo, 0f, config.SporgenzaCorniceFinestra, fronte: true, retro: false,
                            alto: true, basso: false, destra: true, sinistra: true);
                        locali.Add(stipite);
                    }
                    var architrave = new DettaglioMesh { Nome = "Ghiera portone architrave", Ruolo = RuoloMateriale.Cornice, Dettaglio = true };
                    GeometriaDettagli.Scatola(architrave.Dati, -meta - config.LarghezzaGhieraPortone,
                        meta + config.LarghezzaGhieraPortone, config.AltezzaPortonePalazzo,
                        config.AltezzaPortonePalazzo + config.LarghezzaGhieraPortone, 0f, config.SporgenzaCorniceFinestra,
                        fronte: true, retro: false, alto: true, basso: true, destra: true, sinistra: true);
                    locali.Add(architrave);
                }
                Aggiungi(tutti, locali, faccia.Origine, faccia.Fuori);
            }
            return tutti;
        }

        public static List<DettaglioMesh> Podesta(ImprontaLuogo im, float altezza, float altezzaPortico, float passoArchi,
            float latoPilastro, ConfigDettagli config)
        {
            Validazione(config);
            if (altezza <= altezzaPortico) throw new ArgumentException("Il Podestà deve avere piani sopra il portico.", nameof(altezza));
            var tutti = new List<DettaglioMesh>();
            var pilastri = PilastriPodesta(im.Larghezza, passoArchi, latoPilastro);
            var fronte = im.Profondita * 0.5f;
            for (var i = 0; i + 1 < pilastri.Length; i++)
            {
                var luce = pilastri[i + 1] - pilastri[i] - latoPilastro;
                if (luce <= 0.1f) continue;
                var centro = (pilastri[i] + pilastri[i + 1]) * 0.5f;
                var cima = altezzaPortico - config.FasciaArcoPodesta;
                var imposta = cima - (luce * 0.5f + config.SpessoreArcoPodesta);
                var arco = PezziComuni.ArcoPortico(centro, imposta, luce, config.SpessoreArcoPodesta, config, $"Arco portico {i}");
                tutti.Add(GeometriaDettagli.SuFaccia(arco, new Vector3(0f, 0f, fronte), Vector3.forward));
            }
            foreach (var faccia in Facce(im))
            {
                var locali = new List<DettaglioMesh>();
                var piano = 1;
                var yInizio = altezzaPortico + config.QuotaDavanzalePodesta;
                for (var y = yInizio; y + config.AltezzaFinestraPodesta <= altezza - config.MarginePortaFinestra;
                     y += config.AltezzaPianoPalazzo, piano++)
                {
                    var centri = FinestreInFila.Centri(faccia.Lato, config.PassoFinestrePodesta, config.LarghezzaFinestraPodesta,
                        config.MarginePortaFinestra);
                    for (var i = 0; i < centri.Length; i++)
                        locali.AddRange(PezziComuni.FinestraAdArco(centri[i], y, config.LarghezzaFinestraPodesta,
                            config.AltezzaFinestraPodesta, config, $"Finestra Podesta {faccia.Nome} {piano}-{i}"));
                    // Lesene tra le finestre, dal piano del portico alla cima.
                    for (var i = 0; i + 1 < centri.Length; i++)
                    {
                        var meta = (centri[i] + centri[i + 1]) * 0.5f;
                        locali.Add(PezziComuni.Lesena(meta, altezzaPortico, altezza, config, $"Lesena {faccia.Nome} {piano}-{i}"));
                    }
                }
                Aggiungi(tutti, locali, faccia.Origine, faccia.Fuori);
            }
            return tutti;
        }

        public static List<DettaglioMesh> TorreOrologio(ImprontaLuogo im, float altezza, float latoQuadrante, float sottoLaCima,
            ConfigDettagli config)
        {
            Validazione(config);
            if (sottoLaCima <= 0f) throw new ArgumentOutOfRangeException(nameof(sottoLaCima), sottoLaCima, "quota non positiva");
            var tutti = new List<DettaglioMesh>();
            var quotaQuadrante = altezza - sottoLaCima;
            var metaQuadrante = latoQuadrante * 0.5f;
            var limite = altezza - config.QuotaCellaSottoCima;
            foreach (var faccia in Facce(im))
            {
                var locali = new List<DettaglioMesh>();
                for (var y = config.QuotaPrimaMonoforaTorre; y + config.AltezzaMonoforaTorre <= limite;
                     y += config.PassoMonoforaTorre)
                {
                    var davanti = FacciaDavanti(faccia, im);
                    var occupati = davanti && y + config.AltezzaMonoforaTorre > quotaQuadrante - metaQuadrante &&
                                   y < quotaQuadrante + metaQuadrante
                        ? new[] { (-metaQuadrante, metaQuadrante) }
                        : Array.Empty<(float da, float a)>();
                    var centri = FinestreInFila.Centri(faccia.Lato, faccia.Lato, config.LarghezzaMonoforaTorre,
                        config.MarginePortaFinestra, occupati);
                    for (var i = 0; i < centri.Length; i++)
                        locali.AddRange(PezziComuni.Monofora(centri[i], y, config.LarghezzaMonoforaTorre, config.AltezzaMonoforaTorre,
                            config, false, $"Monofora {faccia.Nome} {i}-{y:0}"));
                }
                Aggiungi(tutti, locali, faccia.Origine, faccia.Fuori);
            }
            // Tacche e lancette in rilievo davanti al blocco del quadrante.
            var z = SporgenzaQuadrante + config.RilievoOrologio;
            var tacche = 12;
            for (var i = 0; i < tacche; i++)
            {
                var angolo = Mathf.PI * 2f * i / tacche;
                var raggio = config.RaggioTaccheOrologio;
                var centro = new Vector2(Mathf.Cos(angolo), Mathf.Sin(angolo)) * raggio;
                var radiale = new Vector2(Mathf.Cos(angolo), Mathf.Sin(angolo));
                var tangente = new Vector2(-Mathf.Sin(angolo), Mathf.Cos(angolo));
                var halfL = config.AltezzaTacca * 0.5f;
                var halfW = config.LarghezzaTacca * 0.5f;
                var mesh = new DatiMesh();
                var p0 = centro - radiale * halfL - tangente * halfW;
                var p1 = centro + radiale * halfL - tangente * halfW;
                var p2 = centro + radiale * halfL + tangente * halfW;
                var p3 = centro - radiale * halfL + tangente * halfW;
                mesh.Quadrilatero(new Vector3(p0.x, quotaQuadrante + p0.y, z), new Vector3(p1.x, quotaQuadrante + p1.y, z),
                    new Vector3(p2.x, quotaQuadrante + p2.y, z), new Vector3(p3.x, quotaQuadrante + p3.y, z), Vector3.forward,
                    p0, p1, p2, p3);
                var tacca = new DettaglioMesh { Nome = $"Tacca quadrante {i}", Ruolo = RuoloMateriale.Cornice, Dettaglio = true, Dati = mesh };
                tutti.Add(GeometriaDettagli.SuFaccia(tacca, new Vector3(0f, 0f, im.Profondita * 0.5f), Vector3.forward));
            }
            tutti.Add(Lancetta(im, quotaQuadrante, z, AngoloLancettaOra, config.LunghezzaLancettaOra, "Lancetta ore", config));
            tutti.Add(Lancetta(im, quotaQuadrante, z, AngoloLancettaMinuti, config.LunghezzaLancettaMinuti, "Lancetta minuti", config));
            return tutti;
        }

        public static List<DettaglioMesh> Arengo(ImprontaLuogo im, float altezza, float quotaVoltone, ConfigDettagli config)
        {
            Validazione(config);
            if (quotaVoltone < 0f) throw new ArgumentOutOfRangeException(nameof(quotaVoltone), quotaVoltone, "quota negativa");
            var tutti = new List<DettaglioMesh>();
            var limite = altezza - config.QuotaCellaSottoCima;
            foreach (var faccia in Facce(im))
            {
                var locali = new List<DettaglioMesh>();
                for (var y = Mathf.Max(config.QuotaPrimaMonoforaTorre, quotaVoltone + 1f);
                     y + config.AltezzaMonoforaTorre <= limite;
                     y += config.PassoMonoforaTorre)
                {
                    var centri = FinestreInFila.Centri(faccia.Lato, faccia.Lato, config.LarghezzaMonoforaTorre,
                        config.MarginePortaFinestra);
                    for (var i = 0; i < centri.Length; i++)
                        locali.AddRange(PezziComuni.Monofora(centri[i], y, config.LarghezzaMonoforaTorre, config.AltezzaMonoforaTorre,
                            config, false, $"Monofora {faccia.Nome} {i}-{y:0}"));
                }
                // Quattro aperture ad arco della cella campanaria: un pannello dell'atlante per faccia.
                var yCella = altezza - config.QuotaCellaSottoCima +
                             (config.QuotaCellaSottoCima - config.AltezzaAperturaCella) * 0.5f;
                var apertura = new DettaglioMesh
                {
                    Nome = $"Apertura campanaria {faccia.Nome}", Ruolo = RuoloMateriale.Atlante,
                    Riquadro = AtlanteEdifici.FinestraArcoAcuto, Dettaglio = false,
                };
                GeometriaDettagli.PannelloAtlante(apertura.Dati, -config.LarghezzaAperturaCella * 0.5f,
                    config.LarghezzaAperturaCella * 0.5f, yCella, yCella + config.AltezzaAperturaCella, config.RilievoPannello);
                locali.Add(apertura);
                Aggiungi(tutti, locali, faccia.Origine, faccia.Fuori);
            }
            return tutti;
        }

        static DettaglioMesh Lancetta(ImprontaLuogo im, float quotaQuadrante, float z, float gradi, float lunghezza, string nome, ConfigDettagli config)
        {
            var mesh = new DatiMesh();
            var angolo = gradi * Mathf.Deg2Rad;
            var direzione = new Vector2(Mathf.Cos(angolo), Mathf.Sin(angolo));
            var perp = new Vector2(-direzione.y, direzione.x);
            var mezzo = config.SpessoreLancetta * 0.5f;
            var a = -perp * mezzo;
            var b = perp * mezzo;
            var c = direzione * lunghezza + perp * mezzo;
            var d = direzione * lunghezza - perp * mezzo;
            mesh.Quadrilatero(new Vector3(a.x, quotaQuadrante + a.y, z), new Vector3(b.x, quotaQuadrante + b.y, z),
                new Vector3(c.x, quotaQuadrante + c.y, z), new Vector3(d.x, quotaQuadrante + d.y, z), Vector3.forward, a, b, c, d);
            var pezzo = new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Legno, Dettaglio = true, Dati = mesh };
            return GeometriaDettagli.SuFaccia(pezzo, new Vector3(0f, 0f, im.Profondita * 0.5f), Vector3.forward);
        }

        static float[] PilastriPodesta(float larghezza, float passoArchi, float latoPilastro)
        {
            var archi = Mathf.Max(1, Mathf.RoundToInt(larghezza / passoArchi));
            var passo = larghezza / archi;
            var pilastri = new float[archi + 1];
            for (var i = 0; i <= archi; i++)
            {
                var x = -larghezza * 0.5f + i * passo;
                pilastri[i] = Mathf.Clamp(x, -larghezza * 0.5f + latoPilastro * 0.5f, larghezza * 0.5f - latoPilastro * 0.5f);
            }
            return pilastri;
        }

        readonly struct FacciaLuogo
        {
            public readonly string Nome;
            public readonly Vector3 Origine;
            public readonly Vector3 Fuori;
            public readonly float Lato;

            public FacciaLuogo(string nome, Vector3 origine, Vector3 fuori, float lato)
            {
                Nome = nome;
                Origine = origine;
                Fuori = fuori;
                Lato = lato;
            }
        }

        static FacciaLuogo[] Facce(ImprontaLuogo im)
        {
            var w = im.Larghezza;
            var d = im.Profondita;
            return new[]
            {
                new FacciaLuogo("Fronte", new Vector3(0f, 0f, d * 0.5f), Vector3.forward, w),
                new FacciaLuogo("Destra", new Vector3(w * 0.5f, 0f, 0f), Vector3.right, d),
                new FacciaLuogo("Sinistra", new Vector3(-w * 0.5f, 0f, 0f), Vector3.left, d),
                new FacciaLuogo("Retro", new Vector3(0f, 0f, -d * 0.5f), Vector3.back, w),
            };
        }

        static bool FacciaDavanti(FacciaLuogo faccia, ImprontaLuogo im) => faccia.Nome == "Fronte";

        static void Aggiungi(List<DettaglioMesh> tutti, List<DettaglioMesh> locali, Vector3 origine, Vector3 fuori)
        {
            foreach (var pezzo in locali) tutti.Add(GeometriaDettagli.SuFaccia(pezzo, origine, fuori));
        }

        static void Validazione(ConfigDettagli config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("ConfigDettagli non valida: " + string.Join("; ", errori));
        }
    }
}
