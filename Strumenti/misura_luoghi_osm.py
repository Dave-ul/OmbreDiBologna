#!/usr/bin/env python3
"""Misura su OpenStreetMap (Overpass) l'impronta dei luoghi principali di Bologna per Dati/luoghi-1506.tsv.

Per ogni edificio cercato per nome stampa il centro (lat, lon), il rettangolo minimo che lo contiene (lunghezza e
larghezza in metri reali) e l'azimut del lato lungo. Si lancia una volta: i numeri si ricopiano nel file dei luoghi,
dove ogni riga ha la sua fonte. Il gioco non tocca la rete.

Uso:  python3 -I Strumenti/misura_luoghi_osm.py
Dati © contributori di OpenStreetMap, licenza ODbL (vedi Docs/crediti.md).
"""
import json
import math
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

RETTANGOLO = (44.4815, 11.3225, 44.5085, 11.3640)
SERVER = (
    "https://overpass-api.de/api/interpreter",
    "https://overpass.private.coffee/api/interpreter",
    "https://maps.mail.ru/osm/tools/overpass/api/interpreter",
)
TENTATIVI = 6
ATTESA_INIZIALE_S = 10
TIMEOUT_RICHIESTA_S = 120
AGENTE = "OmbreDiBologna-luoghi/1.0 (misura unica)"
RAGGIO_TERRA_M = 6371008.8

# Nomi come in OpenStreetMap (espressione regolare, senza distinzione di maiuscole).
CERCATI = {
    "San Petronio": "Basilica di San Petronio",
    "Palazzo comunale": "Palazzo d'Accursio|Palazzo Comunale",
    "Palazzo del Podestà": "Salone della Podest",
    "Palazzo Re Enzo": "Palazzo Re Enzo",
    "Due Torri": "^(Asinelli|Garisenda)$",
    "San Giacomo Maggiore": "San Giacomo Maggiore",
    "Santo Stefano": "Basilica di Santo Stefano|Santo Sepolcro|protomartiri",
    "Teatro Comunale": "Teatro Comunale",
    "Torre dell'Orologio": "Torre dell'Orologio|Torre di Accursio|Torre degli Accursi",
    "Torre dell'Arengo": "Arengo",
}


def interrogazione():
    s, o, n, e = RETTANGOLO
    r = f"({s},{o},{n},{e})"
    parti = "".join(
        f'way["name"~"{nomi}",i]["building"]{r};relation["name"~"{nomi}",i]["building"]{r};'
        f'way["name"~"{nomi}",i]["man_made"="tower"]{r};way["name"~"{nomi}",i]["historic"]{r};'
        for nomi in CERCATI.values()
    )
    return f"[out:json][timeout:90];({parti});out geom;"


def scarica(testo):
    dati = urllib.parse.urlencode({"data": testo}).encode()
    attesa = ATTESA_INIZIALE_S
    for tentativo in range(TENTATIVI):
        server = SERVER[tentativo % len(SERVER)]
        richiesta = urllib.request.Request(server, data=dati, headers={"User-Agent": AGENTE})
        try:
            with urllib.request.urlopen(richiesta, timeout=TIMEOUT_RICHIESTA_S) as risposta:
                return json.load(risposta)
        except (urllib.error.HTTPError, urllib.error.URLError, TimeoutError) as errore:
            print(f"{server}: {errore}; riprovo tra {attesa} s", file=sys.stderr)
            time.sleep(attesa)
            attesa *= 2
    raise SystemExit("Overpass non risponde: riprova più tardi.")


def in_metri(punti, lat0, lon0):
    k = math.pi / 180 * RAGGIO_TERRA_M
    return [((lon - lon0) * k * math.cos(math.radians(lat0)), (lat - lat0) * k) for lat, lon in punti]


def rettangolo_minimo(xy):
    """Rettangolo d'area minima allineato a un lato del contorno: (lunghezza, larghezza, azimut del lato lungo)."""
    migliore = None
    for (ax, ay), (bx, by) in zip(xy, xy[1:] + xy[:1]):
        d = math.hypot(bx - ax, by - ay)
        if d < 1e-6:
            continue
        ux, uy = (bx - ax) / d, (by - ay) / d
        su = [x * ux + y * uy for x, y in xy]
        sv = [-x * uy + y * ux for x, y in xy]
        l, w = max(su) - min(su), max(sv) - min(sv)
        if migliore is None or l * w < migliore[0]:
            lungo, corto = (l, w) if l >= w else (w, l)
            dx, dy = (ux, uy) if l >= w else (-uy, ux)
            azimut = math.degrees(math.atan2(dx, dy)) % 180
            migliore = (l * w, lungo, corto, azimut)
    return migliore[1:]


def contorni(elemento):
    if elemento["type"] == "way":
        return [[(p["lat"], p["lon"]) for p in elemento["geometry"]]]
    return [[(p["lat"], p["lon"]) for p in m["geometry"]] for m in elemento.get("members", []) if m.get("role") == "outer"]


def main():
    for elemento in scarica(interrogazione())["elements"]:
        nome = elemento.get("tags", {}).get("name", "?")
        for anello in contorni(elemento):
            punti = anello[:-1] if anello[0] == anello[-1] else anello
            if len(punti) < 3:
                continue
            lat0 = sum(p[0] for p in punti) / len(punti)
            lon0 = sum(p[1] for p in punti) / len(punti)
            lungo, corto, azimut = rettangolo_minimo(in_metri(punti, lat0, lon0))
            print(f"{nome}\t{elemento['type']}/{elemento['id']}\t{lat0:.6f}\t{lon0:.6f}\t{lungo:.1f} x {corto:.1f} m\tazimut {azimut:.0f}")


if __name__ == "__main__":
    main()
