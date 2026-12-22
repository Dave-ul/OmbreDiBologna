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

## I dettagli del 1506 (prompt 9.3)

Una riga per tipo di dettaglio. La fonte è una sigla di `Docs/storia-1506.md` e vale per l'esistenza del dettaglio: misure,
posizioni e quantità sono sempre stimate. "Tipico, stimato" vuol dire che non c'è una fonte per Bologna nel 1506.

| dettaglio | dove | fonte |
|---|---|---|
| finestre ad arco acuto, ad arco ribassato, bifore, inferriate, scuri | case e corpi d'angolo | tipico, stimato |
| cornici, marcapiani, davanzali e archi in cotto | case, palazzi | tipico, stimato |
| porte di bottega col banco, insegne | case sulle strade maggiori | tipico, stimato |
| buche pontaie | case, torri, San Petronio | tipico, stimato |
| intonaco scrostato e mattone a vista | circa una casa su otto, muri di cinta | tipico, stimato |
| sporti su mensole di legno | case senza portico | UNIBO-Portico |
| portici: sostegni di legno su plinto, pilastri di mattoni, colonne di macigno | secondo la via e la zona | UNIBO-Portico |
| portici: solaio piano di travi, volte | legno con le travi, muratura con le volte | UNIBO-Portico |
| pavimento dei portici di legno in terra battuta | portici di legno | UNIBO-Portico |
| coppi in file irregolari, comignoli di tre forme, altane, abbaini, travetti e dentelli di gronda | tetti | tipico, stimato |
| beccatelli con archetti sotto i merli | Palazzo comunale, Re Enzo, casseri, rocca | tipico, stimato (la data dei merli non è verificata) |
| finestre crociate | metà della facciata del Palazzo comunale | tipico, stimato |
| archi del portico, finestre ad arco senza trafori né cornicione | Palazzo del Podestà | SB-Podesta |
| quadrante con lancette, cella campanaria | torri dell'Orologio e dell'Arengo | WP-Accursio (orologio dal 1451) e WP-Podesta (campanone del 1453); aspetto tipico, stimato |
| facciata incompiuta, basamento di pietra | San Petronio | WP-Petronio |
| cantiere con ponteggi, argano, pietre in attesa | fianchi di San Petronio | WP-Petronio per il cantiere; attrezzi tipici, stimati |
| facciata rovinata, zone scorticate, puntelli | Palazzo Bentivoglio dopo il terremoto del 1505 | INGV; puntelli tipici, stimati |
| travi spezzate, mattoni, moncone di muro | Guasto, dal 6 maggio 1507 | OB-Guasto; forme stimate |
| rosone, portale, monofore, lesene, archetti pensili | chiese | tipico, stimato |
| bugnato alla base, monofore strette | torri gentilizie, Asinelli, Garisenda | tipico, stimato |
| feritoie, cordolo, ghiere e grate dei varchi | mura, porte, torresotti | tipico, stimato |
| ruota con cerchione, raggi e pale | mulini | tipico, stimato |
| gradini sull'acqua, ponticelli di legno | canali scoperti | tipico, stimato |
| lavatoi | canali scoperti | SB-CanaliCartigli (la fonte dice solo "in passato": nel 1506 sono una stima) |
| filari, vialetti e siepi | orti | tipico, stimato |
| stemmi dipinti dell'Ordine, della Compagnia del Portico e di due mestieri | Podestà, casseri, tintorie, botteghe | inventati per il gioco |
| neve sui tetti e sugli orti | 1-20 gennaio 1507; 20 dicembre 1511 - 15 gennaio 1512 (`Dati/neve-1506.tsv`) | scelta del gioco; WP-Mirandola parla dell'inverno 1510-1511 alla Mirandola |
| botti, casse, secchi, panche, sacchi, cataste di legna | contro le facciate, mai davanti a porte e banchi | tipico, stimato |
| carri a due ruote | strade larghe, radi | tipico, stimato |
| pozzi | cortili dei conventi e piazzette | tipico, stimato |
| panni stesi tra le case | vie strette, sopra la testa | tipico, stimato |
| stenditoi con le tele | accanto alle tintorie delle Moline | tipico, stimato |
| edicole votive | dietro i lumi votivi, dove il muro è libero (23 su 220) | GB-Madonne (immagini sacre di strada dal Trecento); forma tipica, stimata |

Come sono fatti: la scelta è di `SceltaStileCasa` (semi per isolato, fronte e lotto, uguale a ogni build) e la geometria di classi
pure in `Runtime/Dettagli`; `UnioneIsolato` tiene nella mesh "Aspetto" quello che fa la sagoma e mette i pezzi piccoli in mesh a
celle ("Dettagli x-z", livello "Dettagli", senza ombre né collider), che la telecamera smette di disegnare a 70 m (`CullingDettagli`).
Le finestre sono pannelli dell'atlante da due triangoli: per questo nelle missioni i triangoli disegnati calano.

## Le figure del 1506-1512 (prompt 9.4)

Tutti i personaggi escono da `Editor/Personaggi/CostruttoreFigure`: dal ruolo e da un seme `SceltaFigura` sceglie corpo, viso, capelli,
capi e colori; la veste è cucita da codice (`SartoriaFigura`, `ArtiFigura`, `CopricapiFigura`) sull'involucro convesso del corpo base di
Quaternius, che è come cade un panno. Gli abiti già pronti della libreria sono da avventura fantastica e non si usano. Una figura è una
mesh con lo scheletro umanoide e un solo materiale per tutte ("Figura": colore di vertice per un atlante di dettaglio). Le sigle sono
quelle di `Docs/storia-1506.md`; "tipico, stimato" vuol dire che il capo è dell'epoca ma manca una fonte per quella persona.

| Figura | Veste | Fonte |
| --- | --- | --- |
| Lucio | farsetto e calze da popolano, mantello corto azzurro guado su una spalla, berretta a tagliere rossa | capi TR-Moda; personaggio e colori inventati |
| Nerina | gamurra, camicia allo scollo, cuffia, grembiule e mani con le macchie di guado, robbia e guaderella | capi TR-Moda; personaggio inventato, grembiule tipico, stimato |
| Guardie dell'Ordine | tabarro partito rosso mattone e ocra, berretta scura, scudo con la torre mozza | divisa e stemma inventati |
| Ferracane | la stessa divisa, più alto, berretta rossa con pennacchio e fascia azzurra a tracolla | inventato |
| Uomini pagati | panni diversi uno dall'altro, senza divisa né stemma | inventati, capi tipici, stimati |
| Giulio II | veste bianca, mozzetta e camauro rossi, senza barba (novembre 1506) | NG-GiulioII |
| Mula del papa | mula chiara con gualdrappa rossa | inventata: le fonti lette non dicono come entrò, una cronaca parla di una sedia |
| Bentivoglio, gentiluomini | veste lunga aperta davanti, maniche sfilate dal gomito e pendenti, capelli alle spalle, berretta | COSTA-Pala, COSTA-Thyssen |
| Ercole Marescotti | la veste lunga dei gentiluomini, in rosso | tipico, stimato |
| Michelangelo | farsetto color terra, grembiule da lavoro chiaro, barba scura | tipico, stimato: nessun ritratto del 1507 fra le fonti lette |
| Notaio, mercante | veste lunga, colori più spenti | tipico, stimato |
| Popolani e popolane | farsetto e calze, anche di due colori; gamurra con o senza grembiule; berretta, cuffia, velo, cappello di paglia | TR-Moda |
| Mestieri del mercato e dei canali, demolitori | grembiule corto, cappello di paglia, mani tinte per chi lavora alle vasche | tipico, stimato |
| Cavalli | baio con sella di cuoio e gualdrappa azzurra | tipico, stimato |

Tre livelli per figura: piena (fino a 3.000 triangoli), media (fino a 800, con testa e mani da codice: ridurre il viso vero a duecento
triangoli lo deformava) e sagoma (fino a 150, pronta per le istanze del 10.2). I cavalli ne hanno due. Le folle ferme
(`FollaFerma`) sono figure in posa fuse a blocchi di 10 m, media da vicino e sagoma oltre 18 m.

## Il bilancio

Misurato con `MisuraBilancio` sulla scena vera dopo il 9.4 (22 dicembre 2026): 8079 case, 227 isolati, 17 luoghi.

| categoria | misurato oggi | tetto | nota |
|---|---|---|---|
| triangoli per casa | 300 (9.1: 246) | 490 | dettagli compresi; oltre 70 m se ne disegna solo la sagoma |
| triangoli per luogo | 7.438 (Rocca di Galliera; 9.1: 5.736) | 8.700 | il più grande del 9.1 più metà |
| figura vicina | 2.996 (guardia e Lucio 2.995, popolano 2.923) | 3.000 | dentro dal 9.4 |
| figura a media distanza | 784 | 800 | dal 9.4; è anche il livello vicino delle folle ferme |
| sagoma lontana | 126 | 150 | pronta per le istanze del 10.2 |
| texture | 5 MB stimati (circa 1,2 le generate, il resto gli asset del 9.2) | 8 MB | come il bilancio dell'8.1 |
| ZIP Web | 52.303.682 byte | 100 MB | dopo il 9.4: prima 66.702.907 (le folle a capsule pesavano quanto metà città) |

Misura (Editor chiuso): `unity run . --no-tail --log-file <log> -- -executeMethod
OmbreDiBologna.Editor.MisuraBilancio.DaRigaDiComando -uscita <file.tsv>`. Somma i triangoli con `GetIndexCount/3` anche
sulle mesh non leggibili, divide gli isolati per il numero di case e confronta ogni voce col tetto con `BilancioGrafico`
(le voci fuori stanno in fondo al TSV). Le figure si misurano nei costruttori veri: un popolano, una guardia e Lucio.

Foto ridotte a 800 px di larghezza (JPG, qualità 80), dalle prove foto del 9.1, del 9.3 e del 9.4.

![I ruoli](stile-grafico/figure-ruoli.jpg)

Davanti e dietro: Lucio, Nerina, guardia dell'Ordine, Ferracane, uomo pagato, Giulio II, Michelangelo (`VetrinaFigure`).

![Popolani e altri](stile-grafico/figure-popolani.jpg)

Marescotti, notaio, mercante, cantastorie, popolani, anziani, mestieri, demolitore, Compagnia, serva e gentiluomo.

![La folla prima del 9.4](stile-grafico/figure-folla-prima.jpg)

Missione 7, la folla alla rocca prima del 9.4: capsule da 5.776 triangoli.

![La folla dopo il 9.4](stile-grafico/figure-folla-dopo.jpg)

La stessa inquadratura dopo: figure in posa fuse a blocchi, 784 triangoli al massimo da vicino.

![Il Guasto](stile-grafico/figure-guasto.jpg)

Missione 5, la folla che ascolta Marescotti.

![Il canto di Bice](stile-grafico/figure-canto.jpg)

Missione 6: Bice sul gradino, con il cerchio di chi ascolta girato verso di lei.

![Mercato prima del 9.3](stile-grafico/dettagli-mercato-prima.jpg)

Missione 6, il Mercato di Mezzo prima del 9.3: facciate a tinta piatta con una porta e un solo tipo di finestra.

![Mercato dopo il 9.3](stile-grafico/dettagli-mercato-dopo.jpg)

La stessa inquadratura dopo: inferriate, intonaco scrostato, mattone a vista, cornici, insegne e banchi di bottega.

![Neve](stile-grafico/dettagli-neve.jpg)

Missione 4, il 7 gennaio 1507: la neve sui tetti (`Dati/neve-1506.tsv`).

![Botti e carro](stile-grafico/dettagli-arredo.jpg)

L'arredo contro le facciate, lontano da porte e banchi.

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
