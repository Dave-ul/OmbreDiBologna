using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I posti della missione 1 in Bologna 1506, in metri di scena (x, y, z).</summary>
    public sealed class PostiMissioneBologna
    {
        public Vector3 Bandi;
        public Vector3 SerAnselmoPartenza;
        public Vector3[] TappeSerAnselmo = Array.Empty<Vector3>();
        public Vector3 ArrivoSerAnselmo;
        public Vector3 TettiTintori;
        public Vector3 Nerina;
        public Vector3 PartenzaLucio;
        public TappaRonda[][] Ronde = Array.Empty<TappaRonda[]>();
        public Vector3 CentroPiazza;
    }

    /// <summary>
    /// Dove mettere la missione 1 sulla pianta vera: i bandi davanti alla facciata del Podestà, ser Anselmo che parte da lì,
    /// attraversa la piazza e arriva davanti a una casa dall'altra parte, i tetti della casa più vicina alla tintoria più vicina
    /// alla piazza (o alla piazza stessa, se il 1506 non ne ha), Nerina lì sopra, Lucio poco più a sud del centro e quattro ronde
    /// brevi attorno alla piazza. Tutto in pianta, come le distanze delle missioni.
    /// </summary>
    public static class PianoMissioneBologna
    {
        public const string NomePiazza = "Piazza Maggiore";
        public const string NomePodesta = "Palazzo del Podestà";

        /// <summary>I bandi stanno davanti alla facciata, sotto il portico, non dentro il palazzo.</summary>
        public const float DistanzaBandiDallaFacciata = 1.5f;
        /// <summary>L'arrivo di ser Anselmo è sulla strada, davanti alla facciata di una casa.</summary>
        public const float DistanzaArrivoDallaCasa = 1.5f;

        /// <summary>Le ronde stanno almeno la distanza di vista delle guardie più questo margine da bandi e cammino di ser Anselmo.</summary>
        public const float MargineRonde = 2f;
        /// <summary>Margine attorno ai posti della missione per l'area della NavMesh: lo spazio che serve alle guardie per girare (m).</summary>
        public const float MargineAreaNavMesh = 10f;

        const float ScostamentoNotaio = 1.6f;
        const float DistanzaArrivoDalCentro = 20f;
        const float RaggioRonda = 4f;
        const float InizioRonda = 45f;
        const float SostaRonda = 2f;
        const float NumeroRonde = 4f;
        const float LatiRonda = 4f;
        const float MargineDalBordoPiazza = 1.5f;
        const float MargineDalBordoRonde = 4f;
        const float PassoGrigliaRonde = 2f;
        const float PassoCampioneCammino = 1.5f;
        const float BonusRonde = 1000f;
        const float ScostamentoNerina = 1.2f;
        const float MargineSulColmo = 0.15f;
        const float DistanzaMinimaTraTappe = 1f;

        public static PostiMissioneBologna Calcola(ImprontaLuogo podesta, IReadOnlyList<TracciatoPianta> piazze, CittaStorica citta,
            Opifici opifici, ConfigCitta config, float distanzaVista)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var case_ = Case(citta);
            var piazza = Trova(piazze, NomePiazza) ?? Trova(piazze, null);
            var centro = CentroPiazza(piazze);
            var limiti = Limiti(piazza, centro);
            var bandi = podesta.Facciata + podesta.Avanti * DistanzaBandiDallaFacciata;
            var notaio = bandi + podesta.Destra * ScostamentoNotaio;
            var (arrivo, casaArrivo) = Arrivo(case_, centro, bandi, podesta);
            var (tetti, nerina) = Tetti(case_, centro, opifici, config);
            var tappe = Tappe(notaio, limiti, arrivo);
            return new PostiMissioneBologna
            {
                Bandi = A3(bandi),
                SerAnselmoPartenza = A3(notaio),
                TappeSerAnselmo = tappe,
                ArrivoSerAnselmo = A3(arrivo),
                TettiTintori = tetti,
                Nerina = nerina,
                // Sul tetto di una casa affacciata sulla piazza, non in mezzo alle ronde: la missione si apre con una discesa.
                PartenzaLucio = Colmo(PiuVicinaTranne(case_, centro, casaArrivo), config),
                Ronde = Ronde(limiti, bandi, Campiona(tappe), distanzaVista),
                CentroPiazza = A3(centro),
            };
        }

        /// <summary>I limiti della piazza in pianta (x, z).</summary>
        static (Vector2 min, Vector2 max) Limiti(TracciatoPianta piazza, Vector2 centro)
        {
            if (piazza == null || piazza.Punti.Count == 0) return (centro - Vector2.one * 15f, centro + Vector2.one * 15f);
            var min = piazza.Punti[0];
            var max = piazza.Punti[0];
            foreach (var punto in piazza.Punti)
            {
                min = Vector2.Min(min, punto);
                max = Vector2.Max(max, punto);
            }
            return (min, max);
        }

        /// <summary>
        /// L'area della NavMesh che copre tutti i posti dove camminano ser Anselmo e le guardie: bandi, cammino, arrivo, partenza
        /// di Lucio e ronde, più <see cref="MargineAreaNavMesh"/>. A scala 1 la piazza è grande il doppio e un lato fisso lasciava
        /// le ronde fuori dalla NavMesh, ferme.
        /// </summary>
        public static (Vector3 Centro, float Lato) AreaNavMesh(PostiMissioneBologna piano)
        {
            if (piano == null) return (Vector3.zero, 0f);
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            void Segna(Vector3 punto)
            {
                var p = new Vector2(punto.x, punto.z);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Segna(piano.Bandi);
            Segna(piano.SerAnselmoPartenza);
            Segna(piano.ArrivoSerAnselmo);
            Segna(piano.PartenzaLucio);
            Segna(piano.CentroPiazza);
            foreach (var tappa in piano.TappeSerAnselmo) Segna(tappa);
            foreach (var ronda in piano.Ronde)
                foreach (var tappa in ronda) Segna(tappa.Posizione);
            var centro = (min + max) * 0.5f;
            var lato = Mathf.Max(max.x - min.x, max.y - min.y) + MargineAreaNavMesh * 2f;
            return (new Vector3(centro.x, 0f, centro.y), lato);
        }

        /// <summary>Gli errori dei dati della missione per Bologna: vuoto se ogni bersaglio ha un posto in città.</summary>
        public static List<string> Verifica(Missione missione, PostiMissioneBologna piano)
        {
            var errori = new List<string>();
            if (missione == null)
            {
                errori.Add("Manca la missione.");
                return errori;
            }
            errori.AddRange(missione.Valida());
            var noti = new HashSet<string>
            {
                MissioniDelGioco.BandiPiazzaMaggiore, MissioniDelGioco.SerAnselmo, MissioniDelGioco.TettiTintori, MissioniDelGioco.Nerina,
            };
            if (missione.Obiettivi != null)
                foreach (var obiettivo in missione.Obiettivi)
                    if (obiettivo != null && obiettivo.VuoleBersaglio && !noti.Contains(obiettivo.IdBersaglio))
                        errori.Add($"L'obiettivo {obiettivo.Tipo} punta a \"{obiettivo.IdBersaglio}\", che Bologna 1506 non ha.");
            if (piano == null)
            {
                errori.Add("Manca il piano dei posti.");
                return errori;
            }
            if (piano.TappeSerAnselmo.Length < 2) errori.Add("Ser Anselmo non ha un cammino.");
            if (piano.Ronde.Length == 0) errori.Add("Non ci sono ronde di guardie.");
            return errori;
        }

        static List<Casa> Case(CittaStorica citta)
        {
            var case_ = new List<Casa>();
            if (citta != null)
                foreach (var isolato in citta.Isolati)
                    if (isolato != null && isolato.Case != null)
                        case_.AddRange(isolato.Case);
            if (case_.Count == 0) throw new InvalidOperationException("Bologna 1506 non ha case: la missione non ha dove arrivare.");
            return case_;
        }

        static Vector2 CentroPiazza(IReadOnlyList<TracciatoPianta> piazze)
        {
            var scelta = Trova(piazze, NomePiazza) ?? Trova(piazze, null);
            return scelta != null && scelta.Punti.Count >= 3 ? Geometria2D.Baricentro(scelta.Punti) : Vector2.zero;
        }

        static TracciatoPianta Trova(IReadOnlyList<TracciatoPianta> piazze, string nome)
        {
            if (piazze == null) return null;
            for (var i = 0; i < piazze.Count; i++)
            {
                var piazza = piazze[i];
                if (piazza == null || piazza.Punti.Count < 3) continue;
                if (nome == null || piazza.Nome == nome) return piazza;
            }
            return null;
        }

        /// <summary>La casa dall'altra parte della piazza rispetto ai bandi: ser Anselmo attraversa e si ferma davanti.</summary>
        static (Vector2, Casa) Arrivo(List<Casa> case_, Vector2 centro, Vector2 bandi, ImprontaLuogo podesta)
        {
            var verso = centro - bandi;
            if (verso.sqrMagnitude < 1e-4f) verso = podesta.Avanti;
            var mira = centro + verso.normalized * DistanzaArrivoDalCentro;
            var casa = PiuVicina(case_, mira, false);
            var arrivo = new Vector2(casa.Origine.x, casa.Origine.z) + new Vector2(casa.Avanti.x, casa.Avanti.z) * DistanzaArrivoDallaCasa;
            return (arrivo, casa);
        }

        /// <summary>Il colmo della casa più vicina alla tintoria più vicina alla piazza; Nerina poco di lato, sulla stessa quota.</summary>
        static (Vector3, Vector3) Tetti(List<Casa> case_, Vector2 centro, Opifici opifici, ConfigCitta config)
        {
            var riferimento = centro;
            if (opifici != null && opifici.Tintorie.Count > 0) riferimento = TintoriaPiuVicina(opifici.Tintorie, centro);
            var casa = PiuVicina(case_, riferimento, true);
            var tetti = Colmo(casa, config);
            var destra = new Vector3(casa.Destra.x, 0f, casa.Destra.z);
            return (tetti, tetti + destra * ScostamentoNerina);
        }

        /// <summary>Il colmo del tetto: la quota della facciata più la salita della falda fino a metà profondità.</summary>
        /// <summary>
        /// L'imbardata con cui si apre la missione: verso i bandi, ma puntando anche il centro della piazza. La linea
        /// diretta per i bandi passa dietro la casa d'angolo e la telecamera vedrebbe un muro; la piazza resta nel campo.
        /// </summary>
        public static float ImbardataDiPartenza(PostiMissioneBologna piano)
        {
            var meta = (piano.Bandi + piano.CentroPiazza) * 0.5f;
            return Mathf.Atan2(meta.x - piano.PartenzaLucio.x, meta.z - piano.PartenzaLucio.z) * Mathf.Rad2Deg;
        }

        public static Vector3 Colmo(Casa casa, ConfigCitta config)
        {
            if (casa == null) throw new ArgumentNullException(nameof(casa));
            if (config == null) throw new ArgumentNullException(nameof(config));
            var mezzo = casa.Profondita * 0.5f;
            var colmo = new Vector2(casa.Origine.x, casa.Origine.z) - new Vector2(casa.Avanti.x, casa.Avanti.z) * mezzo;
            var quota = casa.AltezzaFacciata + Mathf.Tan(config.PendenzaFalde * Mathf.Deg2Rad) * mezzo + MargineSulColmo;
            return A3(colmo, quota);
        }

        static Vector2 TintoriaPiuVicina(List<Tintoria> tintorie, Vector2 centro)
        {
            var migliore = centro;
            var minima = float.PositiveInfinity;
            foreach (var tintoria in tintorie)
            {
                if (tintoria == null) continue;
                var distanza = (tintoria.Centro - centro).sqrMagnitude;
                if (distanza >= minima) continue;
                minima = distanza;
                migliore = tintoria.Centro;
            }
            return migliore;
        }

        static Casa PiuVicina(List<Casa> case_, Vector2 punto, bool centroCasa) => PiuVicinaTranne(case_, punto, null, centroCasa);

        static Casa PiuVicinaTranne(List<Casa> case_, Vector2 punto, Casa esclusa, bool centroCasa = true)
        {
            Casa migliore = null;
            var minima = float.PositiveInfinity;
            foreach (var casa in case_)
            {
                if (casa == null || casa == esclusa) continue;
                var dove = centroCasa
                    ? new Vector2(casa.Origine.x, casa.Origine.z) - new Vector2(casa.Avanti.x, casa.Avanti.z) * (casa.Profondita * 0.5f)
                    : new Vector2(casa.Origine.x, casa.Origine.z);
                var distanza = (dove - punto).sqrMagnitude;
                if (distanza >= minima) continue;
                minima = distanza;
                migliore = casa;
            }
            if (migliore != null) return migliore;
            foreach (var casa in case_)
                if (casa != null) return casa;
            return null;
        }

        /// <summary>
        /// Dai bandi lungo la facciata e poi giù per il lato ovest della piazza fino alla casa: il cammino non passa in mezzo
        /// alle ronde, che se no vedrebbero ser Anselmo (e lì vicino Lucio) per tutta la traversata.
        /// </summary>
        static Vector3[] Tappe(Vector2 notaio, (Vector2 min, Vector2 max) limiti, Vector2 arrivo)
        {
            var ovest = new Vector2(limiti.min.x + MargineDalBordoPiazza, notaio.y);
            var oltre = new Vector2(limiti.min.x + MargineDalBordoPiazza, arrivo.y);
            var punti = new List<Vector2> { notaio, ovest, oltre, arrivo };
            var tappe = new List<Vector3>(punti.Count);
            foreach (var punto in punti)
            {
                var tappa = A3(punto);
                if (tappe.Count > 0 && Vector3.Distance(tappe[^1], tappa) < DistanzaMinimaTraTappe) continue;
                tappe.Add(tappa);
            }
            if (tappe.Count == 0) tappe.Add(A3(arrivo));
            else tappe[^1] = A3(arrivo);
            return tappe.ToArray();
        }

        /// <summary>
        /// Quattro ronde corte nel posto della piazza più lontano dai bandi e dal cammino di ser Anselmo, girate nel senso del
        /// cammino. Devono restare fuori dalla distanza di vista delle guardie (più <see cref="MargineRonde"/>): se no Lucio
        /// all'ascolto viene visto e la missione fallisce. Lati paralleli ai lati della piazza, così la guardia non guarda la
        /// facciata dei bandi di traverso per tutto il lato.
        /// </summary>
        static TappaRonda[][] Ronde((Vector2 min, Vector2 max) limiti, Vector2 bandi, IReadOnlyList<Vector2> cammino,
            float distanzaVista)
        {
            var centro = CentroRonde(limiti, bandi, cammino, distanzaVista);
            var ronde = new TappaRonda[(int)NumeroRonde][];
            for (var i = 0; i < ronde.Length; i++)
            {
                var a = centro + Direzione(InizioRonda + i / LatiRonda * 360f) * RaggioRonda;
                var b = centro + Direzione(InizioRonda + (i + 1f) / LatiRonda * 360f) * RaggioRonda;
                ronde[i] = new[] { Tappa(a, Imbardata(a, b)), Tappa(b, Imbardata(b, a)) };
            }
            return ronde;
        }

        /// <summary>Il centro del quadrato di ronde più lontano dai bandi e dal cammino di ser Anselmo (scontando il raggio).</summary>
        static Vector2 CentroRonde((Vector2 min, Vector2 max) limiti, Vector2 bandi, IReadOnlyList<Vector2> cammino,
            float distanzaVista)
        {
            var migliore = (limiti.min + limiti.max) * 0.5f;
            var miglioreDistanza = float.NegativeInfinity;
            var necessaria = distanzaVista + MargineRonde;
            for (var x = limiti.min.x + MargineDalBordoRonde; x <= limiti.max.x - MargineDalBordoRonde; x += PassoGrigliaRonde)
            for (var z = limiti.min.y + MargineDalBordoRonde; z <= limiti.max.y - MargineDalBordoRonde; z += PassoGrigliaRonde)
            {
                var centro = new Vector2(x, z);
                var distanza = DistanzaDaiBersagli(centro, bandi, cammino) - RaggioRonda;
                // Prima i centri che bastano, poi il più lontano di quelli.
                if (distanza >= necessaria) distanza += BonusRonde;
                if (distanza <= miglioreDistanza) continue;
                miglioreDistanza = distanza;
                migliore = centro;
            }
            return migliore;
        }

        /// <summary>
        /// La distanza minima fra una tappa di ronda e i bandi o il cammino di ser Anselmo: deve superare la distanza di vista
        /// delle guardie più <see cref="MargineRonde"/>, se no all'ascolto Lucio viene visto.
        /// </summary>
        public static float DistanzaMinimaRonde(PostiMissioneBologna piano)
        {
            if (piano == null) return 0f;
            var bandi = InPianta(piano.Bandi);
            var cammino = Campiona(piano.TappeSerAnselmo);
            var minima = float.PositiveInfinity;
            foreach (var ronda in piano.Ronde)
                foreach (var tappa in ronda)
                {
                    var punto = InPianta(tappa.Posizione);
                    minima = Mathf.Min(minima, Vector2.Distance(punto, bandi));
                    foreach (var campione in cammino) minima = Mathf.Min(minima, Vector2.Distance(punto, campione));
                }
            return float.IsInfinity(minima) ? 0f : minima;
        }

        /// <summary>La distanza del punto dal più vicino fra i bandi e i punti del cammino.</summary>
        static float DistanzaDaiBersagli(Vector2 punto, Vector2 bandi, IReadOnlyList<Vector2> cammino)
        {
            var minima = Vector2.Distance(punto, bandi);
            for (var i = 0; i < cammino.Count; i++) minima = Mathf.Min(minima, Vector2.Distance(punto, cammino[i]));
            return minima;
        }

        /// <summary>Il cammino spezzato in punti ravvicinati, per misurare le distanze anche in mezzo ai lati.</summary>
        static List<Vector2> Campiona(IReadOnlyList<Vector3> tappe)
        {
            var punti = new List<Vector2>();
            if (tappe == null || tappe.Count == 0) return punti;
            var precedente = InPianta(tappe[0]);
            punti.Add(precedente);
            for (var i = 1; i < tappe.Count; i++)
            {
                var arrivo = InPianta(tappe[i]);
                var passi = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(precedente, arrivo) / PassoCampioneCammino));
                for (var passo = 1; passo <= passi; passo++) punti.Add(Vector2.Lerp(precedente, arrivo, passo / (float)passi));
                precedente = arrivo;
            }
            return punti;
        }

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);

        static TappaRonda Tappa(Vector2 punto, float imbardata) =>
            new() { Posizione = A3(punto), Sosta = SostaRonda, Orienta = true, Imbardata = imbardata };

        static float Imbardata(Vector2 da, Vector2 a) => Mathf.Atan2(a.x - da.x, a.y - da.y) * Mathf.Rad2Deg;

        static Vector2 Direzione(float azimut)
        {
            var radianti = azimut * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radianti), Mathf.Cos(radianti));
        }

        static Vector3 A3(Vector2 punto, float quota = 0f) => new(punto.x, quota, punto.y);
    }
}
