using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il corpo vestito ricavato dal corpo nudo (prompt 9.4, giro A3): snellimento in posa di riposo, profilo esterno,
    /// zona di colore per triangolo dall'osso dominante e dall'ascissa sull'osso, gonfiaggio dei tessuti, orli ad anello
    /// ai confini. Calze, scarpe, farsetto, maniche, camicia: le mani e la testa restano nude.
    /// </summary>
    public static class FiguraCorpo
    {
        /// <summary>Un segmento d'osso in posa di riposo: testa, direzione e lunghezza.</summary>
        public readonly struct Segmento
        {
            public readonly Vector3 Testa;
            public readonly Vector3 Direzione;
            public readonly float Lunghezza;

            public Segmento(Vector3 testa, Vector3 direzione, float lunghezza)
            {
                Testa = testa;
                Direzione = direzione;
                Lunghezza = lunghezza;
            }

            /// <summary>Ascissa del punto sull'osso, da 0 (testa) a 1 (coda).</summary>
            public float Ascissa(Vector3 punto) =>
                Lunghezza <= 1e-5f ? 0f : Mathf.Clamp01(Vector3.Dot(punto - Testa, Direzione) / Lunghezza);
        }

        /// <summary>I segmenti di tutti gli ossi dello scheletro, dalla gerarchia in posa di riposo.</summary>
        public static Dictionary<string, Segmento> Segmenti(Dictionary<string, Transform> ossa)
        {
            var segmenti = new Dictionary<string, Segmento>(StringComparer.Ordinal);
            foreach (var coppia in ossa)
            {
                var osso = coppia.Value;
                var figlio = osso.childCount > 0 ? osso.GetChild(0) : null;
                var direzione = figlio != null ? figlio.position - osso.position : Vector3.down;
                if (direzione.sqrMagnitude < 1e-8f) direzione = Vector3.down;
                segmenti[coppia.Key] = new Segmento(osso.position, direzione.normalized, direzione.magnitude);
            }
            return segmenti;
        }

        /// <summary>L'insieme del profilo a cui appartiene un osso.</summary>
        public static InsiemeProfilo InsiemeDi(string osso)
        {
            if (osso == "Head" || osso.StartsWith("neck", StringComparison.Ordinal)) return InsiemeProfilo.Testa;
            if (osso.StartsWith("upperarm", StringComparison.Ordinal) || osso.StartsWith("lowerarm", StringComparison.Ordinal) ||
                osso.StartsWith("hand", StringComparison.Ordinal) || osso.StartsWith("clavicle", StringComparison.Ordinal) ||
                ManoOFinger(osso)) return InsiemeProfilo.Braccio;
            return InsiemeProfilo.TroncoGambe;
        }

        static bool ManoOFinger(string osso) =>
            osso.StartsWith("thumb", StringComparison.Ordinal) || osso.StartsWith("index", StringComparison.Ordinal) ||
            osso.StartsWith("middle", StringComparison.Ordinal) || osso.StartsWith("ring", StringComparison.Ordinal) ||
            osso.StartsWith("pinky", StringComparison.Ordinal);

        static bool Gamba(string osso) => osso.StartsWith("thigh", StringComparison.Ordinal) ||
                                          osso.StartsWith("calf", StringComparison.Ordinal);

        static bool Braccio(string osso) => osso.StartsWith("upperarm", StringComparison.Ordinal) ||
                                            osso.StartsWith("lowerarm", StringComparison.Ordinal);

        /// <summary>
        /// Snellisce il corpo in posa di riposo: i vertici si avvicinano all'asse del loro osso (busto, braccia e gambe
        /// hanno il loro fattore in ConfigFigure, più la corporatura della descrizione). Scheletro e Avatar non cambiano.
        /// </summary>
        public static void Snellisci(DatiMeshFigura dati, IReadOnlyList<string> dominanti, Dictionary<string, Segmento> segmenti,
            DescrizioneFigura descrizione, ConfigFigure config)
        {
            for (var i = 0; i < dati.Posizioni.Count && i < dominanti.Count; i++)
            {
                var osso = dominanti[i];
                if (!segmenti.TryGetValue(osso, out var segmento)) continue;
                var p = dati.Posizioni[i];
                var fattore = Gamba(osso) ? config.SnellimentoGambe
                    : Braccio(osso) || ManoOFinger(osso) ? config.SnellimentoBraccia
                    : config.SnellimentoBusto;
                // La testa, le mani e i piedi non si snelliscono: perderebbero la forma.
                if (osso == "Head" || osso.StartsWith("hand", StringComparison.Ordinal) || ManoOFinger(osso) ||
                    osso.StartsWith("foot", StringComparison.Ordinal) || osso.StartsWith("ball", StringComparison.Ordinal)) continue;
                var relativo = p - segmento.Testa;
                var lungo = Vector3.Dot(relativo, segmento.Direzione);
                var radiale = relativo - segmento.Direzione * lungo;
                dati.Posizioni[i] = segmento.Testa + segmento.Direzione * lungo + radiale * (fattore * descrizione.Corporatura);
            }
        }

        /// <summary>Il profilo esterno del corpo snellito, con i tre insiemi (per i capi e per i controlli).</summary>
        public static ProfiloCorpo Profilo(DatiMeshFigura dati, IReadOnlyList<string> dominanti)
        {
            var punti = new List<PuntoProfilo>(dati.Posizioni.Count);
            for (var i = 0; i < dati.Posizioni.Count; i++)
            {
                var insieme = i < dominanti.Count ? InsiemeDi(dominanti[i]) : InsiemeProfilo.TroncoGambe;
                punti.Add(new PuntoProfilo(dati.Posizioni[i], insieme));
            }
            return ProfiloCorpo.DaVertici(punti);
        }

        /// <summary>La zona di colore di un vertice dall'osso dominante e dall'ascissa su quell'osso.</summary>
        public static ZonaFigura Zona(string osso, float ascissa, ZonaFigura sorgente, DescrizioneFigura descrizione,
            ConfigFigure config)
        {
            // Capelli, barba, sopracciglia e occhi tengono la loro zona: sono mesh separate, non il corpo nudo.
            if (sorgente != ZonaFigura.Pelle) return sorgente;
            if (osso == "Head" || osso.StartsWith("neck", StringComparison.Ordinal) && ascissa >= config.FasciaColletto)
                return ZonaFigura.Pelle;
            if (ManoOFinger(osso) || osso.StartsWith("hand", StringComparison.Ordinal))
                return descrizione.ManiTinte ? ZonaFigura.ManiTinte : ZonaFigura.Pelle;
            if (osso.StartsWith("foot", StringComparison.Ordinal) || osso.StartsWith("ball", StringComparison.Ordinal))
                return ZonaFigura.Scarpe;
            // L'ascissa va dalla testa dell'osso alla coda: sul polpaccio la caviglia sta in fondo, all'1.
            if (osso.StartsWith("calf", StringComparison.Ordinal) && ascissa > 1f - config.FasciaScarpa) return ZonaFigura.Scarpe;
            if (Gamba(osso)) return osso.EndsWith("_r", StringComparison.Ordinal) ? ZonaFigura.CalzeSecondaria : ZonaFigura.Calze;
            if (osso.StartsWith("neck", StringComparison.Ordinal)) return ZonaFigura.Bianco;
            if (osso.StartsWith("lowerarm", StringComparison.Ordinal) && ascissa > 1f - config.FasciaPolsino)
                return ZonaFigura.Bianco;
            // Divisa partita, corpetto delle donne e robe con le maniche pendenti: la manica ha il secondo colore.
            var partita = descrizione.HaCapo(CapoFigura.TabarroPartito) && osso.EndsWith("_l", StringComparison.Ordinal);
            return partita || descrizione.HaCapo(CapoFigura.GonnaLunga) || descrizione.HaCapo(CapoFigura.ManichePendenti)
                ? ZonaFigura.VesteSecondaria : ZonaFigura.Veste;
        }

        /// <summary>Lo spessore del capo sulla zona: farsetto e maniche gonfiano, calze aderiscono, scarpe sono di cuoio.</summary>
        static float Spessore(ZonaFigura zona, ConfigFigure config) => zona switch
        {
            ZonaFigura.Calze or ZonaFigura.CalzeSecondaria => config.SpessoreCalze,
            ZonaFigura.Scarpe => config.SpessoreScarpe,
            ZonaFigura.Veste or ZonaFigura.VesteSecondaria or ZonaFigura.Bianco => config.SpessoreVeste,
            ZonaFigura.Grembiule or ZonaFigura.Mantello => config.SpessoreVeste,
            _ => 0f,
        };

        /// <summary>
        /// Veste il corpo: zona per triangolo, vertici duplicati ai confini (colore netto), tessuti gonfiati fuori dal
        /// corpo, UV del dettaglio solo su testa e mani. Restituisce la mesh vestita.
        /// </summary>
        public static DatiMeshFigura Vesti(DatiMeshFigura corpo, IReadOnlyList<string> dominanti,
            IReadOnlyList<ZonaFigura> sorgenti, Dictionary<string, Segmento> segmenti, DescrizioneFigura descrizione,
            ConfigFigure config, ProfiloCorpo profilo, Dictionary<string, int> indiceOsso)
        {
            var zonaVertice = new ZonaFigura[corpo.Posizioni.Count];
            var spostati = new Vector3[corpo.Posizioni.Count];
            var ossoDi = new string[corpo.Posizioni.Count];
            var ascissaDi = new float[corpo.Posizioni.Count];
            for (var i = 0; i < corpo.Posizioni.Count; i++)
            {
                var osso = i < dominanti.Count ? dominanti[i] : "pelvis";
                var sorgente = i < sorgenti.Count ? sorgenti[i] : ZonaFigura.Pelle;
                var ascissa = segmenti.TryGetValue(osso, out var segmento) ? segmento.Ascissa(corpo.Posizioni[i]) : 0f;
                ossoDi[i] = osso;
                ascissaDi[i] = ascissa;
                zonaVertice[i] = Zona(osso, ascissa, sorgente, descrizione, config);
                spostati[i] = corpo.Posizioni[i];
                var spessore = Spessore(zonaVertice[i], config);
                if (spessore <= 0f || !segmenti.TryGetValue(osso, out var s)) continue;
                var relativo = corpo.Posizioni[i] - s.Testa;
                var lungo = Vector3.Dot(relativo, s.Direzione);
                var radiale = relativo - s.Direzione * lungo;
                if (radiale.sqrMagnitude < 1e-8f) continue;
                spostati[i] = s.Testa + s.Direzione * lungo + radiale + radiale.normalized * spessore;
            }

            var vestita = new DatiMeshFigura();
            var centroBianco = AtlanteFigura.Centro(RegioneAtlante.Bianco);
            var confini = new FiguraConfini.Contesto
            {
                Corpo = corpo,
                Spostati = spostati,
                Zone = zonaVertice,
                Ossa = ossoDi,
                Ascisse = ascissaDi,
                Descrizione = descrizione,
                Config = config,
                CentroBianco = centroBianco,
            };
            for (var t = 0; t + 2 < corpo.Triangoli.Count; t += 3)
            {
                // Il triangolo si taglia sul piano del confine fra zone (polso, caviglia, collo) e prende la zona
                // del lato: l'orlo è una linea netta, non un dente di sega.
                FiguraConfini.Aggiungi(vestita, confini, corpo.Triangoli[t], corpo.Triangoli[t + 1], corpo.Triangoli[t + 2]);
            }
            vestita.CalcolaNormali();
            if (vestita.Normali.Count < vestita.Posizioni.Count)
                vestita.CalcolaNormali();
            return vestita;
        }

        static int Copia(DatiMeshFigura destinazione, DatiMeshFigura sorgente, Dictionary<long, int> indice,
            Vector3[] spostati, int vertice, ZonaFigura zona, Vector2 centroBianco, DescrizioneFigura descrizione)
        {
            var chiave = (long)vertice * 32 + (long)zona;
            if (indice.TryGetValue(chiave, out var esistente)) return esistente;
            var nuovo = destinazione.Posizioni.Count;
            indice[chiave] = nuovo;
            destinazione.Posizioni.Add(spostati[vertice]);
            destinazione.Normali.Add(Vector3.up);
            destinazione.Colori.Add(Colore(zona, descrizione, vertice));
            destinazione.Uv.Add(zona == ZonaFigura.Pelle || zona == ZonaFigura.ManiTinte ||
                                zona == ZonaFigura.Capelli || zona == ZonaFigura.Barba ||
                                zona == ZonaFigura.Occhi
                ? (vertice < sorgente.Uv.Count ? sorgente.Uv[vertice] : centroBianco)
                : centroBianco);
            destinazione.Pesi.Add(vertice < sorgente.Pesi.Count ? sorgente.Pesi[vertice] : new BoneWeight { weight0 = 1f });
            return nuovo;
        }

        static Color32 Colore(ZonaFigura zona, DescrizioneFigura descrizione, int vertice)
        {
            return descrizione.Colore(zona);
        }

        static ZonaFigura Maggioranza(ZonaFigura a, ZonaFigura b, ZonaFigura c)
        {
            if (a == b || a == c) return a;
            if (b == c) return b;
            return a;
        }
    }
}
