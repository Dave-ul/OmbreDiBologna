using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Dettagli della seconda parte del prompt 9.3: mura, porte e torresotti, mulini e tintorie, torri e campanili,
    /// chiese, Palazzo Bentivoglio, rocca di Galliera, macerie del Guasto e stemmi inventati. Tutti i pezzi non hanno
    /// collider: cambiano solo il disegno. Le parti che si vedono da lontano stanno nella base (Dettaglio = false).
    /// </summary>
    public static class DettagliOpere
    {
        public static List<DettaglioMesh> MuraCortina(float lunghezza, float altezzaCammino, ConfigDettagli config, string nome = "Mura")
        {
            Validazione(config);
            if (lunghezza <= 0f) throw new ArgumentOutOfRangeException(nameof(lunghezza), lunghezza, "lunghezza non positiva");
            var pezzi = new List<DettaglioMesh>();
            var cordolo = new DettaglioMesh { Nome = nome + " cordolo", Ruolo = RuoloMateriale.Cornice, Dettaglio = false };
            ScatolaPiena(cordolo.Dati, -lunghezza * 0.5f, lunghezza * 0.5f, altezzaCammino - config.AltezzaCordoloMura, altezzaCammino,
                0f, config.SporgenzaCordoloMura);
            pezzi.Add(cordolo);
            var quante = Mathf.Max(1, Mathf.FloorToInt(lunghezza / config.PassoFeritoieMura));
            var centri = Ripartizione.Centri(lunghezza, quante);
            var feritoie = new DettaglioMesh { Nome = nome + " feritoie", Ruolo = RuoloMateriale.Atlante, Riquadro = AtlanteEdifici.Scuri, Dettaglio = false };
            foreach (var centro in centri)
                GeometriaDettagli.PannelloAtlante(feritoie.Dati, centro - config.LarghezzaFeritoiaMura * 0.5f,
                    centro + config.LarghezzaFeritoiaMura * 0.5f, altezzaCammino * 0.5f - config.AltezzaFeritoiaMura * 0.5f,
                    altezzaCammino * 0.5f + config.AltezzaFeritoiaMura * 0.5f, config.SporgenzaBucaPontaiaLuogo);
            pezzi.Add(feritoie);
            return pezzi;
        }

        /// <summary>Cassero (o torresotto): beccatelli sotto i merli, e sul fronte aperto lunetta, ghiera, grata e portone.</summary>
        public static List<DettaglioMesh> Cassero(float larghezza, float profondita, float altezza, float altezzaVarco, float lunghezzaVarco,
            bool aperta, ConfigDettagli config, string nome = "Cassero")
        {
            Validazione(config);
            var tutti = new List<DettaglioMesh>();
            foreach (var (faccia, origine, fuori, lato) in Facce(larghezza, profondita))
            {
                var locali = new List<DettaglioMesh>();
                locali.AddRange(PezziComuni.Beccatelli(lato, altezza - config.AltezzaBeccatello, config, $"{nome} beccatelli {faccia}"));
                if (aperta && faccia == "fronte")
                    locali.AddRange(Varco(lunghezzaVarco, altezzaVarco, config, nome));
                foreach (var pezzo in locali) tutti.Add(GeometriaDettagli.SuFaccia(pezzo, origine, fuori));
            }
            return tutti;
        }

        /// <summary>Dettagli del varco stradale nella facciata (X lungo il muro, Z verso fuori).</summary>
        static List<DettaglioMesh> Varco(float varco, float altezzaVarco, ConfigDettagli config, string nome)
        {
            var pezzi = new List<DettaglioMesh>();
            var raggio = varco * 0.5f;
            var imposta = Mathf.Max(0.1f, altezzaVarco - raggio);
            // Lunetta visiva: chiude i due angoli alti del buco rettangolare con la curva dell'arco.
            var lunetta = new DettaglioMesh { Nome = nome + " lunetta", Ruolo = RuoloMateriale.Mattone, Dettaglio = false };
            var segmenti = config.SegmentiArco;
            for (var i = 0; i < segmenti; i++)
            {
                var a0 = Mathf.PI * i / segmenti;
                var a1 = Mathf.PI * (i + 1) / segmenti;
                foreach (var verso in new[] { -1f, 1f })
                {
                    var p0 = new Vector3(verso * Mathf.Cos(a0) * raggio, imposta + Mathf.Sin(a0) * raggio, config.SporgenzaStemma);
                    var p1 = new Vector3(verso * Mathf.Cos(a1) * raggio, imposta + Mathf.Sin(a1) * raggio, config.SporgenzaStemma);
                    var angolo = new Vector3(verso * raggio, altezzaVarco, config.SporgenzaStemma);
                    lunetta.Dati.Triangolo(angolo, p0, p1, Vector3.forward,
                        new Vector2(angolo.x, angolo.y), new Vector2(p0.x, p0.y), new Vector2(p1.x, p1.y));
                }
            }
            pezzi.Add(lunetta);
            pezzi.Add(PezziComuni.GhieraArco(0f, imposta, varco, config, nome + " ghiera"));
            // Grata alzata: sbarre di ferro in alto nel varco.
            var grata = new DettaglioMesh { Nome = nome + " Grata di ferro", Ruolo = RuoloMateriale.Pietra, Dettaglio = true };
            var sbarre = Mathf.Max(2, Mathf.CeilToInt(varco / config.PassoSbarreGrata));
            var basso = Mathf.Max(imposta, altezzaVarco - config.AltezzaGrataAlzata);
            var spessore = config.SpessoreGrataVarco;
            for (var i = 0; i <= sbarre; i++)
            {
                var x = Mathf.Lerp(-raggio + spessore, raggio - spessore, i / (float)sbarre);
                ScatolaPiena(grata.Dati, x - spessore * 0.5f, x + spessore * 0.5f, basso, altezzaVarco - 0.05f,
                    -0.02f, config.SporgenzaGhiera);
            }
            ScatolaPiena(grata.Dati, -raggio, raggio, basso, basso + spessore, -0.02f, config.SporgenzaGhiera);
            pezzi.Add(grata);
            // Portone aperto contro i pilastri: due battenti di legno lungo i fianchi del varco.
            var portone = new DettaglioMesh { Nome = nome + " portone aperto", Ruolo = RuoloMateriale.Legno, Dettaglio = true };
            var spessoreBattente = config.SpessorePortoneAperto;
            var lunghezzaBattente = Mathf.Min(config.LarghezzaPortoneAperto, altezzaVarco * 0.85f);
            foreach (var verso in new[] { -1f, 1f })
            {
                var x0 = verso * raggio;
                var x1 = verso * (raggio + spessoreBattente);
                if (verso < 0f) (x0, x1) = (x1, x0);
                ScatolaPiena(portone.Dati, Mathf.Min(x0, x1), Mathf.Max(x0, x1), 0f, lunghezzaBattente, -config.LarghezzaPortoneAperto, 0f);
            }
            pezzi.Add(portone);
            return pezzi;
        }

        /// <summary>Torre gentilizia o campanile: bugnato di pietra in basso, monofore sfalsate, buche pontaie.</summary>
        public static List<DettaglioMesh> Torre(float lato, float altezza, bool campanile, bool conTetto, ConfigDettagli config, string nome = "Torre")
        {
            Validazione(config);
            if (lato <= 0f || altezza <= 0f) throw new ArgumentOutOfRangeException(nameof(lato), lato, "misure della torre non positive");
            var tutti = new List<DettaglioMesh>();
            var piano = Mathf.Max(1, Mathf.FloorToInt((altezza - config.AltezzaBasamentoTorre) / config.PassoMonoforaTorre));
            var facce = new[]
            {
                (Origine: new Vector3(0f, 0f, lato * 0.5f), Fuori: Vector3.forward),
                (Origine: new Vector3(lato * 0.5f, 0f, 0f), Fuori: Vector3.right),
                (Origine: new Vector3(-lato * 0.5f, 0f, 0f), Fuori: Vector3.left),
                (Origine: new Vector3(0f, 0f, -lato * 0.5f), Fuori: Vector3.back),
            };
            var indiceFaccia = 0;
            foreach (var (origine, fuori) in facce)
            {
                var locali = new List<DettaglioMesh>();
                var bugnato = new DettaglioMesh { Nome = nome + " bugnato", Ruolo = RuoloMateriale.Pietra, Dettaglio = false };
                ScatolaSenzaRetro(bugnato.Dati, -lato * 0.5f, lato * 0.5f, 0f, config.AltezzaBasamentoTorre, 0f, config.SporgenzaBugnatoTorre);
                locali.Add(bugnato);
                var sfalsamento = (indiceFaccia % 2 == 0 ? -1f : 1f) * lato * 0.16f;
                for (var i = 0; i < piano; i++)
                {
                    var y = config.QuotaPrimaMonoforaTorre + i * config.PassoMonoforaTorre;
                    if (y + config.AltezzaMonoforaTorre > altezza - (campanile ? config.QuotaCellaSottoCima : 1.5f)) break;
                    var x = sfalsamento * (i % 2 == 0 ? 1f : -1f);
                    locali.AddRange(PezziComuni.Monofora(x, y, config.LarghezzaMonoforaTorre, config.AltezzaMonoforaTorre, config, true,
                        $"{nome} monofora {indiceFaccia}-{i}"));
                }
                if (config.ProbabilitaBuchePontaie > 0f)
                    locali.Add(PezziComuni.BuchePontaie(-lato * 0.5f + 0.5f, lato * 0.5f - 0.5f, config.AltezzaBasamentoTorre + 0.6f,
                        altezza - 1.2f, config, $"{nome} buche {indiceFaccia}"));
                if (campanile && conTetto)
                {
                    var cella = new DettaglioMesh
                    {
                        Nome = $"{nome} apertura campanaria {indiceFaccia}", Ruolo = RuoloMateriale.Atlante,
                        Riquadro = AtlanteEdifici.FinestraArcoAcuto, Dettaglio = false,
                    };
                    var yCella = altezza - config.QuotaCellaSottoCima +
                                 (config.QuotaCellaSottoCima - config.AltezzaAperturaCella) * 0.5f;
                    GeometriaDettagli.PannelloAtlante(cella.Dati, -config.LarghezzaAperturaCella * 0.5f,
                        config.LarghezzaAperturaCella * 0.5f, yCella, yCella + config.AltezzaAperturaCella, config.RilievoPannello);
                    locali.Add(cella);
                }
                foreach (var pezzo in locali) tutti.Add(GeometriaDettagli.SuFaccia(pezzo, origine, fuori));
                indiceFaccia++;
            }
            if (campanile && conTetto) tutti.Add(TettoCampanile(lato, altezza, config, nome + " tettuccio"));
            return tutti;
        }

        static DettaglioMesh TettoCampanile(float lato, float altezza, ConfigDettagli config, string nome)
        {
            var pezzo = new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Coppi, Dettaglio = false };
            var meta = lato * 0.5f;
            var cima = new Vector3(0f, altezza + config.AltezzaTettoCampanile, 0f);
            var angoli = new[]
            {
                new Vector3(-meta, altezza, -meta), new Vector3(meta, altezza, -meta),
                new Vector3(meta, altezza, meta), new Vector3(-meta, altezza, meta),
            };
            for (var i = 0; i < 4; i++)
            {
                var a = angoli[i];
                var b = angoli[(i + 1) % 4];
                var normale = Vector3.Cross(b - a, cima - a).normalized;
                pezzo.Dati.Triangolo(a, b, cima, normale, new Vector2(a.x, a.z), new Vector2(b.x, b.z),
                    new Vector2((a.x + b.x) * 0.5f, altezza + config.AltezzaTettoCampanile));
            }
            return pezzo;
        }

        /// <summary>Chiesa: rosone, cornice del portale, monofore sui fianchi, lesene e archetti pensili.</summary>
        public static List<DettaglioMesh> Chiesa(float larghezza, float profondita, float altezza, bool conPortico, float larghezzaPortico,
            float altezzaPortico, float passoArchi, float latoPilastro, ConfigDettagli config, string nome = "Chiesa")
        {
            Validazione(config);
            if (larghezza <= 0f || profondita <= 0f || altezza <= 0f)
                throw new ArgumentOutOfRangeException(nameof(larghezza), larghezza, "misure della chiesa non positive");
            var tutti = new List<DettaglioMesh>();
            var fronte = new List<DettaglioMesh>();
            fronte.AddRange(PezziComuni.OcchioTondo(0f, altezza * config.QuotaRosone, config.RaggioRosone, false, config, nome + " rosone"));
            fronte.AddRange(CornicePortale(config, nome));
            foreach (var x in new[] { -larghezza * 0.34f, larghezza * 0.34f })
                fronte.Add(PezziComuni.Lesena(x, 0f, altezza - 0.6f, config, nome + " lesena"));
            fronte.AddRange(PezziComuni.Beccatelli(larghezza, altezza - config.AltezzaBeccatello, config, nome + " archetti pensili"));
            foreach (var pezzo in fronte) tutti.Add(GeometriaDettagli.SuFaccia(pezzo, new Vector3(0f, 0f, profondita * 0.5f), Vector3.forward));
            // Monofore sui due fianchi.
            var quante = Mathf.Max(1, Mathf.FloorToInt(profondita / config.PassoMonoforaChiesa));
            var centri = Ripartizione.Centri(profondita, quante);
            foreach (var (origine, fuori) in new[]
                     {
                         (new Vector3(larghezza * 0.5f, 0f, 0f), Vector3.right),
                         (new Vector3(-larghezza * 0.5f, 0f, 0f), Vector3.left),
                     })
            {
                var locali = new List<DettaglioMesh>();
                for (var i = 0; i < centri.Length; i++)
                    locali.AddRange(PezziComuni.Monofora(centri[i] - profondita * 0.5f, altezza * 0.45f, config.LarghezzaMonoforaChiesa,
                        config.AltezzaMonoforaChiesa, config, false, $"{nome} monofora {i}"));
                foreach (var pezzo in locali) tutti.Add(GeometriaDettagli.SuFaccia(pezzo, origine, fuori));
            }
            if (conPortico && larghezzaPortico > 0f && altezzaPortico > 0f && passoArchi > 0f)
                AggiungiArchiPortico(tutti, larghezza, profondita, altezzaPortico, passoArchi, latoPilastro, config, nome);
            return tutti;
        }

        static IEnumerable<DettaglioMesh> CornicePortale(ConfigDettagli config, string nome)
        {
            var pezzi = new List<DettaglioMesh>();
            var luce = config.LunghezzaPortale;
            var alto = config.AltezzaPortale;
            var cornice = new DettaglioMesh { Nome = nome + " cornice portale", Ruolo = RuoloMateriale.Pietra, Dettaglio = true };
            var a = config.LarghezzaCornicePortale;
            var z = config.SporgenzaCornicePortale;
            var meta = luce * 0.5f;
            ScatolaPiena(cornice.Dati, -meta - a, -meta, 0f, alto, 0f, z);
            ScatolaPiena(cornice.Dati, meta, meta + a, 0f, alto, 0f, z);
            ScatolaPiena(cornice.Dati, -meta - a, meta + a, alto, alto + a, 0f, z);
            pezzi.Add(cornice);
            return pezzi;
        }

        static void AggiungiArchiPortico(List<DettaglioMesh> tutti, float larghezza, float profondita, float altezzaPortico,
            float passoArchi, float latoPilastro, ConfigDettagli config, string nome)
        {
            var colonne = Mathf.Max(1, Mathf.RoundToInt(profondita / passoArchi));
            var passo = profondita / colonne;
            var luce = passo - latoPilastro;
            if (luce <= 0.1f) return;
            var imposta = altezzaPortico - luce * 0.5f - 0.05f;
            for (var i = 0; i < colonne; i++)
            {
                var z = -profondita * 0.5f + (i + 0.5f) * passo;
                var arco = PezziComuni.GhieraArco(0f, Mathf.Max(0.2f, imposta), luce, config, $"{nome} arco portico {i}");
                tutti.Add(GeometriaDettagli.SuFaccia(arco, new Vector3(-larghezza * 0.5f, 0f, z), Vector3.left));
            }
        }

        /// <summary>Palazzo Bentivoglio: bifore e cornice in cotto, zone scorticate del 1505 e puntelli di legno.</summary>
        public static List<DettaglioMesh> PalazzoBentivoglio(float larghezza, float profondita, float altezza, ConfigDettagli config,
            string nome = "Palazzo Bentivoglio")
        {
            Validazione(config);
            if (larghezza <= 0f || profondita <= 0f || altezza <= 0f)
                throw new ArgumentOutOfRangeException(nameof(larghezza), larghezza, "misure del palazzo non positive");
            var tutti = new List<DettaglioMesh>();
            foreach (var (faccia, origine, fuori, lato) in Facce(larghezza, profondita))
            {
                var locali = new List<DettaglioMesh>();
                var cornice = new DettaglioMesh { Nome = $"{nome} cornice in cotto {faccia}", Ruolo = RuoloMateriale.Cornice, Dettaglio = false };
                ScatolaSenzaRetro(cornice.Dati, -lato * 0.5f, lato * 0.5f, altezza - 0.35f, altezza, 0f, 0.16f);
                locali.Add(cornice);
                var piano = 1;
                for (var y = config.QuotaPrimoPianoPalazzo; y + config.AltezzaBiforaPalazzo <= altezza - 0.8f;
                     y += config.AltezzaPianoPalazzo, piano++)
                {
                    var centri = FinestreInFila.Centri(lato, config.PassoFinestrePalazzo, config.LarghezzaBiforaPalazzo, config.MarginePortaFinestra);
                    for (var i = 0; i < centri.Length; i++)
                        locali.AddRange(PezziComuni.Bifora(centri[i], y, config.LarghezzaBiforaPalazzo, config.AltezzaBiforaPalazzo, config,
                            $"{nome} bifora {faccia} {piano}-{i}"));
                }
                foreach (var pezzo in locali) tutti.Add(GeometriaDettagli.SuFaccia(pezzo, origine, fuori));
            }
            // Facciata rovinata dal 1505: tre zone di intonaco caduto, mattone a vista e puntelli di legno.
            var zFronte = profondita * 0.5f;
            var zone = new[] { (-larghezza * 0.3f, 8.5f), (larghezza * 0.05f, 12f), (larghezza * 0.32f, 7f) };
            for (var i = 0; i < zone.Length; i++)
            {
                var (x, y) = zone[i];
                var scrostato = new DettaglioMesh { Nome = $"{nome} intonaco scrostato {i}", Ruolo = RuoloMateriale.Mattone, Dettaglio = false };
                GeometriaDettagli.Fronte(scrostato.Dati, x - config.LarghezzaScrostito * 0.5f, x + config.LarghezzaScrostito * 0.5f,
                    y, y + config.AltezzaScrostito, zFronte + config.SporgenzaStemma);
                tutti.Add(scrostato);
            }
            foreach (var x in new[] { -larghezza * 0.22f, larghezza * 0.2f })
            {
                var puntelli = new DettaglioMesh { Nome = $"{nome} puntello {x:0}", Ruolo = RuoloMateriale.Legno, Dettaglio = true };
                var terra = new Vector3(x, 0f, zFronte + config.SporgenzaPuntello);
                var muro = new Vector3(x, config.AltezzaPuntello, zFronte + 0.05f);
                TraveTraDuePunti(puntelli.Dati, terra, muro, config.SpessorePuntello);
                TraveTraDuePunti(puntelli.Dati, new Vector3(x - 0.25f, 0f, zFronte + config.SporgenzaPuntello * 0.9f),
                    new Vector3(x - 0.25f, config.AltezzaPuntello * 0.55f, zFronte + 0.05f), config.SpessorePuntello * 0.8f);
                tutti.Add(puntelli);
            }
            return tutti;
        }

        /// <summary>Macerie del Guasto: travi spezzate, mattoni sparsi e un moncone di muro con la finestra vuota.</summary>
        public static List<DettaglioMesh> Guasto(ConfigDettagli config, string nome = "Guasto")
        {
            Validazione(config);
            var pezzi = new List<DettaglioMesh>();
            var meshTravi = new DatiMesh();
            for (var i = 0; i < 5; i++)
            {
                var a = new Vector3(-3f + i * 1.5f, config.SpessoreTraveSpezzata * 0.5f, -1.5f + (i % 3) * 1.4f);
                var verso = (i % 2 == 0 ? 1f : -1f) * (0.35f + i * 0.08f);
                var b = a + new Vector3(Mathf.Cos(verso) * config.LunghezzaTraveSpezzata * 0.7f,
                    config.SpessoreTraveSpezzata * (0.5f + (i % 3) * 0.25f), Mathf.Sin(verso) * config.LunghezzaTraveSpezzata * 0.5f);
                TraveTraDuePunti(meshTravi, a, b, config.SpessoreTraveSpezzata);
            }
            pezzi.Add(new DettaglioMesh { Nome = nome + " travi spezzate", Ruolo = RuoloMateriale.Legno, Dettaglio = false, Dati = meshTravi });
            var meshMattoni = new DatiMesh();
            var lato = config.LatoMattoneSpasso;
            for (var i = 0; i < 18; i++)
            {
                var x = -4f + (i * 0.47f) % 8f;
                var z = -2f + (i * 0.83f) % 4f;
                var y = lato * 0.5f + (i % 4) * lato * 0.2f;
                ScatolaPiena(meshMattoni, x - lato, x + lato, y - lato * 0.35f, y + lato * 0.35f, z - lato * 0.5f, z + lato * 0.5f);
            }
            pezzi.Add(new DettaglioMesh { Nome = nome + " mattoni sparsi", Ruolo = RuoloMateriale.Mattone, Dettaglio = false, Dati = meshMattoni });
            // Moncone di muro con la finestra vuota.
            var moncone = new DettaglioMesh { Nome = nome + " moncone con finestra vuota", Ruolo = RuoloMateriale.Mattone, Dettaglio = false };
            var w = config.LarghezzaMonconeGuasto;
            var h = config.AltezzaMonconeGuasto;
            var s = config.SpessoreMonconeGuasto;
            ScatolaPiena(moncone.Dati, -w * 0.5f, w * 0.5f, 0f, h, -s * 0.5f, s * 0.5f);
            var finestra = new DettaglioMesh { Nome = nome + " finestra vuota", Ruolo = RuoloMateriale.Atlante, Riquadro = AtlanteEdifici.Scuri, Dettaglio = false };
            GeometriaDettagli.PannelloAtlante(finestra.Dati, -0.55f, 0.55f, h * 0.35f, h * 0.8f, s * 0.5f + config.SporgenzaStemma);
            pezzi.Add(moncone);
            pezzi.Add(finestra);
            return pezzi;
        }

        /// <summary>Beccatelli e feritoie di una cortina della rocca (X lungo il muro, Z verso fuori).</summary>
        public static List<DettaglioMesh> RoccaCortina(float lunghezza, float altezza, ConfigDettagli config, string nome = "Rocca")
        {
            Validazione(config);
            var pezzi = new List<DettaglioMesh>();
            pezzi.AddRange(PezziComuni.Beccatelli(lunghezza, altezza - config.AltezzaBeccatello, config, nome + " beccatelli"));
            var quante = Mathf.Max(1, Mathf.FloorToInt(lunghezza / config.PassoFeritoieMura));
            var centri = Ripartizione.Centri(lunghezza, quante);
            var feritoie = new DettaglioMesh { Nome = nome + " feritoie", Ruolo = RuoloMateriale.Atlante, Riquadro = AtlanteEdifici.Scuri, Dettaglio = false };
            foreach (var centro in centri)
                GeometriaDettagli.PannelloAtlante(feritoie.Dati, centro - config.LarghezzaFeritoia * 0.5f, centro + config.LarghezzaFeritoia * 0.5f,
                    altezza * 0.45f, altezza * 0.45f + config.AltezzaFeritoia, config.SporgenzaBucaPontaiaLuogo);
            pezzi.Add(feritoie);
            return pezzi;
        }

        /// <summary>Ruota del mulino con cerchione, raggi e pale, nel piano XY (asse lungo Z).</summary>
        public static DettaglioMesh RuotaMulino(ConfigDettagli config, float raggio, float larghezza, string nome = "Ruota")
        {
            Validazione(config);
            if (raggio <= 0f || larghezza <= 0f) throw new ArgumentOutOfRangeException(nameof(raggio), raggio, "misure della ruota non positive");
            var mesh = new DatiMesh();
            var spessore = config.SpessoreCerchione;
            var segmenti = config.SegmentiOcchio;
            var z0 = -larghezza * 0.5f;
            var z1 = larghezza * 0.5f;
            for (var i = 0; i < segmenti; i++)
            {
                var a0 = Mathf.PI * 2f * i / segmenti;
                var a1 = Mathf.PI * 2f * (i + 1) / segmenti;
                var e0 = new Vector3(Mathf.Cos(a0) * raggio, Mathf.Sin(a0) * raggio, 0f);
                var e1 = new Vector3(Mathf.Cos(a1) * raggio, Mathf.Sin(a1) * raggio, 0f);
                var i0 = new Vector3(Mathf.Cos(a0) * (raggio - spessore), Mathf.Sin(a0) * (raggio - spessore), 0f);
                var i1 = new Vector3(Mathf.Cos(a1) * (raggio - spessore), Mathf.Sin(a1) * (raggio - spessore), 0f);
                var n = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), Mathf.Sin((a0 + a1) * 0.5f), 0f);
                // Faccia esterna del cerchione.
                mesh.Quadrilatero(new Vector3(e0.x, e0.y, z0), new Vector3(e1.x, e1.y, z0), new Vector3(e1.x, e1.y, z1), new Vector3(e0.x, e0.y, z1),
                    n, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
                foreach (var z in new[] { z0, z1 })
                {
                    var normale = z < 0f ? Vector3.back : Vector3.forward;
                    mesh.Quadrilatero(new Vector3(i0.x, i0.y, z), new Vector3(i1.x, i1.y, z), new Vector3(e1.x, e1.y, z), new Vector3(e0.x, e0.y, z),
                        normale, new Vector2(i0.x, i0.y), new Vector2(i1.x, i1.y), new Vector2(e1.x, e1.y), new Vector2(e0.x, e0.y));
                }
            }
            for (var i = 0; i < config.RaggiRuota; i++)
            {
                var a = Mathf.PI * 2f * i / config.RaggiRuota;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var t = new Vector3(-d.y, d.x, 0f) * (config.SpessoreAsse * 0.5f);
                var lungo = d * (raggio - spessore * 0.5f);
                var zA = -config.SpessoreAsse * 0.5f;
                var zB = zA + config.SpessoreAsse;
                for (var s = 0; s < 2; s++)
                {
                    var z = s == 0 ? zA : zB;
                    var normale = s == 0 ? Vector3.back : Vector3.forward;
                    var p0 = new Vector3(-t.x, -t.y, z);
                    var p1 = new Vector3(t.x, t.y, z);
                    var p2 = new Vector3(lungo.x + t.x, lungo.y + t.y, z);
                    var p3 = new Vector3(lungo.x - t.x, lungo.y - t.y, z);
                    mesh.Quadrilatero(p0, p1, p2, p3, normale, new Vector2(p0.x, p0.y), new Vector2(p1.x, p1.y),
                        new Vector2(p2.x, p2.y), new Vector2(p3.x, p3.y));
                }
            }
            for (var i = 0; i < config.PaleRuota; i++)
            {
                var a = Mathf.PI * 2f * i / config.PaleRuota;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var t = new Vector3(-d.y, d.x, 0f);
                var centro = d * (raggio - spessore * 0.5f);
                var est = t * (config.LarghezzaPala * 0.5f);
                var rad = d * (config.AltezzaPala * 0.5f);
                var a0 = centro - est - rad;
                var a1 = centro + est - rad;
                var a2 = centro + est + rad;
                var a3 = centro - est + rad;
                foreach (var z in new[] { z0, z1 })
                {
                    var normale = z < 0f ? Vector3.back : Vector3.forward;
                    mesh.Quadrilatero(new Vector3(a0.x, a0.y, z), new Vector3(a1.x, a1.y, z), new Vector3(a2.x, a2.y, z), new Vector3(a3.x, a3.y, z),
                        normale, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
                }
            }
            return new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Legno, Dettaglio = false, Dati = mesh };
        }

        /// <summary>Porta e due finestre di un mulino o di un casotto da tintori (faccia locale, base).</summary>
        public static List<DettaglioMesh> PortaFinestreOpera(ConfigDettagli config, string nome = "Opera")
        {
            Validazione(config);
            var pezzi = new List<DettaglioMesh>
            {
                Pannello($"{nome} porta", AtlanteEdifici.Portone, 1.4f, 2.4f, config),
                Pannello($"{nome} finestra 0", AtlanteEdifici.FinestraArcoRibassato, 0.8f, 1.2f, config, -1.8f, 1.4f),
                Pannello($"{nome} finestra 1", AtlanteEdifici.FinestraArcoRibassato, 0.8f, 1.2f, config, 1.8f, 1.4f),
            };
            return pezzi;
        }

        static DettaglioMesh Pannello(string nome, string riquadro, float larghezza, float altezza, ConfigDettagli config,
            float x = 0f, float y = 0f)
        {
            var pezzo = new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Atlante, Riquadro = riquadro, Dettaglio = false };
            GeometriaDettagli.PannelloAtlante(pezzo.Dati, x - larghezza * 0.5f, x + larghezza * 0.5f, y, y + altezza, config.RilievoPannello);
            return pezzo;
        }

        /// <summary>Stemma dipinto inventato: pannello con le UV del suo riquadro nella texture Stemmi (2x2).</summary>
        public static DettaglioMesh Stemma(int indice, float larghezza, float altezza, ConfigDettagli config, string nome = "Stemma")
        {
            Validazione(config);
            if (indice < 0 || indice > 3) throw new ArgumentOutOfRangeException(nameof(indice), indice, "indice dello stemma fuori da 0 a 3");
            var pezzo = new DettaglioMesh { Nome = nome, Ruolo = RuoloMateriale.Stemmi, Dettaglio = false };
            var col = indice % 2;
            var riga = indice / 2;
            var x0 = -larghezza * 0.5f;
            var x1 = larghezza * 0.5f;
            var y0 = 0f;
            var y1 = altezza;
            var z = config.SporgenzaStemma;
            var u0 = col * 0.5f;
            var u1 = u0 + 0.5f;
            var v0 = riga * 0.5f;
            var v1 = v0 + 0.5f;
            pezzo.Dati.Quadrilatero(new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.forward,
                new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
            return pezzo;
        }

        /// <summary>Porta un pezzo nello spazio della scena con posizione e rotazione date.</summary>
        public static DettaglioMesh Trasforma(DettaglioMesh pezzo, Vector3 posizione, Quaternion rotazione)
        {
            var mesh = new DatiMesh();
            var v = pezzo.Dati.Vertici;
            var n = pezzo.Dati.Normali;
            var uv = pezzo.Dati.Uv;
            var t = pezzo.Dati.Triangoli;
            for (var i = 0; i + 2 < t.Count; i += 3)
            {
                var a = t[i];
                var b = t[i + 1];
                var c = t[i + 2];
                mesh.Triangolo(posizione + rotazione * v[a], posizione + rotazione * v[b], posizione + rotazione * v[c],
                    rotazione * n[a], uv[a], uv[b], uv[c]);
            }
            return new DettaglioMesh
            {
                Nome = pezzo.Nome, Ruolo = pezzo.Ruolo, Riquadro = pezzo.Riquadro, SulTetto = pezzo.SulTetto,
                Dettaglio = pezzo.Dettaglio, SulCortile = pezzo.SulCortile, Dati = mesh,
            };
        }

        static (string Faccia, Vector3 Origine, Vector3 Fuori, float Lato)[] Facce(float larghezza, float profondita)
        {
            var meta = profondita * 0.5f;
            var mezza = larghezza * 0.5f;
            return new[]
            {
                ("fronte", new Vector3(0f, 0f, meta), Vector3.forward, larghezza),
                ("destra", new Vector3(mezza, 0f, 0f), Vector3.right, profondita),
                ("sinistra", new Vector3(-mezza, 0f, 0f), Vector3.left, profondita),
                ("retro", new Vector3(0f, 0f, -meta), Vector3.back, larghezza),
            };
        }

        /// <summary>Trave a sezione quadrata tra due punti, con le sei facce.</summary>
        public static void TraveTraDuePunti(DatiMesh mesh, Vector3 a, Vector3 b, float spessore)
        {
            var asse = (b - a).normalized;
            if (asse.sqrMagnitude < 1e-6f) return;
            var riferimento = Mathf.Abs(asse.y) > 0.95f ? Vector3.right : Vector3.up;
            var u = Vector3.Cross(asse, riferimento).normalized * (spessore * 0.5f);
            var v = Vector3.Cross(asse, u).normalized * (spessore * 0.5f);
            var a0 = a - u - v; var a1 = a + u - v; var a2 = a + u + v; var a3 = a - u + v;
            var b0 = b - u - v; var b1 = b + u - v; var b2 = b + u + v; var b3 = b - u + v;
            FaceQuad(mesh, a0, a1, b1, b0, -v);
            FaceQuad(mesh, a1, a2, b2, b1, u);
            FaceQuad(mesh, a2, a3, b3, b2, v);
            FaceQuad(mesh, a3, a0, b0, b3, -u);
            FaceQuad(mesh, a0, a1, a2, a3, -asse);
            FaceQuad(mesh, b0, b1, b2, b3, asse);
        }

        static void FaceQuad(DatiMesh mesh, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normale)
        {
            var n = normale.normalized;
            mesh.Quadrilatero(p0, p1, p2, p3, n, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
        }

        static void ScatolaPiena(DatiMesh mesh, float x0, float x1, float y0, float y1, float z0, float z1) =>
            GeometriaDettagli.Scatola(mesh, x0, x1, y0, y1, z0, z1);

        static void ScatolaSenzaRetro(DatiMesh mesh, float x0, float x1, float y0, float y1, float z0, float z1) =>
            GeometriaDettagli.Scatola(mesh, x0, x1, y0, y1, z0, z1, fronte: true, retro: false, alto: true, basso: false, destra: true, sinistra: true);

        static void Validazione(ConfigDettagli config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("ConfigDettagli non valida: " + string.Join("; ", errori));
        }
    }
}
