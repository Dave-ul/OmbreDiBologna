# Le altezze degli edifici di Bologna nel 1506

Accertamento del prompt 6.1: nessuna modifica a builder, codice, scene o ai `.tsv` esistenti. I numeri stanno in
`Assets/OmbreDiBologna/Dati/altezze-1506.tsv`; qui ci sono il metodo, le scelte incerte e i problemi aperti. Le sigle
delle fonti rimandano a `Docs/storia-1506.md`.

## Cosa c'è nel tsv

Sessantasei righe di dati, nove colonne (`nome`, `tipo`, `zona`, `altezza_1506`, `altezza_oggi`, `piani`, `fonte`,
`certezza`, `nota`).

- Una riga per ognuno dei 15 nomi di `luoghi-1506.tsv`, dei 12 di `torri-1506.tsv`, dei 5 di `campanili-1506.tsv` e dei
  18 di `porte-1506.tsv` (12 porte, la Grada, 5 torresotti), con i nomi esattamente come sono nei file.
- In più la **torre dei Bentivoglio**, che non è in `torri-1506.tsv` ma è un caso chiesto dal prompt.
- Le 15 categorie: casa centro, casa strade maggiori, casa vicino alle mura, casa lungo i canali, portico, piano terra,
  piano alto, sottotetto, mura, cassero di porta, torresotto, convento, chiostro, mulino, tintoria.
- Certezza: **4 misurate**, **3 storiche**, **59 stimate**. Le stime hanno sempre nella nota la ragione (quota non
  pubblicata, edificio rifatto, altezza di oggi presa come uguale a quella del 1506, ecc.).
- `altezza_oggi` è vuota quando l'edificio del 1506 non c'è più o è stato rifatto in forme diverse (Palazzo Bentivoglio,
  scuderie, rocca di Galliera, porte rifatte o demolite, Serraglio del Poggiale, torre dei Bentivoglio).
- Per le case l'altezza di oggi è un **massimo**: molte sono state sopraelevate dopo il Cinquecento. Il tsv lo dice
  nella nota delle quattro righe "casa ...".

## Metodo

1. Lettura dei file di progetto: `luoghi-1506.tsv`, `torri-1506.tsv`, `campanili-1506.tsv`, `porte-1506.tsv`,
   `conventi-1506.tsv`, `ConfigPianta`, `ConfigCitta`, `ConfigIsolati`, `ConfigMura`, `ConfigCanali`, `ConfigLuoghi`.
2. Ricerca web per ogni numero: pagine di Wikipedia (torri, San Petronio, San Domenico, palazzi, porte), il rilievo
   UNIBO delle mura (PDF, con le sezioni quotate), i PDF di Bologna Welcome su torri e portici, il saggio di Ceccarelli
   sul portico bolognese, "Storia e Memoria di Bologna" per i portici antichi, "Canali di Bologna" e l'archivio CIS per
   mulini e seta. Ogni URL citato in `storia-1506.md` è stato aperto e letto.
3. Per le altezze di oggi delle case: interrogazione Overpass a OpenStreetMap (3 dicembre 2026) sui tag
   `building:levels` e `height`, in quattro riquadri (centro, Strada Maggiore, mura, canali di Reno e Moline). I numeri
   nel tsv sono mediane: 28 edifici al centro (4 piani, 14 m), 19 vicino alle mura (3 piani, 8 m), 27 lungo i canali
   (4 piani, 14 m). Il campione su Strada Maggiore è troppo piccolo per una mediana propria.
4. Dove non esiste una quota pubblicata non si è inventato un numero preciso: si è usata una stima ancorata a una misura
   nota (per esempio il camminamento di ronda a 7,70 m per le porte, il minimo di 7 piedi per il portico) e la si è
   dichiarata "stimata" con la ragione.

## I casi chiesti dal prompt

### San Petronio

- **Lunghezza nel 1506: circa 95 m**, non 132. Il documento del 1469 mette l'altare maggiore a circa 75 m dalla porta,
  nella quarta campata, e la chiesa risulta finita fino alla quinta (WP-Petronio). Con campate di circa 19 m, cinque
  campate più la facciata danno ~95 m. La sesta campata è avviata ma non finita; l'abside è del 1656.
- **Copertura della navata**: fino al 1646 è **in legno**, provvisoria. Le volte in muratura, alte 44,27 m, si fanno dal
  1646 al 1658 (WP-Petronio).
- **Altezza**: la facciata è già a 51 m nel 1506 (è la parte più antica); dentro, la navata non è ancora alta 44,27 m.
  Nel tsv l'altezza è quella della facciata, con la nota che lo dice.
- **Campanile**: 65 m, di Giovanni da Brensa, 1481-1495 (WP-Petronio; PC-SanPetronio dà 1481-1492). Nel 1506 c'è già.

### Due Torri, torre dei Bentivoglio, torri gentilizie

- **Asinelli**: 97,2 m. È stata alzata a questa quota quando passò al Comune (fine XIII secolo); in origine era ~60 m
  (BW-Torri). La cupoletta crolla nel terremoto del 3 gennaio 1505 ed è rifatta subito sulla sommità, senza le colonne
  (INGV): nel 1506 la torre è alta 97,2 m ma con la cupola nuova.
- **Garisenda**: 48 m nel 1506. Era ~60 m e fu mozzata nel 1351 per timore del crollo (WP-Garisenda; BW-Torri dà 47,5 m
  e "metà del XIV secolo").
- **Torre dei Bentivoglio**: 160 piedi (~60 m) fino al terremoto; dal 7 gennaio 1505 è abbassata di circa due terzi,
  quindi ~20 m nel 1506 (INGV). Il palazzo è demolito nel maggio 1507; la torre sopravvive ma oggi non è identificata
  con certezza, per questo `altezza_oggi` è vuota.
- **Torri gentilizie superstiti**: per tutte si è presa l'altezza di oggi come altezza del 1506, perché le mozzature
  note sono anteriori al Cinquecento. Non è una certezza: Azzoguidi, Prendiparte e Galluzzi hanno muri alla base molto
  spessi e finestre mozzate dal tetto attuale, segno che erano più alte (WP-TorreAzzoguidi, WP-TorrePrendiparte,
  WP-TorreGalluzzi); manca però una quota del 1506. Sono quindi tutte "stimate".

### Campanili

San Francesco (48,5 m, 1397-1402, guglia mai eseguita), Servi (52 m, finito nel 1453), San Giacomo (52 m, compiuto nel
1471-72; 55 m per BW-SanGiacomo), San Petronio (65 m) sono nel 1506 come oggi. **San Domenico** è l'unico dubbio: è del
1313 e misura 52 m con la guglia, ma la data della guglia non è documentata (WP-SanDomenico). Se la guglia è posteriore
al 1506, allora la torre era più bassa; la nota lo dice.

### Case

- Le case porticate medievali sono **per lo più a due piani** (CEC-Portico; SM-PorticiAntica: "di un piano, o di due al
  massimo"), con lotti stretti e profondi. I palazzi arrivano a tre piani. Il tsv usa 3 piani al centro e sulle strade
  maggiori, 2 vicino alle mura, 3 lungo i canali (case dei mugnai e mulini da seta, questi ultimi su 3-4 piani:
  CIS-MuliniSeta).
- **Altezza di piano**: non c'è una quota d'epoca. Il tsv stima 3,60 m per il piano terra (portico più solaio), 3,10 m
  per i piani alti, 2,0 m per il sottotetto. Sono le voci più deboli del file.
- **Portico**: lo statuto del 1249 (e quello del 1288) impone 7 piedi bolognesi = **2,66 m**; la maggior parte dei
  portici duecenteschi non supera i 3 m (CEC-Portico). Nel Trecento il minimo per le nuove costruzioni sale a 10 piedi =
  **3,80 m** (1363; SM-PorticiAntica parla di 10 piedi di altezza e 8 per gli esistenti). Il tsv mette 3,0 m nel 1506
  (valore costruito tipico) e 3,8 m oggi.
- **Oggi**: mediana OSM di 4 piani e 14 m al centro e lungo i canali, 3 piani e 8 m vicino alle mura. È un massimo, non
  il valore del 1506: le sopraelevazioni sono la regola.

### Mura, porte, torresotti

- **Mura**: sezione quotata di 8,0 m (in genere fra 6,0 e 9,0), spessore 0,99 m, camminamento di ronda a 7,70 m, merli
  di 10 corsi di mattoni (~0,75 m); nei tratti superstiti oggi sono alte 8,0-8,5 m (UNIBO-Mura; WP-Mura). La riga "mura"
  è "misurata", come le quote puntuali della torre dell'Orologio, dell'Asinelli e del campanile di San Petronio.
- **Porte**: nel Quattrocento, con le artiglierie, le torri delle porte vengono **ribassate** e la parte sommitale
  ricostruita in aggetto su beccatelli (UNIBO-Mura). Non esiste una quota pubblicata per il cassero: il tsv stima 15 m,
  coerente con un camminamento a 7,70 m e un piano di guardia sopra. Porta Mascarella e Porta San Donato conservano il
  cassero medievale; le altre sono state rifatte (Maggiore 1770, Galliera 1661-63, Lame 1677, Santo Stefano 1843,
  Saragozza 1845-47) o demolite (San Mamolo 1903), e per loro `altezza_oggi` è vuota.
- **Torresotti**: non esiste una quota pubblicata; il torresotto è stimato 20 m, più alto delle mura della seconda
  cerchia (WP-Mura). I quattro superstiti e il Poggiale (distrutto nel 1943) sono nel tsv.

### Conventi, chiostri, mulini, tintorie

- **Convento**: 3 piani e 11 m stimati; i chiostri di San Domenico sono del XIV-XVI secolo, quelli di San Francesco del
  XIV-XV (WP-SanDomenico; WP-SanFrancesco). **Chiostro**: due ordini, 7,5 m stimati (WP-SantoStefano per il chiostro
  romanico a due piani).
- **Mulino**: i mulini da grano delle Moline sono a due piani, ~7 m; i mulini da seta stanno su 3-4 piani (CIS-MuliniSeta)
  e sarebbero 12-14 m, ma non sono la stessa categoria. Oggi nessun mulino è in funzione.
- **Tintoria**: le tintorie lungo il Reno sono citate da CB-Canali; il casotto a un piano è stimato 5 m. Anche qui oggi
  non c'è più una tintoria in funzione.

## Tabella riassuntiva per categoria

| Categoria | 1506 (m) | Oggi (m) | Piani 1506 | Certezza | Fonte principale |
|---|---:|---:|---:|---|---|
| casa centro | 11 | 14 | 3 | stimata | SM-PorticiAntica; OSM-Altezze |
| casa strade maggiori | 12 | 14 | 3 | stimata | CEC-Portico; OSM-Altezze |
| casa vicino alle mura | 8 | 8 | 2 | stimata | SM-PorticiAntica; OSM-Altezze |
| casa lungo i canali | 10 | 14 | 3 | stimata | CIS-MuliniSeta; OSM-Altezze |
| portico | 3,0 | 3,8 | — | storica | SM-PorticiAntica; CEC-Portico |
| piano terra | 3,6 | 3,6 | — | stimata | SM-PorticiAntica |
| piano alto | 3,1 | 3,1 | — | stimata | SM-PorticiAntica |
| sottotetto | 2,0 | 2,0 | — | stimata | SM-PorticiAntica |
| mura | 8,0 | 8,5 | — | misurata | UNIBO-Mura |
| cassero di porta | 15 | 15 | — | stimata | UNIBO-Mura |
| torresotto | 20 | 20 | — | stimata | UNIBO-Mura; WP-Mura |
| convento | 11 | 11 | 3 | stimata | WP-SanDomenico |
| chiostro | 7,5 | 7,5 | 2 | stimata | WP-SantoStefano |
| mulino | 7 | 0 | 2 | stimata | CB-Canali |
| tintoria | 5 | 0 | 1 | stimata | CB-Canali |

## Le scelte più incerte

1. **Case: altezza dei piani.** Non esiste una quota d'epoca per piano terra, piani alti e sottotetto: 3,60/3,10/2,0 m
   sono una stima costruita sul portico e sui solai lignei. Da questa dipendono le altezze delle quattro righe "casa".
2. **Porte: 15 m di cassero.** Nessuna fonte pubblica una quota; il valore è ancorato al camminamento di ronda (7,70 m) e
   alla pratica del ribassamento quattrocentesco, non a un rilievo.
3. **Torri gentilizie: altezza del 1506 = altezza di oggi.** Per Azzoguidi, Prendiparte e Galluzzi è probabile un'altezza
   maggiore, ma manca la quota. La scelta sottostima la selva turrita, non la sovrastima.
4. **San Domenico: 52 m con la guglia.** La data della guglia non è documentata; se è settecentesca, nel 1506 il campanile
   era sensibilmente più basso.
5. **Torre dei Conoscenti: 30 m.** `torri-1506.tsv` dà 30 m, ma una voce Wikipedia descrive la torre come alta ~20 m; il
   tsv mantiene 30 m per non contraddire il dato già in uso, e la nota segnala il disaccordo.

Altri punti: il campanile di San Giacomo è 52 m nel tsv e ~55 m per Bologna Welcome; la rocca di Galliera nel 1506 è un
rudere di cui non si conosce l'altezza; la torre dei Bentivoglio è ricostruita da una misura in piedi (160) e da un
"circa due terzi" di abbassamento.

## Problemi aperti

- **Nessuna quota per i casseri delle porte** e per i torresotti: servirebbe un rilievo (UNIBO ne ha fatti due soli, e
  non pubblica l'altezza totale nel testo).
- **Altezza delle case a un piano o due**: le fonti dicono il numero di piani, non i metri. Un confronto con i rilievi
  del centro storico (Comune di Bologna, DBTR) sarebbe il passo successivo; in questa sessione non è stato fatto.
- **Veduta vaticana del 1575**: non è stata contata piano per piano. L'immagine non è georeferenziata e servirebbe un
  ingrandimento delle vie note; resta la fonte più promettente per le case, 69 anni dopo il 1506.
- **San Petronio**: la lunghezza di ~95 m è calcolata dalle campate, non misurata; la quota della copertura lignea non è
  nota (le volte del Seicento sono a 44,27 m, ma il tetto provvisorio stava più in basso).
- **Campione OSM piccolo** (28 + 19 + 27 edifici) e non filtrato per epoca: alcune case "di oggi" sono ottocentesche o
  moderne. Le mediane vanno lette come ordine di grandezza.
- **Edifici scomparsi** (Palazzo Bentivoglio, scuderie, rocca di Galliera, Serraglio del Poggiale): le altezze sono stime
  e non c'è un edificio con cui confrontarle.

## Scala nel gioco

La misura è stata fatta nella scena Bologna 1506 costruita, senza toccare builder, scene, `Config*` o `.tsv`.
Comando (Editor chiuso; i dati grezzi restano in `/tmp` e non entrano nel repo):

```
unity run . --no-tail --log-file /tmp/claude-1000/misura-finale.log -- \
  -executeMethod OmbreDiBologna.Editor.MisuraScala.DaRigaDiComando -uscita /tmp/claude-1000/misura-scala.tsv
```

### La misura, gioco contro vero

| Via | L gioco (m) | H gioco (m) | H/L gioco | L vera (m) | H 1506 (m) | H/L vero | Gioco/vero |
|---|---:|---:|---:|---:|---:|---:|---:|
| Strada Maggiore | 4,72 | 7,38 | 1,55 | 9,45 | 12 | 1,27 | 1,22 |
| Strada San Donato | 3,52 | 12,13 | 3,31 | 10,24 | 12 | 1,17 | 2,83 |
| Mercato di Mezzo | 3,00 | 12,75 | 3,71 | 6,0 | 11 | 1,83 | 2,03 |
| Vicolo (Via Clavature) | 3,01 | 11,25 | 3,80 | 6,16 | 11 | 1,79 | 2,12 |

Le larghezze di gioco sono `ConfigPianta.Larghezze × ConfigPianta.Scala` (0,5), misurate fra le facciate; le altezze
sono a grandezza vera. Dimezzare la larghezza a parità di altezza raddoppia il rapporto: è il difetto principale della
scala attuale. Le eccezioni (Strada Maggiore 1,22, San Donato 2,83) dipendono dal tratto misurato e dalla larghezza
nominale usata dalla pianta (7 m contro 10,2 m veri). Piazza Maggiore è 63,4 × 49,8 m di gioco contro 126,9 × 99,6 m
veri (OSM relation/12719090): metà esatta; San Petronio è alto 48,3 m al colmo del tetto contro 51 m di facciata.

### Parkour e salti tra tetti

Il salto cerca atterraggi fino a `ConfigParkour.DistanzaMassimaSalto` = 6,5 m e mira 0,6 m
(`ConfigParkour.MargineAtterraggio`) oltre il bordo: il vuoto utile è circa **5,9 m**. La gronda sporge di
`ConfigCitta.Gronda` = 0,6 m per lato, quindi il vuoto fra due tetti è la larghezza della strada meno 1,2 m.

| Classe (`ConfigPianta.Larghezze`) | L a 0,5 | vuoto a 0,5 | L a 0,75 | vuoto a 0,75 | L a 1,0 | vuoto a 1,0 |
|---|---:|---:|---:|---:|---:|---:|
| primary 12 | 6,0 | 4,8 sì | 9,0 | 7,8 no | 12,0 | 10,8 no |
| secondary 10 | 5,0 | 3,8 sì | 7,5 | 6,3 no | 10,0 | 8,8 no |
| tertiary 9 | 4,5 | 3,3 sì | 6,75 | 5,55 sì | 9,0 | 7,8 no |
| residential 7 | 3,5 | 2,3 sì | 5,25 | 4,05 sì | 7,0 | 5,8 sì |
| pedestrian 6 | 3,0 | 1,8 sì | 4,5 | 3,3 sì | 6,0 | 4,8 sì |
| living_street 5 | 2,5 | 1,3 sì | 3,75 | 2,55 sì | 5,0 | 3,8 sì |

Oggi **tutte** le strade si saltano. A 0,75 restano saltabili le tertiary e le minori, non primary e secondary; sulle
larghezze vere misurate, Strada Maggiore è al limite (9,45 × 0,75 − 1,2 = 5,89 m) e San Donato no (6,48 m). A 1,0
restano solo residential, pedestrian e living (4,8-5,8 m). Se la scala sale, per tenere il parkour va alzata
`DistanzaMassimaSalto` (a 1,0 servono almeno 10,8 m per le primary), ma allora si salta anche in mezzo alla strada,
cioè si perde il senso dei tetti come percorso.

### Vista delle guardie

La guardia ha gli occhi a `ConfigGuardie.AltezzaOcchi` = 1,65 m, vede fino a `DistanzaVista` = 22 m e non oltre
`AngoloSopra` = 30°. Una gronda alta H è visibile da una distanza orizzontale d ≥ (H − 1,65) / tan 30° = (H − 1,65) /
0,577. Dentro i 22 m si vedono solo altezze fino a 1,65 + 22 × 0,577 = **14,35 m**: sopra, la gronda non entra mai nel
cono. Attraverso la strada, dal muro opposto a distanza L, si vede al massimo H = 1,65 + 0,577 L.

| H gronda (m) | 4 | 6 | 8 | 11 | 12 | 15 | 22 | 45 | 97 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| d minima (m) | 4,1 | 7,5 | 11,0 | 16,2 | 17,9 | 23,1 | 35,2 | 75,1 | 165,2 |

Casi tipici: in un vicolo di 3,0 m la guardia vede solo fino a 3,4 m di altezza di facciata, quindi appena il portico;
per vedere una gronda di 12 m deve stare a 17,9 m lungo la strada, e a 22 m non vede oltre 14,35 m. Con le case a metà
(6 m) basta una guardia a 7,5 m; con i palazzi a 22 m servirebbero 35,2 m, fuori dalla sua `DistanzaVista`. La scala
cambia anche il significato dei metri: `DistanzaVista` 22 è in metri di gioco, cioè 44 m veri a 0,5, 29,3 a 0,75 e 22
a 1,0; a scala più alta le guardie vedono **meno** città vera, non più.

### Torri di osservazione e nebbia della mappa

`CimaTorre.RaggioDa` dà il raggio di scoperta: altezza × `ConfigOsservazione.RaggioPerMetro` (10), con
`RaggioMinimo` 150 e `RaggioMassimo` 600 m di gioco. Oggi: Asinelli 600 (limite), Azzoguidi 600 (61 × 10 = 610),
San Petronio 600, Prendiparte 595, Garisenda 480, Arengo 470, Orologio 462, Scappi 390, Galluzzi 310, Conoscenti 300,
Alberici 270, Toschi 260, Lambertini/Ramponi 250, Guidozagni 200, Bertolotti/Catalani 160 (minimo 150).

Se le torri restano alte, la scala non cambia i raggi in metri di gioco ma cambia la città: a 0,75 la stessa città ha
2,25 volte l'area e a 1,0 quattro volte, mentre il raggio resta 600 m di gioco (a 0,5 sono 1.200 m veri, a 1,0 600):
la copertura reale si dimezza e la nebbia della mappa si allarga. Il costruttore delle torri pretende che nessun punto
d'interesse resti scoperto; a scala 1,0 va alzato `RaggioMassimo` o `RaggioPerMetro`, altrimenti il controllo fallisce.
Se invece si dimezzano le altezze, i raggi scendono: Asinelli 486, Azzoguidi 305, San Petronio 325, Prendiparte 297,
Garisenda 240, Arengo 235, Orologio 231, Scappi 195, Galluzzi 155, e tutte le torri sotto 15 m finiscono sul minimo
di 150. La scoperta dei punti lontani (Porta delle Lame dall'Azzoguidi, Porta Galliera dall'Asinelli) va rifatta.

### Resa visiva

I rapporti 1,55-3,80 danno l'effetto canyon: a Strada San Donato, Mercato e Clavature l'altezza è 3,3-3,8 volte la
larghezza, contro 1,2-1,8 del vero. Il portico è profondo `ConfigCitta.ProfonditaPortico` = 3,5 m, quasi quanto la
strada è larga (3,0-4,7 m di gioco): nella scena si cammina in un corridoio coperto profondo come la via. Piazza
Maggiore è 63,4 × 49,8 m sotto una facciata di 48,3 m: la piazza è metà del vero e San Petronio la sovrasta come in
un cortile. A 1,0 la piazza torna 126,9 × 99,6 m e il portico resta 3,5 m su strade da 9-12 m, cioè torna un portico,
non un tunnel.

### Peso nel Web

Oggi `Generati/MeshUnite` pesa 187 MB su disco, ma 98 MB sono `Missione3Folla.asset` (i 375 popolani in una mesh):
la città è circa **89 MB**. Lo ZIP è 47,1 MB (dati 34,2 + wasm 15,7); tetti in `Docs/contest-2027.md`: ZIP sotto
100 MB, heap wasm sotto 700 MB, fps medio ≥ 55 e fotogramma peggiore ≥ 25. La misura Web dà heap 343,5-412,3 MB e
memoria Unity 252-254 MB. Se il costo cresce con l'area (stima, non misurata), a 0,75 l'area è 2,25 volte e la città
passa a ~200 MB di mesh e ~106 MB di ZIP; a 1,0 a ~356 MB e ~188 MB. La prima sfiora o supera di poco i 100 MB, la
seconda li supera netti. La soluzione 2 lascia mesh e ZIP dov'erano; il misto che allarga solo le strade costa circa
il 10-20% di area costruita in più (stima), cioè ~52-56 MB di ZIP.

### Lavoro da rifare

La pianta è usata da 52.000 appigli, quattro NavMesh (`Bologna1506`, `_Fuga`, `_Ingresso`, `_Asinelli`) e dalle
posizioni fisse di `PianoMissioneBologna` (partenza sul colmo), `PianoMissioneFuga` (cortile, tuffo, tintoria),
`PianoMissioneIngresso` e `PianoMissioneAsinelli` (`AltezzaMinimaTetto` 8, `AltezzaMassimaTetto` 30). Cambiare la
scala significa rifare contorni, appigli, NavMesh e le quattro missioni; cambiare solo le altezze delle case significa
rifare le posizioni sui tetti e i tuffi da 12-13 m, ma non la pianta. Gli appigli restano a misura d'uomo e Lucio resta
alto 1,8 m: un portico di 2,1 m (metà di `ConfigCitta.AltezzaPortico` 4,2) non è
percorribile, e una porta da 1,3 m (metà di `ConfigCitta.AltezzaPorta` 2,6) nemmeno.

### Tre soluzioni

**1. Pianta 0,75 o 1,0, altezze vere.**

- Pro: i rapporti tornano, 1,56-2,44 a 0,75 e 1,17-1,83 a 1,0; il portico (3,5 m) non è più profondo della strada; a
  1,0 la piazza è 126,9 × 99,6 m e San Petronio non la sovrasta più.
- Contro: a 0,75 non si saltano più primary e secondary (vuoti 7,8 e 6,3 m), a 1,0 si salvano solo
  residential/pedestrian/living (4,8-5,8 m); Web ~200 MB di mesh e ~106 MB di ZIP a 0,75, ~356 e ~188 a 1,0, contro
  il tetto di 100 MB; i raggi delle torri vanno ricalibrati (a 1,0 la copertura reale si dimezza); 52.000 appigli,
  4 NavMesh e 4 missioni da rifare.

**2. Case al minimo umano (~8,5 m), palazzi e torri veri, pianta 0,5.**

- Pro: Web e parkour non cambiano (mesh ~89 MB, ZIP 47,1 MB, vuoti 1,3-4,8 m sotto i 5,9 utili); nessun rebuild della
  pianta; San Donato, Mercato e Clavature scendono da 3,3-3,8 a 2,4-2,8 (Strada Maggiore sale da 1,55 a 1,80); torri e
  raggi restano quelli di oggi (Asinelli 600, Azzoguidi 600).
- Contro: i rapporti restano una volta e mezza il vero sui vicoli (2,8 contro 1,8); 8,5 m = portico 2,66 + 2 piani da
  2,6 + 0,7 di sottotetto, con 0,86 m sopra la testa di Lucio; gli appigli delle case si abbassano; le posizioni sui
  tetti e i tuffi da 12-13 m vanno rifatti; la pianta resta a 0,5.

**3. Misto: strade a misura vera, isolati a 0,5, altezze vere.**

- Pro: i rapporti delle strade tornano veri (1,17-1,83) senza cambiare le altezze; il canyon sparisce dove si gioca;
  torri, raggi e osservazione restano quelli di oggi; Web +10-20% di area (~52-56 MB di ZIP).
- Contro: il parkour resta solo sulle vie minori (vuoti 8,25 m su Strada Maggiore e 9,04 su San Donato, contro 5,9
  utili); facciate e isolati si spostano, quindi 52.000 appigli, 4 NavMesh e 4 missioni da rifare; San Petronio e la
  piazza restano in scala 0,5 (63,4 × 49,8 m) e il contrasto con le strade vere si vede.

### Raccomandazione

Raccomando la **2**, ma nella forma "case al minimo umano, palazzi e torri veri": è l'unica che non tocca la pianta,
non peggiora il Web (47,1 MB di ZIP) e lascia intatto il parkour, mentre sulle tre vie strette porta i rapporti da
3,3-3,8 a 2,4-2,8. Se la priorità è la coerenza visiva e il tempo c'è, la **1 a 0,75** è la più fedele per le strade,
ma richiede il rifacimento completo e rischia il tetto dei 100 MB. La scelta spetta all'utente: nessuna delle tre è
obbligata dai dati.


## Altezze nel gioco (prompt 6.2)

Soluzione scelta dall'utente il 5 dicembre 2026: la **1 con la pianta a 1,0**, cioè pianta a grandezza vera
(`ConfigPianta.Scala` = 1) e altezze vere. Pianta, basi dei luoghi e torri hanno la stessa scala: le colonne `scala` di
`luoghi-1506.tsv` e "metri reali" delle torri ora coincidono.

### Da dove vengono le altezze

- `Dati/altezze-1506.tsv` è l'unica fonte. `LettoreAltezze` lo legge e lo valida come gli altri .tsv (intestazione, tipo,
  zona, certezza, altezza positiva, piani interi, fonte obbligatoria, nota obbligatoria per le stime, nomi unici).
  `ControlloAltezze` controlla che ogni luogo, torre, campanile, porta e torresotto degli altri file abbia la sua riga, del
  tipo giusto, e che dove l'altro file ripete l'altezza sia la stessa: San Petronio è passato da 45 a 51 m e la torre
  dell'Orologio da 40 a 46,2 m in `luoghi-1506.tsv`.
- Il builder di Bologna 1506 comincia da `AltezzeBologna.Carica()` (`Editor/Altezze`): un errore nel file lo ferma prima di
  costruire. Le configurazioni di città, mura e canali si copiano e ricevono le altezze della tabella (`AltezzeCase.Applica`,
  `AltezzeOpere.Applica`): gli asset in `Generati/Config` restano come sono.
- Luoghi: `AltezzeLuoghi.Applica` dà a ogni luogo l'altezza della sua riga. Per San Petronio i 51 m sono il colmo della
  capanna: i muri della navata si fermano sotto il tetto (`AltezzeLuoghi.MuriSottoIlColmo`).
- Torri e campanili: l'altezza della riga, senza più il fattore `ScalaAltezzaTorri`.
- Mura e porte: cassero, torresotto, mulino e casotto della tintoria dalle righe di categoria; il cammino con i merli e la
  Grada si confrontano con le loro righe.

### Le case

Facciata = piano terra (3,6 m, il portico) + piani alti da 3,1 m + sottotetto (2,0 m). Il sottotetto è nuovo
(`ConfigCitta.AltezzaSottotetto`) e ha il suo marcapiano con l'appiglio, così tra l'ultimo marcapiano e la gronda non resta
un vuoto da arrampicata. I piani vengono dalla zona della casa (`ContestoBologna.ZonaDi`, in quest'ordine):

| Zona | Quando | Piani (riga) | Facciata |
|---|---|---|---|
| canali | entro `ConfigAltezze.DistanzaCanale` (15 m) da un canale scoperto | 2-3 | 8,7-11,8 m |
| strade maggiori | sulla strada di una porta (`ConfigAltezze.StradeMaggiori`, WP-Mura) | 2-3 | 8,7-11,8 m |
| vicino alle mura | da `SogliaMura` (0,75) del cammino tra centro e mura | 2 | 8,7 m |
| centro | il resto | 2-3 | 8,7-11,8 m |

Il numero massimo è quello della riga, il minimo scende di `VariazionePiani` (1) fino a `PianiMinimi` (2). Le ali dei
chiostri prendono i piani della riga "chiostro".

### Tolleranze e confronto

`ConfrontoAltezze` mette ogni casa, corpo d'angolo e torre della città disposta accanto alla sua riga; la tolleranza è la
più larga fra metri e percentuale secondo la certezza: misurata 0,5 m o 1%, storica 1 m o 3%, stimata 2 m o 15%. Una casa
con meno piani del massimo si confronta con la riga meno i piani alti che le mancano. Il builder lancia un errore se un
edificio esce dalla tolleranza e scrive il riassunto nel resoconto ("Altezze: ...").

Sulla pianta vera (test `DatiAltezzeTest`, 5 dicembre 2026): 227 isolati (4 scartati), **8167 case** (prima 2736 a
scala 0,5), zone centro 3919, strade maggiori 1399, vicino alle mura 2557, canali 292; 9953 confronti, tutti dentro;
nessuna torre fuori dagli isolati. Le case sono il triplo: la città è quattro volte più grande in area.

### Cosa ha cambiato la scala 1,0

Distanze sulla pianta raddoppiate dove erano tarate su 0,5: `ConfigMura.DistanzaMassimaPorta` 50 → 100 m (Via Saragozza
arriva a 51 m dalle mura), raggi di osservazione `ConfigOsservazione` 10/150/600 → 20/300/1200 m (con i vecchi la rocca di
Galliera non la vedeva nessuna torre), `ConfigIsolati.DistanzaDalleMura` 4 → 8 m, `MargineCanale` 3 → 5 m (metà del
Canale di Reno più la sponda), `ConfigCanali.PassoOpifici` 45 → 90 m. Tolti da `ConfigIsolati` i piani senza fonte
(`PianiCentro`, `PianiMura`, `PianiChiostro`) e `ScalaAltezzaTorri`.

### Fatto e da fare

Fatto l'8 dicembre 2026, con Unity: compilazione, **1417 test EditMode tutti passati**, ricostruzione di Bologna 1506
(`Generati/Config/ConfigAltezze.asset` compreso: 227 isolati, 8079 case, 397,63 MB di mesh unite, 9868 altezze nella
tolleranza, scarto massimo 1,80 m), le **18 prove di missione** delle quattro missioni (`missione-*`, `fuga-*`, `papa-*`,
`asinelli-*`, `passaggio`, `dialogo-sottotitoli-spenti`, tutte con `ESITO ok`), la build Web (**ZIP 82,2 MB**, sotto il
tetto di 100 MB) e le **foto "dopo"** dalle stesse inquadrature delle "prima".

Resta da fare:

1. la **misura Web** delle quattro missioni: la build c'è, ma heap wasm, memoria Unity, fps medio e fotogramma peggiore
   vanno misurati con l'utente presente (headless non disegna); tetti in `Docs/contest-2027.md`;
2. le prove di parkour, tuffi e torri in `ProvaBologna` (`-prova fossato|mulino|vasca|porta|torre|ciclo`), non rifatte
   in questa sessione;
3. le altre scene (Palestra, piazza delle guardie) usano ancora `ConfigCitta` senza la tabella: vanno bene per le prove,
   ma le loro case non hanno il sottotetto;
4. l'ottimizzazione solo se la misura Web supera i tetti: scaricamento dei quartieri lontani, isolati più semplici fuori
   dai luoghi delle missioni, mesh comuni per le case uguali.

### Prima e dopo

Le stesse quattro inquadrature (`Docs/altezze/inquadrature.tsv`), prima e dopo la pianta a scala 1 e le altezze vere:

| Inquadratura | Prima (scala 0,5) | Dopo (scala 1,0) |
|---|---|---|
| Piazza Maggiore | ![prima](altezze/prima-piazza-maggiore.jpg) | ![dopo](altezze/dopo-piazza-maggiore.jpg) |
| Due Torri | ![prima](altezze/prima-due-torri.jpg) | ![dopo](altezze/dopo-due-torri.jpg) |
| Strada Maggiore | ![prima](altezze/prima-strada-maggiore.jpg) | ![dopo](altezze/dopo-strada-maggiore.jpg) |
| Dall'Asinelli | ![prima](altezze/prima-dall-asinelli.jpg) | ![dopo](altezze/dopo-dall-asinelli.jpg) |

Nella vista dall'Asinelli il parapetto occupa la fascia centrale e lascia vedere la città solo in una striscia sopra e
sotto: l'inquadratura è la stessa delle "prima" e non è stata cambiata, ma per il confronto delle altezze servono poco.
