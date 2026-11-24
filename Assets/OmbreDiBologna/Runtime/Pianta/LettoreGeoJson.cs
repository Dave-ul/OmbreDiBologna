using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OmbreDiBologna
{
    /// <summary>Legge il GeoJSON scritto da Strumenti/scarica_pianta_osm.py.</summary>
    public static class LettoreGeoJson
    {
        static readonly Dictionary<string, TipoElemento> Tipi = new()
        {
            ["strada"] = TipoElemento.Strada,
            ["piazza"] = TipoElemento.Piazza,
            ["canale"] = TipoElemento.Canale,
            ["porta"] = TipoElemento.Porta,
            ["mura"] = TipoElemento.Mura,
        };

        public static List<ElementoPianta> Leggi(string testo)
        {
            var elementi = Radice(testo)["features"] as JArray
                           ?? throw new FormatException("GeoJSON senza \"features\"");
            var risultato = new List<ElementoPianta>(elementi.Count);
            for (var i = 0; i < elementi.Count; i++)
            {
                try
                {
                    risultato.Add(Elemento((JObject)elementi[i]));
                }
                catch (Exception errore) when (errore is FormatException or InvalidCastException or NullReferenceException)
                {
                    throw new FormatException($"GeoJSON, elemento {i + 1}: {errore.Message}", errore);
                }
            }
            return risultato;
        }

        static JObject Radice(string testo)
        {
            try
            {
                return JObject.Parse(testo);
            }
            catch (JsonException errore)
            {
                throw new FormatException("il testo non è un GeoJSON valido: " + errore.Message, errore);
            }
        }

        static ElementoPianta Elemento(JObject elemento)
        {
            var proprieta = (JObject)elemento["properties"] ?? new JObject();
            var tipo = (string)proprieta["tipo"] ?? "";
            if (!Tipi.TryGetValue(tipo, out var tipoElemento)) throw new FormatException($"tipo sconosciuto \"{tipo}\"");
            var geometria = (JObject)elemento["geometry"] ?? throw new FormatException("manca la geometria");
            var forma = (string)geometria["type"];
            return new ElementoPianta
            {
                Osm = (string)proprieta["osm"] ?? "",
                Tipo = tipoElemento,
                Nome = (string)proprieta["nome"] ?? "",
                Classe = (string)proprieta["classe"] ?? "",
                Coperto = (bool?)proprieta["coperto"] ?? false,
                Poligono = forma is "Polygon" or "MultiPolygon",
                Tratti = Tratti(forma, geometria["coordinates"]),
            };
        }

        static List<List<PuntoGeo>> Tratti(string forma, JToken coordinate) => forma switch
        {
            "Point" => new() { new() { Punto(coordinate) } },
            "LineString" => new() { Linea(coordinate) },
            "MultiLineString" => coordinate.Select(Linea).ToList(),
            "Polygon" => new() { Linea(coordinate[0]) },
            "MultiPolygon" => coordinate.Select(poligono => Linea(poligono[0])).ToList(),
            _ => throw new FormatException($"geometria non gestita \"{forma}\""),
        };

        static List<PuntoGeo> Linea(JToken punti) => punti.Select(Punto).ToList();

        static PuntoGeo Punto(JToken punto) => new((double)punto[1], (double)punto[0]);
    }
}
