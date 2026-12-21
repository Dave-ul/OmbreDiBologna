using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I tipi di arredo delle strade nel 1506 (prompt 9.3, passo D).</summary>
    public enum TipoArredo
    {
        Botte,
        Cassa,
        Secchio,
        Panca,
        CatastaLegna,
        SaccoCesta,
        Carro,
        Pozzo,
        PanniStesi,
        Stenditoi,
        Edicola,
    }

    /// <summary>Un posto d'arredo in pianta (x est, y nord = z di scena) con imbardata, misura, gruppo e collider.</summary>
    public sealed class PostoArredo
    {
        public TipoArredo Tipo;
        public Vector2 Posizione;
        /// <summary>Gradi in cui gira l'oggetto: lo zero del pezzo guarda verso +Z di scena (nord della pianta).</summary>
        public float Imbardata;
        public bool Solido;
        /// <summary>Larghezza (X locale) e profondità (Z locale) in pianta, in metri.</summary>
        public Vector2 Misura;
        /// <summary>Per i solidi è l'altezza del collider; per i panni stesi è la quota della corda; per gli altri l'altezza visiva.</summary>
        public float Altezza;
        /// <summary>Quante unità compongono il posto: 1, oppure 2-3 per un gruppo di botti o casse.</summary>
        public int Quantita = 1;
        public int Seme;
        /// <summary>Per l'edicola è la quota del davanzale: può salire se tocca finestre o cornici.</summary>
        public float Quota;
        /// <summary>Quota del centro visivo dell'oggetto da terra, per le fotografie.</summary>
        public float Centro;
    }

    /// <summary>Quello che serve a <see cref="DisposizioneArredo"/> per posare l'arredo senza toccare la scena.</summary>
    public sealed class DatiArredo
    {
        public PiantaStorica Pianta;
        public CittaStorica Citta;
        public List<PostoLuce> Lumi = new();
        public List<Tintoria> Tintorie = new();
        /// <summary>Punti delle missioni, tuffi, bersagli, scale e porte aperte: niente a meno di 6 m.</summary>
        public List<Vector2> PuntiVietati = new();
        /// <summary>Impronte di luoghi e opere: l'arredo non le tocca.</summary>
        public List<List<Vector2>> IngombriLuoghi = new();
        /// <summary>Riquadri delle NavMesh delle missioni: niente oggetti solidi dentro.</summary>
        public List<Rettangolo> RiquadriNavMesh = new();
        public ConfigCitta ConfigCitta;
        public ConfigDettagli ConfigDettagli;
    }

    /// <summary>
    /// Dove sta l'arredo delle strade: contro le facciate delle case, nelle vie strette i panni stesi, accanto alle
    /// tintorie gli stenditoi, attorno ai lumi le edicole, nei cortili dei conventi il pozzo. Tutto da seme fisso,
    /// così a ogni costruzione gli oggetti stanno negli stessi posti.
    /// </summary>
    public static class DisposizioneArredo
    {
        const float Epsilon = 1e-3f;
        /// <summary>Estensione usata quando l'impronta di una tintoria è vuota: non si sa dove finisce il cortile.</summary>
        const float EstensioneTintoriaMinima = 3f;
        /// <summary>Raggio con cui uno stenditoio si tiene lontano dagli altri oggetti.</summary>
        const float RaggioStenditoi = 0.6f;

        public static List<PostoArredo> Disponi(DatiArredo dati, ConfigArredo config)
        {
            if (dati == null || config == null || dati.Pianta == null || dati.Citta == null) return new List<PostoArredo>();
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("ConfigArredo non valida: " + string.Join("; ", errori));
            dati.ConfigCitta ??= ConfigCitta.Predefinita();
            dati.ConfigDettagli ??= ConfigDettagli.Predefinita();
            var caseIngombro = dati.Citta.Isolati.SelectMany(i => i.Case).Select(c => c.ImprontaSullaPianta()).ToList();
            var contesto = new Contesto
            {
                Dati = dati, Config = config, CaseIngombro = caseIngombro,
                Ingombri = caseIngombro.Concat(dati.IngombriLuoghi).ToList(),
                Posti = new List<PostoArredo>(), CittaConfig = dati.ConfigCitta, Dettagli = dati.ConfigDettagli,
            };
            var facciate = LungoLeFacciate(contesto);
            var speciali = new List<PostoArredo>();
            speciali.AddRange(Edicole(contesto));
            speciali.AddRange(Stenditoi(contesto));
            speciali.AddRange(Pozzi(contesto));
            speciali.AddRange(PanniStesi(contesto));
            var spazio = Mathf.Max(0, config.MassimoOggetti - speciali.Count);
            if (facciate.Count > spazio) facciate = facciate.GetRange(0, spazio);
            return facciate.Concat(speciali).ToList();
        }

        sealed class Contesto
        {
            public DatiArredo Dati;
            public ConfigArredo Config;
            public List<List<Vector2>> CaseIngombro;
            public List<List<Vector2>> Ingombri;
            public List<PostoArredo> Posti;
            public ConfigCitta CittaConfig;
            public ConfigDettagli Dettagli;
            public readonly Dictionary<(int, int), List<PostoArredo>> Griglia = new();
        }

        static float Hash01(int seme)
        {
            var x = (uint)seme;
            x ^= x >> 16;
            x *= 0x7feb352du;
            x ^= x >> 15;
            x *= 0x846ca68bu;
            x ^= x >> 16;
            return (x & 0xffffu) / 65535f;
        }

        static int Mescola(int a, int b) => unchecked((int)((uint)a * 374761393u + (uint)b * 668265263u + 0x9e3779b9u));

        static float Imbardata(Vector3 avanti) => Mathf.Atan2(avanti.x, avanti.z) * Mathf.Rad2Deg;
        static float Imbardata(Vector2 direzione) => Mathf.Atan2(direzione.x, direzione.y) * Mathf.Rad2Deg;

        static bool DentroRiquadri(Contesto c, Vector2 punto) =>
            c.Dati.RiquadriNavMesh.Any(r => r.Contiene(new Vector3(punto.x, 0f, punto.y), 0f));

        static bool VicinoAPuntiVietati(Contesto c, Vector2 punto, float raggio = 0f)
        {
            var limite = c.Config.DistanzaMinimaMissione;
            foreach (var vietato in c.Dati.PuntiVietati)
                if ((vietato - punto).sqrMagnitude < (limite + raggio) * (limite + raggio)) return true;
            return false;
        }

        static bool ToccIngombri(Contesto c, Vector2 punto, float raggio) => ToccPoligoni(c.Ingombri, punto, raggio);

        static bool ToccIngombriLuoghi(Contesto c, Vector2 punto, float raggio) => ToccPoligoni(c.Dati.IngombriLuoghi, punto, raggio);

        static bool ToccPoligoni(List<List<Vector2>> poligoni, Vector2 punto, float raggio)
        {
            foreach (var poligono in poligoni)
            {
                if (poligono.Count < 3) continue;
                if (Geometria2D.Contiene(poligono, punto)) return true;
                if (DistanzaAlPoligono(poligono, punto) < raggio) return true;
            }
            return false;
        }

        static float DistanzaAlPoligono(IReadOnlyList<Vector2> poligono, Vector2 punto)
        {
            var minima = float.MaxValue;
            for (var i = 0; i < poligono.Count; i++)
            {
                var a = poligono[i];
                var b = poligono[(i + 1) % poligono.Count];
                minima = Mathf.Min(minima, DistanzaAlSegmento(punto, a, b));
            }
            return minima;
        }

        static float DistanzaAlSegmento(Vector2 punto, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var lunghezza = ab.sqrMagnitude;
            if (lunghezza < 1e-8f) return Vector2.Distance(punto, a);
            var t = Mathf.Clamp01(Vector2.Dot(punto - a, ab) / lunghezza);
            return Vector2.Distance(punto, a + ab * t);
        }

        static float LarghezzaStrada(DatiArredo dati, Vector2 punto, out bool trovata)
        {
            var migliore = float.MaxValue;
            var larghezza = 0f;
            trovata = false;
            foreach (var strada in dati.Pianta.Strade)
            {
                if (strada.Punti == null || strada.Punti.Count < 2) continue;
                for (var i = 0; i + 1 < strada.Punti.Count; i++)
                {
                    var d = DistanzaAlSegmento(punto, strada.Punti[i], strada.Punti[i + 1]);
                    if (d >= migliore) continue;
                    migliore = d;
                    larghezza = strada.Larghezza;
                    trovata = true;
                }
            }
            return larghezza;
        }

        static bool Libero(Contesto c, Vector2 punto, float raggio)
        {
            var passo = Mathf.Max(1f, c.Config.DistanzaTraOggetti);
            var cella = ((int)Mathf.Floor(punto.x / passo), (int)Mathf.Floor(punto.y / passo));
            for (var dx = -1; dx <= 1; dx++)
            for (var dy = -1; dy <= 1; dy++)
            {
                if (!c.Griglia.TryGetValue((cella.Item1 + dx, cella.Item2 + dy), out var vicini)) continue;
                foreach (var altro in vicini)
                {
                    var minimo = raggio + Mathf.Max(altro.Misura.x, altro.Misura.y) * 0.5f + c.Config.DistanzaTraOggetti;
                    if ((altro.Posizione - punto).sqrMagnitude < minimo * minimo) return false;
                }
            }
            return true;
        }

        /// <summary>Un carro è ammesso solo se non supera il tetto e se nessun altro carro è entro la distanza minima.</summary>
        static bool CarroAmmesso(Contesto c, Vector2 punto)
        {
            var quanti = 0;
            var minimo = c.Config.DistanzaMinimaTraCarri * c.Config.DistanzaMinimaTraCarri;
            foreach (var posto in c.Posti)
            {
                if (posto.Tipo != TipoArredo.Carro) continue;
                quanti++;
                if ((posto.Posizione - punto).sqrMagnitude < minimo) return false;
            }
            return quanti < c.Config.MassimoCarri;
        }

        static void Segna(Contesto c, PostoArredo posto)
        {
            c.Posti.Add(posto);
            var passo = Mathf.Max(1f, c.Config.DistanzaTraOggetti);
            var chiave = ((int)Mathf.Floor(posto.Posizione.x / passo), (int)Mathf.Floor(posto.Posizione.y / passo));
            if (!c.Griglia.TryGetValue(chiave, out var lista)) c.Griglia[chiave] = lista = new List<PostoArredo>();
            lista.Add(posto);
        }

        static List<PostoArredo> LungoLeFacciate(Contesto c)
        {
            var config = c.Config;
            var posti = new List<PostoArredo>();
            foreach (var isolato in c.Dati.Citta.Isolati)
            {
                if (isolato.Tipo == TipoIsolato.Massa) continue;
                foreach (var casa in isolato.Case)
                {
                    var stile = SceltaStileCasa.Scegli(casa, casa.Via, c.CittaConfig.Seme, c.Dettagli);
                    var larghezzaPorta = ApertureCasa.LarghezzaPorta(casa.Larghezza, c.CittaConfig);
                    var larghezzaBanco = stile.Porta == TipoPortaCasa.Bottega
                        ? ApertureCasa.LarghezzaBanco(larghezzaPorta, c.Dettagli)
                        : 0f;
                    var centroVietato = Mathf.Max(larghezzaPorta, larghezzaBanco) * 0.5f + config.MargineApertura;
                    var bordo = casa.Larghezza * 0.5f - config.MargineFacciata;
                    if (bordo <= centroVietato + 0.05f) continue;
                    var destra = Vector3.Cross(Vector3.up, casa.Avanti);
                    var intervalli = new[] { (-bordo, -centroVietato), (centroVietato, bordo) };
                    var indiceSlot = 0;
                    foreach (var (da, a) in intervalli)
                    {
                        var lunghezza = a - da;
                        if (lunghezza < 0.25f) continue;
                        var quanti = Mathf.Max(1, Mathf.FloorToInt(lunghezza / config.PassoFacciata));
                        var passo = lunghezza / quanti;
                        for (var k = 0; k < quanti; k++)
                        {
                            var x = da + passo * (k + 0.5f);
                            var seme = Mescola(Mescola(config.Seme, isolato.Indice), casa.Indice * 31 + indiceSlot++);
                            var sulFilo = new Vector3(casa.Origine.x, 0f, casa.Origine.z) + destra * x;
                            var puntoFilo = new Vector2(sulFilo.x, sulFilo.z);
                            var larghezzaStrada = LarghezzaStrada(c.Dati, puntoFilo, out var suStrada);
                            var portico = casa.Portico;
                            if (!portico && (!suStrada || larghezzaStrada <= config.SpazioLiberoMinimo + config.LatoSecchio + 0.1f))
                                continue;
                            var strada = suStrada ? larghezzaStrada : 12f;
                            var posto = Scegli(puntoFilo, casa.Avanti, strada, seme, config,
                                CarroAmmesso(c, puntoFilo), portico);
                            if (posto == null) continue;
                            if (posto.Tipo == TipoArredo.Carro && larghezzaStrada < config.LarghezzaMinimaCarro) continue;
                            if (portico)
                            {
                                var libero = c.CittaConfig.ProfonditaPortico - config.DistaccoFacciata - posto.Misura.y;
                                if (libero < config.SpazioLiberoPortico - 1e-3f) continue;
                                var zLocale = -c.CittaConfig.ProfonditaPortico + config.DistaccoFacciata + posto.Misura.y * 0.5f;
                                var mondo = casa.Origine + casa.Rotazione * new Vector3(x, 0f, zLocale);
                                posto.Posizione = new Vector2(mondo.x, mondo.z);
                            }
                            if (x - posto.Misura.x * 0.5f < da - 1e-3f || x + posto.Misura.x * 0.5f > a + 1e-3f) continue;
                            if (posto.Tipo == TipoArredo.Carro && !CarroAmmesso(c, posto.Posizione)) continue;
                            var raggio = Mathf.Max(posto.Misura.x, posto.Misura.y) * 0.5f;
                            if (VicinoAPuntiVietati(c, posto.Posizione, raggio)) continue;
                            if (portico)
                            {
                                if (ToccIngombriLuoghi(c, posto.Posizione, posto.Misura.y * 0.5f)) continue;
                            }
                            else if (ToccIngombri(c, posto.Posizione, posto.Misura.y * 0.5f)) continue;
                            if (posto.Solido && DentroRiquadri(c, posto.Posizione)) continue;
                            if (!Libero(c, posto.Posizione, raggio)) continue;
                            Segna(c, posto);
                            posti.Add(posto);
                        }
                    }
                }
            }
            return posti;
        }

        static PostoArredo Scegli(Vector2 puntoFilo, Vector3 avanti, float larghezzaStrada, int seme, ConfigArredo config,
            bool carroAmmesso, bool portico)
        {
            var valore = Hash01(seme);
            var tipo = TipoArredo.Secchio;
            var soglia = 0f;
            if (valore < (soglia += config.ProbabilitaBotte)) tipo = TipoArredo.Botte;
            else if (valore < (soglia += config.ProbabilitaCassa)) tipo = TipoArredo.Cassa;
            else if (valore < (soglia += config.ProbabilitaSecchio)) tipo = TipoArredo.Secchio;
            else if (valore < (soglia += config.ProbabilitaPanca)) tipo = TipoArredo.Panca;
            else if (valore < (soglia += config.ProbabilitaCatasta)) tipo = TipoArredo.CatastaLegna;
            else if (valore < (soglia += config.ProbabilitaSacco)) tipo = TipoArredo.SaccoCesta;
            else if (valore < (soglia += config.ProbabilitaCarro)) tipo = carroAmmesso ? TipoArredo.Carro : TipoArredo.Secchio;
            if (tipo == TipoArredo.Carro && larghezzaStrada < config.LarghezzaMinimaCarro) tipo = TipoArredo.Secchio;

            var misura = MisuraDi(tipo, config);
            if (!portico && misura.y > larghezzaStrada - config.SpazioLiberoMinimo - config.DistaccoFacciata)
            {
                tipo = TipoArredo.Secchio;
                misura = MisuraDi(tipo, config);
                if (misura.y > larghezzaStrada - config.SpazioLiberoMinimo - config.DistaccoFacciata) return null;
            }
            var avantiPiano = new Vector2(avanti.x, avanti.z).normalized;
            var centro = puntoFilo + avantiPiano * (misura.y * 0.5f + config.DistaccoFacciata);
            var posto = new PostoArredo
            {
                Tipo = tipo, Posizione = centro, Imbardata = Imbardata(avanti), Misura = misura, Seme = seme,
                Solido = tipo is TipoArredo.Carro or TipoArredo.Pozzo,
                Altezza = tipo == TipoArredo.Carro ? Mathf.Min(config.AltezzaCarro, config.AltezzaMassimaCollider) : AltezzaDi(tipo, config),
            };
            if (tipo is TipoArredo.Botte or TipoArredo.Cassa && Hash01(Mescola(seme, 17)) < config.ProbabilitaGruppo)
            {
                var quanti = 2 + Mathf.FloorToInt(Hash01(Mescola(seme, 23)) * 2f);
                posto.Quantita = Mathf.Clamp(quanti, 2, 3);
                posto.Misura = new Vector2(posto.Misura.x * posto.Quantita * 1.05f, posto.Misura.y);
                posto.Posizione = puntoFilo + avantiPiano * (posto.Misura.y * 0.5f + config.DistaccoFacciata);
                posto.Solido = true;
                posto.Altezza = Mathf.Min(posto.Altezza, config.AltezzaMassimaCollider);
            }
            return posto;
        }

        static Vector2 MisuraDi(TipoArredo tipo, ConfigArredo c) => tipo switch
        {
            TipoArredo.Botte => new Vector2(c.LatoBotte, c.LatoBotte),
            TipoArredo.Cassa => new Vector2(c.LatoCassa, c.ProfonditaCassa),
            TipoArredo.Secchio => new Vector2(c.LatoSecchio, c.LatoSecchio),
            TipoArredo.Panca => new Vector2(c.LunghezzaPanca, c.ProfonditaPanca),
            TipoArredo.CatastaLegna => new Vector2(c.LunghezzaCatasta, c.ProfonditaCatasta),
            TipoArredo.SaccoCesta => new Vector2(c.LarghezzaSacco, c.ProfonditaSacco),
            TipoArredo.Carro => new Vector2(c.LunghezzaCarro, c.LarghezzaCarro),
            TipoArredo.Pozzo => new Vector2(c.LatoPozzo, c.LatoPozzo),
            _ => new Vector2(0.5f, 0.5f),
        };

        static float AltezzaDi(TipoArredo tipo, ConfigArredo c) => tipo switch
        {
            TipoArredo.Botte => c.AltezzaBotte,
            TipoArredo.Cassa => c.AltezzaCassa,
            TipoArredo.Secchio => c.AltezzaSecchio,
            TipoArredo.Panca => c.AltezzaPanca,
            TipoArredo.CatastaLegna => c.AltezzaCatasta,
            TipoArredo.SaccoCesta => c.AltezzaSacco,
            TipoArredo.Carro => c.AltezzaCarro,
            TipoArredo.Pozzo => c.AltezzaColliderPozzo,
            _ => 1f,
        };

        static IEnumerable<PostoArredo> Edicole(Contesto c)
        {
            var config = c.Config;
            var ultimi = new List<Vector2>();
            foreach (var lume in c.Dati.Lumi)
            {
                if (lume.Tipo != TipoLuce.Lume) continue;
                var punto = new Vector2(lume.Posizione.x, lume.Posizione.z);
                if (VicinoAPuntiVietati(c, punto)) continue;
                if (ultimi.Any(u => (u - punto).sqrMagnitude < config.DistanzaTraLumi * config.DistanzaTraLumi)) continue;
                if (!TrovaCasaLume(c, lume, out var casa, out var stile, out var xLocale)) continue;
                var aperture = ApertureCasa.Aperture(casa, stile, c.CittaConfig, c.Dettagli);
                var larghezza = FormeArredo.LarghezzaTotaleEdicola(config);
                var altezza = FormeArredo.AltezzaTotaleEdicola(config);
                var x0 = xLocale - larghezza * 0.5f;
                var x1 = xLocale + larghezza * 0.5f;
                var trovata = false;
                var quota = 0f;
                for (var tentativo = 0; tentativo < config.TentativiEdicola; tentativo++)
                {
                    var q = config.QuotaEdicola + tentativo * config.PassoEdicola;
                    if (q + altezza > c.CittaConfig.AltezzaPortico - 0.12f) break;
                    if (ApertureCasa.ToccaEdicola(aperture, x0, x1, q, q + altezza, c.Dettagli)) continue;
                    trovata = true;
                    quota = q;
                    break;
                }
                if (!trovata) continue;
                ultimi.Add(punto);
                yield return new PostoArredo
                {
                    Tipo = TipoArredo.Edicola, Posizione = punto, Imbardata = Imbardata(lume.Avanti),
                    Solido = false, Misura = new Vector2(config.LarghezzaEdicola, config.SporgenzaEdicola),
                    Altezza = config.AltezzaEdicola, Quota = quota, Seme = 0,
                };
            }
        }

        static bool TrovaCasaLume(Contesto c, PostoLuce lume, out Casa casa, out StileCasa stile, out float xLocale)
        {
            casa = null;
            stile = null;
            xLocale = 0f;
            foreach (var isolato in c.Dati.Citta.Isolati)
            foreach (var candidata in isolato.Case)
            {
                var locale = Quaternion.Inverse(candidata.Rotazione) * (lume.Posizione - candidata.Origine);
                var attesoZ = candidata.Portico ? -c.CittaConfig.ProfonditaPortico : 0f;
                if (Mathf.Abs(locale.z - attesoZ) > 0.6f) continue;
                if (Mathf.Abs(locale.x) > candidata.Larghezza * 0.5f + 0.05f) continue;
                if (Vector3.Dot(candidata.Avanti.normalized, lume.Avanti.normalized) < 0.9f) continue;
                casa = candidata;
                stile = SceltaStileCasa.Scegli(candidata, candidata.Via, c.CittaConfig.Seme, c.Dettagli);
                xLocale = locale.x;
                return true;
            }
            return false;
        }

        static IEnumerable<PostoArredo> Stenditoi(Contesto c)
        {
            foreach (var tintoria in c.Dati.Tintorie)
            {
                var posto = StenditoioPer(c, tintoria);
                if (posto == null) continue;
                Segna(c, posto);
                yield return posto;
            }
        }

        /// <summary>
        /// Il primo posto attorno alla tintoria che non tocca i punti vietati, il canale, le vasche, il casotto e
        /// gli altri ingombri: il lato del cortile e i due capi, a più distacchi. Il lato del canale non si prova.
        /// Se nessun posto va bene la tintoria resta senza stenditoio.
        /// </summary>
        static PostoArredo StenditoioPer(Contesto c, Tintoria tintoria)
        {
            var config = c.Config;
            var lungo = tintoria.Lungo.sqrMagnitude > 1e-6f ? tintoria.Lungo.normalized : Vector2.right;
            var lato = tintoria.Lato.sqrMagnitude > 1e-6f ? tintoria.Lato.normalized : Vector2.up;
            var direzioni = new[] { lato, lungo, -lungo };
            foreach (var direzione in direzioni)
            {
                var estensione = Estensione(tintoria.Impronta, tintoria.Centro, direzione);
                for (var tentativo = 0; tentativo < config.TentativiStenditoi; tentativo++)
                {
                    var distanza = estensione + config.DistaccoStenditoi + config.PassoStenditoi * tentativo;
                    var centro = tintoria.Centro + direzione * distanza;
                    if (!StenditoioLibero(c, tintoria, centro)) continue;
                    return new PostoArredo
                    {
                        Tipo = TipoArredo.Stenditoi, Posizione = centro, Imbardata = Imbardata(lungo),
                        Solido = false, Misura = new Vector2(0.8f, config.LunghezzaStenditoi),
                        Altezza = config.AltezzaStenditoi,
                    };
                }
            }
            return null;
        }

        static float Estensione(IReadOnlyList<Vector2> impronta, Vector2 centro, Vector2 direzione)
        {
            var massimo = 0f;
            foreach (var punto in impronta) massimo = Mathf.Max(massimo, Vector2.Dot(punto - centro, direzione));
            return massimo > 0f ? massimo : EstensioneTintoriaMinima;
        }

        static bool StenditoioLibero(Contesto c, Tintoria tintoria, Vector2 centro)
        {
            var config = c.Config;
            var raggio = Mathf.Max(0.8f, config.LunghezzaStenditoi) * 0.5f;
            if (VicinoAPuntiVietati(c, centro, raggio)) return false;
            if (ToccIngombri(c, centro, RaggioStenditoi)) return false;
            foreach (var vasca in tintoria.Vasche)
                if (VicinoAlPoligono(vasca, centro, config.MargineStenditoi)) return false;
            if (VicinoAlPoligono(tintoria.Casotto, centro, config.MargineStenditoi)) return false;
            return Libero(c, centro, raggio);
        }

        static bool VicinoAlPoligono(IReadOnlyList<Vector2> poligono, Vector2 punto, float margine)
        {
            if (poligono == null || poligono.Count < 3) return false;
            return Geometria2D.Contiene(poligono, punto) || DistanzaAlPoligono(poligono, punto) < margine;
        }

        static IEnumerable<PostoArredo> Pozzi(Contesto c)
        {
            var config = c.Config;
            foreach (var isolato in c.Dati.Citta.Isolati)
            {
                if (isolato.Tipo != TipoIsolato.Convento) continue;
                if (isolato.Cortile == null || isolato.Cortile.Count < 3) continue;
                if (Geometria2D.Area(isolato.Cortile) < config.AreaMinimaPozzo) continue;
                var dentro = Geometria2D.Contiene(isolato.Cortile, Geometria2D.Baricentro(isolato.Cortile))
                    ? Geometria2D.Baricentro(isolato.Cortile)
                    : Geometria2D.PuntoInterno(isolato.Cortile);
                var pozzo = PozzoIn(c, dentro, config.Seme + isolato.Indice);
                if (pozzo != null) yield return pozzo;
            }
            foreach (var piazza in c.Dati.Pianta.Piazze)
            {
                if (piazza.Punti == null || piazza.Punti.Count < 3) continue;
                var area = Geometria2D.Area(piazza.Punti);
                if (area < config.AreaMinimaPozzo || area > config.AreaMassimaPiazzetta) continue;
                var dentro = Geometria2D.PuntoInterno(piazza.Punti);
                var pozzo = PozzoIn(c, dentro, config.Seme + piazza.Nome.Length);
                if (pozzo != null) yield return pozzo;
            }
        }

        static PostoArredo PozzoIn(Contesto c, Vector2 punto, int seme)
        {
            var config = c.Config;
            var raggio = config.LatoPozzo * 0.5f;
            if (VicinoAPuntiVietati(c, punto, raggio)) return null;
            if (ToccIngombri(c, punto, raggio)) return null;
            if (DentroRiquadri(c, punto)) return null;
            if (c.Posti.Any(p => p.Tipo == TipoArredo.Pozzo && (p.Posizione - punto).sqrMagnitude < 9f)) return null;
            return new PostoArredo
            {
                Tipo = TipoArredo.Pozzo, Posizione = punto, Imbardata = Hash01(seme) * 90f, Solido = true,
                Misura = new Vector2(config.LatoPozzo, config.LatoPozzo), Altezza = config.AltezzaColliderPozzo, Seme = seme,
            };
        }

        static IEnumerable<PostoArredo> PanniStesi(Contesto c)
        {
            var config = c.Config;
            var quanti = 0;
            var indiceStrada = 0;
            foreach (var strada in c.Dati.Pianta.Strade)
            {
                indiceStrada++;
                if (strada.Punti == null || strada.Punti.Count < 2) continue;
                if (strada.Larghezza < config.LarghezzaMinimaPanni || strada.Larghezza > config.LarghezzaMassimaPanni) continue;
                for (var i = 0; i + 1 < strada.Punti.Count && quanti < config.MassimoPanni; i++)
                {
                    var a = strada.Punti[i];
                    var b = strada.Punti[i + 1];
                    var lunghezza = Vector2.Distance(a, b);
                    if (lunghezza < 1f) continue;
                    var lungo = (b - a) / lunghezza;
                    var normale = new Vector2(lungo.y, -lungo.x);
                    var partenza = Mathf.Min(lunghezza * 0.5f, 6f + ((indiceStrada * 7 + i * 11) % 9));
                    for (var s = partenza; s <= lunghezza - 4f && quanti < config.MassimoPanni; s += config.PassoPanni)
                    {
                        var punto = a + lungo * s;
                        if (VicinoAPuntiVietati(c, punto)) continue;
                        if (ToccIngombri(c, punto, 0.5f)) continue;
                        var dPositivo = DistanzaAlMuro(c, punto, normale, config.DistanzaMassimaMuroPanni);
                        var dNegativo = DistanzaAlMuro(c, punto, -normale, config.DistanzaMassimaMuroPanni);
                        if (dPositivo < 0f || dNegativo < 0f) continue;
                        var corda = dPositivo + dNegativo;
                        if (corda > config.LarghezzaMassimaCordaPanni || corda < 1.2f) continue;
                        var centro = punto + normale * ((dPositivo - dNegativo) * 0.5f);
                        var posto = new PostoArredo
                        {
                            Tipo = TipoArredo.PanniStesi, Posizione = centro, Imbardata = Imbardata(lungo), Solido = false,
                            Misura = new Vector2(corda, 0.2f), Altezza = config.AltezzaPanniStesi,
                            Seme = Mescola(config.Seme, indiceStrada * 53 + i * 7 + Mathf.RoundToInt(s)),
                        };
                        Segna(c, posto);
                        quanti++;
                        yield return posto;
                    }
                }
            }
        }

        static float DistanzaAlMuro(Contesto c, Vector2 origine, Vector2 direzione, float massimo)
        {
            var minima = float.MaxValue;
            foreach (var poligono in c.CaseIngombro)
            {
                for (var i = 0; i < poligono.Count; i++)
                {
                    var a = poligono[i];
                    var b = poligono[(i + 1) % poligono.Count];
                    if (!IntersezioneRaggio(origine, direzione, a, b, out var t)) continue;
                    if (t <= 0.02f || t > massimo) continue;
                    if (t < minima) minima = t;
                }
            }
            return minima == float.MaxValue ? -1f : minima;
        }

        static bool IntersezioneRaggio(Vector2 origine, Vector2 direzione, Vector2 a, Vector2 b, out float t)
        {
            t = 0f;
            var e = b - a;
            var den = direzione.x * e.y - direzione.y * e.x;
            if (Mathf.Abs(den) < 1e-7f) return false;
            var ao = a - origine;
            t = (ao.x * e.y - ao.y * e.x) / den;
            var u = (ao.x * direzione.y - ao.y * direzione.x) / den;
            return t >= 0f && u >= -1e-4f && u <= 1f + 1e-4f;
        }
    }
}
