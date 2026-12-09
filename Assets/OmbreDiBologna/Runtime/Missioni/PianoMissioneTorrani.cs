using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I posti della missione 6 in metri di scena (x, y, z), con Nerina in quota sul tetto.</summary>
    public sealed class PostiMissioneTorrani
    {
        public Vector3 PartenzaLucio;
        /// <summary>Dove Bice aspetta e riceve le lettere, davanti alla facciata di San Petronio.</summary>
        public Vector3 Bice;
        /// <summary>Dove Bice canta le lettere alla piazza.</summary>
        public Vector3 Canto;
        public Vector3 Banco;
        /// <summary>Torrani dietro il suo banco, dalla parte della casa.</summary>
        public Vector3 Torrani;
        public Vector3 Guarnaschi;
        public Vector3 Nerina;
        public Vector3 CentroPiazza;
        /// <summary>Il punto a metà via del mercato: lì l'obiettivo della folla si chiude.</summary>
        public Vector3 Folla;
        /// <summary>L'asse della via del mercato, da un capo all'altro: le ronde e i gruppi camminano su questo.</summary>
        public Vector3[] Via = Array.Empty<Vector3>();
        public float LarghezzaVia;
        /// <summary>Il davanti del banco di Torrani guarda la via: da qui l'imbardata del banco e delle tende.</summary>
        public Vector3 VersoLaVia;
    }

    /// <summary>
    /// Dove mettere la missione 6 sulla pianta vera: Bice e il canto davanti alla facciata di San Petronio (fuori
    /// dall'ingombro della chiesa), il banco di Torrani a metà del Mercato di Mezzo su uno dei banchi che il builder posa,
    /// Guarnaschi a qualche banco di distanza, Lucio in piazza lontano dal banco e Nerina sul colmo di una casa vicina.
    /// Tutto in pianta, come le distanze delle missioni; le quote dei tetti vengono dalle altezze vere del 1506.
    /// </summary>
    public static class PianoMissioneTorrani
    {
        public const string NomePiazza = "Piazza Maggiore";

        /// <summary>Bice sta in piazza, a qualche passo dalla facciata: la chiesa non la copre e il portale resta dietro.</summary>
        public const float DistanzaBiceDallaFacciata = 6.5f;
        /// <summary>Il canto è un poco di lato, dove si sente da tutta la piazza.</summary>
        public const float ScostamentoCanto = 3f;
        /// <summary>Quanto può stare il banco lontano dalla metà della via del mercato (m).</summary>
        public const float PassoBancoMassimoDallaMeta = 12f;
        /// <summary>Lucio parte dalla piazza, a piedi fino al mercato.</summary>
        public const float DistanzaMinimaPartenzaDalBanco = 20f;
        /// <summary>Banchi di distanza di Guarnaschi dal banco di Torrani.</summary>
        public const int BanchiDaGuarnaschi = 2;
        public const float ScostamentoNerina = 1.2f;
        public const float MargineSulColmo = 0.15f;
        /// <summary>Quanto sta il banchiere dietro il suo banco, verso la casa.</summary>
        const float DietroIlBanco = 0.4f;
        /// <summary>Quanto ci si avvicina al bordo della piazza per la partenza: i vertici sono sulle strade.</summary>
        const float VersoIlBordoPiazza = 0.8f;
        const float DistanzaMinimaTraPunti = 1e-4f;

        public static PostiMissioneTorrani Calcola(PiantaStorica pianta, ImprontaLuogo sanPetronio, CittaStorica citta,
            ConfigCitta config, ConfigLuoghi luoghi)
        {
            if (pianta == null) throw new ArgumentNullException(nameof(pianta));
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (luoghi == null) throw new ArgumentNullException(nameof(luoghi));

            var piazza = Piazza(pianta);
            var centro = Geometria2D.PuntoInterno(piazza.Punti);
            var via = Mercato(pianta, luoghi, centro);
            var banchi = DisposizioneBanchi.Lungo(via.Punti, via.Larghezza, luoghi.PassoBanchi, luoghi.MargineBanchi,
                luoghi.ProfonditaBanco);
            if (banchi.Count == 0) throw new InvalidOperationException($"{via.Nome}: la via del mercato non ha banchi.");

            var meta = Meta(via.Punti, out var direzione);
            var banco = banchi[PiuVicino(banchi, meta)];
            var altro = banchi[PiuVicino(banchi, meta + direzione * (BanchiDaGuarnaschi * luoghi.PassoBanchi))];
            var bice = sanPetronio.Facciata + sanPetronio.Avanti * DistanzaBiceDallaFacciata;

            return new PostiMissioneTorrani
            {
                PartenzaLucio = A3(Partenza(piazza, banco.Posizione)),
                Bice = A3(bice),
                Canto = A3(Canto(piazza, bice, sanPetronio.Destra)),
                Banco = A3(banco.Posizione),
                Torrani = A3(Dietro(banco, luoghi.ProfonditaBanco)),
                Guarnaschi = A3(Dietro(altro, luoghi.ProfonditaBanco)),
                Nerina = Nerina(citta, centro, config),
                CentroPiazza = A3(centro),
                Folla = A3(meta),
                Via = Via3(via.Punti),
                LarghezzaVia = via.Larghezza,
                VersoLaVia = A3(banco.VersoLaVia),
            };
        }

        /// <summary>Gli errori dei dati della missione per Bologna: vuoto se ogni bersaglio ha un posto in città.</summary>
        public static List<string> Verifica(Missione missione, PostiMissioneTorrani piano)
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
                MissioniDelGioco.Bice, MissioniDelGioco.CantoDiBice, MissioniDelGioco.MercatoDiMezzo,
                MissioniDelGioco.LettereTorrani, MissioniDelGioco.Nerina, MissioniDelGioco.SerAnselmo,
            };
            Verifica(missione.Obiettivi, noti, errori);
            Verifica(missione.Facoltativi, noti, errori);
            if (piano == null) errori.Add("Manca il piano dei posti.");
            return errori;
        }

        static void Verifica(List<ObiettivoMissione> tappe, HashSet<string> noti, List<string> errori)
        {
            if (tappe == null) return;
            foreach (var obiettivo in tappe)
                if (obiettivo != null && obiettivo.VuoleBersaglio && !noti.Contains(obiettivo.IdBersaglio))
                    errori.Add($"L'obiettivo {obiettivo.Tipo} punta a \"{obiettivo.IdBersaglio}\", che il banco di Torrani non ha.");
        }

        static TracciatoPianta Piazza(PiantaStorica pianta)
        {
            if (pianta.Piazze != null)
                foreach (var piazza in pianta.Piazze)
                    if (piazza != null && piazza.Nome == NomePiazza && piazza.Punti.Count >= 3)
                        return piazza;
            throw new InvalidOperationException($"Bologna 1506: manca {NomePiazza} nella pianta.");
        }

        /// <summary>La via del mercato: il tratto che passa più vicino al centro della piazza.</summary>
        static TracciatoPianta Mercato(PiantaStorica pianta, ConfigLuoghi luoghi, Vector2 centro)
        {
            TracciatoPianta migliore = null;
            var minima = float.PositiveInfinity;
            if (pianta.Strade != null)
                foreach (var strada in pianta.Strade)
                {
                    if (strada == null || strada.Nome != luoghi.ViaMercato || strada.Punti.Count < 2) continue;
                    var meta = Meta(strada.Punti, out _);
                    var distanza = (meta - centro).sqrMagnitude;
                    if (distanza >= minima) continue;
                    minima = distanza;
                    migliore = strada;
                }
            if (migliore == null)
                throw new InvalidOperationException($"Bologna 1506: manca {luoghi.ViaMercato}, la via del Mercato di Mezzo.");
            return migliore;
        }

        /// <summary>Il punto a metà della via e la direzione con cui ci si arriva.</summary>
        static Vector2 Meta(IReadOnlyList<Vector2> via, out Vector2 direzione)
        {
            var lunghezza = 0f;
            for (var i = 1; i < via.Count; i++) lunghezza += Vector2.Distance(via[i - 1], via[i]);
            var restante = lunghezza * 0.5f;
            for (var i = 1; i < via.Count; i++)
            {
                var tratto = Vector2.Distance(via[i - 1], via[i]);
                direzione = tratto < DistanzaMinimaTraPunti ? Vector2.up : (via[i] - via[i - 1]) / tratto;
                if (restante <= tratto) return via[i - 1] + direzione * restante;
                restante -= tratto;
            }
            direzione = Vector2.up;
            return via.Count > 0 ? via[^1] : Vector2.zero;
        }

        static int PiuVicino(List<BancoPosato> banchi, Vector2 punto)
        {
            var migliore = 0;
            var minima = float.PositiveInfinity;
            for (var i = 0; i < banchi.Count; i++)
            {
                var distanza = (banchi[i].Posizione - punto).sqrMagnitude;
                if (distanza >= minima) continue;
                minima = distanza;
                migliore = i;
            }
            return migliore;
        }

        /// <summary>Il banchiere sta dietro il banco, dalla parte della casa.</summary>
        static Vector2 Dietro(BancoPosato banco, float profonditaBanco) =>
            banco.Posizione - banco.VersoLaVia * (profonditaBanco * 0.5f + DietroIlBanco);

        /// <summary>
        /// Il punto della piazza più lontano dal banco, tenendosi un poco dentro il bordo: Lucio parte da lì e al mercato
        /// ci arriva camminando.
        /// </summary>
        static Vector2 Partenza(TracciatoPianta piazza, Vector2 banco)
        {
            var centro = Geometria2D.PuntoInterno(piazza.Punti);
            var migliore = centro;
            var massima = Vector2.Distance(centro, banco);
            foreach (var vertice in piazza.Punti)
            {
                var punto = Vector2.Lerp(centro, vertice, VersoIlBordoPiazza);
                if (!Geometria2D.Contiene(piazza.Punti, punto)) continue;
                var distanza = Vector2.Distance(punto, banco);
                if (distanza <= massima) continue;
                massima = distanza;
                migliore = punto;
            }
            return migliore;
        }

        /// <summary>Il canto un poco di lato rispetto a Bice, dal lato che resta dentro la piazza.</summary>
        static Vector2 Canto(TracciatoPianta piazza, Vector2 bice, Vector2 destra)
        {
            var daUnaParte = bice + destra * ScostamentoCanto;
            if (Geometria2D.Contiene(piazza.Punti, daUnaParte)) return daUnaParte;
            var dallAltra = bice - destra * ScostamentoCanto;
            return Geometria2D.Contiene(piazza.Punti, dallAltra) ? dallAltra : bice;
        }

        /// <summary>Il colmo della casa più vicina alla piazza: lì aspetta Nerina.</summary>
        static Vector3 Nerina(CittaStorica citta, Vector2 centro, ConfigCitta config)
        {
            var casa = CasaPiuVicina(citta, centro);
            if (casa == null) throw new InvalidOperationException("Bologna 1506 non ha case: Nerina non ha un tetto.");
            var destra = new Vector3(casa.Destra.x, 0f, casa.Destra.z);
            return PianoMissioneBologna.Colmo(casa, config) + destra * ScostamentoNerina;
        }

        static Casa CasaPiuVicina(CittaStorica citta, Vector2 punto)
        {
            Casa migliore = null;
            var minima = float.PositiveInfinity;
            if (citta != null)
                foreach (var isolato in citta.Isolati)
                {
                    if (isolato == null || isolato.Case == null) continue;
                    foreach (var casa in isolato.Case)
                    {
                        if (casa == null) continue;
                        var colmo = new Vector2(casa.Origine.x, casa.Origine.z) -
                                    new Vector2(casa.Avanti.x, casa.Avanti.z) * (casa.Profondita * 0.5f);
                        var distanza = (colmo - punto).sqrMagnitude;
                        if (distanza >= minima) continue;
                        minima = distanza;
                        migliore = casa;
                    }
                }
            return migliore;
        }

        static Vector3 A3(Vector2 punto, float quota = 0f) => new(punto.x, quota, punto.y);

        static Vector3[] Via3(IReadOnlyList<Vector2> punti)
        {
            var via = new Vector3[punti.Count];
            for (var i = 0; i < punti.Count; i++) via[i] = A3(punti[i]);
            return via;
        }
    }
}
