using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Trova sulla pianta il punto di ogni porta, torresotto o varco d'acqua del file dei dati. Porte e grade stanno sulla
    /// faccia interna delle mura, dove la loro strada o il loro canale ci arriva o davanti alla loro sagoma OSM, girate come la
    /// corda tra i capi delle due cortine; i
    /// torresotti sulla sagoma OSM o all'incrocio di due strade, girati come la strada che li attraversa.
    /// </summary>
    public static class PostiPorte
    {
        const string Via = "via:";
        const string Canale = "canale:";
        const string Osm = "osm:";
        const string Incrocio = "incrocio:";
        const char SeparatoreIncrocio = '|';

        /// <summary>La cerchia dal confine e tutte le porte posate.</summary>
        public static (AnelloMura Anello, List<PortaPosata> Porte) PosaTutte(IReadOnlyList<PortaDati> dati, PiantaStorica pianta,
            ConfigMura config, float scala)
        {
            var anello = CerchiaMura.Traccia(pianta.Confine, config, scala);
            return (anello, dati.Select(d => Posa(d, pianta, anello, config)).ToList());
        }

        public static PortaPosata Posa(PortaDati dati, PiantaStorica pianta, AnelloMura anello, ConfigMura config)
        {
            var (prefisso, nome) = Dividi(dati);
            var porta = new PortaPosata { Nome = dati.Nome, Tipo = dati.Tipo, Fonte = dati.Fonte };
            switch (prefisso)
            {
                case Via:
                    SulleMura(porta, Linee(pianta.Strade, nome, dati.Nome, "strada"), nome, anello, config);
                    break;
                case Canale:
                    SulleMura(porta, Linee(pianta.Canali, nome, dati.Nome, "canale"), nome, anello, config);
                    break;
                case Osm when dati.Tipo == TipoPorta.Torresotto:
                    SullaSagoma(porta, pianta, nome);
                    break;
                case Osm:
                    SulleMura(porta, new List<List<Vector2>> { new() { Geometria2D.Baricentro(Sagoma(pianta, nome, dati.Nome)) } }, nome, anello, config);
                    break;
                default:
                    AllIncrocio(porta, pianta, nome, config);
                    break;
            }
            if (porta.Tipo is TipoPorta.Porta or TipoPorta.Murata) porta.Impronta = ImprontaCassero(porta, config);
            return porta;
        }

        static (string, string) Dividi(PortaDati dati)
        {
            foreach (var prefisso in new[] { Via, Canale, Osm, Incrocio })
                if (dati.Posizione.StartsWith(prefisso, StringComparison.Ordinal))
                    return (prefisso, dati.Posizione[prefisso.Length..].Trim());
            throw new FormatException($"{dati.Nome}: posizione \"{dati.Posizione}\" senza {Via}, {Canale}, {Osm} o {Incrocio}");
        }

        static List<List<Vector2>> Linee(List<TracciatoPianta> tracciati, string nome, string porta, string cosa)
        {
            var linee = tracciati.Where(t => t.Nome == nome && t.Punti.Count > 0).Select(t => t.Punti).ToList();
            if (linee.Count == 0) throw new InvalidOperationException($"{porta}: nessun {cosa} \"{nome}\" nella pianta");
            return linee;
        }

        /// <summary>Il punto delle mura più vicino alla strada o al canale, che deve arrivarci abbastanza vicino.</summary>
        static void SulleMura(PortaPosata porta, List<List<Vector2>> linee, string nome, AnelloMura anello, ConfigMura config)
        {
            var (punto, distanza) = PiuVicinoAllAnello(linee, anello.Interno);
            if (distanza > config.DistanzaMassimaPorta)
                throw new InvalidOperationException(
                    $"{porta.Nome}: \"{nome}\" arriva a {distanza:0} m dalle mura, più di {config.DistanzaMassimaPorta:0} m");
            porta.Ascissa = CerchiaMura.Ascissa(anello.Interno, punto, out _, out _);
            porta.Larghezza = config.LarghezzaCassero;
            // Il cassero sta sulla corda tra i capi delle due cortine: combacia con entrambe anche dove le mura piegano.
            var prima = CerchiaMura.PuntoA(anello.Interno, porta.Ascissa - porta.Larghezza * 0.5f, out _);
            var dopo = CerchiaMura.PuntoA(anello.Interno, porta.Ascissa + porta.Larghezza * 0.5f, out _);
            porta.Centro = (prima + dopo) * 0.5f;
            porta.Avanti = CerchiaMura.Destra((dopo - prima).normalized);
        }

        /// <summary>Dove una linea incrocia l'anello, o il suo punto più vicino all'anello.</summary>
        static (Vector2 Punto, float Distanza) PiuVicinoAllAnello(List<List<Vector2>> linee, List<Vector2> anello)
        {
            var migliore = (Punto: Vector2.zero, Distanza: float.MaxValue);
            foreach (var linea in linee)
            {
                for (var i = 0; i + 1 < linea.Count; i++)
                for (var j = 0; j < anello.Count; j++)
                    if (Geometria2D.Incrocio(linea[i], linea[i + 1], anello[j], anello[(j + 1) % anello.Count], out var t, out _))
                        return (Vector2.Lerp(linea[i], linea[i + 1], t), 0f);
                foreach (var punto in linea)
                {
                    var distanza = Facciate.DistanzaDalBordo(anello, punto);
                    if (distanza < migliore.Distanza) migliore = (punto, distanza);
                }
            }
            return migliore;
        }

        static void SullaSagoma(PortaPosata porta, PiantaStorica pianta, string nome)
        {
            var sagoma = Sagoma(pianta, nome, porta.Nome);
            var baricentro = Geometria2D.Baricentro(sagoma);
            var lungo = DirezioneStrada(pianta.Strade, baricentro);
            var traverso = Facciate.Sinistra(lungo);
            var lungoStrada = sagoma.Select(p => Vector2.Dot(p - baricentro, lungo)).ToList();
            var diTraverso = sagoma.Select(p => Vector2.Dot(p - baricentro, traverso)).ToList();
            porta.Avanti = lungo;
            porta.Profondita = lungoStrada.Max() - lungoStrada.Min();
            porta.Larghezza = diTraverso.Max() - diTraverso.Min();
            porta.Centro = baricentro + lungo * ((lungoStrada.Max() + lungoStrada.Min()) * 0.5f)
                                      + traverso * ((diTraverso.Max() + diTraverso.Min()) * 0.5f);
            porta.Impronta = Rettangolo(porta.Centro, lungo, porta.Profondita, porta.Larghezza);
        }

        static List<Vector2> Sagoma(PiantaStorica pianta, string nome, string porta) =>
            pianta.Porte.FirstOrDefault(p => p.Nome == nome && p.Sagoma.Count >= 3)?.Sagoma
            ?? throw new InvalidOperationException($"{porta}: nessuna sagoma \"{nome}\" tra le porte di OpenStreetMap");

        static void AllIncrocio(PortaPosata porta, PiantaStorica pianta, string nomi, ConfigMura config)
        {
            var parti = nomi.Split(SeparatoreIncrocio).Select(n => n.Trim()).ToArray();
            if (parti.Length != 2) throw new FormatException($"{porta.Nome}: un incrocio vuole due strade separate da \"{SeparatoreIncrocio}\"");
            var prima = Linee(pianta.Strade, parti[0], porta.Nome, "strada");
            var seconda = Linee(pianta.Strade, parti[1], porta.Nome, "strada");
            var incrocio = PrimoIncrocio(prima, seconda)
                           ?? throw new InvalidOperationException($"{porta.Nome}: \"{parti[0]}\" e \"{parti[1]}\" non si incrociano");
            porta.Centro = incrocio.Punto;
            porta.Avanti = incrocio.Direzione;
            porta.Profondita = config.ProfonditaTorresotto;
            porta.Larghezza = config.LarghezzaTorresotto;
            porta.Impronta = Rettangolo(porta.Centro, porta.Avanti, porta.Profondita, porta.Larghezza);
        }

        static (Vector2 Punto, Vector2 Direzione)? PrimoIncrocio(List<List<Vector2>> prima, List<List<Vector2>> seconda)
        {
            foreach (var a in prima)
            foreach (var b in seconda)
                for (var i = 0; i + 1 < a.Count; i++)
                for (var j = 0; j + 1 < b.Count; j++)
                    if (Geometria2D.Incrocio(a[i], a[i + 1], b[j], b[j + 1], out var t, out _))
                        return (Vector2.Lerp(a[i], a[i + 1], t), (a[i + 1] - a[i]).normalized);
            return null;
        }

        /// <summary>Direzione del tratto di strada più vicino al punto.</summary>
        static Vector2 DirezioneStrada(List<TracciatoPianta> strade, Vector2 punto)
        {
            var migliore = float.MaxValue;
            var direzione = Vector2.right;
            foreach (var strada in strade)
                for (var i = 0; i + 1 < strada.Punti.Count; i++)
                {
                    var lato = strada.Punti[i + 1] - strada.Punti[i];
                    if (lato.sqrMagnitude < 1e-8f) continue;
                    Geometria2D.Proiezione(strada.Punti[i], strada.Punti[i + 1], punto, out var distanza);
                    if (distanza >= migliore) continue;
                    migliore = distanza;
                    direzione = lato.normalized;
                }
            return direzione;
        }

        /// <summary>Il cassero lungo le mura, dalla città (sporgenza dentro) a oltre la faccia esterna (sporgenza fuori).</summary>
        static List<Vector2> ImprontaCassero(PortaPosata porta, ConfigMura config)
        {
            var dentro = config.SporgenzaDentro;
            var fuori = config.SpessoreCinta + config.SporgenzaFuori;
            var centro = porta.Centro + porta.Avanti * ((fuori - dentro) * 0.5f);
            return Rettangolo(centro, porta.Avanti, dentro + fuori, porta.Larghezza);
        }

        /// <summary>Rettangolo antiorario centrato, lungo <paramref name="lunghezza"/> nella direzione data e largo di traverso.</summary>
        public static List<Vector2> Rettangolo(Vector2 centro, Vector2 lungo, float lunghezza, float larghezza)
        {
            var a = lungo.normalized * (lunghezza * 0.5f);
            var b = Facciate.Sinistra(lungo.normalized) * (larghezza * 0.5f);
            return new List<Vector2> { centro - a - b, centro + a - b, centro + a + b, centro - a + b };
        }
    }
}
