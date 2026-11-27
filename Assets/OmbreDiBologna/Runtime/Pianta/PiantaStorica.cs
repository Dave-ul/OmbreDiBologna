using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Strada, canale, piazza o porta in metri di gioco.</summary>
    public sealed class TracciatoPianta
    {
        public string Nome = "";
        public List<Vector2> Punti = new();
        /// <summary>Da facciata a facciata, in metri di gioco (solo strade).</summary>
        public float Larghezza;
        public bool Coperto;
        /// <summary>Per le porte: la sagoma in OpenStreetMap (il punto in <see cref="Punti"/> è il suo baricentro).</summary>
        public List<Vector2> Sagoma = new();
    }

    /// <summary>Un isolato: faccia del grafo delle strade, in senso antiorario, con la via di ogni lato.</summary>
    public sealed class IsolatoPianta
    {
        public List<Vector2> Contorno = new();
        public List<string> NomiLati = new();
        /// <summary>Piazze chiuse dentro l'isolato e staccate dalle strade (cortili aperti, sagrati): lì non si costruisce.</summary>
        public List<List<Vector2>> Buchi = new();
    }

    /// <summary>
    /// La pianta di Bologna nel 1506 in metri di gioco (x est, y nord, origine in Piazza Maggiore): gli elementi
    /// OSM corretti, ritagliati dentro le mura, e gli isolati ricavati dal grafo delle strade.
    /// </summary>
    public sealed class PiantaStorica
    {
        public const string NomeMura = "Mura";

        public List<Vector2> Confine = new();
        public List<TracciatoPianta> Strade = new();
        public List<TracciatoPianta> Canali = new();
        /// <summary>I pezzi dei canali fuori dalle mura, interi fino al bordo dei dati.</summary>
        public List<TracciatoPianta> CanaliFuori = new();
        public List<TracciatoPianta> Piazze = new();
        public List<TracciatoPianta> Porte = new();
        public List<IsolatoPianta> Isolati = new();
        /// <summary>Facce del grafo riconosciute come piazze e quindi non costruite.</summary>
        public List<List<Vector2>> FaccePiazza = new();
        public List<Correzione> CorrezioniInutili = new();

        public static PiantaStorica Costruisci(IReadOnlyList<ElementoPianta> osm, IReadOnlyList<Correzione> correzioni, ConfigPianta config)
        {
            var esito = CorrezioniPianta.Applica(osm, correzioni);
            var proiezione = new ProiezioneLocale(config.Origine, config.Scala);
            var pianta = new PiantaStorica { CorrezioniInutili = esito.Inutili };
            List<Vector2> Proietta(List<PuntoGeo> tratto) => tratto.Select(proiezione.InMetri).ToList();
            IEnumerable<ElementoPianta> DiTipo(TipoElemento tipo) => esito.Elementi.Where(e => e.Tipo == tipo);

            var mura = DiTipo(TipoElemento.Mura).SelectMany(e => e.Tratti).Select(Proietta).ToList();
            if (mura.Count == 0)
                throw new InvalidOperationException("nessun elemento \"mura\": senza i viali non si traccia il confine");
            pianta.Confine = ConfineCitta.Stellato(Vector2.zero, mura, config.SettoriConfine, config.PassoCampioniConfine * config.Scala);

            pianta.Strade = Ritagliati(DiTipo(TipoElemento.Strada), Proietta, pianta.Confine,
                e => (e.Larghezza ?? config.LarghezzaDi(e.Classe)) * config.Scala);
            pianta.Canali = Ritagliati(DiTipo(TipoElemento.Canale), Proietta, pianta.Confine, _ => 0f);
            pianta.CanaliFuori = DiTipo(TipoElemento.Canale).SelectMany(e => e.Tratti
                    .SelectMany(t => Geometria2D.RitagliaFuori(Proietta(t), pianta.Confine))
                    .Select(pezzo => new TracciatoPianta { Nome = e.Nome, Punti = pezzo, Coperto = e.Coperto }))
                .ToList();
            pianta.Piazze = DiTipo(TipoElemento.Piazza).Where(e => e.Poligono).SelectMany(e => e.Tratti
                    .Select(t => new TracciatoPianta { Nome = e.Nome, Punti = SenzaChiusura(Proietta(t)) }))
                .Where(p => p.Punti.Count >= 3 && Geometria2D.Contiene(pianta.Confine, Geometria2D.Baricentro(p.Punti)))
                .ToList();
            pianta.Porte = DiTipo(TipoElemento.Porta).Select(e =>
            {
                var sagoma = SenzaChiusura(Proietta(e.Tratti[0]));
                return new TracciatoPianta { Nome = e.Nome, Punti = { Geometria2D.Baricentro(sagoma) }, Sagoma = sagoma };
            }).ToList();
            var bordi = DiTipo(TipoElemento.Strada).Concat(DiTipo(TipoElemento.Piazza).Where(e => e.Poligono));
            ClassificaFacce(pianta, Grafo(bordi, Proietta, pianta.Confine, config), config);
            return pianta;
        }

        static List<TracciatoPianta> Ritagliati(IEnumerable<ElementoPianta> elementi, Func<List<PuntoGeo>, List<Vector2>> proietta,
            List<Vector2> confine, Func<ElementoPianta, float> larghezza) =>
            elementi.SelectMany(e => e.Tratti.SelectMany(t => Geometria2D.Ritaglia(proietta(t), confine))
                    .Select(pezzo => new TracciatoPianta { Nome = e.Nome, Punti = pezzo, Larghezza = larghezza(e), Coperto = e.Coperto }))
                .ToList();

        /// <summary>Le strade e i contorni delle piazze: una piazza divide l'isolato in cui sta da ciò che le si affaccia.</summary>
        static List<FacciaGrafo> Grafo(IEnumerable<ElementoPianta> strade, Func<List<PuntoGeo>, List<Vector2>> proietta,
            List<Vector2> confine, ConfigPianta config)
        {
            var grafo = new GrafoStrade(config.TolleranzaAggancio * config.Scala);
            foreach (var strada in strade)
                foreach (var tratto in strada.Tratti)
                    grafo.AggiungiLinea(proietta(tratto), strada.Nome);
            grafo.Ritaglia(confine, NomeMura);
            return grafo.Facce(config.AreaMinimaIsolato * config.Scala * config.Scala);
        }

        /// <summary>
        /// Una faccia è una piazza se il suo bordo viene quasi tutto da vie con nome di piazza o se le piazze OSM che
        /// contiene ne coprono gran parte. Le piazze più piccole restano buchi dentro l'isolato.
        /// </summary>
        static void ClassificaFacce(PiantaStorica pianta, List<FacciaGrafo> facce, ConfigPianta config)
        {
            var piazze = pianta.Piazze.Select(p => (contorno: p.Punti, interno: Geometria2D.PuntoInterno(p.Punti),
                area: Geometria2D.Area(p.Punti))).ToList();
            foreach (var faccia in facce)
            {
                var dentro = piazze.Where(p => Geometria2D.Contiene(faccia.Contorno, p.interno)).ToList();
                var coperta = dentro.Sum(p => p.area) / Geometria2D.Area(faccia.Contorno);
                if (coperta >= config.QuotaAreaPiazza || faccia.QuotaBordo(config.NomeDiPiazza) >= config.QuotaBordoPiazza)
                {
                    pianta.FaccePiazza.Add(faccia.Contorno);
                    continue;
                }
                pianta.Isolati.Add(new IsolatoPianta
                {
                    Contorno = faccia.Contorno, NomiLati = faccia.NomiLati, Buchi = dentro.Select(p => p.contorno).ToList(),
                });
            }
        }

        static List<Vector2> SenzaChiusura(List<Vector2> anello)
        {
            if (anello.Count > 1 && Vector2.Distance(anello[0], anello[^1]) < 1e-4f) anello.RemoveAt(anello.Count - 1);
            return anello;
        }
    }
}
