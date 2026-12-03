# Crediti

## Dati cartografici

La pianta della città parte dai dati di **OpenStreetMap**: © contributori di OpenStreetMap, disponibili con licenza
[Open Database License (ODbL) 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Copyright e attribuzione:
<https://www.openstreetmap.org/copyright>.

- File derivato: `Assets/OmbreDiBologna/Dati/pianta-osm.geojson` (strade con nome, piazze, canali e porte nel
  rettangolo della cerchia dei viali), scaricato una volta da Overpass con `Strumenti/scarica_pianta_osm.py`. Data
  del download e dei dati OSM sono nell'intestazione del file. Anche questo file è sotto ODbL.
- Le correzioni per il 1506 stanno in `Assets/OmbreDiBologna/Dati/correzioni-1506.tsv`, ognuna con la sua fonte
  (sigle in `Docs/storia-1506.md`). La pianta di gioco che ne risulta è un'opera derivata dal database OSM: se il
  database derivato viene distribuito, va offerto con la stessa licenza ODbL.
- Anche le coordinate delle torri gentilizie (`Dati/torri-1506.tsv`) e delle chiese dei conventi
  (`Dati/conventi-1506.tsv`) vengono da OpenStreetMap, con Overpass e Nominatim, e sono sotto ODbL.
- Le altezze di oggi in `Dati/altezze-1506.tsv` vengono in parte da un'interrogazione Overpass del 3 dicembre 2026 ai tag
  `building:levels` e `height` di OpenStreetMap (mediane per zona): © contributori di OpenStreetMap, ODbL. Sono valori
  indicativi, non un rilievo, e per le case rappresentano un massimo rispetto al 1506.
- Nei titoli di coda e nella pagina del gioco va scritto: "Pianta della città basata su dati © contributori di
  OpenStreetMap (ODbL)".

## Fonti storiche

Elenco completo, con i link, in `Docs/storia-1506.md`.
