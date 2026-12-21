using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Misure di San Petronio che la ricetta già calcola, passate ai dettagli della facciata e del cantiere.</summary>
    public sealed class ParametriSanPetronio
    {
        public float Larghezza;
        public float Profondita;
        public float Muri;
        public float AltezzaBasamento;
        public float LarghezzaPortaMagna;
        public float AltezzaPortaMagna;
        public float SpessoreBasamento;
        public float QuotaNavata;
        public float AltezzaNavatelle;
        public float AltezzaCappelle;
        public float CampataReale;
        public int CampateFinite;
    }

    /// <summary>
    /// Dettagli della facciata incompiuta e del cantiere di San Petronio (prompt 9.3-C): mattone grezzo con buche pontaie
    /// e denti d'attesa, occhi tondi sulle navatelle, basamento in marmo con lesene e specchiature, finestre alte sui
    /// fianchi, contrafforti e cantiere (ponteggi, argano, cataste, capra) lungo i fianchi, lontano dalle missioni.
    /// </summary>
    public static class DettagliSanPetronio
    {
        const float QuotaFinestraAlta = 3f;
        const float AltezzaFinestraAlta = 8f;
        const float LarghezzaFinestraAlta = 1.6f;
        const float QuotaOcchioSottoCima = 3f;
        const float MargineBordo = 0.5f;
        const float SpessoreSpecchiatura = 0.05f;
        const float FasciaSpecchiatura = 0.12f;
        const float LatoArgano = 0.18f;
        const float SpessoreArgano = 0.16f;
        const float MargineCantiere = 2.5f;

        public static List<DettaglioMesh> Crea(ImprontaLuogo im, ParametriSanPetronio p, ConfigDettagli config)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (config == null) throw new ArgumentNullException(nameof(config));
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("ConfigDettagli non valida: " + string.Join("; ", errori));
            var w = p.Larghezza;
            var pr = p.Profondita;
            var fronte = pr * 0.5f;
            var navata = w * p.QuotaNavata;
            var laterale = (w - navata) * 0.25f;
            var muri = p.Muri;
            var navatelle = muri * p.AltezzaNavatelle;
            var cappelle = muri * p.AltezzaCappelle;
            var xNavatella = navata * 0.5f + laterale * 0.5f;
            var xCappelle = xNavatella + laterale * 1.5f;
            var outerX = xCappelle + laterale;
            var zB = fronte + p.SpessoreBasamento;
            var tutti = new List<DettaglioMesh>();
            var fronteOrigine = new Vector3(0f, 0f, fronte);
            var fuoriFronte = Vector3.forward;

            // Facciata in mattone: buche pontaie e denti d'attesa per blocchi, con la Porta Magna libera.
            var blocchi = new List<(string nome, float x0, float x1, float cima)>
            {
                ("Navata", -navata * 0.5f, navata * 0.5f, muri),
                ("Navatella sinistra", -xNavatella - laterale * 0.5f, -xNavatella + laterale * 0.5f, navatelle),
                ("Navatella destra", xNavatella - laterale * 0.5f, xNavatella + laterale * 0.5f, navatelle),
                ("Cappelle sinistra", -xCappelle - laterale, -xCappelle + laterale, cappelle),
                ("Cappelle destra", xCappelle - laterale, xCappelle + laterale, cappelle),
            };
            var cimaPorta = p.AltezzaPortaMagna + config.AltezzaDenteAttesa * 3f;
            foreach (var b in blocchi)
            {
                var y0 = b.cima <= p.AltezzaBasamento + 1f ? p.AltezzaBasamento : p.AltezzaBasamento;
                var y1 = b.cima - MargineBordo;
                if (y1 - y0 < config.PassoRigheBuche) continue;
                var buche = PezziComuni.BuchePontaie(b.x0 + MargineBordo, b.x1 - MargineBordo, y0, y1, config,
                    $"Buca pontaia {b.nome}");
                tutti.Add(GeometriaDettagli.SuFaccia(buche, fronteOrigine, fuoriFronte));
                var denti = PezziComuni.DentiAttesa(b.x0 + MargineBordo, b.x1 - MargineBordo, y0, y1, config,
                    $"Dente d'attesa {b.nome}");
                if (denti.Dati.Vertici.Count > 0)
                    tutti.Add(GeometriaDettagli.SuFaccia(denti, fronteOrigine, fuoriFronte));
            }
            // Sopra la Porta Magna le buche riprendono regolari.
            var bucheSopra = PezziComuni.BuchePontaie(-navata * 0.5f + MargineBordo, navata * 0.5f - MargineBordo,
                cimaPorta, muri - MargineBordo, config, "Buca pontaia sopra la porta");
            if (bucheSopra.Dati.Vertici.Count > 0)
                tutti.Add(GeometriaDettagli.SuFaccia(bucheSopra, fronteOrigine, fuoriFronte));

            // Occhi tondi: chiusi in mattone sulle navatelle in facciata, bui sui fianchi alti delle navatelle.
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var q = navatelle - config.RaggioOcchioTondo - QuotaOcchioSottoCima;
                foreach (var o in PezziComuni.OcchioTondo(lato * xNavatella, q, config.RaggioOcchioTondo, true, config,
                             $"Occhio tondo fronte {(lato < 0 ? "sinistro" : "destro")}"))
                    tutti.Add(GeometriaDettagli.SuFaccia(o, fronteOrigine, fuoriFronte));
                var centroFianco = new Vector3(lato * (navata * 0.5f + laterale), 0f, 0f);
                var fuori = Vector3.right * lato;
                var zCentri = Ripartizione.Centri(pr, 4);
                for (var i = 0; i < zCentri.Length; i++)
                {
                    var xLocale = lato > 0 ? -zCentri[i] : zCentri[i];
                    foreach (var o in PezziComuni.OcchioTondo(xLocale, q, config.RaggioOcchioTondo, false, config,
                                 $"Occhio tondo fianco {lato} {i}"))
                        tutti.Add(GeometriaDettagli.SuFaccia(o, centroFianco, fuori));
                }
            }

            // Basamento in marmo: lesene e specchiature, con la Porta Magna libera.
            var metaPorta = p.LarghezzaPortaMagna * 0.5f + config.LarghezzaGhieraPortone + config.MarginePortaFinestra;
            var occupati = new[] { (-metaPorta, metaPorta) };
            var lesene = FinestreInFila.Centri(w, config.PassoContrafforti, config.LarghezzaLesena, config.MarginePortaFinestra, occupati);
            var basamentoOrigine = new Vector3(0f, 0f, zB);
            for (var i = 0; i < lesene.Length; i++)
            {
                var lesena = PezziComuni.Lesena(lesene[i], 0f, p.AltezzaBasamento, config, $"Lesena basamento {i}");
                tutti.Add(GeometriaDettagli.SuFaccia(lesena, basamentoOrigine, fuoriFronte));
            }
            var estremi = new List<float> { -w * 0.5f + MargineBordo };
            estremi.AddRange(lesene);
            estremi.Add(w * 0.5f - MargineBordo);
            for (var i = 0; i + 1 < estremi.Count; i++)
            {
                var da = estremi[i] + (i == 0 ? 0f : config.LarghezzaLesena * 0.5f + FasciaSpecchiatura);
                var a = estremi[i + 1] - (i + 2 == estremi.Count ? 0f : config.LarghezzaLesena * 0.5f + FasciaSpecchiatura);
                if (a - da < FasciaSpecchiatura * 4f) continue;
                if (a > -metaPorta && da < metaPorta) continue;
                var spec = new DettaglioMesh { Nome = $"Specchiatura basamento {i}", Ruolo = RuoloMateriale.Cornice, Dettaglio = true };
                var y0 = MargineBordo;
                var y1 = p.AltezzaBasamento - MargineBordo;
                GeometriaDettagli.Scatola(spec.Dati, da, a, y0, y0 + FasciaSpecchiatura, 0f, SpessoreSpecchiatura,
                    fronte: true, retro: false, alto: true, basso: false, destra: true, sinistra: true);
                GeometriaDettagli.Scatola(spec.Dati, da, a, y1 - FasciaSpecchiatura, y1, 0f, SpessoreSpecchiatura,
                    fronte: true, retro: false, alto: true, basso: false, destra: true, sinistra: true);
                GeometriaDettagli.Scatola(spec.Dati, da, da + FasciaSpecchiatura, y0, y1, 0f, SpessoreSpecchiatura,
                    fronte: true, retro: false, alto: true, basso: false, destra: true, sinistra: true);
                GeometriaDettagli.Scatola(spec.Dati, a - FasciaSpecchiatura, a, y0, y1, 0f, SpessoreSpecchiatura,
                    fronte: true, retro: false, alto: true, basso: false, destra: true, sinistra: true);
                tutti.Add(GeometriaDettagli.SuFaccia(spec, basamentoOrigine, fuoriFronte));
            }

            // Finestre alte ad arco acuto sulla parte alta dei fianchi della navata.
            var zFinestre = Ripartizione.Centri(pr, Mathf.Max(1, p.CampateFinite));
            var yFinestra = navatelle + QuotaFinestraAlta;
            var altezzaFinestra = Mathf.Min(AltezzaFinestraAlta, muri - yFinestra - MargineBordo);
            foreach (var lato in new[] { -1, 1 })
            {
                var origine = new Vector3(lato * navata * 0.5f, 0f, 0f);
                var fuori = Vector3.right * lato;
                for (var i = 0; i < zFinestre.Length; i++)
                {
                    if (altezzaFinestra <= 1f) break;
                    var xLocale = lato > 0 ? -zFinestre[i] : zFinestre[i];
                    var finestra = new DettaglioMesh
                    {
                        Nome = $"Finestra alta {lato} {i}", Ruolo = RuoloMateriale.Atlante,
                        Riquadro = AtlanteEdifici.FinestraArcoAcuto, Dettaglio = false,
                    };
                    GeometriaDettagli.PannelloAtlante(finestra.Dati, xLocale - LarghezzaFinestraAlta * 0.5f,
                        xLocale + LarghezzaFinestraAlta * 0.5f, yFinestra, yFinestra + altezzaFinestra, config.RilievoPannello);
                    tutti.Add(GeometriaDettagli.SuFaccia(finestra, origine, fuori));
                }
            }

            // Contrafforti sui fianchi esterni, sporgenza contenuta.
            var quantiContrafforti = Mathf.Max(1, Mathf.FloorToInt(pr / config.PassoContrafforti));
            var zContrafforti = Ripartizione.Centri(pr, quantiContrafforti);
            foreach (var lato in new[] { -1, 1 })
            {
                var origine = new Vector3(lato * outerX, 0f, 0f);
                var fuori = Vector3.right * lato;
                for (var i = 0; i < zContrafforti.Length; i++)
                {
                    var xLocale = lato > 0 ? -zContrafforti[i] : zContrafforti[i];
                    var m = new DettaglioMesh { Nome = $"Contrafforte {lato} {i}", Ruolo = RuoloMateriale.Mattone, Dettaglio = false };
                    GeometriaDettagli.Scatola(m.Dati, xLocale - config.LarghezzaContrafforte * 0.5f,
                        xLocale + config.LarghezzaContrafforte * 0.5f, 0f, cappelle, 0f, config.SporgenzaContrafforte,
                        fronte: true, retro: false, alto: true, basso: false, destra: true, sinistra: true);
                    tutti.Add(GeometriaDettagli.SuFaccia(m, origine, fuori));
                }
            }

            // Cantiere lungo i fianchi, verso il fondo: ponteggi, argano, cataste e capra.
            var lunghezzaPonteggio = Mathf.Min(p.CampataReale, pr);
            var zPonteggio = -fronte + lunghezzaPonteggio * 0.5f;
            foreach (var lato in new[] { -1, 1 })
            {
                var origine = new Vector3(lato * outerX, 0f, 0f);
                var fuori = Vector3.right * lato;
                var xLocale = lato > 0 ? -zPonteggio : zPonteggio;
                tutti.Add(GeometriaDettagli.SuFaccia(Ponteggio(xLocale, lunghezzaPonteggio, config, lato),
                    origine, fuori));
            }
            var xArgano = xCappelle;
            var zArgano = -fronte + Mathf.Min(pr * 0.55f, lunghezzaPonteggio * 1.8f);
            tutti.Add(GeometriaDettagli.SuFaccia(Argano(config), new Vector3(xArgano, cappelle, zArgano), fuoriFronte));

            var xCatasta = outerX + config.ProfonditaPonteggi + config.LarghezzaCatasta * 0.5f + MargineCantiere;
            var zCataste = new[] { -fronte + Mathf.Min(pr * 0.35f, 28f), -fronte + Mathf.Min(pr * 0.65f, 52f) };
            for (var lato = -1; lato <= 1; lato += 2)
            {
                for (var i = 0; i < zCataste.Length; i++)
                {
                    var pietra = (lato < 0 && i == 0) || (lato > 0 && i == 0);
                    var catasta = Catasta(config, pietra, $"{lato}-{i}");
                    tutti.Add(GeometriaDettagli.SuFaccia(catasta, new Vector3(lato * xCatasta, 0f, zCataste[i]), fuoriFronte));
                }
            }
            var xCapra = outerX + config.ProfonditaPonteggi + config.LarghezzaCatasta + MargineCantiere * 2f;
            var zCapra = -fronte + Mathf.Min(pr * 0.5f, 40f);
            tutti.Add(GeometriaDettagli.SuFaccia(Capra(config), new Vector3(xCapra, 0f, zCapra), fuoriFronte));
            return tutti;
        }

        static DettaglioMesh Ponteggio(float xCentro, float lunghezza, ConfigDettagli config, int lato)
        {
            var mesh = new DatiMesh();
            var spessorePalo = config.SpessorePaloPonteggi;
            var profondita = config.ProfonditaPonteggi;
            var quanti = Mathf.Max(1, Mathf.FloorToInt(lunghezza / config.PassoPaloPonteggi));
            var xPali = Ripartizione.Centri(lunghezza, quanti + 1);
            foreach (var x in xPali)
            {
                foreach (var z in new[] { spessorePalo * 0.5f, profondita - spessorePalo * 0.5f })
                    GeometriaDettagli.Scatola(mesh, xCentro + x - spessorePalo * 0.5f, xCentro + x + spessorePalo * 0.5f,
                        0f, config.AltezzaPonteggi, z - spessorePalo * 0.5f, z + spessorePalo * 0.5f,
                        fronte: true, retro: true, alto: true, basso: false, destra: true, sinistra: true);
            }
            for (var i = 1; i <= config.PontiPonteggi + 1; i++)
            {
                var y = config.AltezzaPonteggi * i / (config.PontiPonteggi + 1f);
                var spessore = config.LarghezzaTavolaPonteggi;
                GeometriaDettagli.Scatola(mesh, xCentro - lunghezza * 0.5f, xCentro + lunghezza * 0.5f,
                    y - spessore, y, 0f, profondita,
                    fronte: true, retro: false, alto: true, basso: true, destra: true, sinistra: true);
            }
            return new DettaglioMesh
            {
                Nome = lato < 0 ? "Ponteggio sinistro" : "Ponteggio destro", Ruolo = RuoloMateriale.Legno, Dettaglio = true, Dati = mesh,
            };
        }

        static DettaglioMesh Argano(ConfigDettagli config)
        {
            var mesh = new DatiMesh();
            var lato = config.LatoRuotaArgano;
            var altezza = config.AltezzaArgano;
            var meta = lato * 0.5f;
            foreach (var x in new[] { -lato * 0.35f, lato * 0.35f })
                GeometriaDettagli.Scatola(mesh, x - SpessoreArgano * 0.5f, x + SpessoreArgano * 0.5f, 0f, altezza,
                    0f, LatoArgano, fronte: true, retro: true, alto: true, basso: false, destra: true, sinistra: true);
            GeometriaDettagli.Scatola(mesh, -meta, meta, altezza - SpessoreArgano, altezza, 0f, LatoArgano,
                fronte: true, retro: true, alto: true, basso: true, destra: true, sinistra: true);
            var raggio = lato * 0.5f;
            var ruotaZ = LatoArgano + SpessoreArgano;
            var anello = PezziComuni.AnelloArco(0f, altezza * 0.72f, raggio * 0.72f, raggio * 0.28f, 8, ruotaZ, 0f, Mathf.PI * 2f);
            for (var t = 0; t + 2 < anello.Triangoli.Count; t += 3)
            {
                var a = anello.Triangoli[t];
                var b = anello.Triangoli[t + 1];
                var c = anello.Triangoli[t + 2];
                mesh.Triangolo(anello.Vertici[a], anello.Vertici[b], anello.Vertici[c],
                    anello.Normali[a], anello.Uv[a], anello.Uv[b], anello.Uv[c]);
            }
            foreach (var verso in new[] { -1f, 1f })
                GeometriaDettagli.Fronte(mesh, -0.04f, 0.04f, altezza * 0.72f - raggio * 0.72f, altezza * 0.72f + raggio * 0.72f,
                    verso < 0f ? ruotaZ - 0.01f : ruotaZ + 0.01f);
            return new DettaglioMesh { Nome = "Argano", Ruolo = RuoloMateriale.Legno, Dettaglio = true, Dati = mesh };
        }

        static DettaglioMesh Catasta(ConfigDettagli config, bool pietra, string tag)
        {
            var mesh = new DatiMesh();
            var l = config.LunghezzaCatasta;
            var larg = config.LarghezzaCatasta;
            var h = config.AltezzaCatasta;
            for (var strato = 0; strato < 2; strato++)
            {
                var k = 1f - strato * 0.18f;
                var y0 = h * 0.5f * strato;
                var y1 = h * 0.5f * (strato + 1);
                GeometriaDettagli.Scatola(mesh, -l * 0.5f * k, l * 0.5f * k, y0, y1, -larg * 0.5f * k, larg * 0.5f * k,
                    fronte: true, retro: true, alto: true, basso: false, destra: true, sinistra: true);
            }
            return new DettaglioMesh
            {
                Nome = (pietra ? "Catasta pietre " : "Catasta mattoni ") + tag,
                Ruolo = pietra ? RuoloMateriale.Pietra : RuoloMateriale.Mattone, Dettaglio = true, Dati = mesh,
            };
        }

        static DettaglioMesh Capra(ConfigDettagli config)
        {
            var mesh = new DatiMesh();
            var lung = config.LunghezzaCapra;
            var lar = config.LarghezzaCapra;
            var alto = config.AltezzaCapra;
            GeometriaDettagli.Scatola(mesh, -lar * 0.25f, lar * 0.25f, alto - 0.18f, alto, -lung * 0.5f, lung * 0.5f,
                fronte: true, retro: true, alto: true, basso: true, destra: true, sinistra: true);
            foreach (var z in new[] { -lung * 0.35f, lung * 0.35f })
            foreach (var x in new[] { -lar * 0.3f, lar * 0.3f })
                GeometriaDettagli.Scatola(mesh, x - 0.08f, x + 0.08f, 0f, alto - 0.18f, z - 0.08f, z + 0.08f,
                    fronte: true, retro: true, alto: false, basso: false, destra: true, sinistra: true);
            return new DettaglioMesh { Nome = "Capra di legno", Ruolo = RuoloMateriale.Legno, Dettaglio = true, Dati = mesh };
        }
    }
}
