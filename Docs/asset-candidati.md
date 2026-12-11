# Asset candidati per la fase 9 (prompt 9.2)

Ricerca dell'11 dicembre 2026 su siti di asset gratuiti, con la licenza letta sulla pagina. I file scaricati stanno fuori dal repo (sezione "Scaricati" in fondo).
Vincolo: lo ZIP Web è a 97,8 MB su 100, quindi ogni asset nuovo va pagato con un risparmio (prompt 8.2) e preso in versione
leggera (texture 256-512 px, personaggi sotto i 5-8 mila triangoli per la folla). Ogni asset usato va in `Docs/crediti.md`.

## Licenze

- **CC0** (Poly Haven, ambientCG, Kenney, copie Quaternius su OpenGameArt): nessun obbligo.
- **Quaternius Asset License (QAL) v1.0**, in vigore dal 28 agosto 2026 per i download nuovi: uso gratuito anche
  commerciale, credito non obbligatorio, vietato solo ridistribuire gli asset da soli. Va bene per una build su itch.io; i
  file sorgente degli asset non vanno messi in un repo pubblico. Le pagine dei pacchetti dicono ancora "CC0".
  Di ogni pacchetto solo "una parte" è gratuita; il resto è su Patreon.
- **Licenza Craftpix**: giochi anche commerciali, vietato ridistribuire o rivendere i file.

## Personaggi e animazioni (9.4, 9.5)

| Cosa | Fonte | Licenza | Note |
|---|---|---|---|
| Universal Base Characters (6 corpi umanoidi, 20 acconciature) | quaternius.com | QAL | ~13k triangoli: Lucio, Nerina e i personaggi principali, non la folla |
| Modular Character Outfits - Fantasy (12 abiti, 62 pezzi) | quaternius.com | QAL | abiti medievali da adattare al primo Cinquecento |
| Universal Animation Library 1 e 2 (250+ animazioni) | quaternius.com | QAL | la 2 ha parkour, combo corpo a corpo e nuoto; rig umanoide, si riadatta in Unity |
| Free Medieval 3D People Low Poly Pack (14 figure: popolani, mercanti, corte) | free-game-assets.itch.io (Craftpix) | Craftpix | texture 64x64: adatto alla folla e alle figure ferme |
| Background Posed Humans Pack (20 figure in posa) | quaternius.com | QAL | alternativa per la folla ferma |
| Farm Animal Pack (cavallo animato compreso) | OpenGameArt, copia di Quaternius | CC0 | cavalli dell'epilogo e della mula del papa |
| Rigged Horse | OpenGameArt (Lyndon Daniels) | CC0 | solo .blend, senza texture |

Scartati: Sketchfab (modelli d'epoca da 90 a 380 mila facce), i pacchetti Quaternius del 2021 con abiti moderni.

## Texture (9.1, 9.3)

| Uso | Poly Haven (CC0) | ambientCG (CC0) |
|---|---|---|
| Coppi dei tetti | `clay_roof_tiles_02`, `roof_tiles_14`, `ceramic_roof_01` | `RoofingTiles011A`-`015A` |
| Mattoni (torri, mura, chiese) | `red_brick`, `red_brick_03`, `castle_brick_02_red`, `red_bricks_04` | `Bricks105`-`Bricks113A` |
| Intonaci delle case | `plastered_wall`, `plastered_wall_05`, `beige_wall_001/002`, `grey_plaster` | `Plaster001`-`007`, `PaintedPlaster017` |
| Selciato e piazze | `cobblestone_floor_04`, `cobblestone_floor_08`, `cobblestone_01`, `patterned_cobblestone` | `PavingStones128`-`153` |
| Macigno e arenaria (portici, colonne) | `sandstone_blocks_05`, `medieval_blocks_03` | |
| Legno (banchi, ponteggi, imposte) | `wood_planks`, `dark_wooden_planks`, `raw_plank_wall` | |
| Tende dei banchi | | `Fabric081C`-`087` |

Prima servono UV coerenti sulle case generate (vedi prompt 9.1).

## Cielo

HDRI di Poly Haven (CC0), in risoluzione 1k per il Web: `kloofendal_48d_partly_cloudy_puresky` e `kloppenheim_06_puresky`
(giorno), `spruit_sunrise` e `kiara_1_dawn` (alba), `satara_night_no_lamps` e `moonless_golf` (notte, senza luci moderne).
Il ciclo giorno-notte oggi usa il cielo procedurale: un HDRI va sfumato con `CicloGiornoNotte`.

## Oggetti di scena ed effetti

| Cosa | Fonte | Licenza | Note |
|---|---|---|---|
| Fantasy Props MegaKit (200+ oggetti: banchi del mercato, casse, barili, attrezzi, armi, mobili) | quaternius.com | QAL | 4 texture condivise per tutto il pacchetto: leggero |
| Medieval Village MegaKit (300+ pezzi modulari) | quaternius.com | QAL | solo dettagli (porte, finestre, scale), non case intere: la città resta generata |
| Fantasy Town Kit (160 pezzi) | kenney.nl | CC0 | alternativa per i dettagli |
| Particle Pack (80) e Smoke Particles | kenney.nl | CC0 | fuoco, fumo, polvere dei crolli e delle bombe fumogene |

## KayKit (scaricato dopo)

Kay Lousberg su itch.io, CC0 (credito facoltativo): Adventurers (5 personaggi animati, stile più tondo di Quaternius),
Character Animations (per il rig KayKit), Fantasy Weapons Bits (pugnali e spade), RPG Tools Bits, Resource Bits, Furniture Bits,
Medieval Hexagon. In totale 79 MB.

## Siti da riprovare con l'utente presente

L'estensione non ha il permesso per `poly.pizza`. Mixamo vuole un account Adobe.

## Scaricati

Tutto quanto sopra è scaricato in `~/Unity/Progetti/Ombre di Bologna/Asset scaricati/` (circa 900 MB,
fuori dal repo); l'elenco con le licenze è nel `LEGGIMI.md` di quella cartella. Da lì si importa in `Assets/` solo ciò
che serve, alleggerito.
