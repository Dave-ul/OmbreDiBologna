using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using OmbreDiBologna.Editor;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove del passo D, seconda parte: l'arredo delle strade (posti, divieti, tipi e collider).</summary>
    public class DettagliTestArredo
    {
        ConfigArredo config;
        ConfigCitta citta;
        ConfigDettagli dettagli;

        [SetUp]
        public void Prepara()
        {
            config = ConfigArredo.Predefinita();
            citta = ConfigCitta.Predefinita();
            dettagli = ConfigDettagli.Predefinita();
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(citta);
            Object.DestroyImmediate(dettagli);
        }

        static Casa CasaSuStrada(float centroX, float z, Vector3 avanti, int isolato, int indice, bool portico = false)
        {
            var origine = new Vector3(centroX, 0f, z);
            return new Casa
            {
                Isolato = isolato, Fronte = 0, Indice = indice, Origine = origine, Avanti = avanti,
                Larghezza = 8f, Profondita = 10f, Piani = 3, AltezzaFacciata = 9f, Portico = portico, Via = "Via Prova",
            };
        }

        /// <summary>Una strada dritta lungo X, case ai due lati a 2*sqrt dall'asse (larghezza strada data).</summary>
        DatiArredo Strada(float larghezza, bool convento = false, bool portico = false, float? distanzaMuri = null,
            bool muroNord = true, bool muroSud = true)
        {
            var pianta = new PiantaStorica();
            pianta.Strade.Add(new TracciatoPianta
            {
                Nome = "Via Prova", Punti = { new Vector2(-60f, 0f), new Vector2(60f, 0f) }, Larghezza = larghezza,
            });
            var isolato = new IsolatoCostruito { Indice = 1, Tipo = TipoIsolato.Case };
            var mezzi = (distanzaMuri ?? larghezza) * 0.5f;
            for (var i = 0; i < 15; i++)
            {
                var x = -56f + i * 8f + 4f;
                if (muroNord) isolato.Case.Add(CasaSuStrada(x, mezzi, Vector3.back, 1, i, portico));
                if (muroSud) isolato.Case.Add(CasaSuStrada(x, -mezzi, Vector3.forward, 1, i + 15, portico));
            }
            var citta = new CittaStorica();
            citta.Isolati.Add(isolato);
            if (convento)
            {
                var isolatoConvento = new IsolatoCostruito { Indice = 2, Tipo = TipoIsolato.Convento, Convento = "San Prova" };
                isolatoConvento.Cortile.AddRange(new[]
                {
                    new Vector2(90f, 90f), new Vector2(110f, 90f), new Vector2(110f, 110f), new Vector2(90f, 110f),
                });
                citta.Isolati.Add(isolatoConvento);
            }
            return new DatiArredo { Pianta = pianta, Citta = citta, ConfigCitta = this.citta, ConfigDettagli = dettagli };
        }

        static float Distanza(Vector2 a, Vector2 b) => Vector2.Distance(a, b);

        [Test]
        public void Predefinita_Valida()
        {
            Assert.IsEmpty(config.Errori());
            Assert.LessOrEqual(config.MassimoOggetti, 1200);
            Assert.GreaterOrEqual(config.AltezzaPanniStesi, 3.5f);
            Assert.Less(config.AltezzaPanniStesi, config.QuotaSecondoPiano);
        }

        [Test]
        public void Deterministico_StessiPostiAOgniCostruzione()
        {
            var dati = Strada(8f, true);
            var primo = DisposizioneArredo.Disponi(dati, config);
            var secondo = DisposizioneArredo.Disponi(dati, config);
            Assert.Greater(primo.Count, 0, "nessun oggetto posato");
            Assert.AreEqual(primo.Count, secondo.Count);
            for (var i = 0; i < primo.Count; i++)
            {
                Assert.AreEqual(primo[i].Tipo, secondo[i].Tipo);
                Assert.AreEqual(primo[i].Posizione, secondo[i].Posizione);
                Assert.AreEqual(primo[i].Imbardata, secondo[i].Imbardata, 1e-4f);
            }
        }

        [Test]
        public void MaiVicinoAiPuntiDiMissione()
        {
            var dati = Strada(8f);
            dati.PuntiVietati.AddRange(new[] { new Vector2(-20f, 3.95f), new Vector2(10f, 0f), new Vector2(30f, -3.95f) });
            var posti = DisposizioneArredo.Disponi(dati, config);
            Assert.Greater(posti.Count, 0);
            foreach (var posto in posti)
            foreach (var vietato in dati.PuntiVietati)
                Assert.GreaterOrEqual(Distanza(posto.Posizione, vietato), config.DistanzaMinimaMissione - 1e-3f,
                    $"{posto.Tipo} a {Distanza(posto.Posizione, vietato):0.0} m da un punto di missione");
        }

        [Test]
        public void SolidiMaiNeiRiquadriDiNavMesh()
        {
            var dati = Strada(8f);
            dati.RiquadriNavMesh.Add(new Rettangolo(-40f, -4f, 40f, 4f));
            var posti = DisposizioneArredo.Disponi(dati, config);
            Assert.Greater(posti.Count, 0);
            foreach (var posto in posti.Where(p => p.Solido))
                Assert.IsFalse(dati.RiquadriNavMesh.Any(r => r.Contiene(new Vector3(posto.Posizione.x, 0f, posto.Posizione.y), 0f)),
                    $"{posto.Tipo} solido dentro la NavMesh");
        }

        [Test]
        public void ControLeFacciate_SpazioLiberoAlMenoTreMetri()
        {
            foreach (var larghezza in new[] { 4f, 6f, 8f, 12f })
            {
                var dati = Strada(larghezza);
                var posti = DisposizioneArredo.Disponi(dati, config);
                var mezzo = larghezza * 0.5f;
                foreach (var posto in posti.Where(p => p.Tipo is not (TipoArredo.Pozzo or TipoArredo.PanniStesi or TipoArredo.Stenditoi or TipoArredo.Edicola)))
                {
                    var scansione = Mathf.Abs(Mathf.Abs(posto.Posizione.y) - mezzo);
                    Assert.LessOrEqual(scansione, posto.Misura.y * 0.5f + config.DistaccoFacciata + 0.06f,
                        $"{posto.Tipo} non appoggiato alla facciata su via larga {larghezza}");
                    Assert.LessOrEqual(posto.Misura.y, larghezza - config.SpazioLiberoMinimo + 1e-3f,
                        $"{posto.Tipo} lascia meno di {config.SpazioLiberoMinimo} m liberi su via larga {larghezza}");
                }
            }
        }

        [Test]
        public void CarroSoloSuVieLargheAlmenoSetteMetri()
        {
            var stretta = Strada(4f);
            Assert.IsFalse(DisposizioneArredo.Disponi(stretta, config).Any(p => p.Tipo == TipoArredo.Carro),
                "un carro su una via stretta");
            var larga = Strada(10f);
            var posti = DisposizioneArredo.Disponi(larga, config);
            Assert.IsTrue(posti.All(p => p.Tipo != TipoArredo.Carro || p.Misura.y <= 10f - config.SpazioLiberoMinimo));
            Assert.GreaterOrEqual(config.LarghezzaMinimaCarro, 7f);
        }

        [Test]
        public void PanniStesi_SoloSuVieStretteInAlto()
        {
            var stretta = Strada(4f);
            var posti = DisposizioneArredo.Disponi(stretta, config);
            var panni = posti.Where(p => p.Tipo == TipoArredo.PanniStesi).ToList();
            Assert.Greater(panni.Count, 0, "nessun panno steso su una via stretta lunga");
            foreach (var p in panni)
            {
                Assert.LessOrEqual(Mathf.Abs(p.Posizione.y), 0.05f, "i panni stesi non attraversano la via");
                Assert.AreEqual(config.AltezzaPanniStesi, p.Altezza, 1e-3f);
                Assert.GreaterOrEqual(p.Altezza, 3.5f);
                Assert.Less(p.Altezza, config.QuotaSecondoPiano, "i panni stesi coprono le finestre del secondo piano");
                Assert.IsFalse(p.Solido);
            }
            var larga = Strada(10f);
            Assert.IsFalse(DisposizioneArredo.Disponi(larga, config).Any(p => p.Tipo == TipoArredo.PanniStesi),
                "panni stesi su una via larga");
        }

        [Test]
        public void Edicola_VicinoAOgniLume()
        {
            var dati = Strada(8f);
            dati.Lumi.Add(new PostoLuce(new Vector3(-30f, 2.6f, 3.95f), Vector3.back, TipoLuce.Lume));
            dati.Lumi.Add(new PostoLuce(new Vector3(25f, 2.6f, -3.95f), Vector3.forward, TipoLuce.Lume));
            var edicole = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Edicola).ToList();
            Assert.AreEqual(2, edicole.Count);
            foreach (var lume in dati.Lumi)
            {
                var punto = new Vector2(lume.Posizione.x, lume.Posizione.z);
                Assert.IsTrue(edicole.Any(e => Distanza(e.Posizione, punto) <= 0.6f), "edicola lontana dal suo lume");
            }
            Assert.IsTrue(edicole.All(e => !e.Solido));
        }

        [Test]
        public void Stenditoi_AccantoAlleTintorie()
        {
            var dati = Strada(8f);
            dati.Tintorie.Add(new Tintoria
            {
                Centro = new Vector2(200f, 0f), Lungo = Vector2.right, Lato = Vector2.up,
                Impronta = new List<Vector2>
                {
                    new(195f, -5f), new(205f, -5f), new(205f, 5f), new(195f, 5f),
                },
            });
            var stenditoi = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Stenditoi).ToList();
            Assert.AreEqual(1, stenditoi.Count);
            Assert.LessOrEqual(Distanza(stenditoi[0].Posizione, dati.Tintorie[0].Centro), 12f);
            Assert.IsFalse(stenditoi[0].Solido);
        }

        static Tintoria TintoriaProva() => new()
        {
            Centro = new Vector2(200f, 0f), Lungo = Vector2.right, Lato = Vector2.up,
            Impronta = new List<Vector2>
            {
                new(195f, -5f), new(205f, -5f), new(205f, 5f), new(195f, 5f),
            },
            Vasche = new List<List<Vector2>>
            {
                new() { new(196f, -4f), new(198f, -4f), new(198f, -2f), new(196f, -2f) },
            },
        };

        [Test]
        public void Stenditoi_VannoAltrove_SeVicinoAlTuffo()
        {
            var dati = Strada(8f);
            dati.Tintorie.Add(TintoriaProva());
            dati.PuntiVietati.Add(new Vector2(200f, 7.4f));
            var stenditoi = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Stenditoi).ToList();
            Assert.AreEqual(1, stenditoi.Count, "con il tuffo davanti lo stenditoio sparisce invece di spostarsi");
            Assert.Greater(Distanza(stenditoi[0].Posizione, new Vector2(200f, 7.4f)), config.DistanzaMinimaMissione - 1e-3f,
                "lo stenditoio resta vicino al punto di tuffo");
            Assert.LessOrEqual(Distanza(stenditoi[0].Posizione, dati.Tintorie[0].Centro), 12f);
        }

        [Test]
        public void Stenditoi_NessunPostoLibero_NienteStenditoio()
        {
            var dati = Strada(8f);
            dati.Tintorie.Add(TintoriaProva());
            config.DistanzaMinimaMissione = 20f;
            dati.PuntiVietati.Add(dati.Tintorie[0].Centro);
            var stenditoi = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Stenditoi).ToList();
            Assert.IsEmpty(stenditoi, "uno stenditoio è stato posato nonostante tutti i posti siano vietati");
        }

        [Test]
        public void Stenditoi_NonNelleVascheNeControIlCanale()
        {
            var dati = Strada(8f);
            var tintoria = TintoriaProva();
            dati.Tintorie.Add(tintoria);
            var stenditoi = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Stenditoi).ToList();
            Assert.AreEqual(1, stenditoi.Count);
            Assert.Greater(stenditoi[0].Posizione.y, tintoria.Centro.y, "lo stenditoio è finito dal lato del canale");
            foreach (var vasca in tintoria.Vasche)
                Assert.IsFalse(Geometria2D.Contiene(vasca, stenditoi[0].Posizione), "stenditoio dentro una vasca");
        }

        [Test]
        public void Carri_MaiDueEntroQuarantaMetri_EAlMassimoVenticinque()
        {
            Assert.AreEqual(40f, config.DistanzaMinimaTraCarri, 1e-3f);
            Assert.LessOrEqual(config.MassimoCarri, 25);
            Assert.GreaterOrEqual(config.MassimoCarri, 20);
            var dati = Strada(10f);
            for (var i = -30; i <= 30; i += 4) dati.PuntiVietati.Add(new Vector2(0f, i));
            config.ProbabilitaCarro = 1f;
            var carri = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Carro).ToList();
            Assert.LessOrEqual(carri.Count, config.MassimoCarri);
            for (var i = 0; i < carri.Count; i++)
            for (var j = i + 1; j < carri.Count; j++)
                Assert.GreaterOrEqual(Distanza(carri[i].Posizione, carri[j].Posizione), config.DistanzaMinimaTraCarri - 1e-3f,
                    "due carri troppo vicini");
        }

        [Test]
        public void Stenditoi_MassimoUnoPerTintoria()
        {
            var dati = Strada(8f);
            dati.Tintorie.Add(TintoriaProva());
            var stenditoi = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Stenditoi).ToList();
            Assert.AreEqual(1, stenditoi.Count);
            Assert.LessOrEqual(Distanza(stenditoi[0].Posizione, dati.Tintorie[0].Centro), 12f);
            Assert.IsTrue(config.TentativiStenditoi >= 2);
        }

        [Test]
        public void Pozzo_NeiCortiliDeiConventi()
        {
            var dati = Strada(8f, true);
            var pozzi = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Pozzo).ToList();
            Assert.AreEqual(1, pozzi.Count);
            Assert.LessOrEqual(Distanza(pozzi[0].Posizione, new Vector2(100f, 100f)), 4f);
            Assert.IsTrue(pozzi[0].Solido);
            Assert.LessOrEqual(pozzi[0].Altezza, config.AltezzaMassimaCollider + 1e-3f);
        }

        [Test]
        public void Collider_SoloPozziCarriEGrandiGruppi()
        {
            var dati = Strada(10f, true);
            foreach (var posto in DisposizioneArredo.Disponi(dati, config).Where(p => p.Solido))
            {
                Assert.IsTrue(posto.Tipo is TipoArredo.Pozzo or TipoArredo.Carro or TipoArredo.Botte or TipoArredo.Cassa,
                    $"collider su {posto.Tipo}");
                Assert.LessOrEqual(posto.Altezza, config.AltezzaMassimaCollider + 1e-3f, $"collider troppo alto su {posto.Tipo}");
                if (posto.Tipo is TipoArredo.Botte or TipoArredo.Cassa) Assert.GreaterOrEqual(posto.Quantita, 2);
            }
        }

        [Test]
        public void TettoAgliOggetti_NonSuperaIlMassimo()
        {
            var dati = Strada(8f, true);
            for (var i = -50; i <= 50; i++) dati.PuntiVietati.Add(new Vector2(i * 10f, 0f));
            for (var i = 0; i < 200; i++)
                dati.Lumi.Add(new PostoLuce(new Vector3(-50f + i * 0.5f, 2.6f, 3.95f), Vector3.back, TipoLuce.Lume));
            var posti = DisposizioneArredo.Disponi(dati, config);
            Assert.LessOrEqual(posti.Count, config.MassimoOggetti);
        }

        static PostoArredo PostoProva(TipoArredo tipo, ConfigArredo c) => new()
        {
            Tipo = tipo, Posizione = Vector2.zero, Imbardata = 0f, Seme = 1506, Quantita = 1,
            Misura = tipo switch
            {
                TipoArredo.Botte => new Vector2(c.LatoBotte, c.LatoBotte),
                TipoArredo.Cassa => new Vector2(c.LatoCassa, c.ProfonditaCassa),
                TipoArredo.Secchio => new Vector2(c.LatoSecchio, c.LatoSecchio),
                TipoArredo.Panca => new Vector2(c.LunghezzaPanca, c.ProfonditaPanca),
                TipoArredo.CatastaLegna => new Vector2(c.LunghezzaCatasta, c.ProfonditaCatasta),
                TipoArredo.SaccoCesta => new Vector2(c.LarghezzaSacco, c.ProfonditaSacco),
                TipoArredo.Carro => new Vector2(c.LunghezzaCarro, c.LarghezzaCarro),
                TipoArredo.Pozzo => new Vector2(c.LatoPozzo, c.LatoPozzo),
                TipoArredo.PanniStesi => new Vector2(5f, 0.2f),
                TipoArredo.Stenditoi => new Vector2(0.8f, c.LunghezzaStenditoi),
                TipoArredo.Edicola => new Vector2(c.LarghezzaEdicola, c.SporgenzaEdicola),
                _ => new Vector2(0.5f, 0.5f),
            },
            Altezza = tipo switch
            {
                TipoArredo.Botte => c.AltezzaBotte,
                TipoArredo.Cassa => c.AltezzaCassa,
                TipoArredo.Secchio => c.AltezzaSecchio,
                TipoArredo.Panca => c.AltezzaPanca,
                TipoArredo.CatastaLegna => c.AltezzaCatasta,
                TipoArredo.SaccoCesta => c.AltezzaSacco,
                TipoArredo.Carro => c.AltezzaCarro,
                TipoArredo.Pozzo => c.AltezzaColliderPozzo,
                TipoArredo.PanniStesi => c.AltezzaPanniStesi,
                TipoArredo.Stenditoi => c.AltezzaStenditoi,
                TipoArredo.Edicola => c.AltezzaEdicola,
                _ => 1f,
            },
            Quota = tipo == TipoArredo.Edicola ? c.QuotaEdicola : 0f,
        };

        static Bounds Confini(DatiMesh mesh)
        {
            var b = new Bounds(mesh.Vertici[0], Vector3.zero);
            foreach (var v in mesh.Vertici) b.Encapsulate(v);
            return b;
        }

        static float DistanzaAlContorno(Casa casa, Vector2 punto)
        {
            var poligono = casa.ImprontaSullaPianta();
            var minima = float.MaxValue;
            for (var i = 0; i < poligono.Count; i++)
                minima = Mathf.Min(minima, DistanzaAlSegmento(punto, poligono[i], poligono[(i + 1) % poligono.Count]));
            return minima;
        }

        static float DistanzaAlSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var q = ab.sqrMagnitude;
            if (q < 1e-8f) return Vector2.Distance(p, a);
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / q);
            return Vector2.Distance(p, a + ab * t);
        }

        static void AssertSulContorno(DatiArredo dati, Vector2 punto, float tolleranza, string chi)
        {
            foreach (var casa in dati.Citta.Isolati.SelectMany(i => i.Case))
                if (DistanzaAlContorno(casa, punto) <= tolleranza) return;
            Assert.Fail($"{chi}: {punto} non sta sul contorno di una casa entro {tolleranza} m");
        }

        static void PrefabTrasformato(string voce, TipoArredo tipo, ConfigArredo c, System.Action<Bounds, Vector3[], Vector3[]> controlla)
        {
            var prefab = ArredoBologna.CaricaPrefab(voce);
            if (prefab == null) Assert.Ignore($"Quaternius manca: {voce}");
            var istanza = Object.Instantiate(prefab);
            try
            {
                var filtro = istanza.GetComponentInChildren<MeshFilter>(true);
                Assert.IsNotNull(filtro, $"{voce}: nessun MeshFilter");
                var mesh = filtro.sharedMesh;
                var (vertici, normali) = GeometriaPrefabArredo.Trasforma(mesh, ArredoBologna.MatriceFiltro(istanza.transform, filtro.transform));
                var b = new Bounds(vertici[0], Vector3.zero);
                foreach (var v in vertici) b.Encapsulate(v);
                controlla(b, vertici, normali);
            }
            finally
            {
                Object.DestroyImmediate(istanza);
            }
        }

        [Test]
        public void PrefabQuaternius_TrasformatoConIlNodo_BotteInPiedi_PancaSedutaOrizzontale()
        {
            PrefabTrasformato("Barrel", TipoArredo.Botte, config, (b, vertici, normali) =>
            {
                Assert.Greater(b.size.y, b.size.x + 0.01f, "la botte non è più alta che larga");
                Assert.Greater(b.size.y, b.size.z + 0.01f, "la botte non è più alta che profonda");
                var sopra = 0;
                var sommaY = 0f;
                for (var i = 0; i < normali.Length; i++)
                    if (normali[i].y > 0.9f) { sopra++; sommaY += vertici[i].y; }
                Assert.Greater(sopra, 0, "la botte non ha il coperchio rivolto in alto");
                Assert.Greater(sommaY / sopra, b.center.y, "il coperchio della botte non sta in alto");
            });
            PrefabTrasformato("Bench", TipoArredo.Panca, config, (b, vertici, normali) =>
            {
                Assert.Less(b.size.y, Mathf.Max(b.size.x, b.size.z) * 0.8f, "la panca non è bassa e larga");
                var sopra = 0;
                var sommaY = 0f;
                for (var i = 0; i < normali.Length; i++)
                    if (normali[i].y > 0.9f) { sopra++; sommaY += vertici[i].y; }
                Assert.Greater(sopra, 0, "la panca non ha il sedile orizzontale");
                Assert.Greater(sommaY / sopra, b.center.y, "il sedile della panca non sta sopra");
            });
        }

        [Test]
        public void PostiSullaFacciata_MaiDavantiaPortaOBanco_SottoLeFinestre()
        {
            foreach (var portico in new[] { false, true })
            {
                var dati = Strada(8f, false, portico);
                var posti = DisposizioneArredo.Disponi(dati, config);
                Assert.Greater(posti.Count, 0, $"nessun oggetto (portico {portico})");
                foreach (var posto in posti.Where(p => p.Tipo is TipoArredo.Botte or TipoArredo.Cassa or TipoArredo.Secchio
                             or TipoArredo.Panca or TipoArredo.CatastaLegna or TipoArredo.SaccoCesta or TipoArredo.Carro))
                {
                    var trovata = false;
                    foreach (var casa in dati.Citta.Isolati.SelectMany(i => i.Case))
                    {
                        var locale = Quaternion.Inverse(casa.Rotazione) *
                                     (new Vector3(posto.Posizione.x, 0f, posto.Posizione.y) - casa.Origine);
                        var attesaZ = casa.Portico
                            ? -citta.ProfonditaPortico + config.DistaccoFacciata + posto.Misura.y * 0.5f
                            : config.DistaccoFacciata + posto.Misura.y * 0.5f;
                        if (Mathf.Abs(locale.z - attesaZ) > 0.15f) continue;
                        if (Mathf.Abs(locale.x) > casa.Larghezza * 0.5f + 0.01f) continue;
                        trovata = true;
                        var stile = SceltaStileCasa.Scegli(casa, casa.Via, citta.Seme, dettagli);
                        var portaW = ApertureCasa.LarghezzaPorta(casa.Larghezza, citta);
                        var bancoW = stile.Porta == TipoPortaCasa.Bottega ? ApertureCasa.LarghezzaBanco(portaW, dettagli) : 0f;
                        var vietata = Mathf.Max(portaW, bancoW) * 0.5f + config.MargineApertura;
                        var x0 = locale.x - posto.Misura.x * 0.5f;
                        var x1 = locale.x + posto.Misura.x * 0.5f;
                        Assert.IsTrue(x1 <= -vietata + 1e-3f || x0 >= vietata - 1e-3f,
                            $"{posto.Tipo} davanti alla porta: [{x0:0.00}, {x1:0.00}] contro ±{vietata:0.00} (portico {portico})");
                        Assert.LessOrEqual(Mathf.Abs(locale.x) + posto.Misura.x * 0.5f, casa.Larghezza * 0.5f + 0.02f,
                            $"{posto.Tipo} esce dallo spigolo del lotto");
                        foreach (var a in ApertureCasa.Aperture(casa, stile, citta, dettagli))
                            if (a.Tipo is TipoApertura.Porta or TipoApertura.Banco)
                                Assert.IsFalse(x0 < a.X1 + config.MargineApertura - 1e-3f && x1 > a.X0 - config.MargineApertura + 1e-3f,
                                    $"{posto.Tipo} si sovrappone a {a.Tipo}");
                        if (casa.Portico)
                            Assert.GreaterOrEqual(citta.ProfonditaPortico - config.DistaccoFacciata - posto.Misura.y,
                                config.SpazioLiberoPortico - 1e-3f, $"{posto.Tipo} lascia meno di 1,5 m nel portico");
                        break;
                    }
                    Assert.IsTrue(trovata, $"{posto.Tipo} a {posto.Posizione} non accostato a nessuna casa");
                }
            }
        }

        [Test]
        public void Edicola_Piccola_SpostataInAltezza_NonToccaLeAperture()
        {
            var dati = Strada(8f);
            var casa = dati.Citta.Isolati[0].Case.First(c => c.Origine.z > 0f && Mathf.Abs(c.Origine.x + 28f) < 0.01f);
            var centri = ApertureCasa.CentriFinestre(casa.Larghezza, citta);
            var xWindow = centri.OrderByDescending(Mathf.Abs).First();
            var locale = new Vector3(xWindow, 2.6f, 0.12f);
            var posizione = casa.Origine + casa.Rotazione * locale;
            dati.Lumi.Add(new PostoLuce(posizione, casa.Avanti, TipoLuce.Lume));
            var edicole = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Edicola).ToList();
            Assert.AreEqual(1, edicole.Count, "l'edicola davanti alla finestra sparisce invece di salire in altezza");
            var edicola = edicole[0];
            Assert.Greater(edicola.Quota, config.QuotaEdicola + 0.1f, "l'edicola non è salita in altezza");
            var stile = SceltaStileCasa.Scegli(casa, casa.Via, citta.Seme, dettagli);
            var aperture = ApertureCasa.Aperture(casa, stile, citta, dettagli);
            var x0 = xWindow - (config.LarghezzaEdicola * 0.5f + config.SporgenzaTettoEdicola);
            var x1 = xWindow + (config.LarghezzaEdicola * 0.5f + config.SporgenzaTettoEdicola);
            var y1 = edicola.Quota + config.AltezzaEdicola + config.AltezzaTettoEdicola + config.AltezzaCroceEdicola;
            Assert.IsFalse(ApertureCasa.ToccaEdicola(aperture, x0, x1, edicola.Quota, y1, dettagli),
                "l'edicola tocca ancora una finestra, una cornice o un marcapiano");
        }

        [Test]
        public void Edicola_Geometria_PiccolaFondoBluConMandorla()
        {
            var parti = FormeArredo.Crea(TipoArredo.Edicola, PostoProva(TipoArredo.Edicola, config), config);
            var fondo = parti.FirstOrDefault(p => p.Materiale == MaterialeArredo.TelaBlu);
            Assert.IsNotNull(fondo, "manca il fondo azzurro dell'edicola");
            var bf = Confini(fondo.Dati);
            Assert.LessOrEqual(bf.size.x, config.LarghezzaEdicola + 1e-3f, "il fondo è più largo dell'edicola");
            Assert.LessOrEqual(bf.size.y, config.AltezzaEdicola + 1e-3f, "il fondo è più alto dell'edicola");
            var mandorle = parti.Where(p => p.Materiale == MaterialeArredo.TelaAvorio).ToList();
            Assert.Greater(mandorle.Count, 0, "manca la mandorla chiara");
            var bm = Confini(mandorle[0].Dati);
            Assert.Less(bm.size.x, bf.size.x * 0.8f);
            Assert.Greater(bm.size.y, bm.size.x);
            Assert.AreEqual(bf.center.x, bm.center.x, 0.05f);
            Assert.IsFalse(parti.Any(p => p.Materiale is MaterialeArredo.Atlante or MaterialeArredo.TelaRossa));
        }

        [Test]
        public void Edicola_SeNonCiSta_NonMessa()
        {
            config.AltezzaEdicola = 2f;
            var dati = Strada(8f);
            var casa = dati.Citta.Isolati[0].Case.First(c => c.Origine.z > 0f && Mathf.Abs(c.Origine.x + 28f) < 0.01f);
            var xWindow = ApertureCasa.CentriFinestre(casa.Larghezza, citta).OrderByDescending(Mathf.Abs).First();
            var posizione = casa.Origine + casa.Rotazione * new Vector3(xWindow, 2.6f, 0.12f);
            dati.Lumi.Add(new PostoLuce(posizione, casa.Avanti, TipoLuce.Lume));
            var edicole = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Edicola).ToList();
            Assert.IsEmpty(edicole, "un'edicola è stata messa nonostante non ci stia");
        }

        [Test]
        public void Carro_RuoteVerticali_PianaleESponde_EntroTreCentoTriangoli()
        {
            var parti = FormeArredo.Crea(TipoArredo.Carro, PostoProva(TipoArredo.Carro, config), config);
            Assert.LessOrEqual(parti.Sum(p => p.Dati.Triangoli.Count / 3), 300, "il carro supera i 300 triangoli");
            var ruote = parti.Where(p => p.Nome.Contains("Ruota")).ToList();
            Assert.AreEqual(2, ruote.Count, "il carro non ha due ruote");
            foreach (var ruota in ruote)
            {
                var b = Confini(ruota.Dati);
                Assert.AreEqual(1.1f, b.size.y, 0.12f, "la ruota non è alta un diametro");
                Assert.AreEqual(b.size.x, b.size.y, 0.05f, "la ruota non è un disco verticale");
                Assert.Less(b.size.z, 0.25f, "la ruota non ha lo spessore");
            }
            var pianale = parti.First(p => p.Nome.Contains("Pianale"));
            Assert.AreEqual(0.75f, Confini(pianale.Dati).max.y, 0.07f, "il pianale non sta a circa 0,75 m");
            Assert.IsTrue(parti.Any(p => p.Nome.Contains("Sponde")), "mancano le sponde");
            Assert.IsTrue(parti.Any(p => p.Nome.Contains("Stanghe")), "mancano le stanghe");
        }

        [Test]
        public void Carro_ParalleloAllaFacciata_FuoriDallePorte()
        {
            config.ProbabilitaCarro = 1f;
            var dati = Strada(10f, false, true);
            var carri = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.Carro).ToList();
            Assert.Greater(carri.Count, 0, "nessun carro sulle vie larghe");
            foreach (var carro in carri)
            {
                var casa = dati.Citta.Isolati.SelectMany(i => i.Case).First(c =>
                {
                    var l = Quaternion.Inverse(c.Rotazione) * (new Vector3(carro.Posizione.x, 0f, carro.Posizione.y) - c.Origine);
                    return Mathf.Abs(l.x) <= c.Larghezza * 0.5f + 0.01f &&
                           Mathf.Abs(l.z - (-citta.ProfonditaPortico + config.DistaccoFacciata + carro.Misura.y * 0.5f)) <= 0.15f;
                });
                var imbardataCasa = Mathf.Atan2(casa.Avanti.x, casa.Avanti.z) * Mathf.Rad2Deg;
                Assert.AreEqual(imbardataCasa, carro.Imbardata, 0.1f, "il carro non è parallelo alla facciata");
                var locale = Quaternion.Inverse(casa.Rotazione) * (new Vector3(carro.Posizione.x, 0f, carro.Posizione.y) - casa.Origine);
                var portaW = ApertureCasa.LarghezzaPorta(casa.Larghezza, citta);
                var vietata = portaW * 0.5f + config.MargineApertura;
                Assert.IsTrue(locale.x + carro.Misura.x * 0.5f <= -vietata + 1e-3f || locale.x - carro.Misura.x * 0.5f >= vietata - 1e-3f,
                    "il carro sta davanti alla porta");
            }
        }

        [Test]
        public void Catasta_TronchiEsagonali_FileQuattroTreDue_EntroDueCentoVenti()
        {
            var tronchi = FormeArredo.TronchiCatasta(config);
            Assert.AreEqual(9, tronchi.Count);
            var righe = tronchi.GroupBy(t => Mathf.RoundToInt(t.Centro.y * 1000f)).OrderBy(g => g.Key).Select(g => g.Count()).ToArray();
            CollectionAssert.AreEqual(new[] { 4, 3, 2 }, righe, "le file della catasta non sono 4-3-2");
            foreach (var t in tronchi)
            {
                Assert.AreEqual(0.22f, t.Diametro, 0.02f, "il tronco non ha diametro circa 0,22");
                Assert.AreEqual(config.LunghezzaCatasta, t.Lunghezza, 0.01f);
            }
            var parti = FormeArredo.Crea(TipoArredo.CatastaLegna, PostoProva(TipoArredo.CatastaLegna, config), config);
            Assert.LessOrEqual(parti.Sum(p => p.Dati.Triangoli.Count / 3), 220, "la catasta supera i 220 triangoli");
            Assert.IsTrue(parti.All(p => p.Chiusa), "la catasta ha parti aperte");
        }

        [Test]
        public void PanniStesi_CordaTraIMuriVeri_ConESenzaPortico()
        {
            foreach (var portico in new[] { false, true })
            {
                var dati = Strada(4f, false, portico, 5.2f);
                var panni = DisposizioneArredo.Disponi(dati, config).Where(p => p.Tipo == TipoArredo.PanniStesi).ToList();
                Assert.Greater(panni.Count, 0, $"nessun panno steso (portico {portico})");
                foreach (var p in panni)
                {
                    Assert.AreEqual(5.2f, p.Misura.x, 0.12f, "la corda usa la larghezza nominale, non i muri veri");
                    var destra = Quaternion.Euler(0f, p.Imbardata, 0f) * Vector3.right;
                    var mezzo = new Vector2(destra.x, destra.z) * (p.Misura.x * 0.5f);
                    AssertSulContorno(dati, p.Posizione + mezzo, 0.2f, "capo A");
                    AssertSulContorno(dati, p.Posizione - mezzo, 0.2f, "capo B");
                }
            }
        }

        [Test]
        public void PanniStesi_NienteSeMancaUnMuroOCordaTroppoLunga()
        {
            var senzaMuro = Strada(4f, false, false, null, muroNord: true, muroSud: false);
            Assert.IsEmpty(DisposizioneArredo.Disponi(senzaMuro, config).Where(p => p.Tipo == TipoArredo.PanniStesi),
                "panni stesi con un muro mancante");
            var troppoLarga = Strada(4f, false, false, 9f);
            Assert.IsEmpty(DisposizioneArredo.Disponi(troppoLarga, config).Where(p => p.Tipo == TipoArredo.PanniStesi),
                "panni stesi con una corda più lunga di 8 m");
        }

        [Test]
        public void PanniStesi_Geometria_CatenariaEColoriVari()
        {
            var colori = new HashSet<MaterialeArredo>();
            var larghezze = new List<float>();
            var vuoto = new Vector3[4];
            for (var seme = 0; seme < 8; seme++)
            {
                var posto = PostoProva(TipoArredo.PanniStesi, config);
                posto.Seme = seme;
                var parti = FormeArredo.Crea(TipoArredo.PanniStesi, posto, config);
                var corda = parti.Where(p => p.Nome.StartsWith("Corda")).ToList();
                Assert.GreaterOrEqual(corda.Count, 3, "la corda non ha tre o quattro tratti");
                Assert.LessOrEqual(corda.Count, 4, "la corda ha troppi tratti");
                var minY = float.MaxValue;
                var maxY = float.MinValue;
                foreach (var c in corda)
                foreach (var v in c.Dati.Vertici)
                {
                    minY = Mathf.Min(minY, v.y);
                    maxY = Mathf.Max(maxY, v.y);
                }
                Assert.Less(minY, config.AltezzaPanniStesi - 0.01f, "la corda non ha la catenaria");
                Assert.LessOrEqual(maxY, config.AltezzaPanniStesi + 0.05f, "la corda sale sopra la quota");
                var teli = parti.Where(p => p.Nome.StartsWith("Panno")).ToList();
                Assert.Greater(teli.Count, 0, "nessun panno appeso");
                foreach (var t in teli)
                {
                    var b = Confini(t.Dati);
                    Assert.GreaterOrEqual(b.size.x, 0.45f, "panno troppo stretto");
                    Assert.LessOrEqual(b.size.x, 1.15f, "panno troppo largo");
                    larghezze.Add(b.size.x);
                    colori.Add(t.Materiale);
                }
            }
            Assert.Greater(larghezze.Max() - larghezze.Min(), 0.1f, "i panni hanno tutti la stessa larghezza");
            foreach (var atteso in new[] { MaterialeArredo.TelaBianca, MaterialeArredo.TelaAvorio, MaterialeArredo.TelaBlu, MaterialeArredo.TelaRossa })
                Assert.IsTrue(colori.Contains(atteso), $"manca il colore {atteso}");
        }

        [Test]
        public void BotteESacco_TornitiDentroMisuraETetto()
        {
            foreach (var (tipo, altezza, larghezza) in new[]
                     {
                         (TipoArredo.Botte, config.AltezzaBotte, config.LatoBotte),
                         (TipoArredo.SaccoCesta, config.AltezzaSacco, config.LarghezzaSacco),
                     })
            {
                var parti = FormeArredo.Crea(tipo, PostoProva(tipo, config), config);
                Assert.LessOrEqual(parti.Max(p => p.Dati.Triangoli.Count / 3), 300, $"{tipo}: troppi triangoli");
                var vertici = parti[0].Dati.Vertici;
                Assert.AreEqual(altezza, vertici.Max(v => v.y) - vertici.Min(v => v.y), 0.01f, $"{tipo}: altezza");
                Assert.LessOrEqual(vertici.Max(v => v.z) - vertici.Min(v => v.z), larghezza + 0.01f, $"{tipo}: larghezza");
                var pancia = vertici.Where(v => Mathf.Abs(v.y - altezza * 0.5f) < altezza * 0.05f).Max(v => Mathf.Abs(v.z));
                var cima = vertici.Where(v => v.y > altezza * 0.95f).Max(v => Mathf.Abs(v.z));
                Assert.Greater(pancia, cima, $"{tipo}: la pancia è più larga della cima");
            }
        }

        [Test]
        public void FormeDaCodice_NormaliConcordiECloseVersoLesterno()
        {
            var tipi = new[]
            {
                TipoArredo.Botte, TipoArredo.Cassa, TipoArredo.Secchio, TipoArredo.Panca, TipoArredo.CatastaLegna,
                TipoArredo.SaccoCesta, TipoArredo.Carro, TipoArredo.Pozzo, TipoArredo.Stenditoi, TipoArredo.Edicola,
            };
            foreach (var tipo in tipi)
            {
                var parti = FormeArredo.Crea(tipo, PostoProva(tipo, config), config);
                Assert.Greater(parti.Count, 0, $"{tipo}: nessuna parte");
                var triangoli = 0;
                var chiuse = 0;
                foreach (var parte in parti)
                {
                    var v = parte.Dati.Vertici;
                    var n = parte.Dati.Normali;
                    var idx = parte.Dati.Triangoli;
                    Assert.AreEqual(v.Count, n.Count, $"{tipo} {parte.Nome}: mancano le normali");
                    for (var t = 0; t + 2 < idx.Count; t += 3)
                    {
                        var a = idx[t];
                        var b = idx[t + 1];
                        var c = idx[t + 2];
                        var geometrica = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                        Assert.Greater(geometrica.magnitude, 1e-10f, $"{tipo} {parte.Nome}: triangolo degenere");
                        geometrica.Normalize();
                        Assert.GreaterOrEqual(Vector3.Dot(geometrica, n[a]), 0.95f, $"{tipo} {parte.Nome}: normale contraria al triangolo in a");
                        Assert.GreaterOrEqual(Vector3.Dot(geometrica, n[b]), 0.95f, $"{tipo} {parte.Nome}: normale contraria al triangolo in b");
                        Assert.GreaterOrEqual(Vector3.Dot(geometrica, n[c]), 0.95f, $"{tipo} {parte.Nome}: normale contraria al triangolo in c");
                        triangoli++;
                    }
                    if (!parte.Chiusa) continue;
                    chiuse++;
                    double volume = 0;
                    for (var t = 0; t + 2 < idx.Count; t += 3)
                        volume += Vector3.Dot(v[idx[t]], Vector3.Cross(v[idx[t + 1]], v[idx[t + 2]])) / 6.0;
                    Assert.Greater(volume, 1e-7, $"{tipo} {parte.Nome}: forma chiusa rivolta verso dentro (volume {volume:0.000000})");
                }
                Assert.Greater(triangoli, 0, $"{tipo}: nessun triangolo");
                Assert.Greater(chiuse, 0, $"{tipo}: nessuna forma chiusa da controllare");
            }
        }

    }
}
