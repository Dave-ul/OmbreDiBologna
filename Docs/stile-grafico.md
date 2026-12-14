# La guida di stile di Ombre di Bologna (prompt 9.1)

Qui stanno la direzione artistica e i numeri del bilancio grafico. I dati veri sono in `ConfigMateriali.asset` (classe
`ConfigMateriali`, `Runtime/Materiali`); le texture le scrive `Editor/Materiali/TextureMateriali` con
`GeneratoreTexture`, i pezzi si vestono in `Editor/Citta/UnioneIsolato`.

## Bologna dipinta

Lo stile è "Bologna dipinta": low poly a colori pieni, texture dipinte generate da codice con seme fisso, nessun
realismo. La città deve sembrare una stampa del Cinquecento venuta gioco: carta, inchiostro e capilettera dell'HUD
(`Dati/Interfaccia/Hud.uxml`, font Noto Serif) e la città hanno la stessa mano. Niente contorni neri né cel shading: i
volumi li danno la luce del giorno e le tinte piene. Un mattone non è una fotografia, è un segno dipinto che a due metri
si legge come mattone. Regola per la Fase 9: ogni superficie nuova segue questa tavola, e niente viene da un altro gioco.

## La palette

Valori veri di `PaletteStile.Bologna`, RGB 0-255: i colori di `ConfigCitta` portati a 8 bit più le tre tinture del 1506.

| colore | RGB | esadecimale | dove |
|---|---|---|---|
| mattone | 163, 74, 50 | #A34A32 | mattone a vista, cornici, comignoli |
| malta | 201, 191, 168 | #C9BFA8 | giunti del mattone, pietra chiara |
| ocra | 217, 168, 92 | #D9A85C | intonaco delle case |
| cotto | 180, 101, 63 | #B4653F | marcapiani, davanzali, cornici |
| coppi | 173, 87, 51 | #AD5733 | tetti |
| macigno | 153, 148, 135 | #999487 | arenaria grigia di porte e mura |
| legno | 107, 71, 41 | #6B4729 | portoni, travi, altane, banchi |
| selciato | 115, 107, 97 | #736B61 | strade selciate |
| terra | 122, 98, 72 | #7A6248 | terra battuta di orti e cortili |
| acqua | 41, 87, 92 | #29575C | canali, fossato, vasche |
| apertura | 17, 24, 38 | #111826 | dentro finestre e portoni dell'atlante |
| guado | 58, 79, 122 | #3A4F7A | tintura blu dei tintori |
| robbia | 160, 42, 34 | #A02A22 | tintura rossa, veste di Lucio |
| guaderella | 201, 169, 58 | #C9A93A | tintura gialla |

La luce cambia la tavola, non la sostituisce: `ConfigAtmosfera` e `CalcoloAtmosfera` (`Runtime/Atmosfera`) sfumano sole,
luna, ambiente, nebbia e lumi con l'elevazione del sole. Di giorno i colori sono pieni, al crepuscolo virano all'arancio,
di notte restano leggibili con la luna (0,9) e le lanterne (4,5 su 12 m), perché nel 1506 non c'era illuminazione
pubblica. La nebbia del mattino schiarisce i tetti lontani senza spegnere la palette. Le foto sono di giorno: la notte si
controlla con `-ora 21` in `FotografieBologna`.

## Le superfici: cosa è generato e cosa è CC0

Ogni scelta viene dalle foto di confronto del 9.1 (stesse inquadrature, prima generate e poi CC0), tranne il mattone.

| superficie | fonte | ripetizione | perché |
|---|---|---|---|
| coppi | generata | 1,2 m | la CC0 `RoofingTiles013A` è ardesia grigia: il grigio spegne la città |
| legno | generata | 1 m | la CC0 `wood_planks` è fangosa, le assi non si leggono |
| selciato | generata | 1,5 m | Voronoi con ciottoli da 12-18 cm; la CC0 era bella ma fotografica |
| macigno | CC0 `sandstone_blocks_05` | 3 m | la pietra dipinta non regge nei marcapiani; qui i blocchi sono giusti |
| intonaco | generata | 4 m | quasi piatta: le macchie ovali ripetute facevano un motivo brutto |
| mattone | generata | 2,625 m | corsi sfalsati di 36x9 cm, malta da 1,5 cm, 25 righe per 7 mattoni (la CC0 non è stata provata) |
| cotto | generata | 1,26 m | corsi sfalsati, 12 righe per 3 mattoni, per cornici e davanzali |
| terra battuta | generata | 6 m | chiazze larghe, niente ciottoli, per orti e cortili |
| acqua | generata | 8 m | onde larghe e riflesso dipinto; canali, fossato e vasche dei tintori |

Il selciato ai primi tentativi era a rombi e sembrava un pavimento; ora i ciottoli sono celle di Voronoi. Lati: 256 px
per tutte, 512 per selciato, trim sheet e atlante. I candidati CC0 restano in `Esterni` e si provano con
`-fonte-materiali`; solo il macigno è CC0 nella configurazione vera, con la riga in `Docs/crediti.md`.

## La base tecnica

- UV in ripetizioni: ogni pezzo proietta nello spazio del corpo che lo contiene (`SpazioProiezione`), così una casa
  ruotata verso la sua strada non stira i mattoni; `ProiezioneUv.Scatola` dà una ripetizione ogni N metri veri e
  `ProiezioneUv` sposta di un numero intero di ripetizioni. `SceltaUv` sceglie la proiezione dal nome del materiale
  (scatola, fascia del trim sheet o riquadro dell'atlante) e il seme per isolato. I UV restano piccoli e ci stanno in
  Float16 (`VerticeCompatto`).
- Trim sheet: cinque fasce da 0,2 (cotto, macigno, legno, selciato, intonaco) in `TextureMateriali.NomeTrimSheet`, per
  cornici, marcapiani, davanzali e architravi. `TrimSheet.Fascia` mette u lungo il lato in metri e v nella fascia.
- Atlante: otto riquadri da 512 (finestra ad arco acuto e ribassato, bifora, inferriata, scuri, portone, porta di
  bottega, macigno) in `TextureMateriali.NomeAtlante`, assegnati dal seme con `ProiezioneAtlante.Riquadri`.
- Materiali URP Lit/Simple Lit/Unlit compatibili con lo SRP Batcher: le case di un isolato sono nove sotto-mesh di una
  mesh sola (una per materiale), non migliaia di renderer.
- Confronto da rifare: `unity run . --no-tail --log-file <log> -- -executeMethod
  OmbreDiBologna.Editor.CostruttoreBologna.DaRigaDiComando -fonte-materiali generate` (o `cc0`), poi le foto.

## Il bilancio

Misurato con `MisuraBilancio` sulla scena vera: 8079 case, 227 isolati, 17 luoghi, 18 texture. TSV in
`/tmp/claude-1000/bilancio-9-1.tsv`.

| categoria | misurato oggi | tetto | nota |
|---|---|---|---|
| triangoli per casa | 246 | 490 | meno del doppio, per i dettagli del 9.3 nel LOD vicino |
| triangoli per luogo | 5.736 (Rocca di Galliera) | 8.700 | il più grande più metà |
| figura vicina | 5.776 (popolano a capsule) | 3.000 | fuori: le figure nuove del 9.4 |
| figura a media distanza | non c'è ancora | 800 | LOD del 9.4 |
| sagoma lontana | non c'è ancora | 150 | istanze del 10.2 |
| texture degli edifici | 1,25 MB stimati | 8 MB | come il bilancio dell'8.1 |
| ZIP Web | 56.276.376 byte | 100 MB | dopo il 9.1: prima 54.673.696, più 1,60 MB |

Misura (Editor chiuso): `unity run . --no-tail --log-file <log> -- -executeMethod
OmbreDiBologna.Editor.MisuraBilancio.DaRigaDiComando -uscita <file.tsv>`. Somma i triangoli con `GetIndexCount/3` anche
sulle mesh non leggibili, divide gli isolati per il numero di case e confronta ogni voce col tetto con `BilancioGrafico`
(le voci fuori stanno in fondo al TSV). Le figure si misurano nei costruttori veri: un popolano, una guardia e Lucio.

Foto ridotte a 800 px di larghezza (JPG, qualità 80), dalle prove foto del 9.1.

![Missione 1 prima](stile-grafico/missione1-tetto-prima.jpg)

Missione 1, la partenza sul tetto, prima del 9.1: coppi a scacchi, muri e piazza a tinta piatta.

![Missione 1 dopo](stile-grafico/missione1-tetto-dopo.jpg)

La stessa inquadratura dopo: coppi a file, selciato a ciottoli; sul Palazzo del Podestà mattone, macigno e una finestra dell'atlante.

![Asinelli da vicino](stile-grafico/asinelli-mattone.jpg)

La torre degli Asinelli: mattone a corsi sfalsati con malta leggera, marcapiani in cotto, finestre dell'atlante sulle case.

![Torrani dall'alto, generate](stile-grafico/torrani-dallalto-generate.jpg)

Torrani dall'alto con le sole texture generate: tetti di cotto rosso, banchi con le tende, selciato a ciottoli.

![Torrani dall'alto, CC0](stile-grafico/torrani-dallalto-cc0.jpg)

La stessa vista con i candidati CC0: i tetti diventano ardesia grigia, ed è la ragione per cui i coppi sono generati.
