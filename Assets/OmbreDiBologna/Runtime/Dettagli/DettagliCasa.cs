using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I pezzi di dettaglio di una casa a schiera, già nello spazio locale della casa: finestre, davanzali,
    /// archivolti, porta o bottega con insegna, sporto, buche pontaie, gronda, soffitto del portico e, sul tetto,
    /// comignolo, abbaino e coppi rialzati. Geometria povera: solo le facce che si vedono.
    /// </summary>
    public static class DettagliCasa
    {
        public static List<DettaglioMesh> Crea(Casa casa, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            if (casa == null) throw new ArgumentException("Manca la casa.");
            if (stile == null) throw new ArgumentException("Manca lo stile della casa.");
            if (citta == null) throw new ArgumentException("Manca la configurazione della città.");
            if (config == null) throw new ArgumentException("Manca la configurazione dei dettagli.");
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("ConfigDettagli non valida: " + string.Join("; ", errori));
            var pezzi = new List<DettaglioMesh>();
            AggiungiFacciata(pezzi, casa.Larghezza, casa.Piani, casa.AltezzaFacciata, casa.Portico, stile, citta, config);
            if (casa.HaComignolo) AggiungiComignolo(pezzi, casa, stile, citta, config);
            if (stile.Abbaino && !casa.HaAltana && !casa.HaComignolo) AggiungiAbbaino(pezzi, casa, stile, citta, config);
            if (stile.CoppiRialzati) AggiungiCoppiRialzati(pezzi, casa, stile, citta, config);
            AggiungiCortile(pezzi, casa, stile, citta, config);
            return pezzi;
        }

        /// <summary>La facciata in un sistema locale: centro a terra sul muro, X lungo la facciata, Z verso la strada.</summary>
        internal static void AggiungiFacciata(List<DettaglioMesh> pezzi, float larghezza, int piani, float altezzaFacciata, bool portico,
            StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            var zTerra = portico ? -citta.ProfonditaPortico : 0f;
            AggiungiPorta(pezzi, larghezza, stile, citta, config, zTerra);
            if (!portico) AggiungiFinestrePianoTerra(pezzi, larghezza, stile, citta, config);
            for (var piano = 1; piano < piani; piano++) AggiungiPiano(pezzi, larghezza, piano, piani, stile, citta, config);
            if (!portico && stile.Sporto) AggiungiSporto(pezzi, larghezza, citta, config);
            if (stile.BuchePontaie && stile.Muro == TipoMuro.MattoneAVista) AggiungiBuche(pezzi, larghezza, piani, stile, citta, config);
            AggiungiGronda(pezzi, larghezza, altezzaFacciata, stile, citta, config);
            if (portico) AggiungiSoffitto(pezzi, larghezza, stile, citta, config);
        }

        static float AltezzaFinestraPiano(ConfigCitta citta, ConfigDettagli config, int piano, int piani) =>
            ApertureCasa.AltezzaFinestraPiano(citta, config, piano, piani);

        static void AggiungiPorta(List<DettaglioMesh> pezzi, float larghezza, StileCasa stile, ConfigCitta citta, ConfigDettagli config, float zTerra)
        {
            var larghezzaPorta = ApertureCasa.LarghezzaPorta(larghezza, citta);
            var riquadro = stile.Porta == TipoPortaCasa.Bottega ? AtlanteEdifici.PortaBottega : AtlanteEdifici.Portone;
            var porta = new DettaglioMesh { Nome = "Porta", Ruolo = RuoloMateriale.Atlante, Riquadro = riquadro, Dettaglio = false };
            GeometriaDettagli.PannelloAtlante(porta.Dati, -larghezzaPorta * 0.5f, larghezzaPorta * 0.5f, 0f, citta.AltezzaPorta,
                zTerra + config.RilievoPannello);
            pezzi.Add(porta);
            if (stile.Porta != TipoPortaCasa.Bottega) return;
            AggiungiBanco(pezzi, larghezzaPorta, stile, config, zTerra);
            if (stile.HaInsegna) AggiungiInsegna(pezzi, citta, config, zTerra);
        }

        static void AggiungiBanco(List<DettaglioMesh> pezzi, float larghezzaPorta, StileCasa stile, ConfigDettagli config, float zTerra)
        {
            var larghezza = ApertureCasa.LarghezzaBanco(larghezzaPorta, config);
            var banco = new DettaglioMesh { Nome = "Banco", Ruolo = stile.BancoInMuratura ? RuoloMateriale.Mattone : RuoloMateriale.Legno };
            var z0 = zTerra;
            var z1 = z0 + config.ProfonditaBanco;
            GeometriaDettagli.Scatola(banco.Dati, -larghezza * 0.5f, larghezza * 0.5f, 0f, config.AltezzaBanco, z0, z1,
                fronte: true, retro: false, alto: true, basso: false, destra: true, sinistra: true);
            pezzi.Add(banco);
        }

        static void AggiungiInsegna(List<DettaglioMesh> pezzi, ConfigCitta citta, ConfigDettagli config, float zTerra)
        {
            var insegna = new DettaglioMesh { Nome = "Insegna", Ruolo = RuoloMateriale.Legno };
            var y0 = config.AltezzaInsegnaMinima;
            var y1 = y0 + config.AltezzaInsegna;
            var z0 = zTerra + config.RilievoPannello;
            var z1 = zTerra + config.SporgenzaInsegna;
            var spessore = config.SpessoreInsegna * 0.5f;
            GeometriaDettagli.Fianco(insegna.Dati, z0 + 0.05f, z1, y0, y1, spessore, true);
            GeometriaDettagli.Fianco(insegna.Dati, z0 + 0.05f, z1, y0, y1, -spessore, false);
            GeometriaDettagli.Trave(insegna.Dati, -spessore, spessore, y1, y1 + 0.05f, zTerra, z1);
            pezzi.Add(insegna);
        }

        static void AggiungiFinestrePianoTerra(List<DettaglioMesh> pezzi, float larghezza, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            if (stile.Finestre.Length == 0 || string.IsNullOrEmpty(stile.Finestre[0])) return;
            var larghezzaPorta = ApertureCasa.LarghezzaPorta(larghezza, citta);
            var centri = ApertureCasa.CentriFinestre(larghezza, citta);
            var piano = 0;
            foreach (var x in centri)
            {
                if (!ApertureCasa.FinestraPianoTerraAmmessa(x, larghezzaPorta, citta, config)) continue;
                AggiungiFinestra(pezzi, x, piano, stile.Finestre[0], 0f + citta.AltezzaDavanzale, citta.AltezzaFinestra, false, citta, config);
            }
        }

        static void AggiungiPiano(List<DettaglioMesh> pezzi, float larghezza, int piano, int piani, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            if (stile.Finestre.Length <= piano || string.IsNullOrEmpty(stile.Finestre[piano])) return;
            var pavimento = citta.AltezzaPortico + (piano - 1) * citta.AltezzaPiano;
            var davanzale = pavimento + citta.AltezzaDavanzale;
            var altezza = AltezzaFinestraPiano(citta, config, piano, piani);
            var nobile = piano == 1;
            var centri = ApertureCasa.CentriFinestre(larghezza, citta);
            foreach (var x in centri)
                AggiungiFinestra(pezzi, x, piano, stile.Finestre[piano], davanzale, altezza, nobile, citta, config);
        }

        static void AggiungiFinestra(List<DettaglioMesh> pezzi, float x, int piano, string riquadro, float davanzale, float altezza,
            bool nobile, ConfigCitta citta, ConfigDettagli config)
        {
            var mezzo = citta.LarghezzaFinestra * 0.5f;
            var top = davanzale + altezza;
            var z = config.RilievoPannello;
            var finestra = new DettaglioMesh { Nome = $"Finestra {piano}-{pezzi.Count}", Ruolo = RuoloMateriale.Atlante, Riquadro = riquadro, Dettaglio = false };
            GeometriaDettagli.PannelloAtlante(finestra.Dati, x - mezzo, x + mezzo, davanzale, top, z);
            pezzi.Add(finestra);
            // Il davanzale e l'architrave sono le cornici degli appigli della casa: qui non si ripetono.
            // L'archivolto appoggia direttamente sul bordo alto della finestra: niente cornice orizzontale staccata.
            if (nobile && riquadro != AtlanteEdifici.Inferriata) AggiungiArchivolto(pezzi, x, piano, top, citta, config);
            if (riquadro == AtlanteEdifici.Scuri) AggiungiScuri(pezzi, x, piano, davanzale, top, citta, config);
        }

        static void AggiungiArchivolto(List<DettaglioMesh> pezzi, float x, int piano, float top, ConfigCitta citta, ConfigDettagli config)
        {
            var archivolt = new DettaglioMesh { Nome = $"Archivolto {piano}-{pezzi.Count}", Ruolo = RuoloMateriale.Cornice };
            var mezzo = citta.LarghezzaFinestra * 0.5f;
            var segmenti = config.SegmentiArchivolto;
            var z = config.SporgenzaArchivolto;
            var precedente = new Vector2(x - mezzo, top);
            for (var i = 1; i <= segmenti; i++)
            {
                var t = i / (float)segmenti;
                var px = x - mezzo + 2f * mezzo * t;
                var py = top + config.AltezzaArchivolto * Mathf.Sin(Mathf.PI * t);
                var punto = new Vector2(px, py);
                QuadStriscia(archivolt.Dati, precedente, punto, config.LarghezzaArchivolto, z);
                precedente = punto;
            }
            pezzi.Add(archivolt);
        }

        static void QuadStriscia(DatiMesh mesh, Vector2 a, Vector2 b, float spessore, float z)
        {
            var a1 = a + Vector2.up * spessore;
            var b1 = b + Vector2.up * spessore;
            mesh.Quadrilatero(
                new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z), new Vector3(b1.x, b1.y, z), new Vector3(a1.x, a1.y, z), Vector3.forward,
                a, b, b1, a1);
        }

        static void AggiungiScuri(List<DettaglioMesh> pezzi, float x, int piano, float davanzale, float top, ConfigCitta citta, ConfigDettagli config)
        {
            var scuri = new DettaglioMesh { Nome = $"Scuri {piano}-{pezzi.Count}", Ruolo = RuoloMateriale.Legno };
            var z = config.RilievoPannello + config.SpessoreScuro;
            var mezzo = citta.LarghezzaFinestra * 0.5f;
            GeometriaDettagli.Fronte(scuri.Dati, x - mezzo - config.LarghezzaScuro, x - mezzo, davanzale, top, z);
            GeometriaDettagli.Fronte(scuri.Dati, x + mezzo, x + mezzo + config.LarghezzaScuro, davanzale, top, z);
            pezzi.Add(scuri);
        }

        static void AggiungiSporto(List<DettaglioMesh> pezzi, float larghezza, ConfigCitta citta, ConfigDettagli config)
        {
            // Le mensole stanno sotto il primo marcapiano (quota del pavimento del piano nobile): sopra il muro non
            // sporge, quindi non escono oltre la cornice del marcapiano.
            var sporgenza = Mathf.Min(config.SporgenzaSporto, citta.SporgenzaCornice + config.SporgenzaSportoMassima);
            var pavimento = citta.AltezzaPortico;
            var numero = Mathf.Max(2, Mathf.RoundToInt(larghezza / config.PassoMensole));
            var passo = larghezza / numero;
            for (var i = 0; i < numero; i++)
            {
                var centro = -larghezza * 0.5f + passo * (i + 0.5f);
                var mensola = new DettaglioMesh { Nome = $"Mensola sporto {i}", Ruolo = RuoloMateriale.Legno };
                GeometriaDettagli.Trave(mensola.Dati, centro - config.LarghezzaMensola * 0.5f, centro + config.LarghezzaMensola * 0.5f,
                    pavimento - config.AltezzaMensola, pavimento, 0f, sporgenza);
                pezzi.Add(mensola);
            }
            var fascia = new DettaglioMesh { Nome = "Fascia sporto", Ruolo = RuoloMateriale.Legno };
            var y1 = pavimento;
            var y0 = pavimento - config.AltezzaFasciaTravetti;
            GeometriaDettagli.Fronte(fascia.Dati, -larghezza * 0.5f + citta.SpazioTraCornici * 0.5f, larghezza * 0.5f - citta.SpazioTraCornici * 0.5f,
                y0, y1, sporgenza);
            GeometriaDettagli.Basso(fascia.Dati, -larghezza * 0.5f + citta.SpazioTraCornici * 0.5f, larghezza * 0.5f - citta.SpazioTraCornici * 0.5f,
                0f, sporgenza, y0);
            pezzi.Add(fascia);
        }

        static void AggiungiBuche(List<DettaglioMesh> pezzi, float larghezza, int piani, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            var quanti = Mathf.Max(1, Mathf.FloorToInt(larghezza / config.PassoBuche));
            var passo = larghezza / quanti;
            var centriFinestre = ApertureCasa.CentriFinestre(larghezza, citta);
            var mezzo = config.LatoBucaPontana * 0.5f;
            for (var piano = 1; piano < piani; piano++)
            {
                if (stile.Finestre.Length <= piano || string.IsNullOrEmpty(stile.Finestre[piano])) continue;
                var pavimento = citta.AltezzaPortico + (piano - 1) * citta.AltezzaPiano;
                var y = pavimento + config.LatoBucaPontana * 0.6f;
                for (var i = 0; i < quanti; i++)
                {
                    var x = -larghezza * 0.5f + passo * (i + 0.5f);
                    var coperta = false;
                    foreach (var cx in centriFinestre)
                        if (Mathf.Abs(x - cx) < citta.LarghezzaFinestra * 0.5f + mezzo + 0.1f) { coperta = true; break; }
                    if (coperta) continue;
                    var buca = new DettaglioMesh { Nome = $"Buca pontana {piano}-{i}", Ruolo = RuoloMateriale.Legno };
                    GeometriaDettagli.Fronte(buca.Dati, x - mezzo, x + mezzo, y, y + config.LatoBucaPontana, config.SporgenzaBucaPontana);
                    pezzi.Add(buca);
                }
            }
        }

        static void AggiungiGronda(List<DettaglioMesh> pezzi, float larghezza, float altezzaFacciata, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            var larghezzaGronda = Mathf.Max(0.5f, larghezza - citta.SpazioTraCornici);
            var x0 = -larghezzaGronda * 0.5f;
            var x1 = larghezzaGronda * 0.5f;
            var y1 = altezzaFacciata;
            var y0 = y1 - config.AltezzaGronda;
            var z1 = config.SporgenzaGronda;
            var dentelli = stile.Gronda == TipoGronda.Dentelli;
            var gronda = new DettaglioMesh { Nome = "Gronda", Ruolo = dentelli ? RuoloMateriale.Cornice : RuoloMateriale.Legno };
            GeometriaDettagli.Fronte(gronda.Dati, x0, x1, y0, y1, z1);
            GeometriaDettagli.Basso(gronda.Dati, x0, x1, 0f, z1, y0);
            if (dentelli)
            {
                var quanti = Mathf.Max(1, Mathf.FloorToInt(larghezzaGronda / config.PassoDentelli));
                var passo = larghezzaGronda / quanti;
                for (var i = 0; i < quanti; i++)
                {
                    var cx = x0 + passo * (i + 0.5f);
                    GeometriaDettagli.Fronte(gronda.Dati, cx - config.LarghezzaDente * 0.5f, cx + config.LarghezzaDente * 0.5f,
                        y0 - config.LarghezzaDente, y0, z1);
                }
            }
            else
            {
                var quanti = Mathf.Max(1, Mathf.FloorToInt(larghezzaGronda / config.PassoTravettiGronda));
                var passo = larghezzaGronda / quanti;
                for (var i = 0; i < quanti; i++)
                {
                    var cx = x0 + passo * (i + 0.5f);
                    GeometriaDettagli.Trave(gronda.Dati, cx - config.SpessoreTravetto * 0.5f, cx + config.SpessoreTravetto * 0.5f,
                        y0 - config.SpessoreTravetto, y0, 0f, z1);
                }
            }
            pezzi.Add(gronda);
        }

        static void AggiungiSoffitto(List<DettaglioMesh> pezzi, float larghezza, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            if (stile.Soffitto == TipoSoffitto.Volte)
            {
                var volta = new DettaglioMesh { Nome = "Volta", Ruolo = RuoloMateriale.Mattone };
                var alto = citta.AltezzaPortico - config.QuotaChiaveVolta;
                var basso = citta.AltezzaPortico - config.AltezzaVolta;
                var mezzo = larghezza * 0.5f;
                var dietro = -citta.ProfonditaPortico;
                var a = new Vector3(-mezzo, basso, 0f);
                var b = new Vector3(mezzo, basso, 0f);
                var c = new Vector3(mezzo, basso, dietro);
                var d = new Vector3(-mezzo, basso, dietro);
                var ab = new Vector3(0f, alto, 0f);
                var bc = new Vector3(mezzo, alto, dietro * 0.5f);
                var cd = new Vector3(0f, alto, dietro);
                var da = new Vector3(-mezzo, alto, dietro * 0.5f);
                var centro = new Vector3(0f, alto, dietro * 0.5f);
                // Otto spicchi: ogni lato del rettangolo ha due triangoli verso la chiave (la faccia guarda in giù).
                foreach (var (p, q) in new[] { (a, ab), (ab, b), (b, bc), (bc, c), (c, cd), (cd, d), (d, da), (da, a) })
                    AggiungiTriangolo(volta.Dati, p, q, centro);
                pezzi.Add(volta);
                return;
            }
            var numero = Mathf.Max(2, Mathf.RoundToInt(larghezza / config.PassoTraviSoffitto));
            var passo = larghezza / numero;
            for (var i = 0; i < numero; i++)
            {
                var x = -larghezza * 0.5f + passo * (i + 0.5f);
                var trave = new DettaglioMesh { Nome = $"Trave soffitto {i}", Ruolo = RuoloMateriale.Legno };
                GeometriaDettagli.Trave(trave.Dati, x - config.LarghezzaTrave * 0.5f, x + config.LarghezzaTrave * 0.5f,
                    citta.AltezzaPortico - config.AltezzaTrave, citta.AltezzaPortico, -citta.ProfonditaPortico, 0f);
                pezzi.Add(trave);
            }
        }

        static void AggiungiTriangolo(DatiMesh mesh, Vector3 a, Vector3 b, Vector3 c)
        {
            var normale = Vector3.Cross(b - a, c - a).normalized;
            if (normale.y > 0f) normale = -normale;
            var ua = new Vector2(a.x, a.z);
            var ub = new Vector2(b.x, b.z);
            var uc = new Vector2(c.x, c.z);
            mesh.Triangolo(a, b, c, normale, ua, ub, uc);
        }

        static void AggiungiComignolo(List<DettaglioMesh> pezzi, Casa casa, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            var lato = citta.LatoComignolo;
            var x = casa.Comignolo.x;
            var z = casa.Comignolo.y;
            var versoStrada = z > -casa.Profondita * 0.5f;
            var zValle = z + (versoStrada ? lato : -lato) * 0.5f;
            var fondo = QuotaFalda(casa, zValle, citta) - config.AffondamentoComignolo;
            var cima = QuotaFalda(casa, zValle, citta) + citta.AltezzaComignolo;
            var mezzo = lato * 0.5f;
            var forma = stile.Comignolo;
            if (forma == FormaComignolo.Semplice)
            {
                var semplice = new DettaglioMesh { Nome = "Comignolo", Ruolo = RuoloMateriale.Mattone, SulTetto = true, Dettaglio = false };
                GeometriaDettagli.Scatola(semplice.Dati, x - mezzo, x + mezzo, fondo, cima, z - mezzo, z + mezzo,
                    fronte: true, retro: true, alto: true, basso: false, destra: true, sinistra: true);
                pezzi.Add(semplice);
                return;
            }
            var cappello = config.AltezzaCappello;
            var cimaFusto = cima - cappello;
            var fusto = new DettaglioMesh { Nome = "Comignolo", Ruolo = RuoloMateriale.Mattone, SulTetto = true, Dettaglio = false };
            GeometriaDettagli.Scatola(fusto.Dati, x - mezzo, x + mezzo, fondo, cimaFusto, z - mezzo, z + mezzo,
                fronte: true, retro: true, alto: false, basso: false, destra: true, sinistra: true);
            pezzi.Add(fusto);
            var cappelloHalf = mezzo * config.LarghezzaCappello;
            var copertura = new DettaglioMesh { Nome = "Comignolo cappello", Ruolo = RuoloMateriale.Cornice, SulTetto = true };
            GeometriaDettagli.Scatola(copertura.Dati, x - cappelloHalf, x + cappelloHalf, cimaFusto, cima, z - cappelloHalf, z + cappelloHalf);
            pezzi.Add(copertura);
            if (forma != FormaComignolo.ATorretta) return;
            var aperture = new DettaglioMesh { Nome = "Comignolo aperture", Ruolo = RuoloMateriale.Legno, SulTetto = true };
            var ya = fondo + (cimaFusto - fondo) * 0.5f;
            var y0 = ya;
            var y1 = y0 + config.AltezzaApertura;
            var larghezza = config.LatoApertura * 0.5f;
            GeometriaDettagli.Fronte(aperture.Dati, x - larghezza, x + larghezza, y0, y1, z + mezzo + 0.01f);
            GeometriaDettagli.Retro(aperture.Dati, x - larghezza, x + larghezza, y0, y1, z - mezzo - 0.01f);
            GeometriaDettagli.Fianco(aperture.Dati, z - larghezza, z + larghezza, y0, y1, x + mezzo + 0.01f, true);
            GeometriaDettagli.Fianco(aperture.Dati, z - larghezza, z + larghezza, y0, y1, x - mezzo - 0.01f, false);
            pezzi.Add(aperture);
        }

        static void AggiungiAbbaino(List<DettaglioMesh> pezzi, Casa casa, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            var larghezza = config.LarghezzaAbbaino;
            var profondita = config.ProfonditaAbbaino;
            var zFronte = Mathf.Min(-casa.Profondita * 0.15f, -0.35f);
            var yBasso = QuotaFalda(casa, zFronte, citta);
            var colmoTetto = casa.AltezzaFacciata + Tetto.AltezzaColmo(casa.Profondita, citta.Gronda, citta.PendenzaFalde);
            var yAlto = Mathf.Min(yBasso + config.AltezzaAbbaino, colmoTetto - config.AltezzaColmoAbbaino - 0.02f);
            if (yAlto <= yBasso + 0.2f) return;
            var pendenza = Mathf.Tan(citta.PendenzaFalde * Mathf.Deg2Rad);
            // Il fianco finisce dove la falda della casa lo incontra: dove la falda arriva a yAlto.
            var zFine = Mathf.Clamp(citta.Gronda - (yAlto - casa.AltezzaFacciata) / pendenza, -casa.Profondita * 0.5f, zFronte - 0.05f);
            if (zFine >= zFronte - 0.02f) return;
            var mezzo = larghezza * 0.5f;
            var yColmo = yAlto + config.AltezzaColmoAbbaino;
            var corpo = new DettaglioMesh { Nome = "Abbaino", Ruolo = RuoloMateriale.Mattone, SulTetto = true };
            GeometriaDettagli.Fronte(corpo.Dati, -mezzo, mezzo, yBasso, yAlto, zFronte);
            // Timpano del fronte sotto le due faldine.
            var t = corpo.Dati;
            var pa = new Vector3(-mezzo, yAlto, zFronte);
            var pb = new Vector3(mezzo, yAlto, zFronte);
            var pc = new Vector3(0f, yColmo, zFronte);
            t.Triangolo(pa, pb, pc, Vector3.forward, new Vector2(pa.x, pa.y), new Vector2(pb.x, pb.y), new Vector2(pc.x, pc.y));
            pezzi.Add(corpo);
            // Fianchi triangolari: dal fronte al punto dove la falda della casa arriva a yAlto.
            var fianchi = new DettaglioMesh { Nome = "Abbaino fianchi", Ruolo = RuoloMateriale.Mattone, SulTetto = true };
            foreach (var verso in new[] { 1f, -1f })
            {
                var x = verso * mezzo;
                var normale = verso > 0f ? Vector3.right : Vector3.left;
                var a = new Vector3(x, yBasso, zFronte);
                var b = new Vector3(x, yAlto, zFronte);
                var c = new Vector3(x, yAlto, zFine);
                fianchi.Dati.Triangolo(a, b, c, normale, new Vector2(a.z, a.y), new Vector2(b.z, b.y), new Vector2(c.z, c.y));
            }
            pezzi.Add(fianchi);
            var tetto = new DettaglioMesh { Nome = "Abbaino tetto", Ruolo = RuoloMateriale.Coppi, SulTetto = true };
            foreach (var verso in new[] { 1f, -1f })
            {
                var x = verso * mezzo;
                var pendenzaFalda = new Vector3(verso * (yColmo - yAlto), -mezzo, 0f).normalized;
                if (pendenzaFalda.y < 0f) pendenzaFalda = -pendenzaFalda;
                tetto.Dati.Quadrilatero(
                    new Vector3(0f, yColmo, zFronte), new Vector3(x, yAlto, zFronte),
                    new Vector3(x, yAlto, zFine), new Vector3(0f, yColmo, zFine), pendenzaFalda,
                    new Vector2(0f, 0f), new Vector2(mezzo, 0f), new Vector2(mezzo, zFronte - zFine), new Vector2(0f, zFronte - zFine));
            }
            pezzi.Add(tetto);
            var finestrino = new DettaglioMesh { Nome = "Abbaino finestra", Ruolo = RuoloMateriale.Atlante, Riquadro = AtlanteEdifici.FinestraArcoRibassato, SulTetto = true };
            var larghezzaFinestra = Mathf.Clamp(config.LarghezzaFinestraAbbaino, 0.6f, larghezza - 0.2f);
            var yFinestra0 = yBasso + Mathf.Min(0.15f, (yAlto - yBasso) * 0.2f);
            var yFinestra1 = yAlto - Mathf.Min(0.12f, (yAlto - yBasso) * 0.2f);
            GeometriaDettagli.PannelloAtlante(finestrino.Dati, -larghezzaFinestra * 0.5f, larghezzaFinestra * 0.5f,
                yFinestra0, yFinestra1, zFronte + 0.01f);
            pezzi.Add(finestrino);
        }

        static void AggiungiCoppiRialzati(List<DettaglioMesh> pezzi, Casa casa, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            var quanti = config.CoppiRialzatiPerLato;
            var larghezzaCasa = casa.Larghezza;
            var meta = larghezzaCasa * 0.5f;
            var zInizio = -0.25f;
            var zFine = -casa.Profondita * 0.5f + 0.45f;
            if (zFine <= zInizio) return;
            var normale = new Vector3(0f, Mathf.Cos(citta.PendenzaFalde * Mathf.Deg2Rad), Mathf.Sin(citta.PendenzaFalde * Mathf.Deg2Rad));
            var larghezza = config.LarghezzaCoppoRialzato;
            for (var i = 0; i < quanti; i++)
            {
                var baseX = -meta + larghezzaCasa * (i + 0.5f) / quanti;
                var scarto = (Hash(casa, i) % 100 / 100f - 0.5f) * (larghezzaCasa / quanti) * 0.35f;
                var x = Mathf.Clamp(baseX + scarto, -meta + larghezza, meta - larghezza);
                if (x - larghezza < -meta || x + larghezza > meta) continue;
                if (casa.HaAltana && Mathf.Abs(x) < citta.LatoAltana * 0.5f + citta.SporgenzaCornice + larghezza) continue;
                var coppo = new DettaglioMesh { Nome = $"Coppi rialzati {i}", Ruolo = RuoloMateriale.Coppi, SulTetto = true };
                var yInizio = QuotaFalda(casa, zInizio, citta) + config.AltezzaCoppoRialzato;
                var yFine = QuotaFalda(casa, zFine, citta) + config.AltezzaCoppoRialzato;
                coppo.Dati.Quadrilatero(
                    new Vector3(x - larghezza, yInizio, zInizio), new Vector3(x + larghezza, yInizio, zInizio),
                    new Vector3(x + larghezza, yFine, zFine), new Vector3(x - larghezza, yFine, zFine), normale,
                    new Vector2(0f, 0f), new Vector2(larghezza * 2f, 0f), new Vector2(larghezza * 2f, zFine - zInizio), new Vector2(0f, zFine - zInizio));
                pezzi.Add(coppo);
            }
        }

        static float QuotaFalda(Casa casa, float z, ConfigCitta citta) =>
            casa.AltezzaFacciata + Tetto.QuotaFalda(z, casa.Profondita, citta.Gronda, citta.PendenzaFalde);

        /// <summary>Finestre semplici sul muro del cortile (verso -Z) e, a volte, un ballatoio di legno.</summary>
        static void AggiungiCortile(List<DettaglioMesh> pezzi, Casa casa, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            var z = -casa.Profondita - config.RilievoPannello;
            var mezzo = citta.LarghezzaFinestra * 0.5f;
            for (var piano = 1; piano < casa.Piani; piano++)
            {
                var pavimento = citta.AltezzaPortico + (piano - 1) * citta.AltezzaPiano;
                var davanzale = pavimento + citta.AltezzaDavanzale;
                var top = davanzale + AltezzaFinestraPiano(citta, config, piano, casa.Piani);
                var quante = 1 + Hash(casa, 700 + piano) % 2;
                var riquadro = (Hash(casa, 800 + piano) % 2 == 0) ? AtlanteEdifici.Scuri : AtlanteEdifici.FinestraArcoRibassato;
                var centri = Ripartizione.Centri(casa.Larghezza, quante);
                for (var i = 0; i < centri.Length; i++)
                {
                    var x = centri[i];
                    var finestra = new DettaglioMesh { Nome = $"Finestra cortile {piano}-{i}", Ruolo = RuoloMateriale.Atlante, Riquadro = riquadro, Dettaglio = false, SulCortile = true };
                    GeometriaDettagli.PannelloAtlanteRetro(finestra.Dati, x - mezzo, x + mezzo, davanzale, top, z);
                    pezzi.Add(finestra);
                }
            }
            if (casa.Piani < 2 || !Prova(casa, 900, config.ProbabilitaBallatoio)) return;
            var pianoBallatoio = 1 + Hash(casa, 901) % (casa.Piani - 1);
            var quota = citta.AltezzaPortico + (pianoBallatoio - 1) * citta.AltezzaPiano + 0.05f;
            var larghezza = Mathf.Min(config.LarghezzaBallatoio, casa.Larghezza - 0.4f);
            if (larghezza < 0.8f) return;
            var sporgenza = Mathf.Min(config.SporgenzaBallatoio, 0.9f);
            var spessore = config.SpessoreBallatoio;
            var ballatoio = new DettaglioMesh { Nome = "Ballatoio", Ruolo = RuoloMateriale.Legno, SulCortile = true };
            var x0 = -larghezza * 0.5f;
            var x1 = larghezza * 0.5f;
            // Piano del ballatoio.
            GeometriaDettagli.Scatola(ballatoio.Dati, x0, x1, quota - spessore, quota, -casa.Profondita - sporgenza, -casa.Profondita,
                fronte: false, retro: true, alto: true, basso: true, destra: true, sinistra: true);
            // Ringhiera: corrente in cima e paletti.
            var cima = quota + config.AltezzaRinghieraBallatoio;
            var paletto = config.SpessorePalettoBallatoio * 0.5f;
            var zRinghiera = -casa.Profondita - sporgenza + paletto;
            GeometriaDettagli.Scatola(ballatoio.Dati, x0, x1, cima - paletto, cima, zRinghiera - paletto, zRinghiera + paletto);
            var quanti = Mathf.Max(2, Mathf.RoundToInt(larghezza / config.PassoPalettiBallatoio));
            for (var i = 0; i <= quanti; i++)
            {
                var x = x0 + (x1 - x0) * i / quanti;
                GeometriaDettagli.Scatola(ballatoio.Dati, x - paletto, x + paletto, quota, cima, zRinghiera - paletto, zRinghiera + paletto,
                    fronte: true, retro: true, alto: false, basso: false, destra: true, sinistra: true);
            }
            pezzi.Add(ballatoio);
        }

        static bool Prova(Casa casa, int chiave, float probabilita) => (Hash(casa, chiave) % 10000) / 10000f < probabilita;

        static int Hash(Casa casa, int i)
        {
            unchecked
            {
                var h = 17u;
                h = h * 31u + (uint)casa.Isolato;
                h = h * 31u + (uint)casa.Fronte;
                h = h * 31u + (uint)casa.Indice;
                h = h * 31u + (uint)i;
                h ^= h >> 13;
                h *= 2654435761u;
                h ^= h >> 16;
                return (int)(h & 0x7FFFFFFFu);
            }
        }
    }
}
