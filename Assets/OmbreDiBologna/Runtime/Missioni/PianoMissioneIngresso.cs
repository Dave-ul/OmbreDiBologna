using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I posti della missione 3 in metri di scena (x, y, z).</summary>
    public sealed class PostiMissioneIngresso
    {
        public Vector3 PartenzaLucio;
        public Vector3 FollaAllaPorta;
        public Vector3 Accoglienza;
        public Vector3 Vicolo;
        public Vector3 Nerina;
        public Vector3[] PercorsoCorteo = Array.Empty<Vector3>();
        public Vector3[] PercorsoSassoferri = Array.Empty<Vector3>();
    }

    /// <summary>
    /// Dove mettere la missione 3 sulla pianta vera: il corteo entra da Porta Maggiore e cammina lungo le strade della
    /// ricostruzione fino a Piazza Maggiore, Sassoferri lo aspetta davanti alla porta e poi gli cammina di fianco. Accoglienza,
    /// folla, vicolo della fuga e Nerina si ricavano dagli stessi punti, così nessun posto è inventato.
    /// </summary>
    public static class PianoMissioneIngresso
    {
        public const string NomeStrada = "Strada Maggiore";
        public const string NomePiazza = "Piazza Maggiore";

        /// <summary>Lucio entra dalla porta e si tiene qualche passo dentro le mura.</summary>
        public const float DistanzaPartenza = 3f;
        /// <summary>La folla guarda il corteo poco dopo la porta, dal lato opposto a Sassoferri.</summary>
        public const float DistanzaFolla = 8f;
        public const float ScostamentoFolla = 3.5f;
        /// <summary>Dove Sassoferri accoglie il papa, sulla strada davanti a Porta Maggiore.</summary>
        public const float DistanzaAccoglienza = 16f;
        public const float ScostamentoAccoglienza = 2.5f;
        /// <summary>Sassoferri cammina di fianco alla colonna del corteo, non in mezzo.</summary>
        public const float ScostamentoSassoferri = 1.5f;
        /// <summary>La fuga imbocca un vicolo laterale; Nerina aspetta più avanti, lontano dalla strada.</summary>
        public const float DistanzaVicolo = 12f;
        public const float DistanzaNerina = 24f;

        const float DistanzaAggancio = 3f;
        const float DistanzaMinimaPercorso = 1f;
        const float RaggioArrivoPiazza = 15f;
        const float AngoloVicolo = 35f;
        const float ProgressoMinimoVicolo = 0.15f;
        const float ProgressoMassimoVicolo = 0.95f;
        const float LunghezzaMinimaVicolo = 18f;
        const float DistanzaMinimaTraPunti = 0.5f;
        const int PassiMassimi = 16;

        readonly struct Pezzo
        {
            public readonly string Nome;
            public readonly List<Vector2> Punti;

            public Pezzo(string nome, List<Vector2> punti)
            {
                Nome = nome;
                Punti = punti;
            }
        }

        public static PostiMissioneIngresso Calcola(PiantaStorica pianta)
        {
            if (pianta == null) throw new ArgumentNullException(nameof(pianta));
            var piazza = Piazza(pianta);
            var arrivo = Geometria2D.PuntoInterno(piazza.Punti);
            var pezzi = Pezzi(pianta);
            var cammino = Cammino(pezzi, arrivo);
            if (Vector2.Distance(cammino[^1], arrivo) > DistanzaMinimaTraPunti) cammino.Add(arrivo);

            var partenza = cammino[0];
            var fine = cammino[^1];
            var avanti = fine - partenza;
            if (avanti.sqrMagnitude < 1e-4f) avanti = Vector2.up;
            var destra = new Vector2(avanti.normalized.y, -avanti.normalized.x);
            var (vicolo, nerina) = Fuga(pezzi, cammino, arrivo);

            return new PostiMissioneIngresso
            {
                PartenzaLucio = A3(PuntoA(cammino, DistanzaPartenza)),
                FollaAllaPorta = A3(PuntoA(cammino, DistanzaFolla) - destra * ScostamentoFolla),
                Accoglienza = A3(PuntoA(cammino, DistanzaAccoglienza) + destra * ScostamentoAccoglienza),
                Vicolo = A3(vicolo),
                Nerina = A3(nerina),
                PercorsoCorteo = A3(cammino),
                PercorsoSassoferri = A3(Spostato(cammino, destra * ScostamentoSassoferri)),
            };
        }

        static TracciatoPianta Piazza(PiantaStorica pianta)
        {
            if (pianta.Piazze != null)
                foreach (var piazza in pianta.Piazze)
                    if (piazza != null && piazza.Nome == NomePiazza && piazza.Punti.Count >= 3)
                        return piazza;
            throw new InvalidOperationException($"Bologna 1506: manca {NomePiazza} nella pianta.");
        }

        static List<Pezzo> Pezzi(PiantaStorica pianta)
        {
            var pezzi = new List<Pezzo>();
            if (pianta.Strade != null)
                foreach (var strada in pianta.Strade)
                    if (strada != null && strada.Punti.Count >= 2)
                        pezzi.Add(new Pezzo(strada.Nome, strada.Punti));
            return pezzi;
        }

        /// <summary>
        /// La strada dalla porta alla piazza: si parte dal capo di Strada Maggiore più lontano dalla piazza e si continua per i
        /// pezzi di strada che si agganciano al capo raggiunto e si avvicinano alla piazza (via Rizzoli, il Mercato), finché non
        /// ci si arriva. Niente punti inventati: sono i vertici delle strade della pianta.
        /// </summary>
        static List<Vector2> Cammino(List<Pezzo> pezzi, Vector2 arrivo)
        {
            var porta = Porta(pezzi, arrivo);
            var cammino = new List<Vector2> { porta };
            var usati = new HashSet<List<Vector2>>();
            for (var passo = 0; passo < PassiMassimi; passo++)
            {
                var scelta = Prossimo(pezzi, cammino[^1], arrivo, usati, passo == 0);
                if (scelta == null) break;
                var (pezzo, daInizio) = scelta.Value;
                usati.Add(pezzo.Punti);
                var punti = daInizio ? pezzo.Punti : Invertito(pezzo.Punti);
                foreach (var punto in punti) Aggiungi(cammino, punto);
                if (Vector2.Distance(cammino[^1], arrivo) <= RaggioArrivoPiazza) break;
            }
            return cammino;
        }

        /// <summary>Il capo di Strada Maggiore più lontano dalla piazza: lì la strada esce dalle mura, a Porta Maggiore.</summary>
        static Vector2 Porta(List<Pezzo> pezzi, Vector2 arrivo)
        {
            var trovata = false;
            var porta = Vector2.zero;
            var massima = -1f;
            foreach (var pezzo in pezzi)
            {
                if (pezzo.Nome != NomeStrada) continue;
                trovata = true;
                foreach (var punto in pezzo.Punti)
                {
                    var distanza = (punto - arrivo).sqrMagnitude;
                    if (distanza <= massima) continue;
                    massima = distanza;
                    porta = punto;
                }
            }
            if (!trovata) throw new InvalidOperationException($"Bologna 1506: manca {NomeStrada} nella pianta.");
            return porta;
        }

        /// <summary>
        /// Il pezzo di strada che comincia vicino a <paramref name="corrente"/> e finisce più vicino alla piazza. Al primo passo
        /// deve essere Strada Maggiore; dopo vale qualunque via che continui il cammino.
        /// </summary>
        static (Pezzo Pezzo, bool DaInizio)? Prossimo(List<Pezzo> pezzi, Vector2 corrente, Vector2 arrivo,
            HashSet<List<Vector2>> usati, bool primo)
        {
            (Pezzo, bool)? migliore = null;
            var miglioreArrivo = Vector2.Distance(corrente, arrivo) - DistanzaMinimaPercorso;
            foreach (var pezzo in pezzi)
            {
                if (usati.Contains(pezzo.Punti)) continue;
                if (primo && pezzo.Nome != NomeStrada) continue;
                foreach (var daInizio in new[] { true, false })
                {
                    var inizio = daInizio ? pezzo.Punti[0] : pezzo.Punti[^1];
                    var fine = daInizio ? pezzo.Punti[^1] : pezzo.Punti[0];
                    if (Vector2.Distance(inizio, corrente) > DistanzaAggancio) continue;
                    var arrivoPezzo = Vector2.Distance(fine, arrivo);
                    if (arrivoPezzo >= miglioreArrivo) continue;
                    miglioreArrivo = arrivoPezzo;
                    migliore = (pezzo, daInizio);
                }
            }
            return migliore;
        }

        /// <summary>
        /// Il vicolo della fuga: la strada laterale che taglia il cammino più avanti possibile senza arrivare in piazza, e che se
        /// ne va di traverso invece di continuare lungo il corteo. Nerina aspetta più dentro il vicolo, verso l'uscita.
        /// </summary>
        static (Vector2 Vicolo, Vector2 Nerina) Fuga(List<Pezzo> pezzi, List<Vector2> cammino, Vector2 arrivo)
        {
            var lunghezze = Lunghezze(cammino);
            var totale = lunghezze[^1];
            var migliore = -1f;
            var vicolo = Vector2.zero;
            var nerina = Vector2.zero;
            foreach (var pezzo in pezzi)
            {
                if (pezzo.Nome == NomeStrada) continue;
                var lontano = Vector2.Distance(pezzo.Punti[0], arrivo) >= Vector2.Distance(pezzo.Punti[^1], arrivo)
                    ? pezzo.Punti[0]
                    : pezzo.Punti[^1];
                for (var i = 0; i + 1 < cammino.Count; i++)
                for (var j = 0; j + 1 < pezzo.Punti.Count; j++)
                {
                    if (!Geometria2D.Incrocio(cammino[i], cammino[i + 1], pezzo.Punti[j], pezzo.Punti[j + 1],
                            out var t, out _)) continue;
                    var incrocio = Vector2.Lerp(cammino[i], cammino[i + 1], t);
                    var progresso = (lunghezze[i] + Vector2.Distance(cammino[i], incrocio)) / totale;
                    if (progresso < ProgressoMinimoVicolo || progresso > ProgressoMassimoVicolo) continue;
                    if (progresso <= migliore) continue;
                    var dentro = lontano - incrocio;
                    if (dentro.magnitude < LunghezzaMinimaVicolo) continue;
                    var direzione = dentro.normalized;
                    var lungoStrada = (cammino[i + 1] - cammino[i]).normalized;
                    if (Vector2.Angle(direzione, lungoStrada) < AngoloVicolo) continue;
                    migliore = progresso;
                    vicolo = incrocio + direzione * DistanzaVicolo;
                    nerina = incrocio + direzione * Mathf.Min(DistanzaNerina, dentro.magnitude * 0.9f);
                }
            }
            if (migliore < 0f)
                throw new InvalidOperationException($"{NomeStrada}: nessun vicolo laterale da cui fuggire sulla pianta.");
            return (vicolo, nerina);
        }

        /// <summary>La distanza dall'inizio del cammino a ogni suo punto.</summary>
        static float[] Lunghezze(List<Vector2> cammino)
        {
            var lunghezze = new float[cammino.Count];
            for (var i = 1; i < cammino.Count; i++)
                lunghezze[i] = lunghezze[i - 1] + Vector2.Distance(cammino[i - 1], cammino[i]);
            return lunghezze;
        }

        /// <summary>Il punto del cammino a quella distanza dal suo inizio (l'ultimo se il cammino è più corto).</summary>
        static Vector2 PuntoA(List<Vector2> cammino, float distanza)
        {
            var restante = distanza;
            for (var i = 0; i + 1 < cammino.Count; i++)
            {
                var tratto = Vector2.Distance(cammino[i], cammino[i + 1]);
                if (restante <= tratto) return Vector2.Lerp(cammino[i], cammino[i + 1], restante / Mathf.Max(tratto, 1e-4f));
                restante -= tratto;
            }
            return cammino[^1];
        }

        static void Aggiungi(List<Vector2> cammino, Vector2 punto)
        {
            if (cammino.Count > 0 && Vector2.Distance(cammino[^1], punto) < DistanzaMinimaTraPunti) return;
            cammino.Add(punto);
        }

        static List<Vector2> Invertito(List<Vector2> punti)
        {
            var invertiti = new List<Vector2>(punti.Count);
            for (var i = punti.Count - 1; i >= 0; i--) invertiti.Add(punti[i]);
            return invertiti;
        }

        static List<Vector2> Spostato(List<Vector2> punti, Vector2 scostamento)
        {
            var spostati = new List<Vector2>(punti.Count);
            foreach (var punto in punti) spostati.Add(punto + scostamento);
            return spostati;
        }

        static Vector3[] A3(List<Vector2> punti)
        {
            var convertiti = new Vector3[punti.Count];
            for (var i = 0; i < punti.Count; i++) convertiti[i] = A3(punti[i]);
            return convertiti;
        }

        static Vector3 A3(Vector2 punto) => new(punto.x, 0f, punto.y);
    }
}
