using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace OmbreDiBologna
{
    /// <summary>
    /// Gli isolati della pianta storica diventano case: la facciata sta a mezza strada dal contorno, l'anello delle case è
    /// profondo quanto ci sta, i lotti si allargano verso le mura e i piani vengono dalla zona di altezze-1506.tsv (centro,
    /// strade maggiori, mura, canali; vedi <see cref="AltezzeCase"/>). Gli isolati dei conventi diventano
    /// recinti con il chiostro, quelli più vicini alle mura in parte orti; dove passano canali scoperti, piazze chiuse o
    /// torri, e dove stanno gli ingombri (porte, torresotti, mulini, tintorie), le case si tolgono.
    /// </summary>
    public static class DisposizioneBologna
    {
        const int MoltiplicatoreSeme = 7919;
        public const int PrimoFronteChiostro = 100;
        const string NomeChiostro = "Chiostro";

        /// <summary>
        /// <paramref name="citta"/> deve avere già le altezze di <paramref name="altezze"/> (<see cref="AltezzeCase.Applica"/>):
        /// il builder delle case le legge da lì.
        /// </summary>
        public static CittaStorica Disponi(PiantaStorica pianta, ConfigCitta citta, ConfigIsolati config, AltezzeCase altezze,
            ConfigAltezze configAltezze, IReadOnlyList<TorreSullaPianta> torri, IReadOnlyList<ConventoSullaPianta> conventi,
            IReadOnlyList<List<Vector2>> ingombri = null)
        {
            Valida(citta, config, altezze, configAltezze);
            var contesto = new ContestoBologna(pianta, citta, config, altezze, configAltezze);
            var perIsolato = AssegnaConventi(pianta, conventi);
            var esito = new CittaStorica();
            for (var i = 0; i < pianta.Isolati.Count; i++)
            {
                var caso = new Random(unchecked(citta.Seme * MoltiplicatoreSeme + i));
                var isolato = Costruisci(i, pianta.Isolati[i], contesto, perIsolato.GetValueOrDefault(i), caso);
                if (isolato == null) esito.Scartati.Add(i);
                else esito.Isolati.Add(isolato);
            }
            if (ingombri is { Count: > 0 })
                foreach (var isolato in esito.Isolati)
                    TogliDove(isolato, poligono => ingombri.Any(ingombro => Facciate.SiSovrappongono(poligono, ingombro)));
            foreach (var torre in torri) RecintiETorri.PosaTorre(esito, pianta, torre, config);
            foreach (var isolato in esito.Isolati) RicalcolaCode(isolato);
            return esito;
        }

        static void Valida(ConfigCitta citta, ConfigIsolati config, AltezzeCase altezze, ConfigAltezze configAltezze)
        {
            DisposizioneCitta.Valida(citta);
            DisposizioneCitta.ValidaArchi(citta, Mathf.Min(config.LottiCentro.x, config.LottiMura.x), Mathf.Max(config.LottiCentro.y, config.LottiMura.y));
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("Configurazione degli isolati non valida: " + string.Join("; ", errori) + ".");
            errori = configAltezze.Errori();
            if (errori.Count > 0) throw new ArgumentException("Configurazione delle altezze non valida: " + string.Join("; ", errori) + ".");
            if (!Mathf.Approximately(citta.AltezzaPortico, altezze.PianoTerra) || !Mathf.Approximately(citta.AltezzaPiano, altezze.PianoAlto) ||
                !Mathf.Approximately(citta.AltezzaSottotetto, altezze.Sottotetto))
                throw new ArgumentException("Le altezze di piano terra, piani e sottotetto della configurazione delle case non sono quelle di " +
                                            "altezze-1506.tsv: chiama AltezzeCase.Applica prima di disporre la città.");
        }

        /// <summary>Ogni convento va all'isolato che contiene il suo punto o, se cade su una piazza, al più vicino.</summary>
        static Dictionary<int, ConventoSullaPianta> AssegnaConventi(PiantaStorica pianta, IReadOnlyList<ConventoSullaPianta> conventi)
        {
            var assegnati = new Dictionary<int, ConventoSullaPianta>();
            if (pianta.Isolati.Count == 0) return assegnati;
            foreach (var convento in conventi)
            {
                var indice = Enumerable.Range(0, pianta.Isolati.Count)
                    .OrderBy(i => Geometria2D.Contiene(pianta.Isolati[i].Contorno, convento.Punto) ? 0f
                        : Facciate.DistanzaDalBordo(pianta.Isolati[i].Contorno, convento.Punto))
                    .First();
                assegnati[indice] = convento;
            }
            return assegnati;
        }

        static IsolatoCostruito Costruisci(int indice, IsolatoPianta pianta, ContestoBologna contesto, ConventoSullaPianta convento, Random caso)
        {
            var config = contesto.Config;
            var semplice = Facciate.Semplifica(pianta.Contorno, pianta.NomiLati, config.TolleranzaSemplifica, config.LatoMinimo);
            if (!Facciate.Semplice(semplice.Punti)) semplice = new ContornoConNomi { Punti = pianta.Contorno, Nomi = pianta.NomiLati };
            var rientro = Facciata(semplice, contesto);
            if (rientro == null) return null;
            var facciata = rientro.Rientrato;
            var nomi = rientro.Contorno.Nomi;
            var isolato = new IsolatoCostruito
            {
                Indice = indice, Facciata = facciata, Centro = Geometria2D.PuntoInterno(pianta.Contorno), Cortile = facciata,
            };
            if (convento != null)
            {
                RecintiETorri.Convento(isolato, convento, contesto, caso);
                return isolato;
            }
            var anello = AnelloPiuProfondo(facciata, nomi, contesto);
            if (anello == null) return Massa(isolato, nomi, contesto, caso);
            isolato.Tipo = TipoIsolato.Case;
            isolato.Profondita = anello.Profondita;
            isolato.Cortile = anello.Interno;
            AggiungiCase(isolato, anello, contesto, caso, null);
            if (contesto.VersoLeMura(isolato.Centro) >= config.SogliaOrti && caso.NextDouble() < config.ProbabilitaOrto)
                RecintiETorri.FaiOrto(isolato, config, caso);
            TogliDove(isolato, poligono => pianta.Buchi.Any(b => Facciate.SiSovrappongono(poligono, b)) || contesto.SulCanale(poligono));
            return isolato;
        }

        /// <summary>
        /// La facciata a mezza strada dal contorno; dove le vie strette e storte non lo permettono, a un quarto di strada e
        /// poi sul contorno stesso.
        /// </summary>
        static Rientro Facciata(ContornoConNomi contorno, ContestoBologna contesto)
        {
            foreach (var quota in QuoteStrada)
            {
                var distanze = contorno.Nomi.Select(n => contesto.MezzaStrada(n) * quota).ToList();
                var rientro = Facciate.Regola(contorno.Punti, contorno.Nomi, distanze, contesto.Config.SvoltaMassima);
                if (rientro != null) return rientro;
            }
            return null;
        }

        static readonly float[] QuoteStrada = { 1f, 0.5f, 0.05f };

        /// <summary>
        /// L'anello più profondo che ci sta, dalla profondità delle case fino alla minima. A ogni profondità la facciata si
        /// regola: i lati che non reggono le case si chiudono e gli spigoli troppo acuti si smussano.
        /// </summary>
        static Anello AnelloPiuProfondo(List<Vector2> facciata, List<string> nomi, ContestoBologna contesto)
        {
            var config = contesto.Config;
            for (var profondita = contesto.Citta.ProfonditaCase; profondita >= config.ProfonditaMinima; profondita *= config.RiduzioneProfondita)
            {
                var regolata = Facciate.Regola(facciata, nomi, Enumerable.Repeat(profondita, facciata.Count).ToList(), config.SvoltaMassima);
                if (regolata == null) continue;
                var anello = AnelloIsolato.Costruisci(regolata.Contorno.Punti, regolata.Contorno.Nomi, profondita, contesto.Citta.Modulo,
                    contesto.ModuliLotto, config.SvoltaMassima);
                if (anello != null) return anello;
            }
            return null;
        }

        static IsolatoCostruito Massa(IsolatoCostruito isolato, List<string> nomi, ContestoBologna contesto, Random caso)
        {
            if (Geometria2D.Area(isolato.Facciata) > contesto.Config.AreaMassimaMassa) return null;
            isolato.Tipo = TipoIsolato.Massa;
            var tratti = isolato.Facciata.Select((p, i) => new TrattoFacciata(p, isolato.Facciata[(i + 1) % isolato.Facciata.Count], nomi[i])).ToList();
            var zona = contesto.ZonaDi(isolato.Centro, StradaMaggiore(tratti, contesto));
            isolato.Angoli.Add(Corpo(isolato.Facciata, tratti, zona, contesto.PianiIn(zona), contesto.Citta, caso,
                StradaMaggiore(tratti, contesto) ?? tratti.Select(t => t.Strada).FirstOrDefault() ?? string.Empty));
            isolato.Cortile = new List<Vector2>();
            return isolato;
        }

        /// <summary>
        /// Le case dei fronti dell'anello e i suoi pezzi d'angolo. Con <paramref name="chiostro"/> sono le ali di un chiostro:
        /// tutte con il portico, alte uguali e di una tinta sola.
        /// </summary>
        public static void AggiungiCase(IsolatoCostruito isolato, Anello anello, ContestoBologna contesto, Random caso, int? chiostro)
        {
            var citta = contesto.Citta;
            var primoFronte = chiostro.HasValue ? PrimoFronteChiostro : 0;
            foreach (var fronte in anello.Fronti.Where(f => f.Moduli > 0))
            {
                var medio = fronte.Inizio + fronte.Direzione * (fronte.Lunghezza * 0.5f);
                var lotti = DivisioneLotti.Dividi(fronte.Moduli, fronte.ModuliLotto.x, fronte.ModuliLotto.y, caso);
                var zona = chiostro.HasValue ? ZonaAltezza.Centro : contesto.ZonaDi(medio, fronte.Strada);
                var piani = chiostro.HasValue
                    ? Enumerable.Repeat(contesto.Altezze.PianiChiostro, lotti.Length).ToArray()
                    : SequenzaPiani(lotti.Length, contesto.PianiIn(zona), citta, caso);
                var portico = chiostro.HasValue || contesto.Config.Porticata(fronte.Strada);
                AggiungiFronte(isolato, primoFronte + fronte.Lato, fronte, anello.Profondita, lotti, piani, zona, portico, chiostro, citta, caso);
            }
            foreach (var angolo in anello.Angoli)
            {
                var zona = chiostro.HasValue
                    ? ZonaAltezza.Centro
                    : contesto.ZonaDi(Geometria2D.Baricentro(angolo.Contorno), StradaMaggiore(angolo.SullaStrada, contesto));
                var piani = chiostro.HasValue ? new Vector2Int(contesto.Altezze.PianiChiostro, contesto.Altezze.PianiChiostro) : contesto.PianiIn(zona);
                var corpo = Corpo(angolo.Contorno, angolo.SullaStrada, zona, piani, citta, caso,
                    StradaMaggiore(angolo.SullaStrada, contesto) ?? angolo.SullaStrada.Select(t => t.Strada).FirstOrDefault() ?? string.Empty);
                if (chiostro.HasValue) corpo.Tinta = chiostro.Value;
                isolato.Angoli.Add(corpo);
            }
        }

        static int[] SequenzaPiani(int quante, Vector2Int piani, ConfigCitta citta, Random caso) =>
            Piani.Sequenza(quante, piani.x, piani.y, citta.SaltoPianiMassimo, caso);

        /// <summary>La prima strada maggiore fra quelle su cui guarda un pezzo, se c'è.</summary>
        static string StradaMaggiore(IEnumerable<TrattoFacciata> tratti, ContestoBologna contesto) =>
            tratti.Select(t => t.Strada).FirstOrDefault(contesto.ConfigAltezze.Maggiore);

        static float Facciata(int piani, ConfigCitta citta) =>
            Piani.AltezzaFacciata(piani, citta.AltezzaPortico, citta.AltezzaPiano, citta.AltezzaSottotetto);

        /// <summary>
        /// Le case vanno lungo la loro destra, che è contraria al verso del fronte: si parte dalla fine del fronte, così il
        /// pilastro tra due case resta della seconda come nella città di prova.
        /// </summary>
        static void AggiungiFronte(IsolatoCostruito isolato, int numeroFronte, FronteAnello fronte, float profondita, int[] lotti, int[] piani,
            ZonaAltezza zona, bool portico, int? tintaUnica, ConfigCitta citta, Random caso)
        {
            var d = fronte.Direzione;
            var fine = fronte.Inizio + d * fronte.Lunghezza;
            var avanti = new Vector3(d.y, 0f, -d.x);
            var percorso = 0f;
            var tinta = -1;
            for (var i = 0; i < lotti.Length; i++)
            {
                var larghezza = lotti[i] * citta.Modulo;
                tinta = tintaUnica ?? DisposizioneCitta.TintaDiversa(tinta, citta.Tinte.Length, caso);
                var centro = fine - d * (percorso + larghezza * 0.5f);
                var casa = new Casa
                {
                    Isolato = isolato.Indice, Fronte = numeroFronte, Indice = i,
                    Origine = new Vector3(centro.x, 0f, centro.y), Avanti = avanti,
                    Larghezza = larghezza, Profondita = profondita, Piani = piani[i], Zona = zona,
                    AltezzaFacciata = Facciata(piani[i], citta),
                    Tinta = tinta, Portico = portico, Via = fronte.Strada ?? string.Empty,
                };
                DisposizioneCitta.DecoraTetto(casa, citta, caso);
                isolato.Case.Add(casa);
                percorso += larghezza;
            }
        }

        public static CorpoAngolo Corpo(List<Vector2> contorno, IEnumerable<TrattoFacciata> sullaStrada, ZonaAltezza zona, Vector2Int piani,
            ConfigCitta citta, Random caso, string via = "")
        {
            var numero = caso.Next(piani.x, piani.y + 1);
            var tratti = sullaStrada.ToList();
            return new CorpoAngolo
            {
                Contorno = contorno, SullaStrada = tratti, Piani = numero, Zona = zona,
                AltezzaFacciata = Facciata(numero, citta),
                Tinta = caso.Next(citta.Tinte.Length),
                Via = via ?? tratti.Select(t => t.Strada).FirstOrDefault() ?? string.Empty,
            };
        }

        /// <summary>Toglie case e pezzi d'angolo il cui poligono soddisfa la condizione (piazze chiuse, canali, torri).</summary>
        public static void TogliDove(IsolatoCostruito isolato, Func<List<Vector2>, bool> condizione)
        {
            isolato.Case.RemoveAll(c => condizione(c.ImprontaSullaPianta()));
            isolato.Angoli.RemoveAll(a => condizione(a.Contorno));
        }

        /// <summary>Dopo aver tolto delle case, la prima e l'ultima di ogni fila rimasta chiudono il portico con un pilastro.</summary>
        static void RicalcolaCode(IsolatoCostruito isolato)
        {
            var presenti = isolato.Case.Select(c => (c.Fronte, c.Indice)).ToHashSet();
            foreach (var casa in isolato.Case)
            {
                casa.PrimaDelFronte = !presenti.Contains((casa.Fronte, casa.Indice - 1));
                casa.UltimaDelFronte = !presenti.Contains((casa.Fronte, casa.Indice + 1));
            }
        }

        public static List<string> NomiChiostro(int lati) => Enumerable.Repeat(NomeChiostro, lati).ToList();
    }
}
