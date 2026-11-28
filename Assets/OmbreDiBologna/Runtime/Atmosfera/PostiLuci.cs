using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum TipoLuce
    {
        /// <summary>Lume votivo a un'immagine sacra, sul muro di una casa o sotto il suo portico.</summary>
        Lume,
        /// <summary>Fiaccola della guardia, alle porte e ai palazzi del governo.</summary>
        Fiaccola,
    }

    /// <summary>Punto della fiamma (metri di gioco) e verso in cui guarda, fuori dal muro.</summary>
    public readonly struct PostoLuce
    {
        public readonly Vector3 Posizione;
        public readonly Vector3 Avanti;
        public readonly TipoLuce Tipo;

        public PostoLuce(Vector3 posizione, Vector3 avanti, TipoLuce tipo)
        {
            Posizione = posizione;
            Avanti = avanti;
            Tipo = tipo;
        }
    }

    /// <summary>
    /// Dove stanno lumi e fiaccole. Nel 1506 Bologna non aveva illuminazione pubblica (arriva nel 1801): di notte restano i lumi
    /// alle immagini sacre e le fiaccole della guardia alle porte e alle sedi del governo.
    /// </summary>
    public static class PostiLuci
    {
        /// <summary>Il posto del lume su una casa: sul muro di fondo del portico, se c'è, altrimenti sulla facciata.</summary>
        public static PostoLuce Lume(Casa casa, float profonditaPortico, ConfigAtmosfera config)
        {
            var fondo = casa.Portico ? -profonditaPortico : 0f;
            var locale = new Vector3(casa.Larghezza * config.LatoLume, config.AltezzaLume, fondo + config.SporgenzaLume);
            return new PostoLuce(casa.Origine + casa.Rotazione * locale, casa.Avanti, TipoLuce.Lume);
        }

        /// <summary>
        /// Lumi distanti almeno <see cref="ConfigAtmosfera.DistanzaLumi"/>, al massimo <see cref="ConfigAtmosfera.MassimoLumi"/>:
        /// prima le case d'angolo, poi le altre, dalle più vicine al centro.
        /// </summary>
        public static List<PostoLuce> Lumi(IEnumerable<Casa> case_, float profonditaPortico, ConfigAtmosfera config)
        {
            var candidati = case_
                .Select(c => (Posto: Lume(c, profonditaPortico, config), Angolo: c.PrimaDelFronte || c.UltimaDelFronte))
                .OrderByDescending(c => c.Angolo)
                .ThenBy(c => InPianta(c.Posto.Posizione).sqrMagnitude);
            var griglia = new Dictionary<Vector2Int, List<Vector2>>();
            var scelti = new List<PostoLuce>();
            foreach (var (posto, _) in candidati)
            {
                if (scelti.Count >= config.MassimoLumi) break;
                var punto = InPianta(posto.Posizione);
                if (!Libero(griglia, punto, config.DistanzaLumi)) continue;
                Segna(griglia, punto, config.DistanzaLumi);
                scelti.Add(posto);
            }
            return scelti;
        }

        /// <summary>Due fiaccole sulla faccia verso la città, ai lati del varco; nessuna se la porta non è aperta.</summary>
        public static List<PostoLuce> Fiaccole(PortaPosata porta, float sporgenzaDentro, float larghezzaVarco, ConfigAtmosfera config)
        {
            if (porta.Tipo != TipoPorta.Porta) return new List<PostoLuce>();
            var dentro = -porta.Avanti;
            var faccia = porta.Centro + dentro * (sporgenzaDentro + config.SporgenzaFiaccola);
            var lato = Facciate.Sinistra(porta.Avanti) * (larghezzaVarco * 0.5f + config.ScostamentoDalVarco);
            return Coppia(faccia, lato, dentro, config);
        }

        /// <summary>Due fiaccole sulla facciata, ai lati del portone, a <see cref="ConfigAtmosfera.ScostamentoDalPortone"/> dal centro.</summary>
        public static List<PostoLuce> Fiaccole(ImprontaLuogo luogo, ConfigAtmosfera config)
        {
            var faccia = luogo.Facciata + luogo.Avanti * config.SporgenzaFiaccola;
            var lato = luogo.Destra * Mathf.Min(config.ScostamentoDalPortone, luogo.Larghezza * 0.5f);
            return Coppia(faccia, lato, luogo.Avanti, config);
        }

        static List<PostoLuce> Coppia(Vector2 centro, Vector2 lato, Vector2 avanti, ConfigAtmosfera config) => new[] { -1f, 1f }
            .Select(segno => new PostoLuce(InScena(centro + lato * segno, config.AltezzaFiaccola), InScena(avanti, 0f), TipoLuce.Fiaccola))
            .ToList();

        static Vector2 InPianta(Vector3 punto) => new(punto.x, punto.z);
        static Vector3 InScena(Vector2 punto, float quota) => new(punto.x, quota, punto.y);

        static Vector2Int Cella(Vector2 punto, float lato) => new(Mathf.FloorToInt(punto.x / lato), Mathf.FloorToInt(punto.y / lato));

        static bool Libero(Dictionary<Vector2Int, List<Vector2>> griglia, Vector2 punto, float distanza)
        {
            var cella = Cella(punto, distanza);
            for (var dx = -1; dx <= 1; dx++)
            for (var dy = -1; dy <= 1; dy++)
                if (griglia.TryGetValue(cella + new Vector2Int(dx, dy), out var vicini) && vicini.Any(v => (v - punto).sqrMagnitude < distanza * distanza))
                    return false;
            return true;
        }

        static void Segna(Dictionary<Vector2Int, List<Vector2>> griglia, Vector2 punto, float distanza)
        {
            var cella = Cella(punto, distanza);
            if (!griglia.TryGetValue(cella, out var lista)) griglia[cella] = lista = new List<Vector2>();
            lista.Add(punto);
        }
    }
}
