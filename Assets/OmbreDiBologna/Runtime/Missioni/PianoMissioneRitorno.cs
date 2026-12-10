using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I posti della parte A in metri di scena (x, y, z): la folla davanti alla rocca, Ferracane tra le rovine, Nerina in quota.</summary>
    public sealed class PostiMissioneRocca
    {
        public Vector3 PartenzaLucio;
        public Vector3 Folla;
        public Vector3 Capopopolo;
        public Vector3 Ferracane;
        public Vector3 PuntoDiFuga;
        public Vector3 Nerina;
        public Vector3 CentroRuderi;
    }

    /// <summary>I posti della parte B in metri di scena: i ponteggi, la cima, Torrani, la caduta della statua e Nerina in quota.</summary>
    public sealed class PostiMissioneStatua
    {
        public Vector3 PartenzaLucio;
        /// <summary>La folla in piazza, lontana dal punto dove arriva la statua.</summary>
        public Vector3 PiazzaPiena;
        public Vector3 PuntoCadutaStatua;
        public Vector3 CimaPonteggi;
        public Vector3 Torrani;
        public Vector3 PuntoDiFuga;
        public Vector3 Nerina;
        /// <summary>I pianerottoli dei ponteggi, da terra fino alla statua.</summary>
        public Vector3[] Ponteggi = Array.Empty<Vector3>();
    }

    /// <summary>
    /// Dove mettere la missione 7 sulla pianta vera: la parte A attorno all'impronta della rocca di Galliera (folla davanti
    /// ai ruderi, Ferracane tra le rovine, Lucio ad almeno venti metri, Nerina sul tetto della casa più vicina) e la parte B
    /// davanti a San Petronio (ponteggi sulla facciata fino alla statua, Torrani in cima, il punto di caduta in piazza fuori
    /// dalla folla). Tutto in pianta, come i piani delle altre missioni; le quote dei tetti vengono dalle altezze vere.
    /// </summary>
    public static class PianoMissioneRitorno
    {
        public const string NomePiazza = "Piazza Maggiore";

        /// <summary>Quanto ci si avvicina al bordo della piazza: i vertici sono sulle strade.</summary>
        const float VersoIlBordoPiazza = 0.8f;
        /// <summary>Quanto si esce dal bordo per la fuga in strada.</summary>
        const float FuoriDalBordoPiazza = 1.15f;
        /// <summary>Due posti più vicini di così sono lo stesso posto.</summary>
        const float DistanzaTraPuntiDistinti = 3f;

        public static PostiMissioneRocca CalcolaRocca(ImprontaLuogo rocca, CittaStorica citta, ConfigCitta config,
            ConfigRitorno ritorno)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (ritorno == null) throw new ArgumentNullException(nameof(ritorno));
            if (rocca.Larghezza <= 0f || rocca.Profondita <= 0f)
                throw new ArgumentOutOfRangeException(nameof(rocca), "la rocca non ha un'impronta");

            var avanti = rocca.Avanti;
            var destra = rocca.Destra;
            var facciata = rocca.Facciata;

            var ferracane = rocca.Centro - destra * ritorno.ScostamentoFerracane;
            var folla = facciata + avanti * ritorno.DistanzaFollaDaiRuderi;
            var partenza = facciata + avanti * ritorno.DistanzaPartenzaDaiRuderi +
                           destra * ritorno.ScostamentoPartenza;
            partenza = AlmenoLontano(partenza, ferracane, ritorno.DistanzaMinimaPartenzaRocca, avanti);

            return new PostiMissioneRocca
            {
                PartenzaLucio = A3(partenza),
                Folla = A3(folla),
                Capopopolo = A3(folla - destra * ritorno.ScostamentoCapopopolo),
                Ferracane = A3(ferracane),
                PuntoDiFuga = A3(facciata + avanti * (ritorno.DistanzaPartenzaDaiRuderi + ritorno.DistanzaFuga)),
                Nerina = Nerina(citta, rocca.Centro, config, ritorno),
                CentroRuderi = A3(rocca.Centro),
            };
        }

        /// <summary>Gli errori dei dati della parte A: vuoto se ogni bersaglio ha un posto tra le rovine.</summary>
        public static List<string> VerificaRocca(Missione missione, PostiMissioneRocca piano)
        {
            var noti = new HashSet<string>
            {
                MissioniDelGioco.FollaAllaRocca, MissioniDelGioco.CapopopoloRocca, MissioniDelGioco.Ferracane,
                MissioniDelGioco.PuntoFugaRocca, MissioniDelGioco.Nerina,
            };
            return Verifica(missione, noti, piano != null, "la rocca di Galliera");
        }

        public static PostiMissioneStatua CalcolaStatua(ImprontaLuogo sanPetronio, PiantaStorica pianta, CittaStorica citta,
            ConfigCitta config, ConfigRitorno ritorno, float quotaStatua, float altezzaStatua)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (ritorno == null) throw new ArgumentNullException(nameof(ritorno));
            if (quotaStatua < 0f)
                throw new ArgumentOutOfRangeException(nameof(quotaStatua), "la statua non può stare sotto terra");
            if (altezzaStatua <= 0f)
                throw new ArgumentOutOfRangeException(nameof(altezzaStatua), "la statua deve stare sopra la facciata");

            var piazza = Piazza(pianta);
            var centro = Geometria2D.PuntoInterno(piazza.Punti);
            var facciata = sanPetronio.Facciata;
            var avanti = sanPetronio.Avanti;
            var cimaStatua = quotaStatua + altezzaStatua;

            // La statua ruota sul perno alla base, che sporge appena dalla facciata: la cima arriva tanto lontano
            // quanto è alta la statua, non quanto è in alto il suo piede.
            var caduta = facciata + avanti * (ritorno.SporgenzaBaseStatua + altezzaStatua);
            // Gli appigli stanno sul bordo esterno delle assi; in cima ci si sta al centro dell'asse, che è largo
            // <see cref="ConfigRitorno.DistanzaPonteggiDallaFacciata"/>: sul bordo il CharacterController non trova appoggio.
            var bordo = facciata + avanti * ritorno.DistanzaPonteggiDallaFacciata;
            var cima = facciata + avanti * (ritorno.DistanzaPonteggiDallaFacciata * 0.5f);
            var torrani = cima + sanPetronio.Destra * ritorno.ScostamentoTorrani;
            var piazzaPiena = PuntoLontano(piazza, caduta, ritorno.MargineCadutaDallaFolla, centro);
            var partenza = Partenza(piazza, torrani, piazzaPiena, ritorno.DistanzaMinimaPartenzaStatua);

            return new PostiMissioneStatua
            {
                PartenzaLucio = A3(partenza),
                PiazzaPiena = A3(piazzaPiena),
                PuntoCadutaStatua = A3(caduta),
                CimaPonteggi = A3(cima, cimaStatua),
                Torrani = A3(torrani, cimaStatua),
                PuntoDiFuga = A3(Fuori(piazza, facciata)),
                Nerina = Nerina(citta, centro, config, ritorno),
                Ponteggi = Ponteggi(bordo, cimaStatua, ritorno.PassoPonteggi),
            };
        }

        /// <summary>Gli errori dei dati della parte B: vuoto se ogni bersaglio ha un posto davanti a San Petronio.</summary>
        public static List<string> VerificaStatua(Missione missione, PostiMissioneStatua piano)
        {
            var noti = new HashSet<string>
            {
                MissioniDelGioco.PiazzaPiena, MissioniDelGioco.CadutaDellaStatua, MissioniDelGioco.CimaDeiPonteggi,
                MissioniDelGioco.TorraniDeiPonteggi, MissioniDelGioco.PuntoFugaStatua, MissioniDelGioco.Nerina,
            };
            return Verifica(missione, noti, piano != null, "i ponteggi di San Petronio");
        }

        static List<string> Verifica(Missione missione, HashSet<string> noti, bool cEPiano, string dove)
        {
            var errori = new List<string>();
            if (missione == null)
            {
                errori.Add("Manca la missione.");
                return errori;
            }
            errori.AddRange(missione.Valida());
            if (missione.Obiettivi != null)
                foreach (var obiettivo in missione.Obiettivi)
                    if (obiettivo != null && obiettivo.VuoleBersaglio && !noti.Contains(obiettivo.IdBersaglio))
                        errori.Add($"L'obiettivo {obiettivo.Tipo} punta a \"{obiettivo.IdBersaglio}\", che {dove} non ha.");
            if (!cEPiano) errori.Add("Manca il piano dei posti.");
            return errori;
        }

        static TracciatoPianta Piazza(PiantaStorica pianta)
        {
            if (pianta != null && pianta.Piazze != null)
                foreach (var piazza in pianta.Piazze)
                    if (piazza != null && piazza.Nome == NomePiazza && piazza.Punti.Count >= 3)
                        return piazza;
            throw new InvalidOperationException($"Bologna 1506: manca {NomePiazza} nella pianta.");
        }

        /// <summary>Il posto della piazza più lontano da un punto, tenendosi dentro il bordo e almeno a una distanza minima.</summary>
        static Vector2 PuntoLontano(TracciatoPianta piazza, Vector2 da, float minima, Vector2 centro)
        {
            var migliore = centro;
            var massima = Vector2.Distance(centro, da);
            foreach (var vertice in piazza.Punti)
            {
                var punto = InPiazza(piazza, vertice);
                if (punto == null) continue;
                var distanza = Vector2.Distance(punto.Value, da);
                if (distanza <= massima) continue;
                massima = distanza;
                migliore = punto.Value;
            }
            if (massima >= minima) return migliore;
            var direzione = migliore - da;
            return direzione.sqrMagnitude > 1e-6f ? migliore + direzione.normalized * (minima - massima) : migliore;
        }

        /// <summary>
        /// La partenza di Lucio: il vertice della piazza più lontano dai ponteggi, dentro il bordo, lontano dalla folla e ad
        /// almeno la distanza minima da Torrani.
        /// </summary>
        static Vector2 Partenza(TracciatoPianta piazza, Vector2 torrani, Vector2 folla, float minima)
        {
            var migliore = Geometria2D.PuntoInterno(piazza.Punti);
            var massima = -1f;
            foreach (var vertice in piazza.Punti)
            {
                var punto = InPiazza(piazza, vertice);
                if (punto == null) continue;
                if (Vector2.Distance(punto.Value, folla) < DistanzaTraPuntiDistinti) continue;
                var distanza = Vector2.Distance(punto.Value, torrani);
                if (distanza <= massima) continue;
                massima = distanza;
                migliore = punto.Value;
            }
            return AlmenoLontano(migliore, torrani, minima, (migliore - torrani).normalized);
        }

        /// <summary>Il punto dove si esce dalla piazza, oltre il vertice più lontano dalla facciata.</summary>
        static Vector2 Fuori(TracciatoPianta piazza, Vector2 facciata)
        {
            var centro = Geometria2D.PuntoInterno(piazza.Punti);
            var vertice = centro;
            var massima = -1f;
            foreach (var punto in piazza.Punti)
            {
                var distanza = Vector2.Distance(punto, facciata);
                if (distanza <= massima) continue;
                massima = distanza;
                vertice = punto;
            }
            return centro + (vertice - centro) * FuoriDalBordoPiazza;
        }

        static Vector2? InPiazza(TracciatoPianta piazza, Vector2 vertice)
        {
            var punto = Vector2.Lerp(Geometria2D.PuntoInterno(piazza.Punti), vertice, VersoIlBordoPiazza);
            return Geometria2D.Contiene(piazza.Punti, punto) ? punto : null;
        }

        static Vector3[] Ponteggi(Vector2 cima, float altezza, float passo)
        {
            var passi = Mathf.Max(1, Mathf.CeilToInt(altezza / Mathf.Max(0.01f, passo)));
            var punti = new Vector3[passi + 1];
            for (var i = 0; i <= passi; i++)
                punti[i] = A3(cima, i == passi ? altezza : i * passo);
            return punti;
        }

        /// <summary>Nerina sul colmo della casa più vicina, un poco di lato.</summary>
        static Vector3 Nerina(CittaStorica citta, Vector2 centro, ConfigCitta config, ConfigRitorno ritorno)
        {
            var casa = CasaPiuVicina(citta, centro);
            if (casa == null) throw new InvalidOperationException("Bologna 1506 non ha case: Nerina non ha un tetto.");
            var destra = new Vector3(casa.Destra.x, 0f, casa.Destra.z);
            return PianoMissioneBologna.Colmo(casa, config) + destra * ritorno.ScostamentoNerina;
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

        /// <summary>Se un posto è troppo vicino, lo si spinge indietro lungo una direzione.</summary>
        static Vector2 AlmenoLontano(Vector2 punto, Vector2 da, float minima, Vector2 direzione)
        {
            var distanza = Vector2.Distance(punto, da);
            return distanza >= minima ? punto : punto + direzione.normalized * (minima - distanza);
        }

        static Vector3 A3(Vector2 punto, float quota = 0f) => new(punto.x, quota, punto.y);
    }
}
