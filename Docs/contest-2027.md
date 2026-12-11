# Contest "Informatica x Gioco = Fantasia + Regole" 2026/27 (UNICAM)

Ombre di Bologna si presenta a questo contest. Le fonti sono i PDF della presentazione e delle lezioni 1-4,
più le due lezioni introduttive di Niccolò Lucozzi (Introduzione alla programmazione, Introduzione a Unity lezione 1:
basi di C#, GameObject, componenti, game loop, Input System, Rigidbody; nessun requisito nuovo per la consegna),
fuori dal repo in `~/Unity/Progetti/Ombre di Bologna/Contest 2027/` (testo estratto in `testo/*.txt`, da cercare
con grep). Ogni requisito qui sotto ha la sua fonte tra parentesi.

## Consegna (Presentazione; Lezione 3; Lezione 4)

- Scadenza: **31 marzo 2027 alle 23:59** (ora italiana), sulla jam https://itch.io/jam/informatica-x-gioco-2027.
- Tre cose da consegnare:
  1. **build giocabile direttamente nel browser** (Unity "Web", pagina itch.io di tipo HTML/HTML5, non
     "Downloadable");
  2. **Game Design Document** completo;
  3. **video di presentazione di circa 2 minuti**.
- Passi su itch.io (Lezione 4): build Web → ZIP con `index.html` e le cartelle di Unity alla radice (nessuna
  cartella in mezzo) → Dashboard, Create new game, tipo HTML, caricare lo ZIP, impostare il gioco nel browser →
  copertina, descrizione, screenshot, GDD, video (o link al video) → **dichiarare l'uso di contenuti generati
  da AI** → progetto pubblico (Draft/Private non vale come consegna) → Join jam → dal 1° marzo 2027 "Submit your
  game". Iscriversi alla jam o avere la pagina pubblica non è un invio.
- Verifica finale in finestra in incognito: il gioco si avvia, GDD e video si aprono senza chiedere permessi.
- Fino alla scadenza si aggiorna lo ZIP in Edit game → Uploads, senza ripetere il Submit.
- Consiglio delle lezioni: build finale almeno 7 giorni prima della scadenza.
- Gruppi da 3 a 5 partecipanti, un solo progetto per gruppo (Presentazione).
- Premio social a parte: foto del team con immagini del gioco su Instagram entro il 31 marzo 2027, con
  @unicamente_informatica e #informaticaxgiocounicam2027 #nomegruppo (Presentazione).

## Criteri di valutazione (Presentazione; Lezione 2)

Un'unica classifica per tutte le aree tematiche:

1. **Originalità**: inventiva e novità rispetto agli esempi, personalizzazioni grafiche e sonore.
2. **Complessità**: quanto il gioco è articolato e intrigante.
3. **Correttezza**: nessuna situazione imprevista, stallo o errore.
4. **Attinenza al tema**: quanto il gioco rappresenta la tematica e i suoi concetti.
5. **Accuratezza della documentazione**.

Nei giudizi sui vincitori 2025 e 2026 pesano molto pagina itch.io curata, GDD ben strutturato, video pitch chiaro,
suono e atmosfera (Lezione 2).

## Area tematica

Le tre aree sono: nuove ed emergenti tecnologie; **promozione del territorio e dei beni culturali**; obiettivi
Agenda ONU 2030 (Presentazione). Ombre di Bologna sta nella seconda. La Lezione 3 dice cosa conta in quest'area:
ricostruzioni virtuali fedeli che fanno venire voglia di visitare i luoghi veri, storie e tradizioni locali in
missioni, il giocatore come esploratore e "ambasciatore culturale" del patrimonio. Va quindi reso visibile nel gioco
e nel GDD cosa è storico (`Docs/storia-1506.md` con fonti) e quali luoghi di Bologna esistono ancora oggi.

## Contenuto del GDD (Lezione 3, domande guida)

Non c'è un modello obbligatorio. Le domande da coprire: tema in una frase; tre pilastri (emozioni); genere;
pubblico (e classificazione); caratteristiche uniche; meccaniche; obiettivi e progressione dal tutorial alla fine;
esperienza e punto di vista del giocatore; interfaccia e controlli; stile artistico con riferimenti; musica e suono
con le emozioni attese; storia; monetizzazione; piattaforme e tecnologie; team e ruoli; piano di sviluppo e rischi;
titolo. Modello e esempi delle lezioni (Google Drive, link nella Lezione 3) sono facoltativi.

Struttura suggerita per il pitch e quindi per il video (Lezione 3): titolo e slogan; riepilogo (genere, tema,
stile, piattaforma, pubblico, durata); concetto e trama; gameplay; controlli; aspetti artistici; team; confronto
con giochi simili. Iniziare da piattaforma, pubblico e genere, non dalla storia; mostrare più che dire.

## Cosa significa per il progetto

- **Build Web obbligatoria.** Oggi c'è solo la build Linux e l'Editor 6000.3.29f1 ha solo
  `LinuxStandaloneSupport`: va aggiunto il modulo Web Build Support da Unity Hub (le lezioni usano 6000.6.9f1, ma
  il regolamento chiede solo che il gioco giri nel browser). Rischi da verificare il prima possibile con una build
  Web di prova:
  - prestazioni e memoria nel browser di Bologna 1506, della folla di 375 popolani e delle NavMesh;
  - salvataggi e opzioni con `File` in `FileJson.cs`: sul Web `persistentDataPath` sta in IndexedDB e va
    controllato che i dati restino dopo aver ricaricato la pagina;
  - `Application.Quit()` nel menu principale non fa nulla nel browser: il pulsante Esci va nascosto sul Web;
  - tempi di caricamento e dimensione dello ZIP (compressione della build, texture).
- **Correttezza** pesa quanto l'originalità: stalli e bug aperti (vedi i limiti in `Docs/prompt.md`) contano
  contro.
- **Suono**: il volume ha le prime sorgenti audio (8 dicembre 2026: passi, colpi, campane, ambienti, musica); le
  personalizzazioni sonore sono nel primo criterio e restano da sentire nella build Web.
- **AI**: su itch.io va dichiarato l'uso di contenuti generati da AI.
- Da preparare oltre al gioco: GDD (si può partire da `Docs/design.md`), video di ~2 minuti, pagina itch.io con
  copertina e screenshot.

## Build Web (prompt 5.6, 1 dicembre 2026)

Il modulo Web non era installato: `unity install-modules --editor-version 6000.3.29f1 -m webgl` lo aggiunge
all'Editor. La build si fa da `Editor/Build/BuildGioco` (menu "Ombre/Build/Web", o in batchmode:
`~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -nographics -projectPath . -buildTarget WebGL -logFile <log>
-executeMethod OmbreDiBologna.Editor.BuildGioco.Web`, circa 6 minuti). Compressione Gzip con Decompression
Fallback: i file diventano `.unityweb` e il fallback serve perché itch.io non manda gli header di compressione. La
build esce in `Build/Web` e lo ZIP pronto per itch.io è `Build/OmbreDiBologna-Web.zip`, con `index.html` alla radice
e le cartelle di Unity accanto (nessuna cartella in mezzo).

Adattamenti al browser:

- **Esci**: il pulsante del menu principale e quello della pausa si nascondono sul Web (`Piattaforma.Browser`), dove
  `Application.Quit` non fa nulla.
- **Puntatore e pausa**: Esc nel browser toglie il blocco del puntatore senza che il gioco riceva il tasto. Se il
  blocco cade da solo mentre si gioca la pausa si apre lo stesso (`RegoleCursore.ApriPausa`) e un clic sul gioco lo
  riprende. La logica è testata in EditMode; la prova a mano nel browser vero resta da fare.
- **Salvataggi**: in Web `persistentDataPath` sta in IndexedDB e i file ci arrivano solo con `FS.syncfs`. Una piccola
  `.jslib` (`Runtime/Web/SincronizzaFile.jslib`, `SincronizzazioneFile`) la chiama dopo ogni scrittura di `FileJson`.
  Verificato: dopo il ricaricamento della pagina il file di prova c'è ancora.
- **NavMesh**: gli agenti nascevano prima che la `NavMeshSurface` dell'allestimento della missione registrasse la sua
  NavMesh, e la console dava "Failed to create agent because there is no valid NavMesh" cinque volte per missione,
  con le guardie ferme. Ora i builder salvano gli agenti spenti e `AgenteNavMesh.Riaggancia` li accende nello `Start`
  (`Prepara` nell'`Awake` resta come rete di sicurezza). Dopo la ricostruzione delle scene: zero errori NavMesh.
- **Intoppo della missione 4 (2 dicembre 2026)**: due fotogrammi lenti, 64 ms a t=7,0 s e 71 ms a t=40,1 s, sempre negli
  stessi punti della misura. Non erano la raccolta di rifiuti (i cali di memoria cadevano altrove) né l'inquadratura (imbardate
  diverse, e la missione 3 non ne aveva nessuno): erano i glifi del font dinamico alla prima battuta dei sottotitoli e il primo
  impaginato del messaggio HUD all'obiettivo completato. `HudLucio` ora scrive l'alfabeto (`CaratteriHud.Tutti`) per due
  fotogrammi, a opacità 0, in tutte le etichette che ricevono testo più tardi, così i glifi si preparano all'avvio (53 ms una
  volta, a t=1,4 s). La misura scrive una riga `[Misura] lento t=... ms=... obiettivo=... dialogo=... suggerimento=...
  imbardata=... monoMB=...` per ogni fotogramma oltre 50 ms dopo il primo secondo, e una riga `[Misura] gc` quando la memoria
  managed scende di colpo (`DatiLento`).
- **Misura**: `?misura=1&missione=<id>` nell'indirizzo accende `MisuraPrestazioni`, che per 60 s scrive in console una
  riga `[Misura]` ogni 5 s (scena, fps medio e minimo, fotogramma peggiore, memoria mono e totale, heap wasm) mentre la
  telecamera gira piano attorno a Lucio. Il primo avvio scrive anche `[Misura] persistenza precedente=<n>` e riscrive
  il contatore (`PersistenzaMisura`): due aperture con lo stesso profilo danno `nessuna` e poi `1`.
  Misura fatta in Brave a 1280x720 su Ryzen 5 5600 e RTX 5060, con la build servita in locale.
  Script: `Strumenti/misura-web.sh "?misura=1&missione=<id>" 80 <log> [--finestra]` apre Brave con un profilo nuovo
  e salva la console; `python3 -I Strumenti/riassumi-misura.py <log>...` riassume avvio, fps, heap ed errori.
  Vuole un `TMPDIR` corto (il socket di Brave non accetta percorsi lunghi): `/tmp` va bene.

| Missione | fps medio | fotogramma peggiore | heap wasm | memoria Unity |
|---|---|---|---|---|
| 1, Piazza Maggiore | 60 | 41,7 fps | 343,5 MB | 252 MB |
| 2, fuga dal palazzo | 59,8 | 27,8 fps | 343,5 MB | 252 MB |
| 3, Strada Maggiore con la folla | 60 | 43,5 fps | 412,3 MB | 254 MB |
| 4, lume dell'Asinelli | 60 | 58,8 fps | 343,5 MB | 254 MB |

ZIP 47,1 MB (cartella 47,8 MB: data 34,2 MB, wasm 15,7 MB). In locale il gioco è pronto 2,6 s dopo l'apertura della
pagina (2,8 s nella missione 3); su rete vera conta lo scaricamento, e 47 MB a 20 Mbit/s sono circa 20 s. In console
non c'è nessuna eccezione e nessun errore NavMesh; restano avvisi innocui: shader URP non supportati in WebGL
(`Hidden/CoreSRP/CoreCopy`, `StencilDitherMaskSeed`, `HDRDebugView`), un "INVALID_ENUM getInternalformatParameter",
l'AudioContext che parte solo dopo un gesto e l'invito a mandare `Content-Encoding: gzip`. In finestra 3840x2160 la
missione 3 resta a 60 fps; col solo rendering software (SwiftShader, nessuna GPU) fa circa 3 fps, quindi una GPU serve.

Tetti per le missioni 4-7 (e per le Fasi 8 e 10 di misure e ottimizzazioni, che li rimisurano): ZIP sotto 100 MB (itch.io accetta giochi HTML fino a 500 MB
estratti, 1000 file e 200 MB per file, ma il caricamento conta per i giurati); heap wasm sotto 700 MB (massimo
impostato 2048); fps medio almeno 55 e fotogramma peggiore almeno 25 fps nella misura qui sopra; zero eccezioni e zero
errori NavMesh in console. Ogni missione nuova si misura con `?misura=1&missione=<id>`.

Problemi aperti: il blocco del puntatore va provato a mano nel browser vero; non c'è nessuna prova su una GPU
integrata; il caricamento su rete vera non è misurato.

### Build Web dopo il 5.8 (8 dicembre 2026)

Con la missione 5 e il palazzo del Guasto la build resta sotto i tetti:

| | dopo il 5.8 | tetto |
|---|---|---|
| ZIP `OmbreDiBologna-Web.zip` | 91.329.560 byte (91,3 MB) | 100 MB, sotto |
| `Web.data.unityweb` | 76.416.129 byte (76,4 MB) | |
| `Web.wasm.unityweb` | 15.724.387 byte (15,7 MB) | |
| `Web.framework.js.unityweb` | 92.600 byte | |
| fps medio / fotogramma peggiore | da misurare con l'utente | 55 / 25 fps |
| heap wasm / memoria Unity | 590,8 / circa 420 MB | 700 MB, sotto |
| avvio della scena | 3,2 s | |

La cartella `Build/Web` è 92 MB. La misura della missione 5 (`?missione=il-guasto&misura=1`) si fa con `Strumenti/misura-web.sh ... --finestra` e
`brave` che punta a `brave-origin` (il comando `brave` non c'è più): heap wasm 590,8 MB e memoria Unity circa 420 MB,
come la missione 4 misurata nello stesso modo, quindi la crescita rispetto ai 343 MB del 5.7 viene dalla città a grandezza
vera del 6.2, non dal Guasto. In console solo i tre avvisi noti degli shader nascosti di URP (CoreCopy,
StencilDitherMaskSeed, HDRDebugView). Gli fps non si misurano senza l'utente: con la finestra non visibile il browser
dà un fotogramma al secondo esatto (1000 ms) anche alla missione 4, quindi è il rallentamento delle finestre nascoste,
non il gioco. Restano da misurare con l'utente presente fps medio e fotogramma peggiore delle missioni 1-5.

### Build Web dopo il 6.2 (8 dicembre 2026)

Con la pianta a grandezza vera e le altezze vere la scena si ricostruisce in 63 s: 227 isolati, **8079 case** (prima
2736), 4162125 vertici uniti, **397,63 MB di mesh unite** (401 MB su disco), 9868 altezze nella tolleranza (scarto
massimo 1,80 m). La build si è fatta con il comando di sopra.

| | dopo il 6.2 | tetto |
|---|---|---|
| ZIP `OmbreDiBologna-Web.zip` | 82.219.078 byte (82,2 MB) | 100 MB, **sotto** |
| `Web.data.unityweb` | 67.326.342 byte (67,3 MB) | |
| `Web.wasm.unityweb` | 15.712.076 byte (15,7 MB) | |
| `Web.framework.js.unityweb` | 92.597 byte | |
| fps medio / fotogramma peggiore | da misurare | 55 / 25 fps |
| heap wasm / memoria Unity | da misurare | 700 MB |

Lo ZIP resta **sotto il tetto di 100 MB**; la stima del 6.1 (~188 MB) era troppo alta di più del doppio. Le quattro
misure nel browser (`?misura=1&missione=<id>`) dopo il 6.2 sono **da rifare con l'utente presente**: Brave headless
non disegna il gioco (console vuota) e la finestra vera non si apre senza qualcuno al PC. Heap wasm, memoria Unity,
fps medio e fotogramma peggiore delle quattro missioni restano quindi da verificare contro i tetti, e non ci sono
numeri nuovi da mettere al posto della tabella del 5.6. Se la misura li supererà, le strade sono lo scaricamento dei
quartieri lontani (`CaricatoreQuartieri`), isolati più semplici fuori dai luoghi delle missioni, o mesh comuni per le
case uguali.

### Build Web dopo il 5.9 (9 dicembre 2026)

Con la missione 6 (mercato di mezzo, banco di Torrani, canto di Bice) la build resta sotto i tetti:

| | dopo il 5.9 | tetto |
|---|---|---|
| ZIP `OmbreDiBologna-Web.zip` | 92.344.853 byte (92,3 MB) | 100 MB, sotto |
| `Web.data.unityweb` | 77.438.767 byte (77,4 MB) | |
| `Web.wasm.unityweb` | 15.727.430 byte (15,7 MB) | |
| `Web.framework.js.unityweb` | 92.600 byte | |
| fps medio / minimo / fotogramma peggiore (missione 6) | 60,0 / 58,8 / 17 ms | 55 / 25 fps, sopra |
| heap wasm / memoria Unity | 590,9 / 424 MB | 700 MB, sotto |
| avvio della scena | 3,0 s | |

Prima misura con l'utente presente e la finestra visibile (`Strumenti/misura-web.sh "?missione=il-banco-di-torrani&misura=1" 95
<log> --finestra`, che ora chiama `brave-origin`; senza finestra brave-origin non carica nemmeno una pagina vuota). Il primo
fotogramma lento (2,1 s) è il caricamento; dopo, a regime, 60 fps con la telecamera che gira. In console solo i tre avvisi noti
degli shader nascosti di URP. Le missioni 2-5 misurate subito dopo hanno dato 1 fps con fotogrammi da 1000 ms esatti: la finestra
non era in primo piano, quindi è il rallentamento del browser e non il gioco. Heap wasm 590,9 MB in tutte e cinque. Restano da
rifare con la finestra in primo piano gli fps delle missioni 1-5. Lo ZIP cresce di 1 MB rispetto al 5.8 (dati della scena): restano
7,7 MB per le missioni 7 ed epilogo.

### Build Web dopo il 5.10 (10 dicembre 2026)

Con la missione 7 (rocca di Galliera, ponteggi di San Petronio, duello di Ferracane, caduta della statua) la build sforava il
tetto: la prima, con 80 figure ferme alla rocca e 100 in piazza, faceva uno ZIP di 100.396.606 byte (100,4 MB). Ridotte le
figure di `ConfigRitorno` a 48 e 60 e ricostruite le scene, la build torna sotto:

| | dopo il 5.10 | tetto |
|---|---|---|
| ZIP `OmbreDiBologna-Web.zip` | 97.436.939 byte (97,4 MB) | 100 MB, sotto |
| `Web.data.unityweb` | 82.514.225 byte (82,5 MB) | |
| `Web.wasm.unityweb` | 15.747.398 byte (15,7 MB) | |
| `Web.framework.js.unityweb` | 92.637 byte | |

La differenza con il 5.9 (92,3 MB) sono le due scene della missione 7, le due NavMesh e le mesh unite delle folle ferme: sono
quelle che pesavano di più, e dimezzare le figure (da 180 a 108 in tutto) ha portato lo ZIP sotto il tetto con circa 2,6 MB di
margine. Heap, fps e console delle missioni 1-7 restano da misurare nel browser con l'utente presente e la finestra in primo
piano, come dopo il 5.9: i numeri del 5.6 valgono ancora come tetti.

### Build Web dopo il 5.11 (11 dicembre 2026)

Il conto di Nerina e l'epilogo (allestimento alle vasche dei tintori, Compagnia di dodici figure in una mesh, cavalli, insegne,
titoli di coda) pesano poco: niente NavMesh nuova e niente guardie.

| | dopo il 5.11 | tetto |
|---|---|---|
| ZIP `OmbreDiBologna-Web.zip` | 97.787.580 byte (97,8 MB) | 100 MB, sotto |
| `Web.data.unityweb` | 82.821.829 byte (82,8 MB) | |
| `Web.wasm.unityweb` | 15.784.684 byte (15,8 MB) | |
| `Web.framework.js.unityweb` | 92.604 byte | |

Lo ZIP cresce di 0,35 MB rispetto al 5.10: restano circa 2,2 MB di margine per il 5.12 (capitoli e comandi, solo interfaccia).
Heap, fps e console delle missioni 1-7 e dell'epilogo restano da misurare nel browser con l'utente presente.

Capitoli e comandi (5.12) e taccuino dei luoghi (7.1) sono solo interfaccia e testi: tredici schede JSON, un pannello UXML/USS e
poche classi.

| | dopo il 7.1 | tetto |
|---|---|---|
| ZIP `OmbreDiBologna-Web.zip` | 97.820.348 byte (97,8 MB) | 100 MB, sotto |
| `Web.data.unityweb` | 82.842.925 byte (82,8 MB) | |
| `Web.wasm.unityweb` | 15.805.165 byte (15,8 MB) | |
| `Web.framework.js.unityweb` | 92.612 byte | |

Lo ZIP cresce di 33 KB rispetto al 5.11: il margine resta circa 2,2 MB, e la grafica della fase 9 non ci sta senza i 20 MB da
liberare nell'8.2.
