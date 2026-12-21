using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Pezzi comuni dei luoghi (prompt 9.3-C) nello spazio locale della facciata: X lungo il muro, Y in alto,
    /// Z verso la strada. I pannelli delle finestre stanno nella base (si vedono da lontano), cornici, croci,
    /// archetti e rilievi stanno nei dettagli.
    /// </summary>
    public static class PezziComuni
    {
        public static float[] PosizioniBeccatelli(float larghezza, ConfigDettagli config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (larghezza <= 0f) throw new ArgumentOutOfRangeException(nameof(larghezza), larghezza, "larghezza non positiva");
            var quanti = Mathf.Max(1, Mathf.FloorToInt(larghezza / config.PassoBeccatelli));
            return Ripartizione.Centri(larghezza, quanti);
        }

        public static List<DettaglioMesh> Beccatelli(float larghezza, float quota, ConfigDettagli config, string nome = "Beccatelli")
        {
            Validazione(config);
            var posizioni = PosizioniBeccatelli(larghezza, config);
            var mesh = new DatiMesh();
            var passo = posizioni.Length > 1 ? PosizioniDistanza(posizioni) : config.PassoBeccatelli;
            var largo = Mathf.Min(config.LarghezzaBeccatello, passo * 0.65f);
            var alto = config.AltezzaBeccatello;
            var sporgente = config.SporgenzaBeccatello;
            foreach (var x in posizioni)
            {
                Scatola(mesh, x - largo * 0.5f, x + largo * 0.5f, quota, quota + alto, 0f, sporgente, false);
            }
            // Archetti tondi tra un beccatello e l'altro, sotto la fila.
            for (var i = 0; i + 1 < posizioni.Length; i++)
            {
                var sinistra = posizioni[i] + largo * 0.5f;
                var destra = posizioni[i + 1] - largo * 0.5f;
                var luce = destra - sinistra;
                if (luce <= 0.05f) continue;
                var raggio = luce * 0.5f;
                var centroX = (sinistra + destra) * 0.5f;
                var centroY = quota - raggio;
                var z = sporgente * 0.65f;
                var segmenti = config.SegmentiArchetto;
                var spesso = Mathf.Min(config.SpessoreArchetto, raggio * 0.5f);
                var precedente = Arco(centroX, centroY, raggio, 0f, z);
                for (var s = 1; s <= segmenti; s++)
                {
                    var a = Mathf.PI * s / segmenti;
                    var punto = Arco(centroX, centroY, raggio, a, z);
                    var preEsterno = precedente;
                    var preInterno = Arco(centroX, centroY, raggio - spesso, Mathf.PI * (s - 1) / segmenti, z);
                    var est = punto;
                    var inte = Arco(centroX, centroY, raggio - spesso, a, z);
                    mesh.Quadrilatero(preInterno, preEsterno, est, inte, Vector3.forward,
                        new Vector2(preInterno.x, preInterno.y), new Vector2(preEsterno.x, preEsterno.y),
                        new Vector2(est.x, est.y), new Vector2(inte.x, inte.y));
                    precedente = punto;
                }
            }
            return new List<DettaglioMesh> { new() { Nome = nome, Ruolo = RuoloMateriale.Cornice, Dati = mesh, Dettaglio = true } };
        }

        static float PosizioniDistanza(float[] posizioni) => posizioni[1] - posizioni[0];

        static Vector3 Arco(float cx, float cy, float raggio, float angolo, float z) =>
            new(cx + Mathf.Cos(angolo) * raggio, cy + Mathf.Sin(angolo) * raggio, z);

        public static List<DettaglioMesh> FinestraCrociata(float x, float y0, float larghezza, float altezza, ConfigDettagli config,
            string nome = "Crociata")
        {
            Validazione(config);
            var pezzi = new List<DettaglioMesh>();
            var pannello = Pannello(x, y0, larghezza, altezza, AtlanteEdifici.Scuri, nome + " pannello", config);
            pezzi.Add(pannello);
            var cornice = Cornice(x, y0, larghezza, altezza, nome + " cornice", config);
            pezzi.Add(cornice);
            var croce = new DettaglioMesh { Nome = nome + " Croce", Ruolo = RuoloMateriale.Pietra, Dettaglio = true };
            var rilievo = config.SporgenzaCorniceFinestra;
            var spessore = config.SpessoreCroce;
            Scatola(croce.Dati, x - spessore * 0.5f, x + spessore * 0.5f, y0, y0 + altezza, 0f, rilievo, true);
            var centro = y0 + altezza * 0.48f;
            Scatola(croce.Dati, x - larghezza * 0.5f, x + larghezza * 0.5f, centro - spessore * 0.5f, centro + spessore * 0.5f, 0f, rilievo, true);
            pezzi.Add(croce);
            return pezzi;
        }

        public static List<DettaglioMesh> Bifora(float x, float y0, float larghezza, float altezza, ConfigDettagli config,
            string nome = "Bifora")
        {
            Validazione(config);
            return new List<DettaglioMesh>
            {
                Pannello(x, y0, larghezza, altezza, AtlanteEdifici.Bifora, nome + " pannello", config),
                Cornice(x, y0, larghezza, altezza, nome + " cornice", config),
            };
        }

        /// <summary>Finestra ad arco con cornice: il pannello sta nella base, la cornice nei dettagli.</summary>
        public static List<DettaglioMesh> FinestraAdArco(float x, float y0, float larghezza, float altezza, ConfigDettagli config,
            string nome = "Finestra")
        {
            Validazione(config);
            return new List<DettaglioMesh>
            {
                Pannello(x, y0, larghezza, altezza, AtlanteEdifici.FinestraArcoRibassato, nome + " pannello", config),
                Cornice(x, y0, larghezza, altezza, "Cornice " + nome, config),
            };
        }

        public static List<DettaglioMesh> Monofora(float x, float y0, float larghezza, float altezza, ConfigDettagli config,
            bool feritoia, string nome = "Monofora")
        {
            Validazione(config);
            var pezzi = new List<DettaglioMesh>
            {
                Pannello(x, y0, larghezza, altezza, feritoia ? AtlanteEdifici.FinestraArcoAcuto : AtlanteEdifici.FinestraArcoAcuto,
                    nome + " pannello", config),
            };
            if (!feritoia) pezzi.Add(Cornice(x, y0, larghezza, altezza, nome + " cornice", config));
            return pezzi;
        }

        static DettaglioMesh Pannello(float x, float y0, float larghezza, float altezza, string riquadro, string nome, ConfigDettagli config)
        {
            var mesh = new DatiMesh();
            GeometriaDettagli.PannelloAtlante(mesh, x - larghezza * 0.5f, x + larghezza * 0.5f, y0, y0 + altezza, config.RilievoPannello);
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Atlante, Riquadro = riquadro, Dettaglio = false, Dati = mesh };
        }

        static DettaglioMesh Cornice(float x, float y0, float larghezza, float altezza, string nome, ConfigDettagli config)
        {
            var mesh = new DatiMesh();
            var a = config.LarghezzaCorniceFinestra;
            var z = config.SporgenzaCorniceFinestra;
            var x0 = x - larghezza * 0.5f;
            var x1 = x + larghezza * 0.5f;
            var y1 = y0 + altezza;
            Scatola(mesh, x0 - a, x0, y0 - a, y1, 0f, z, true);
            Scatola(mesh, x1, x1 + a, y0 - a, y1, 0f, z, true);
            Scatola(mesh, x0, x1, y1, y1 + a, 0f, z, true);
            Scatola(mesh, x0, x1, y0 - a, y0, 0f, z, true);
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Cornice, Dettaglio = true, Dati = mesh };
        }

        public static DettaglioMesh GhieraArco(float x, float yImposta, float luce, ConfigDettagli config, string nome = "Ghiera")
        {
            Validazione(config);
            var mesh = AnelloArco(x, yImposta, luce * 0.5f, config.LarghezzaGhiera, config.SegmentiArco,
                config.SporgenzaGhiera, 0f, Mathf.PI);
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Cornice, Dettaglio = true, Dati = mesh };
        }

        public static DatiMesh AnelloArco(float cx, float cy, float raggioInterno, float spessore, int segmenti, float z, float da, float a)
        {
            var mesh = new DatiMesh();
            for (var i = 0; i < segmenti; i++)
            {
                var a0 = Mathf.Lerp(da, a, i / (float)segmenti);
                var a1 = Mathf.Lerp(da, a, (i + 1) / (float)segmenti);
                var p0i = new Vector3(cx + Mathf.Cos(a0) * raggioInterno, cy + Mathf.Sin(a0) * raggioInterno, z);
                var p0e = new Vector3(cx + Mathf.Cos(a0) * (raggioInterno + spessore), cy + Mathf.Sin(a0) * (raggioInterno + spessore), z);
                var p1i = new Vector3(cx + Mathf.Cos(a1) * raggioInterno, cy + Mathf.Sin(a1) * raggioInterno, z);
                var p1e = new Vector3(cx + Mathf.Cos(a1) * (raggioInterno + spessore), cy + Mathf.Sin(a1) * (raggioInterno + spessore), z);
                mesh.Quadrilatero(p0i, p1i, p1e, p0e, Vector3.forward,
                    new Vector2(p0i.x, p0i.y), new Vector2(p1i.x, p1i.y), new Vector2(p1e.x, p1e.y), new Vector2(p0e.x, p0e.y));
            }
            return mesh;
        }

        public static DettaglioMesh ArcoPortico(float x, float imposta, float luce, float spessore, ConfigDettagli config, string nome)
        {
            Validazione(config);
            var mesh = AnelloArco(x, imposta, luce * 0.5f, spessore, config.SegmentiArco, config.SporgenzaArcoPodesta, 0f, Mathf.PI);
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Cornice, Dettaglio = false, Dati = mesh };
        }

        public static DettaglioMesh ArcoCieco(float x, float y0, float larghezza, float altezza, ConfigDettagli config,
            string nome = "Arco cieco")
        {
            Validazione(config);
            var mesh = new DatiMesh();
            var raggio = larghezza * 0.5f;
            var imposta = y0 + Mathf.Max(0f, altezza - raggio);
            var z = config.SporgenzaGhiera;
            // Pannello cieco dentro l'arco e anello attorno.
            var segmenti = config.SegmentiArco;
            var basso = Mathf.Min(imposta, y0 + altezza);
            for (var i = 0; i < segmenti; i++)
            {
                var a0 = Mathf.PI * i / segmenti;
                var a1 = Mathf.PI * (i + 1) / segmenti;
                var p0 = new Vector3(x + Mathf.Cos(a0) * raggio, basso + Mathf.Sin(a0) * raggio, config.RilievoPannello);
                var p1 = new Vector3(x + Mathf.Cos(a1) * raggio, basso + Mathf.Sin(a1) * raggio, config.RilievoPannello);
                var c = new Vector3(x, basso, config.RilievoPannello);
                mesh.Triangolo(c, p0, p1, Vector3.forward, new Vector2(c.x, c.y), new Vector2(p0.x, p0.y), new Vector2(p1.x, p1.y));
            }
            GeometriaDettagli.Fronte(mesh, x - raggio, x + raggio, y0, basso, config.RilievoPannello);
            var anello = AnelloArco(x, basso, raggio, config.LarghezzaGhiera, segmenti, z, 0f, Mathf.PI);
            Unisci(mesh, anello);
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Cornice, Dettaglio = true, Dati = mesh };
        }

        static void Unisci(DatiMesh destinazione, DatiMesh aggiunta)
        {
            var tri = aggiunta.Triangoli;
            for (var t = 0; t + 2 < tri.Count; t += 3)
            {
                var a = tri[t];
                var b = tri[t + 1];
                var c = tri[t + 2];
                destinazione.Triangolo(aggiunta.Vertici[a], aggiunta.Vertici[b], aggiunta.Vertici[c], aggiunta.Normali[a],
                    aggiunta.Uv[a], aggiunta.Uv[b], aggiunta.Uv[c]);
            }
        }

        public static DettaglioMesh Lesena(float x, float y0, float y1, ConfigDettagli config, string nome = "Lesena")
        {
            Validazione(config);
            if (y1 <= y0) throw new ArgumentException("La lesena deve salire.", nameof(y1));
            var mesh = new DatiMesh();
            var meta = config.LarghezzaLesena * 0.5f;
            Scatola(mesh, x - meta, x + meta, y0, y1, 0f, config.SporgenzaLesena, false);
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Cornice, Dettaglio = true, Dati = mesh };
        }

        public static List<Vector2> GrigliaBuche(float x0, float x1, float y0, float y1, ConfigDettagli config)
        {
            Validazione(config);
            if (x1 <= x0 || y1 <= y0) return new List<Vector2>();
            var colonne = Mathf.Max(1, Mathf.FloorToInt((x1 - x0) / config.PassoBuchePontaieLuogo));
            var righe = Mathf.Max(1, Mathf.FloorToInt((y1 - y0) / config.PassoRigheBuche));
            var cx = Ripartizione.Centri(x1 - x0, colonne);
            var cy = Ripartizione.Centri(y1 - y0, righe);
            var punti = new List<Vector2>();
            foreach (var y in cy)
            foreach (var x in cx)
                punti.Add(new Vector2(x0 + (x1 - x0) * 0.5f + x, y0 + (y1 - y0) * 0.5f + y));
            return punti;
        }

        public static DettaglioMesh BuchePontaie(float x0, float x1, float y0, float y1, ConfigDettagli config,
            string nome = "Buche pontaie")
        {
            var mesh = new DatiMesh();
            var meta = config.LatoBucaPontaiaLuogo * 0.5f;
            foreach (var p in GrigliaBuche(x0, x1, y0, y1, config))
                GeometriaDettagli.Fronte(mesh, p.x - meta, p.x + meta, p.y - meta, p.y + meta, config.SporgenzaBucaPontaiaLuogo);
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Legno, Dettaglio = true, Dati = mesh };
        }

        public static List<Vector3> PosizioniDenti(float x0, float x1, float y0, float y1, ConfigDettagli config)
        {
            Validazione(config);
            var punti = new List<Vector3>();
            if (x1 <= x0 || y1 <= y0) return punti;
            var meta = config.LarghezzaDenteAttesa * 0.5f;
            var alto = config.AltezzaDenteAttesa * 0.5f;
            var prima = y0 + alto;
            var ultima = y1 - alto;
            if (ultima < prima) return punti;
            var righe = Mathf.Max(1, Mathf.RoundToInt((ultima - prima) / config.PassoFileDenti) + 1);
            var quanti = Mathf.Max(1, Mathf.FloorToInt((x1 - x0) / config.PassoDentiAttesa));
            var passo = (x1 - x0) / quanti;
            for (var r = 0; r < righe; r++)
            {
                var y = righe == 1 ? (y0 + y1) * 0.5f : Mathf.Lerp(prima, ultima, r / (float)(righe - 1));
                var scarto = r % 2 == 0 ? 0f : passo * 0.5f;
                var x = x0 + scarto + passo * 0.5f;
                while (x + meta <= x1 + 1e-3f)
                {
                    if (x - meta >= x0 - 1e-3f) punti.Add(new Vector3(x, y, 0f));
                    x += passo;
                }
            }
            return punti;
        }

        public static DettaglioMesh DentiAttesa(float x0, float x1, float y0, float y1, ConfigDettagli config,
            string nome = "Denti d'attesa")
        {
            var mesh = new DatiMesh();
            var meta = config.LarghezzaDenteAttesa * 0.5f;
            var alto = config.AltezzaDenteAttesa * 0.5f;
            foreach (var p in PosizioniDenti(x0, x1, y0, y1, config))
            {
                GeometriaDettagli.Fronte(mesh, p.x - meta, p.x + meta, p.y - alto, p.y + alto, config.SporgenzaDenteAttesa);
                GeometriaDettagli.Alto(mesh, p.x - meta, p.x + meta, 0f, config.SporgenzaDenteAttesa, p.y + alto);
            }
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Mattone, Dettaglio = true, Dati = mesh };
        }

        public static List<DettaglioMesh> OcchioTondo(float x, float y, float raggio, bool chiuso, ConfigDettagli config,
            string nome = "Occhio tondo")
        {
            Validazione(config);
            var segmenti = config.SegmentiOcchio;
            var anello = new DatiMesh();
            var disco = new DatiMesh();
            var interno = Mathf.Max(0.05f, raggio - config.LarghezzaAnelloOcchio);
            for (var i = 0; i < segmenti; i++)
            {
                var a0 = Mathf.PI * 2f * i / segmenti;
                var a1 = Mathf.PI * 2f * (i + 1) / segmenti;
                var e0 = new Vector3(x + Mathf.Cos(a0) * raggio, y + Mathf.Sin(a0) * raggio, config.SporgenzaOcchio);
                var e1 = new Vector3(x + Mathf.Cos(a1) * raggio, y + Mathf.Sin(a1) * raggio, config.SporgenzaOcchio);
                var i0 = new Vector3(x + Mathf.Cos(a0) * interno, y + Mathf.Sin(a0) * interno, config.SporgenzaOcchio);
                var i1 = new Vector3(x + Mathf.Cos(a1) * interno, y + Mathf.Sin(a1) * interno, config.SporgenzaOcchio);
                anello.Quadrilatero(i0, i1, e1, e0, Vector3.forward,
                    new Vector2(i0.x, i0.y), new Vector2(i1.x, i1.y), new Vector2(e1.x, e1.y), new Vector2(e0.x, e0.y));
                var c = new Vector3(x, y, config.RilievoPannello);
                var d0 = new Vector3(x + Mathf.Cos(a0) * interno, y + Mathf.Sin(a0) * interno, config.RilievoPannello);
                var d1 = new Vector3(x + Mathf.Cos(a1) * interno, y + Mathf.Sin(a1) * interno, config.RilievoPannello);
                disco.Triangolo(c, d0, d1, Vector3.forward, new Vector2(c.x, c.y), new Vector2(d0.x, d0.y), new Vector2(d1.x, d1.y));
            }
            return new List<DettaglioMesh>
            {
                new() { Nome = nome + " anello", Ruolo = RuoloMateriale.Cornice, Dettaglio = true, Dati = anello },
                new()
                {
                    Nome = nome + " disco", Ruolo = chiuso ? RuoloMateriale.Mattone : RuoloMateriale.Atlante,
                    Riquadro = chiuso ? string.Empty : AtlanteEdifici.Scuri, Dettaglio = true, Dati = disco,
                },
            };
        }

        /// <summary>Scatola con le facce richieste; <paramref name="tutteLeVicinanze"/> chiede anche il fondo e i fianchi.</summary>
        static void Scatola(DatiMesh mesh, float x0, float x1, float y0, float y1, float z0, float z1, bool tutteLeVicinanze) =>
            GeometriaDettagli.Scatola(mesh, x0, x1, y0, y1, z0, z1,
                fronte: true, retro: false, alto: true, basso: tutteLeVicinanze, destra: true, sinistra: true);

        static void Validazione(ConfigDettagli config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("ConfigDettagli non valida: " + string.Join("; ", errori));
        }
    }
}
