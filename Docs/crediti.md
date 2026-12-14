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

## Audio

Tutti i suoni sono liberi: gli effetti da Freesound sono **CC0** (pubblico dominio, nessuna attribuzione richiesta, qui
comunque data), gli "50 RPG sound effects" di Kenney sono CC0, i brani musicali sono di pubblico dominio su
[Mutopia](https://www.mutopiaproject.org/) e suonati con il soundfont libero GeneralUser GS. I file di gioco stanno in
`Assets/OmbreDiBologna/Audio/` (OGG Vorbis, mono 44,1 kHz q3 per effetti e ambienti, accorciati al pezzo utile; i
brani come sono stati esportati).

### Effetti e ambienti da Freesound (CC0)

Ogni riga: file di gioco ← id Freesound, titolo, autore, <https://freesound.org/s/<id>/>.

- `Campana_Ora.ogg` ← 57070, "sorana bells\_uno\_casa.wav", dADDoiT, <https://freesound.org/s/57070/>
- `Campana_Lontana.ogg` ← 341866, "ChurchBellKonstanz.wav", edschaefer, <https://freesound.org/s/341866/>
- `Colpo_1.ogg` ← 383882, "Punch Punching Fist To Skin Hit", deleted\_user\_7146007, <https://freesound.org/s/383882/>
- `Colpo_2.ogg` ← 369328, "CLARKS Punches Hits Lighter", cryanrautha, <https://freesound.org/s/369328/>
- `Spada_Cozzo_1.ogg` ← 326868, "Sword\_Clash (7).wav", JohnBuhr, <https://freesound.org/s/326868/>
- `Spada_Cozzo_2.ogg` ← 334169, "Sword Clash", loudernoises, <https://freesound.org/s/334169/>
- `Spada_Cozzo_3.ogg` ← 170709, "Union Sword Clash 9.wav", mooseranger, <https://freesound.org/s/170709/>
- `CadutaCorpo_1.ogg` ← 504626, "BODY FALL - V HVY - DIRT", leonelmail, <https://freesound.org/s/504626/>
- `CadutaCorpo_2.ogg` ← 455536, "bodyfall on carpet.wav", kooust, <https://freesound.org/s/455536/>
- `Tuffo_1.ogg` ← 434978, "Water Splash", felix.blume, <https://freesound.org/s/434978/>
- `Tuffo_2.ogg` ← 438844, "G54-25-Swimmer Diving.wav", craigsmith, <https://freesound.org/s/438844/>
- `Piccioni_Volo_1.ogg` ← 616623, "121003 Pigeon flock fly away, wing flaps, Toronto.wav", TRP,
  <https://freesound.org/s/616623/>
- `Piccioni_Volo_2.ogg` ← 154866, "pidgeons city park.wav", pawsound, <https://freesound.org/s/154866/>
- `Fruscio_Mantello_1.ogg` ← 391448, "Shirt Whoosh 1.wav", saturdaysoundguy, <https://freesound.org/s/391448/>
- `Fruscio_Mantello_2.ogg` ← 875462, "Whooshes", IENBA, <https://freesound.org/s/875462/>
- `Fumo_Sbuffo.ogg` ← 442873, "PuffOfSmoke.wav", euanmj, <https://freesound.org/s/442873/>
- `Passo_Terra_1.ogg`, `Passo_Terra_2.ogg` ← 264469, "Footsteps Dirt 01", aglinder, <https://freesound.org/s/264469/>
- `Folla_Mercato.ogg` (ambiente) ← 861594, "People Chatting in the Square of Scorrano, Puglia, Italy", bassimat,
  <https://freesound.org/s/861594/>
- `Acqua_Fiume.ogg` (ambiente) ← 156014, "Water flowing in a small river of the High Atlas in Morocco.", felix.blume,
  <https://freesound.org/s/156014/>
- `Mulino_Ruota.ogg` (ambiente) ← 566463, "Water Wheel.mp3", blackatomproductions, <https://freesound.org/s/566463/>
- `Grilli_Notte.ogg` (ambiente) ← 422582, "Countryside at the night crickets", Martin.Sadoux,
  <https://freesound.org/s/422582/>

### Effetti da Kenney (CC0)

"50 RPG sound effects" di Kenney Vleugels (www.kenney.nl), CC0, <https://opengameart.org/content/50-rpg-sound-effects>.
I file di gioco sono conversioni mono a 44,1 kHz dei suoi OGG:

- `Passo_Pietra_00.ogg` … `Passo_Pietra_09.ogg` ← `footstep00` … `footstep09`
- `Monete_1.ogg`, `Monete_2.ogg` ← `handleCoins`, `handleCoins2`
- `Coltello_Estratto_1.ogg` … `_3.ogg` ← `drawKnife1` … `drawKnife3`; `Coltello_Colpo_1.ogg`, `_2.ogg` ← `knifeSlice`,
  `knifeSlice2`
- `Porta_Apre_1.ogg`, `Porta_Apre_2.ogg` ← `doorOpen_1`, `doorOpen_2`; `Porta_Chiude_1.ogg` ← `doorClose_1`
- `Corda_Lancio.ogg` ← `cloth1`; `Corda_Taglio.ogg` ← `cloth3`; `Rampino_Appiglio.ogg` ← `metalLatch`

### Musica (pubblico dominio, Mutopia)

Registrazioni suonate dall'autore del gioco con fluidsynth e il soundfont GeneralUser GS; i brani sono di pubblico
dominio e le edizioni Mutopia sono state liberate dai loro tipografi per l'uso, la modifica e l'esecuzione.

- Josquin des Prez, *El Grillo* (frottola, pubblicata a Venezia da Petrucci nel 1505):
  <https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=339>, pubblico dominio.
- Jean Japart, *Tmeiskin* (Harmonice musices odhecaton, 1501):
  <https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=1734>, pubblico dominio.
- Luis Milán, *Pavana 2*: <https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=24>, pubblico dominio.
- Vincenzo Galilei, *Saltarello*: <https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=110>, pubblico dominio.

Soundfont **GeneralUser GS v2.0.3** di S. Christian Collins: <https://github.com/mrbumpy409/GeneralUser-GS>. La sua
licenza permette l'uso libero per la musica, anche commerciale, e di distribuire il soundfont insieme alle
registrazioni; i crediti del soundfont sono nella pagina del progetto.

## Texture

Le texture CC0 vengono dalla cartella degli asset scaricati (fuori dal repo). Per ognuna il gioco importa solo la
mappa diffusa, ridotta al lato della voce di `ConfigMateriali` (256 o 512 px): le altre mappe non entrano.

### Texture CC0 da Poly Haven

Poly Haven, CC0 (<https://polyhaven.com/license>).

- `red_brick_03.png` (mattone a vista) ← "Red Brick 03", Poly Haven, <https://polyhaven.com/a/red_brick_03>, CC0.
- `wood_planks.png` (legno) ← "Wood Planks", Poly Haven, <https://polyhaven.com/a/wood_planks>, CC0.
- `sandstone_blocks_05.png` (macigno) ← "Sandstone Blocks 05", Poly Haven, <https://polyhaven.com/a/sandstone_blocks_05>, CC0.
- `cobblestone_floor_04.png` (selciato) ← "Cobblestone Floor 04", Poly Haven, <https://polyhaven.com/a/cobblestone_floor_04>, CC0.

### Texture CC0 da ambientCG

ambientCG, CC0 (<https://ambientcg.com/license>).

- `Plaster001.png` (intonaco) ← ambientCG, <https://ambientcg.com/view?id=Plaster001>, CC0.
- `RoofingTiles013A.png` (coppi) ← ambientCG, <https://ambientcg.com/view?id=RoofingTiles013A>, CC0.

Le superfici senza una texture CC0 adatta (terra battuta, cotto, acqua, l'intonaco chiaro delle tinte) sono
dipinte da `GeneratoreTexture` con un seme fisso: nessun file esterno.

## Fonti storiche

Elenco completo, con i link, in `Docs/storia-1506.md`.
