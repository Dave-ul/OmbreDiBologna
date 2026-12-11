using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I posti dell'epilogo in metri di scena (x, y, z).</summary>
    public sealed class PostiMissioneEpilogo
    {
        public Vector3 PartenzaLucio;
        public Vector3 Vasche;
        public Vector3 Nerina;
        /// <summary>Il tetto del casotto dei tintori: lì finisce la storia se Lucio resta.</summary>
        public Vector3 TettiTintori;
        public Vector3[] Compagnia = Array.Empty<Vector3>();
        public Vector3 Fratelli;
        public Vector3[] Cavalli = Array.Empty<Vector3>();
        public Vector3 DestinoAllaPorta;
        public Vector3 DestinoSuiTetti;
        public Vector3 Lanterna;
        public string NomePorta = "";
    }

    /// <summary>
    /// Dove mettere l'epilogo sulla pianta vera: Lucio parte da una strada a poca distanza dalle vasche (le insegne del duca
    /// di Urbino sono lì vicino), Nerina aspetta alle vasche dei tintori della missione 2 con la Compagnia del Portico sulla
    /// riva, e i fratelli aspettano alla porta delle mura più vicina alla strada per Ferrara (nord-est). Il destino si sposta
    /// alla porta o sul tetto del casotto dei tintori secondo la scelta del dialogo. Tutto in pianta, in metri di scena.
    /// </summary>
    public static class PianoMissioneEpilogo
    {
        /// <summary>La strada per Ferrara esce a nord-est: la porta si sceglie da questa direzione.</summary>
        static readonly Vector2 VersoFerrara = new(0.70710678f, 0.70710678f);
        const float DistanzaMinimaTraPunti = 1e-4f;
        /// <summary>Passo con cui si campionano le strade per la partenza (m).</summary>
        const float PassoCampioneStrada = 1f;

        public static PostiMissioneEpilogo Calcola(PiantaStorica pianta, PostiMissioneFuga postiFuga, Tintoria tintoria,
            IReadOnlyList<PortaPosata> porte, CittaStorica citta, ConfigEpilogo config, float altezzaCasotto)
        {
            if (pianta == null) throw new ArgumentNullException(nameof(pianta));
            if (postiFuga == null) throw new ArgumentNullException(nameof(postiFuga));
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (altezzaCasotto <= 0f)
                throw new ArgumentOutOfRangeException(nameof(altezzaCasotto), "il casotto dei tintori non ha un tetto");

            var porta = PortaVersoFerrara(porte);
            if (porta == null)
                throw new InvalidOperationException("Bologna 1506: nessuna porta delle mura guarda verso Ferrara.");
            var avanti = porta.Avanti.sqrMagnitude > DistanzaMinimaTraPunti ? porta.Avanti.normalized : VersoFerrara;
            var destra = new Vector2(avanti.y, -avanti.x);
            var tetti = Tetti(tintoria, altezzaCasotto);
            var fratelli = porta.Centro - avanti * (config.DistanzaDestinoDallaPorta + config.DistanzaFratelliDallaPorta);

            return new PostiMissioneEpilogo
            {
                PartenzaLucio = A3(PartenzaSuStrada(pianta, citta, A2(postiFuga.Vasche), config)),
                Vasche = postiFuga.Vasche,
                Nerina = postiFuga.Nerina,
                TettiTintori = tetti,
                Compagnia = Compagnia(postiFuga.Vasche, postiFuga.Nerina, config),
                Fratelli = A3(fratelli),
                Cavalli = new[]
                {
                    A3(fratelli + destra * config.ScostamentoCavalli),
                    A3(fratelli - destra * config.ScostamentoCavalli),
                },
                DestinoAllaPorta = A3(porta.Centro - avanti * config.DistanzaDestinoDallaPorta),
                DestinoSuiTetti = tetti,
                Lanterna = A3(fratelli + avanti * 0.8f),
                NomePorta = porta.Nome ?? "",
            };
        }

        /// <summary>Gli errori dei dati dell'epilogo: vuoto se ogni bersaglio ha un posto in città.</summary>
        public static List<string> Verifica(Missione missione, PostiMissioneEpilogo piano)
        {
            var errori = new List<string>();
            if (missione == null)
            {
                errori.Add("Manca la missione.");
                return errori;
            }
            errori.AddRange(missione.Valida());
            var noti = new HashSet<string> { MissioniDelGioco.VascheTintori, MissioniDelGioco.Nerina, MissioniDelGioco.Destino };
            if (missione.Obiettivi != null)
                foreach (var obiettivo in missione.Obiettivi)
                    if (obiettivo != null && obiettivo.VuoleBersaglio && !noti.Contains(obiettivo.IdBersaglio))
                        errori.Add($"L'obiettivo {obiettivo.Tipo} punta a \"{obiettivo.IdBersaglio}\", che l'epilogo non ha.");
            if (piano == null) errori.Add("Manca il piano dei posti.");
            else if (piano.Compagnia.Length == 0) errori.Add("La Compagnia del Portico non ha figure.");
            return errori;
        }

        /// <summary>La porta delle mura la cui direzione dal centro della città è più vicina a nord-est.</summary>
        static PortaPosata PortaVersoFerrara(IReadOnlyList<PortaPosata> porte)
        {
            PortaPosata migliore = null;
            var massimo = float.NegativeInfinity;
            if (porte == null) return null;
            foreach (var porta in porte)
            {
                if (porta == null || porta.Tipo != TipoPorta.Porta) continue;
                var direzione = porta.Centro.sqrMagnitude > DistanzaMinimaTraPunti ? porta.Centro.normalized : VersoFerrara;
                var verso = Vector2.Dot(direzione, VersoFerrara);
                if (verso <= massimo) continue;
                massimo = verso;
                migliore = porta;
            }
            return migliore;
        }

        /// <summary>
        /// Il punto di partenza su una strada, a metà della banda di distanza dalle vasche: Lucio ci arriva camminando senza
        /// attraversare mezza città. La strada è libera dalle case, come gli altri posti delle missioni: si scartano i punti
        /// che cadono dentro l'impronta di una casa (lo stesso ingombro dei suoi collider).
        /// </summary>
        static Vector2 PartenzaSuStrada(PiantaStorica pianta, CittaStorica citta, Vector2 vasche, ConfigEpilogo config)
        {
            var minima = Mathf.Min(config.DistanzaMinimaDalleVasche, config.DistanzaMassimaDalleVasche);
            var massima = Mathf.Max(config.DistanzaMinimaDalleVasche, config.DistanzaMassimaDalleVasche);
            var centroBanda = (minima + massima) * 0.5f;
            var migliore = Vector2.zero;
            var punteggioMigliore = float.NegativeInfinity;
            var trovato = false;
            if (pianta.Strade != null)
                foreach (var via in pianta.Strade)
                {
                    if (via?.Punti == null || via.Punti.Count < 2) continue;
                    for (var i = 1; i < via.Punti.Count; i++)
                    {
                        var passi = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(via.Punti[i - 1], via.Punti[i]) /
                                                                   PassoCampioneStrada));
                        for (var j = 0; j <= passi; j++)
                        {
                            var punto = Vector2.Lerp(via.Punti[i - 1], via.Punti[i], (float)j / passi);
                            var distanza = Vector2.Distance(punto, vasche);
                            if (distanza < minima || distanza > massima) continue;
                            if (!DentroLaCitta(pianta, punto) || !FuoriDalleCase(citta, punto)) continue;
                            var punteggio = -Mathf.Abs(distanza - centroBanda);
                            if (punteggio <= punteggioMigliore) continue;
                            punteggioMigliore = punteggio;
                            migliore = punto;
                            trovato = true;
                        }
                    }
                }
            if (!trovato)
                throw new InvalidOperationException(
                    $"Bologna 1506: nessuna strada tra {minima:0} e {massima:0} m dalle vasche per la partenza dell'epilogo.");
            return migliore;
        }

        static bool DentroLaCitta(PiantaStorica pianta, Vector2 punto) =>
            pianta.Confine == null || pianta.Confine.Count < 3 || Geometria2D.Contiene(pianta.Confine, punto);

        /// <summary>Vero se il punto non cade dentro l'impronta a terra di nessuna casa.</summary>
        static bool FuoriDalleCase(CittaStorica citta, Vector2 punto)
        {
            if (citta?.Isolati == null) return true;
            foreach (var isolato in citta.Isolati)
            {
                if (isolato?.Case == null) continue;
                foreach (var casa in isolato.Case)
                    if (casa != null && Geometria2D.Contiene(casa.ImprontaSullaPianta(), punto)) return false;
            }
            return true;
        }

        /// <summary>Il tetto del casotto dei tintori, al centro dell'impronta e all'altezza vera del casotto.</summary>
        static Vector3 Tetti(Tintoria tintoria, float altezza)
        {
            if (tintoria == null || tintoria.Casotto == null || tintoria.Casotto.Count < 3)
                throw new InvalidOperationException("Bologna 1506: la tintoria non ha il casotto su cui restare.");
            var centro = Geometria2D.PuntoInterno(tintoria.Casotto);
            return A3(centro, altezza);
        }

        /// <summary>La Compagnia in cerchio sulla riva, girata verso le vasche e fuori dal posto di Nerina.</summary>
        static Vector3[] Compagnia(Vector3 vasche, Vector3 nerina, ConfigEpilogo config)
        {
            var quante = Mathf.Max(0, config.FigureCompagnia);
            var figure = new Vector3[quante];
            if (quante == 0) return figure;
            var landa = new Vector2(nerina.x - vasche.x, nerina.z - vasche.z);
            if (landa.sqrMagnitude < DistanzaMinimaTraPunti) landa = -VersoFerrara;
            landa.Normalize();
            var perpendicolare = new Vector2(landa.y, -landa.x);
            for (var i = 0; i < quante; i++)
            {
                // Mezzo cerchio dal lato della terra: nessuno finisce nell'acqua con le spalle al canale.
                var angolo = quante > 1 ? -Mathf.PI * 0.5f + Mathf.PI * i / (quante - 1) : 0f;
                var punto = new Vector2(nerina.x, nerina.z) +
                            (landa * Mathf.Cos(angolo) + perpendicolare * Mathf.Sin(angolo)) * config.RaggioCompagnia;
                figure[i] = A3(punto);
            }
            return figure;
        }

        static Vector2 A2(Vector3 punto) => new(punto.x, punto.z);

        static Vector3 A3(Vector2 punto, float quota = 0f) => new(punto.x, quota, punto.y);
    }
}
