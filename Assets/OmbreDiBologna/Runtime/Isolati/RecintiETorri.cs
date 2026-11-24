using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace OmbreDiBologna
{
    /// <summary>Orti e conventi chiusi dal muro di cinta, chiostri e torri gentilizie posate negli isolati.</summary>
    public static class RecintiETorri
    {
        /// <summary>Se il chiostro intero non ci sta, si prova con questa parte del lato.</summary>
        const float ChiostroRidotto = 0.7f;
        const float MargineChiostro = 1f;

        /// <summary>Il recinto lungo tutta la facciata, l'orto dentro e, dove c'era, il chiostro nel punto più interno.</summary>
        public static void Convento(IsolatoCostruito isolato, ConventoSullaPianta convento, ContestoBologna contesto, Random caso)
        {
            var config = contesto.Config;
            isolato.Tipo = TipoIsolato.Convento;
            isolato.Convento = convento.Nome;
            var f = isolato.Facciata;
            for (var i = 0; i < f.Count; i++) isolato.Muri.Add(new MuroCinta { A = f[i], B = f[(i + 1) % f.Count] });
            var dentro = Facciate.Rientra(f, Enumerable.Repeat(config.SpessoreMuro, f.Count).ToList());
            isolato.Cortile = dentro ?? f;
            if (!convento.Chiostro || dentro == null) return;
            var tinta = caso.Next(contesto.Citta.Tinte.Length);
            foreach (var scala in new[] { 1f, ChiostroRidotto })
            {
                var cortile = Cortile(dentro, f, config.LatoChiostro * scala, config.ProfonditaChiostro + MargineChiostro);
                if (cortile == null) continue;
                var anello = AnelloIsolato.Costruisci(cortile, DisposizioneBologna.NomiChiostro(cortile.Count), config.ProfonditaChiostro,
                    contesto.Citta.Modulo, _ => contesto.ModuliLottoCentro, config.SvoltaMassima);
                if (anello == null) continue;
                DisposizioneBologna.AggiungiCase(isolato, anello, contesto, caso, tinta);
                return;
            }
        }

        /// <summary>
        /// Cortile quadrato in senso orario (le ali stanno fuori), allineato al lato più lungo della facciata e centrato nel
        /// punto più interno; null se con le ali attorno esce dallo spazio libero.
        /// </summary>
        static List<Vector2> Cortile(List<Vector2> libero, List<Vector2> facciata, float lato, float ali)
        {
            var piuLungo = Enumerable.Range(0, facciata.Count)
                .OrderByDescending(i => Vector2.Distance(facciata[i], facciata[(i + 1) % facciata.Count])).First();
            var u = (facciata[(piuLungo + 1) % facciata.Count] - facciata[piuLungo]).normalized;
            var v = Facciate.Sinistra(u);
            var centro = Geometria2D.PuntoInterno(libero);
            List<Vector2> Quadrato(float mezzo) => new()
            {
                centro + (-u - v) * mezzo, centro + (-u + v) * mezzo, centro + (u + v) * mezzo, centro + (u - v) * mezzo,
            };
            var esterno = Quadrato(lato * 0.5f + ali);
            if (!esterno.All(p => Geometria2D.Contiene(libero, p)) || Incrociano(esterno, libero)) return null;
            return Quadrato(lato * 0.5f);
        }

        static bool Incrociano(List<Vector2> a, List<Vector2> b)
        {
            for (var i = 0; i < a.Count; i++)
            for (var j = 0; j < b.Count; j++)
                if (Geometria2D.Incrocio(a[i], a[(i + 1) % a.Count], b[j], b[(j + 1) % b.Count], out _, out _))
                    return true;
            return false;
        }

        /// <summary>
        /// Lungo ogni fronte resta costruita una fila sola di case, il resto e gli angoli diventano muro di cinta
        /// con l'orto dentro, come nella fascia vicino alle mura della veduta del 1575.
        /// </summary>
        public static void FaiOrto(IsolatoCostruito isolato, ConfigIsolati config, Random caso)
        {
            isolato.Tipo = TipoIsolato.Orto;
            var tenute = new List<Casa>();
            foreach (var fila in isolato.Case.GroupBy(c => c.Fronte))
            {
                var case_ = fila.OrderBy(c => c.Indice).ToList();
                var quante = Mathf.RoundToInt(case_.Count * config.QuotaCaseOrto);
                var inizio = caso.Next(case_.Count - quante + 1);
                for (var i = 0; i < case_.Count; i++)
                {
                    if (i >= inizio && i < inizio + quante) tenute.Add(case_[i]);
                    else isolato.Muri.Add(MuroDavanti(case_[i]));
                }
            }
            foreach (var angolo in isolato.Angoli)
                foreach (var tratto in angolo.SullaStrada)
                    isolato.Muri.Add(new MuroCinta { A = tratto.A, B = tratto.B });
            isolato.Case = tenute;
            isolato.Angoli.Clear();
            isolato.Cortile = isolato.Facciata;
        }

        /// <summary>Muro sulla facciata della casa, con l'interno dell'isolato a sinistra.</summary>
        static MuroCinta MuroDavanti(Casa casa)
        {
            var mezzo = casa.Destra * (casa.Larghezza * 0.5f);
            var a = casa.Origine + mezzo;
            var b = casa.Origine - mezzo;
            return new MuroCinta { A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z) };
        }

        /// <summary>
        /// La torre va nell'isolato che contiene il suo punto, girata come la via più vicina; le case, gli angoli e i muri
        /// che prende si tolgono. Una torre fuori da tutti gli isolati finisce in <see cref="CittaStorica.TorriFuori"/>.
        /// </summary>
        public static void PosaTorre(CittaStorica citta, PiantaStorica pianta, TorreSullaPianta dati, ConfigIsolati config)
        {
            var isolato = citta.Isolati.FirstOrDefault(i => Geometria2D.Contiene(pianta.Isolati[i.Indice].Contorno, dati.Punto));
            if (isolato == null)
            {
                citta.TorriFuori.Add(dati.Nome);
                return;
            }
            var lato = dati.Lato > 0f ? dati.Lato : config.LatoTorre;
            var verso = VersoLaVia(isolato.Facciata, dati.Punto);
            var torre = new TorrePosata
            {
                Nome = dati.Nome, Centro = dati.Punto, Lato = lato, Altezza = dati.Altezza * config.ScalaAltezzaTorri,
                Imbardata = Mathf.Atan2(verso.x, verso.y) * Mathf.Rad2Deg,
                Impronta = Quadrato(dati.Punto, verso, lato * 0.5f),
            };
            isolato.Torri.Add(torre);
            var ingombro = Quadrato(dati.Punto, verso, lato * 0.5f + config.SpazioAttornoTorre);
            DisposizioneBologna.TogliDove(isolato, poligono => Facciate.SiSovrappongono(poligono, ingombro));
            isolato.Muri.RemoveAll(m => Facciate.Distanza(ingombro, m.A, m.B) <= 0f);
        }

        /// <summary>Normale verso la strada del lato di facciata più vicino al punto.</summary>
        static Vector2 VersoLaVia(List<Vector2> facciata, Vector2 punto)
        {
            var migliore = 0;
            var minima = float.MaxValue;
            for (var i = 0; i < facciata.Count; i++)
            {
                Geometria2D.Proiezione(facciata[i], facciata[(i + 1) % facciata.Count], punto, out var distanza);
                if (distanza >= minima) continue;
                minima = distanza;
                migliore = i;
            }
            var d = (facciata[(migliore + 1) % facciata.Count] - facciata[migliore]).normalized;
            return -Facciate.Sinistra(d);
        }

        static List<Vector2> Quadrato(Vector2 centro, Vector2 avanti, float mezzo)
        {
            var destra = new Vector2(avanti.y, -avanti.x);
            return new List<Vector2>
            {
                centro + (-avanti - destra) * mezzo, centro + (-avanti + destra) * mezzo,
                centro + (avanti + destra) * mezzo, centro + (avanti - destra) * mezzo,
            };
        }
    }
}
