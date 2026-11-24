#!/usr/bin/env python3
"""Scarica da OpenStreetMap (Overpass) strade, piazze, canali e porte del centro di Bologna.

Si lancia una volta sola: il GeoJSON resta nel repo e il gioco non tocca la rete.
Le correzioni per il 1506 non stanno qui ma in Assets/OmbreDiBologna/Dati/correzioni-1506.tsv.

Uso:  python3 -I Strumenti/scarica_pianta_osm.py [--uscita FILE]
Dati © contributori di OpenStreetMap, licenza ODbL (vedi Docs/crediti.md).
"""
import argparse
import json
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

# Rettangolo che contiene tutta la cerchia dei viali (sud, ovest, nord, est). Il taglio esatto lungo le mura
# lo fa il gioco (ConfineCitta), così le strade che toccano i viali arrivano intere.
RETTANGOLO = (44.4815, 11.3225, 44.5085, 11.3640)

SERVER = (
    "https://overpass-api.de/api/interpreter",
    "https://overpass.private.coffee/api/interpreter",
    "https://maps.mail.ru/osm/tools/overpass/api/interpreter",
)
TENTATIVI = 6
ATTESA_INIZIALE_S = 10
TIMEOUT_RICHIESTA_S = 200
AGENTE = "OmbreDiBologna-pianta/1.0 (download unico)"
DECIMALI = 7

CLASSI_STRADA = "primary|secondary|tertiary|unclassified|residential|living_street|pedestrian"
CLASSI_ACQUA = "canal|river|stream|drain|ditch"
COPERTI = {"yes", "culvert", "flooded", "building_passage"}

PERCORSO_PREDEFINITO = Path(__file__).resolve().parent.parent / "Assets/OmbreDiBologna/Dati/pianta-osm.geojson"


def interrogazione(sud, ovest, nord, est):
    r = f"({sud},{ovest},{nord},{est})"
    return f"""[out:json][timeout:180];
(
  way["highway"~"^({CLASSI_STRADA})$"]["name"]{r};
  way["place"="square"]{r};
  relation["place"="square"]{r};
  way["highway"="pedestrian"]["area"="yes"]["name"]{r};
  relation["highway"="pedestrian"]["name"]{r};
  way["area:highway"="pedestrian"]["name"]{r};
  way["waterway"~"^({CLASSI_ACQUA})$"]{r};
  node["historic"="city_gate"]{r};
  way["historic"="city_gate"]{r};
);
out geom;"""


def scarica(testo):
    dati = urllib.parse.urlencode({"data": testo}).encode()
    attesa = ATTESA_INIZIALE_S
    for tentativo in range(TENTATIVI):
        for server in SERVER:
            richiesta = urllib.request.Request(server, data=dati, headers={"User-Agent": AGENTE})
            try:
                with urllib.request.urlopen(richiesta, timeout=TIMEOUT_RICHIESTA_S) as risposta:
                    return json.load(risposta), server
            except (urllib.error.URLError, TimeoutError, json.JSONDecodeError) as errore:
                print(f"tentativo {tentativo + 1}, {server}: {errore}", file=sys.stderr)
        print(f"attendo {attesa} s", file=sys.stderr)
        time.sleep(attesa)
        attesa *= 2
    raise SystemExit("Overpass non risponde: riprova più tardi.")


def punti(geometria):
    return [[round(p["lon"], DECIMALI), round(p["lat"], DECIMALI)] for p in geometria]


def chiuso(linea):
    return len(linea) >= 4 and linea[0] == linea[-1]


def unisci_anelli(tratti):
    """Concatena le vie di una relazione in anelli chiusi, girando i tratti quando serve."""
    restanti = [list(t) for t in tratti if len(t) >= 2]
    anelli = []
    while restanti:
        anello = restanti.pop(0)
        cresciuto = True
        while not chiuso(anello) and cresciuto:
            cresciuto = False
            for i, tratto in enumerate(restanti):
                if tratto[0] == anello[-1]:
                    anello += tratto[1:]
                elif tratto[-1] == anello[-1]:
                    anello += tratto[::-1][1:]
                else:
                    continue
                restanti.pop(i)
                cresciuto = True
                break
        if chiuso(anello):
            anelli.append(anello)
    return anelli


def tipo_di(etichette):
    if "waterway" in etichette:
        return "canale"
    if etichette.get("historic") == "city_gate":
        return "porta"
    if etichette.get("place") == "square" or etichette.get("area") == "yes" or "area:highway" in etichette:
        return "piazza"
    if etichette.get("type") == "multipolygon":
        return "piazza"
    return "strada"


def proprieta(elemento, tipo):
    t = elemento.get("tags", {})
    return {
        "osm": f"{elemento['type']}/{elemento['id']}",
        "tipo": tipo,
        "nome": t.get("name", ""),
        "classe": t.get("highway") or t.get("waterway") or t.get("place") or t.get("historic") or "",
        "coperto": t.get("tunnel") in COPERTI or t.get("covered") == "yes",
    }


def geometria(elemento, tipo):
    if elemento["type"] == "node":
        return {"type": "Point", "coordinates": [round(elemento["lon"], DECIMALI), round(elemento["lat"], DECIMALI)]}
    if elemento["type"] == "relation":
        esterni = [punti(m["geometry"]) for m in elemento.get("members", []) if m.get("role") == "outer" and "geometry" in m]
        anelli = unisci_anelli(esterni)
        return {"type": "MultiPolygon", "coordinates": [[a] for a in anelli]} if anelli else None
    linea = punti(elemento.get("geometry", []))
    if len(linea) < 2:
        return None
    if tipo in ("piazza", "porta") and chiuso(linea):
        return {"type": "Polygon", "coordinates": [linea]}
    return {"type": "LineString", "coordinates": linea}


def in_geojson(risposta, server):
    elementi = []
    for elemento in risposta.get("elements", []):
        tipo = tipo_di(elemento.get("tags", {}))
        forma = geometria(elemento, tipo)
        if forma is not None:
            elementi.append({"type": "Feature", "properties": proprieta(elemento, tipo), "geometry": forma})
    elementi.sort(key=lambda e: (e["properties"]["tipo"], e["properties"]["nome"], e["properties"]["osm"]))
    return {
        "type": "FeatureCollection",
        "attribuzione": "© contributori di OpenStreetMap, ODbL 1.0, https://www.openstreetmap.org/copyright",
        "scaricato": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "dati_osm": risposta.get("osm3s", {}).get("timestamp_osm_base", ""),
        "server": server,
        "rettangolo": list(RETTANGOLO),
        "features": elementi,
    }


def scrivi(collezione, uscita):
    """Un elemento per riga, così i diff di un nuovo download restano leggibili."""
    compatto = {"ensure_ascii": False, "separators": (",", ":")}
    testa = {k: v for k, v in collezione.items() if k != "features"}
    with open(uscita, "w", encoding="utf-8") as file:
        file.write(json.dumps(testa, **compatto)[:-1] + ',"features":[\n')
        file.write(",\n".join(json.dumps(e, **compatto) for e in collezione["features"]))
        file.write("\n]}\n")


def main():
    argomenti = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    argomenti.add_argument("--uscita", type=Path, default=PERCORSO_PREDEFINITO)
    uscita = argomenti.parse_args().uscita
    risposta, server = scarica(interrogazione(*RETTANGOLO))
    collezione = in_geojson(risposta, server)
    uscita.parent.mkdir(parents=True, exist_ok=True)
    scrivi(collezione, uscita)
    conteggi = {}
    for e in collezione["features"]:
        conteggi[e["properties"]["tipo"]] = conteggi.get(e["properties"]["tipo"], 0) + 1
    print(f"{uscita}: {conteggi} da {server}, dati OSM del {collezione['dati_osm']}")


if __name__ == "__main__":
    main()
