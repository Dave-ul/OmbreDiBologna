using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I dettagli di un corpo d'angolo: su ogni tratto di facciata le stesse finestre, davanzali, archivolti,
    /// porta o bottega e gronda, con lo stile scelto una volta per tutto il corpo. Le coordinate dei pezzi
    /// sono nello spazio locale del corpo (origine a terra al baricentro del contorno, come la radice di
    /// CostruttoreCorpi).
    /// </summary>
    public static class DettagliCorpo
    {
        public static List<DettaglioMesh> Crea(CorpoAngolo corpo, StileCasa stile, ConfigCitta citta, ConfigDettagli config)
        {
            if (corpo == null) throw new ArgumentException("Manca il corpo d'angolo.");
            if (stile == null) throw new ArgumentException("Manca lo stile del corpo.");
            if (citta == null) throw new ArgumentException("Manca la configurazione della città.");
            if (config == null) throw new ArgumentException("Manca la configurazione dei dettagli.");
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("ConfigDettagli non valida: " + string.Join("; ", errori));
            var risultati = new List<DettaglioMesh>();
            if (corpo.SullaStrada == null || corpo.SullaStrada.Count == 0) return risultati;
            var centro = Geometria2D.Baricentro(corpo.Contorno);
            foreach (var tratto in corpo.SullaStrada)
            {
                var lunghezza = Vector2.Distance(tratto.A, tratto.B) - citta.SpazioTraCornici;
                if (lunghezza < 2f) continue;
                var locali = new List<DettaglioMesh>();
                DettagliCasa.AggiungiFacciata(locali, lunghezza, corpo.Piani, corpo.AltezzaFacciata, false, stile, citta, config);
                var d = (tratto.B - tratto.A).normalized;
                var fuori = new Vector2(d.y, -d.x);
                var medio = (tratto.A + tratto.B) * 0.5f - centro;
                foreach (var pezzo in locali) risultati.Add(Trasforma(pezzo, medio, d, fuori));
            }
            // I lati verso orti e cortili non restano ciechi: poche finestre piccole, senza appigli nuovi.
            for (var i = 0; i < corpo.Contorno.Count; i++)
            {
                var a = corpo.Contorno[i];
                var b = corpo.Contorno[(i + 1) % corpo.Contorno.Count];
                if (SuStrada(a, b, corpo.SullaStrada)) continue;
                var lunghezza = Vector2.Distance(a, b);
                if (lunghezza < 2.5f) continue;
                var locali = new List<DettaglioMesh>();
                AggiungiFinestreCieche(locali, lunghezza, corpo.Piani, citta, config);
                var d = (b - a).normalized;
                var fuori = new Vector2(d.y, -d.x);
                var medio = (a + b) * 0.5f - centro;
                foreach (var pezzo in locali) risultati.Add(Trasforma(pezzo, medio, d, fuori));
            }
            return risultati;
        }

        const float PassoFinestreCieche = 6f;
        const float FattoreFinestraCieca = 0.72f;
        const float LarghezzaMinimaFinestraCieca = 2.5f;

        static bool SuStrada(Vector2 a, Vector2 b, List<TrattoFacciata> tratti)
        {
            const float tolleranza = 0.08f;
            foreach (var t in tratti)
                if ((Vector2.Distance(a, t.A) < tolleranza && Vector2.Distance(b, t.B) < tolleranza) ||
                    (Vector2.Distance(a, t.B) < tolleranza && Vector2.Distance(b, t.A) < tolleranza)) return true;
            return false;
        }

        static void AggiungiFinestreCieche(List<DettaglioMesh> pezzi, float lunghezza, int piani, ConfigCitta citta, ConfigDettagli config)
        {
            var quante = Mathf.Max(1, Mathf.RoundToInt(lunghezza / PassoFinestreCieche));
            var centri = Ripartizione.Centri(lunghezza, quante);
            var larghezza = citta.LarghezzaFinestra * FattoreFinestraCieca;
            var altezza = citta.AltezzaFinestra * FattoreFinestraCieca;
            for (var piano = 0; piano < piani; piano++)
            {
                var pavimento = piano == 0 ? 0f : citta.AltezzaPortico + (piano - 1) * citta.AltezzaPiano;
                var davanzale = pavimento + citta.AltezzaDavanzale;
                for (var i = 0; i < centri.Length; i++)
                {
                    var finestra = new DettaglioMesh
                    {
                        Nome = $"Finestra cortile corpo {piano}-{i}", Ruolo = RuoloMateriale.Atlante,
                        Riquadro = AtlanteEdifici.FinestraArcoRibassato, Dettaglio = false,
                    };
                    GeometriaDettagli.PannelloAtlante(finestra.Dati, centri[i] - larghezza * 0.5f,
                        centri[i] + larghezza * 0.5f, davanzale, davanzale + altezza, config.RilievoPannello);
                    pezzi.Add(finestra);
                }
            }
        }

        /// <summary>
        /// Porta un pezzo dalla facciata locale (X lungo la facciata, Z verso la strada) nello spazio del corpo:
        /// l'asse X locale diventa -d (in modo destro con Y alto e Z verso fuori), Z locale diventa la normale esterna.
        /// </summary>
        static DettaglioMesh Trasforma(DettaglioMesh pezzo, Vector2 medio, Vector2 d, Vector2 fuori)
        {
            var mesh = new DatiMesh();
            var vertici = pezzo.Dati.Vertici;
            var normali = pezzo.Dati.Normali;
            var uv = pezzo.Dati.Uv;
            var indiceVertice = 0;
            var triangoli = pezzo.Dati.Triangoli;
            for (var t = 0; t + 2 < triangoli.Count; t += 3)
            {
                var a = triangoli[t];
                var b = triangoli[t + 1];
                var c = triangoli[t + 2];
                var pa = Punto(vertici[a], medio, d, fuori);
                var pb = Punto(vertici[b], medio, d, fuori);
                var pc = Punto(vertici[c], medio, d, fuori);
                var normale = Normale(normali[a], d, fuori);
                mesh.Triangolo(pa, pb, pc, normale, uv[a], uv[b], uv[c]);
            }
            return new DettaglioMesh
            {
                Nome = pezzo.Nome, Ruolo = pezzo.Ruolo, Riquadro = pezzo.Riquadro, SulTetto = pezzo.SulTetto, Dettaglio = pezzo.Dettaglio,
                SulCortile = pezzo.SulCortile, Dati = mesh,
            };
        }

        static Vector3 Punto(Vector3 p, Vector2 medio, Vector2 d, Vector2 fuori) =>
            new(medio.x - d.x * p.x + fuori.x * p.z, p.y, medio.y - d.y * p.x + fuori.y * p.z);

        static Vector3 Normale(Vector3 n, Vector2 d, Vector2 fuori) =>
            new(-d.x * n.x + fuori.x * n.z, n.y, -d.y * n.x + fuori.y * n.z);
    }
}
