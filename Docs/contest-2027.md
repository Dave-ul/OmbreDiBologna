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

## Profilo e bilancio (prompt 8.1, 12 dicembre 2026)

Misure fatte con la build Web del 12 dicembre (ZIP 97.882.468 byte, 97,9 MB) in Brave a 1280x720 su Ryzen 5 5600 e RTX 5060,
e in Play mode in batchmode con la prova `profilo`. Strumenti nuovi:

- `MisuraPrestazioni` scrive nella riga `[Misura]` anche draw call, SetPass, batch, triangoli, vertici, oggetti che fanno ombra,
  GC per fotogramma e memoria per categoria (`ContatoriProfilo`, `LettoreContatori`, con `ProfilerRecorder`). Nella build Web
  di rilascio i contatori di rendering ci sono; GC, texture e mesh danno `nd` (solo nelle development build). `?missione=menu`
  misura il menu senza avviare la prima missione.
- `ProvaMissione -prova profilo -missione <id|menu> [-larghezza 640 -altezza 360] [-qualita <livello>]` rende per 30 s in una
  RenderTexture con la telecamera che gira e scrive un TSV per secondo (fps, ms, ms CPU, contatori) più
  `<uscita>.renderer.tsv` con triangoli, ombre e materiali per famiglia di oggetti. Usa il livello di qualità del Web
  ("Mobile": `Mobile_RPAsset`, una cascata, shadow map 1024, ombre a 50 m); l'Editor da solo usa "PC" (quattro cascate,
  2048) e conta circa il doppio dei triangoli. Il tempo GPU non si legge in batchmode (`FrameTimingManager` dà `nd`).
- Dopo la build Web `BuildGioco` scrive `Build/peso-per-cartella.tsv` dal BuildReport (anche dal menu "Ombre/Build/Peso per
  cartella dall'ultima build").
- `Strumenti/misura-web.sh --finestra` riporta la finestra del gioco davanti ogni 5 s con `hyprctl`: su Hyprland la finestra
  nuova restava senza fuoco su un altro workspace e Brave la teneva a 1 fps. Anche così la misura non vale se intanto si usa il
  PC o un'altra sessione pilota il browser: si scartano le finestre di 5 s sotto i 20 fps e si rifà la missione.

### Nel browser

| | fps medio | fotogramma peggiore | heap wasm | memoria Unity | draw call max | triangoli max | ombre max |
|---|---|---|---|---|---|---|---|
| Menu | 60 | 52,6 fps | 165,6 MB | 118,5 MB | 2 | 0,2 K | 0 |
| 1, Il bando | 60 | 26,3 fps | 591,4 MB | 442,0 MB | 882 | 774 K | 95 |
| 2, La notte della fuga | 60 | 52,6 fps | 591,4 MB | 439,6 MB | 941 | 771 K | 55 |
| 3, L'ingresso del papa | 60 | **24,4 fps** | 591,4 MB | 444,0 MB | 698 | **8545 K** | 189 |
| 4, Il lume dell'Asinelli | 60 | 52,6 fps | 591,4 MB | 442,5 MB | 998 | 755 K | 63 |
| 5, Il Guasto | da rifare | | 591,4 MB | 442,6 MB | 1155 | 3197 K | 286 |
| 6, Il banco di Torrani | 60 | 27,0 fps | 593,8 MB | 443,6 MB | 978 | 1018 K | 83 |
| 7A, Il ritorno, la rocca | 60 | 50,0 fps | 591,4 MB | 442,9 MB | 516 | 1073 K | 211 |
| 7B, Il ritorno, la statua | 60 | 28,6 fps | 591,4 MB | 439,2 MB | 1074 | 1536 K | 206 |
| Epilogo | 60 | 47,6 fps | 591,4 MB | 440,6 MB | 959 | 711 K | 84 |

Il gioco è pronto circa 3,3 s dopo l'apertura della pagina (menu 5,9 s fino alla prima riga). Console: zero eccezioni; restano
gli avvisi noti (tre shader nascosti di URP, `INVALID_ENUM getInternalformatParameter`, AudioContext prima del gesto, invito a
mandare `Content-Encoding: gzip`, "Trying to get length of sound which is not loaded yet" 38 volte all'avvio). Il Guasto dava
quattro "Failed to create agent": la NavMesh della missione era un riquadro fisso a terra e lasciava fuori Ferracane e l'uomo di
ronda sul cammino dei tetti. Corretto: il riquadro si calcola dai punti della missione e la NavMesh dei tetti si cuoce da una scatola che ricalca il
cammino, tolta dopo la cottura; il builder ora rifiuta una scena con un agente fuori dalla NavMesh
(`ControlloNavMesh`). Tutte le missioni stanno sotto i tetti tranne il fotogramma peggiore della missione 3 (24,4 fps contro 25).
Il Guasto è l'unica misura da rifare: tre volte la finestra è rimasta dietro (un'altra sessione usava Brave sul workspace
visibile) e ha dato 1 fps; heap, memoria e contatori della tabella vengono da quelle corse e valgono. Anche l'epilogo con il conto
alto dava 36 "Failed to create agent": `Popolano` chiedeva un NavMeshAgent con `RequireComponent`, quindi ogni figura ferma delle
folle ne aveva uno, e l'epilogo non ha NavMesh. Ora le figure ferme non hanno agente e `MissioneEpilogo` rifiuta un allestimento
senza NavMesh che ne contiene uno. Senza quei 735 agenti la missione 3 in Play scende da 4,8 a 3,9 ms per fotogramma e il Guasto
da 3,3 a 2,7 ms.

Le misure nel browser sono state fatte con la build del mattino (ZIP 97.882.468 byte); quella finale, con le due correzioni,
fa **97.911.516 byte (97,9 MB)**: margine 2,1 MB sotto il tetto di 100.

### In Play mode, qualità del Web (prova `profilo`, 1280x720, medie su 30 s)

| | ms | ms CPU | draw call (max) | SetPass | triangoli (max) | ombre (max) |
|---|---|---|---|---|---|---|
| Menu | 0,5 | 0,6 | 1 (12) | 1 | 0,2 K | 0 |
| 1 | 2,2 | 2,5 | 638 (1063) | 23 | 707 K (926 K) | 71 (116) |
| 2 | 2,4 | 2,8 | 693 (1116) | 23 | 672 K (934 K) | 54 (118) |
| 3 | 4,8 | 5,5 | 442 (884) | 23 | 8314 K (8727 K) | 130 (247) |
| 4 | 2,4 | 2,8 | 608 (1184) | 23 | 600 K (904 K) | 52 (73) |
| 5 | 3,3 | 3,8 | 741 (1208) | 33 | 2912 K (3263 K) | 199 (283) |
| 6 | 2,6 | 3,0 | 698 (1196) | 23 | 923 K (1210 K) | 82 (117) |
| 7A | 2,6 | 3,0 | 438 (573) | 23 | 1022 K (1244 K) | 101 (228) |
| 7B | 2,9 | 3,3 | 849 (1250) | 23 | 1453 K (1673 K) | 169 (232) |
| Epilogo | 2,2 | 2,6 | 598 (1171) | 23 | 545 K (876 K) | 67 (117) |

Memoria nell'Editor (vale come ordine di grandezza, l'Editor tiene le sue copie): texture 91,7 MB, mesh 483,1 MB, audio 6,3 MB,
animazioni 0. GC per fotogramma circa 2 KB (picco 400 KB al caricamento). Il menu: texture 79,3 MB, mesh 0.
A risoluzione ridotta (640x360, stessa qualità) la missione 1 fa 2,2 ms come a 1280x720 e la 3 fa 5,1 ms contro 4,8, con le
stesse draw call e gli stessi triangoli: sulla RTX 5060 il fotogramma dipende dalla CPU (draw call, culling, ombre) e non dai pixel.

### Peso dello ZIP

`Web.data.unityweb` 82,9 MB, `Web.wasm.unityweb` 15,8 MB, framework e loader 0,14 MB. Byte impacchettati per cartella (prima
del Gzip; in tutto 265,6 MB, che il Gzip porta a 82,9 MB):

| cartella | MB impacchettati |
|---|---|
| `Generati/MeshUnite` (952 mesh) | 240,7 |
| `Generati/Interfaccia` (soprattutto `PiantaBologna.png` non compressa) | 8,0 |
| pacchetto URP (shader) | 5,1 |
| `Audio/Musica` | 3,3 |
| risorse interne di Unity | 3,2 |
| `Dati/Font` | 2,1 |
| `Audio/Ambienti` | 1,5 |
| `Audio/Effetti` | 0,6 |
| tutto il resto | 1,1 |

### Le dieci cause di costo più grandi

| # | causa | numeri | rimedio | guadagno stimato |
|---|---|---|---|---|
| 1 | Mesh unite della città nello ZIP | 240,7 MB impacchettati, circa 75 MB dello ZIP; `m_MeshCompression` 0 | generarle nel browser dai dati, o compressione e quantizzazione dei vertici (8.2) | 20-60 MB di ZIP |
| 2 | Mesh unite leggibili dalla CPU | `m_IsReadable` 1: in memoria resta la copia dei vertici; heap 591 MB in ogni missione | `isReadable` spento sulle mesh solo visive ("Aspetto"); quelle dei MeshCollider (tetti, suolo, opere) restano o si precuociono con Prebake Collision Meshes | 100-200 MB di heap |
| 3 | Folla ferma della missione 3 | 735 figure, 5346 triangoli l'una, 3,93 M visibili e 8,3 M con le ombre; fotogramma peggiore 24,4 fps | figure da circa 300 triangoli, niente ombra oltre 15 m | circa 7 M triangoli, peggiore sopra 25 fps |
| 4 | Folla del Guasto | 224 figure in una mesh, 1,13 M triangoli visibili, 2,9 M con le ombre | come sopra | circa 2 M triangoli |
| 5 | Draw call degli isolati | 440-850 di media, fino a 1250; ogni isolato è un renderer con circa 11 sotto-mesh, una per materiale | atlante e un materiale per isolato (colori nei vertici) | 50-70 % delle draw call, CPU del browser |
| 6 | Lumi, fiaccole e atmosfera | 246 renderer da pochi triangoli | unirli per quartiere o GPU instancing | fino a 200 draw call di notte |
| 7 | Ombre | 52-199 oggetti di media; "Mura e porte" fanno 64.812 triangoli d'ombra contro 8.352 visibili | ombre a 30 m, niente ombre dalle opere lontane e dai pezzi piccoli | 30-50 % dei triangoli d'ombra |
| 8 | Codice wasm | 15,8 MB | stripping alto, IL2CPP per la dimensione, togliere `com.unity.visualscripting` che il gioco non usa | 2-4 MB di ZIP |
| 9 | Texture dell'interfaccia | `PiantaBologna.png` circa 8 MB non compressa | compressione per il Web e misura massima | 1-2 MB di ZIP, 6 MB di memoria |
| 10 | Shader URP e audio | 5,1 MB di shader (con i tre non supportati), 5,4 MB di audio | stripping delle varianti; Vorbis più basso per la musica | 2-3 MB di ZIP |

### Bilancio per la Fase 9

Con i 20 MB che l'8.2 deve liberare (ZIP sotto 80 MB prima della grafica, tetto 100 MB):

| voce | MB di ZIP |
|---|---|
| texture degli edifici (atlante di facciate, tetti, portici, compresse) | 8 |
| personaggi (Lucio, Nerina, guardie, popolani: pochi modelli a basso numero di poligoni) | 4 |
| animazioni (camminata, corsa, arrampicata, combattimento, condivise) | 3 |
| dettagli degli edifici (mesh di cornici, comignoli, insegne) | 2 |
| riserva | 3 |

In memoria la Fase 9 non deve portare l'heap oltre 650 MB (tetto 700), quindi la voce 2 va fatta prima.

### Tetto per una GPU integrata

Non c'è una GPU integrata da provare: il tetto è una stima, da verificare in 11.2 su un portatile con grafica integrata (Intel Iris Xe
o simile). La misura a 640x360 dice che ridurre la risoluzione non basta, perché il costo sta nel numero di oggetti e di triangoli,
che su una GPU integrata pesano molto di più (vertici e ombre si elaborano a una frazione della velocità della RTX 5060). Tetto per
fotogramma, a 960x540 e con la qualità del Web: al massimo **600 draw call**, **1,5 milioni di triangoli** ombre comprese e **120
oggetti che fanno ombra**. Oggi stanno sotto le missioni 1, 2, 4, 6, 7A e l'epilogo come media (non i picchi, fino a 1250 draw
call); lo superano la 3 (8,5 M triangoli), la 5 (3,2 M) e di poco la 7B (1,7 M). Le cause 3, 4, 5 e 7 lo fanno rispettare;
la qualità adattiva del 10.3 può spegnere le ombre sotto i 30 fps.

## Peso e caricamento (prompt 8.2, 13 dicembre 2026)

Obiettivo: liberare almeno 20 MB dello ZIP per la Fase 9. Risultato: **ZIP da 97.911.516 a 54.673.696 byte (da 97,9 a 54,7 MB)**,
43,2 MB liberati; margine sotto il tetto di 100 MB da 2,1 a **45,3 MB**.

| file | 8.1 (Gzip) | 8.2 |
|---|---|---|
| `Web.data.unityweb` | 82,9 MB | 46,3 MB |
| `Web.wasm.unityweb` | 15,9 MB | 8,4 MB |
| framework e loader | 0,14 MB | 0,20 MB |
| ZIP | 97,9 MB | **54,7 MB** |

### Generare la città nel browser: no

La prima voce da valutare era generare le mesh della città nel browser dai dati, invece di scaricarle. I numeri:

- i dati di partenza sono piccoli: `pianta-osm.geojson` pesa 641 KB (76 KB con Brotli), più i `.tsv`;
- le mesh unite sono 302 visive con 8,3 milioni di vertici (più quelle dei collider), 490 MB su disco e 240,7 MB impacchettati, cioè
  quasi tutto `Web.data` (circa il 94 % dei byte prima della compressione);
- il builder impiega 77-80 s a costruirle nell'Editor nativo su un Ryzen 5 5600, e quella è la strada più veloce che c'è: nel browser
  il codice gira in WebAssembly su un solo thread, quindi l'attesa a ogni avvio sarebbe di minuti, peggio su un portatile;
- la generazione usa codice di Editor (case, unione, appigli e collider passano per GameObject e `UnityEditor`): portarla nel gioco
  vuol dire riscrivere `Editor/Citta`, `Editor/Bologna`, `Editor/Mura` e `Editor/Luoghi` senza API di Editor, e intanto l'heap
  terrebbe insieme i dati intermedi e le mesh finite (il tetto è 700 MB).

Il guadagno massimo sarebbe la parte delle mesh nello ZIP (circa 40 MB), ma Brotli ne libera 43 senza toccare il gioco. Scelta: le
mesh restano costruite dal builder e scaricate.

### Cosa è cambiato e quanto vale

| voce | effetto misurato |
|---|---|
| Brotli invece di Gzip (con Decompression Fallback, perché itch.io non manda gli header) | sui file dell'8.1 `data` da 82,9 a 45,4 MB e `wasm` da 15,9 a 11,0 MB: quasi tutto il guadagno. Brotli tiene una finestra più lunga e trova le ripetizioni delle mesh unite |
| Stripping gestito High con `link.xml` (OmbreDiBologna, Newtonsoft.Json, Unity.InputSystem), IL2CPP `OptimizeSize`, stripping del motore | `wasm` da 11,0 a 8,4 MB |
| Tolti `com.unity.visualscripting`, `timeline`, `collab-proxy`, `multiplayer.center` (nessun riferimento nel codice) | meno di 0,1 MB nello ZIP, compilazione più corta |
| `PiantaBologna` DXT5 a 2048 senza copia per la CPU | `Generati/Interfaccia` da 8,0 a 3,1 MB impacchettati |
| Mesh unite visive non leggibili (`m_IsReadable: 0`; restano leggibili le `_Collisioni` e il suolo, che fa da MeshCollider) | heap nel browser da 591,4 a **413,5 MB**, memoria di Unity da 442 a 196 MB |
| Qualità Vorbis più bassa e musica mono | nessun effetto sul Web (3.459.218 contro 3.458.129 byte impacchettati): tolto, la musica resta stereo |
| Shader | lo stripping di URP (debug, varianti inutilizzate, post-processing) era già acceso; i tre shader nascosti non supportati restano, sono di URP |
| Scene caricate solo quando servono | non fatto: nel Web `Web.data` si scarica tutto all'avvio, e caricare i quartieri a parte vorrebbe Addressables o AssetBundle. Con 45 MB di margine non serve; resta un'idea per il 10.x se l'avvio su rete lenta pesa troppo |

### Caricamento

La pagina ora è nostra (`Assets/WebGLTemplates/OmbreDiBologna`): fondo carta, titolo, barra d'inchiostro e "Scarico la città… N %",
poi "Preparo la città…" quando i file sono arrivati. In gioco i cambi di scena (menu → partita, missione riuscita, ritorno al menu,
titoli di coda) mostrano un velo uguale con la barra di `LoadSceneAsync` (`SchermataCaricamento`).

Misure in Brave a 1280x720 con un profilo nuovo (senza cache), build servita da `Strumenti/servi-build.py`. "Pronto" è la prima riga
`[Misura]`, che il gioco scrive 5 s dopo l'avvio della scena: è la stessa definizione dell'8.1.

| | rete | file scaricati | prima riga `[Misura]` |
|---|---|---|---|
| Menu | 20 Mbit/s | 22,7 s (`data` 21,9 s, `wasm` 6,8 s in parallelo) | 27,4 s |
| Menu | localhost | 0,9 s | 6,1 s (8.1: 5,9 s) |
| Missione 1 | localhost | 0,9 s | 6,0 s (8.1: 8,3 s) |
| Missione 3 | localhost | 0,9 s | 6,0 s |

Con lo ZIP dell'8.1 i soli file a 20 Mbit/s avrebbero chiesto circa 39 s. La decompressione Brotli in JavaScript non ha rallentato
l'avvio in modo visibile: il menu parte come prima, le missioni 2,3 s prima (meno memoria da preparare).

Nel browser (stessa build, localhost): menu heap 165,6 MB; missione 1 heap 413,5 MB, memoria Unity 196,3 MB, 60 fps medi, peggiore
30,3; missione 3 heap 413,5 MB, memoria Unity 196,5 MB, 59,5 fps medi, peggiore 26,3, 8,7 M triangoli. Gli fps valgono poco: l'utente
era al PC e la finestra stava in un riquadro di Hyprland più piccolo di 1280x720. Console: zero eccezioni, nessun errore di NavMesh né
di lettura dei JSON con lo stripping High (all'avvio il gioco legge dialoghi e regole del conto e scrive il salvataggio); restano gli
avvisi noti (tre shader nascosti di URP, `INVALID_ENUM getInternalformatParameter`, "Trying to get length of sound", invito a mandare
`Content-Encoding`).

Trappola delle misure: con un profilo nuovo Brave Origin apre la sua schermata di benvenuto e non carica l'indirizzo, anche in
headless. Si salta scrivendo `{"brave":{"origin":{"free_tier_accepted":true}}}` nel `Local State` del profilo prima di aprirlo.

### Misure nel browser con la build dell'8.2

Giro completo del 13 dicembre 2026 con la build del commit `d868b87` (ZIP 54.673.696 byte), Brave Origin con la finestra visibile
(`misura-web.sh --finestra`, un profilo nuovo per scena), localhost senza limite di banda, PC fermo. Il fotogramma peggiore esclude
la prima finestra di 5 s, quella del caricamento (un fotogramma da circa 2,1 s in tutte le scene).

| | fps medio (minimo tra le finestre) | fotogramma peggiore | heap wasm | memoria Unity | draw call max | triangoli max | ombre max |
|---|---|---|---|---|---|---|---|
| Menu | 59,8 | 30,3 fps | 165,6 MB | 106,9 MB | 2 | 0,2 K | 0 |
| 1, Il bando | 60 | 45,5 fps | 413,5 MB | 196,2 MB | 1031 | 894 K | 110 |
| 2, La notte della fuga | 60 | 27,8 fps | 413,5 MB | 196,6 MB | 1082 | 869 K | 108 |
| 3, L'ingresso del papa | 59,1 / 59,8 | **17,5** / 25,6 fps | 413,5 MB | 196,5 MB | 870 | **8705 K** | 247 |
| 4, Il lume dell'Asinelli | 59,8 | 27,8 fps | 413,5 MB | 196,4 MB | 1128 | 843 K | 72 |
| 5, Il Guasto | 60 | 52,6 fps | 413,5 MB | 196,8 MB | 1339 | 3163 K | 309 |
| 6, Il banco di Torrani | 59,8 | 27,8 fps | 413,5 MB | 196,1 MB | 1143 | 1108 K | 117 |
| 7A, Il ritorno, la rocca | 59,8 | 27,0 fps | 413,5 MB | 196,2 MB | 629 | 1228 K | 238 |
| 7B, Il ritorno, la statua | 59,8 | 29,4 fps | 413,5 MB | 195,9 MB | 1202 | 1687 K | 255 |
| Epilogo | 60 | 58,8 fps | 413,5 MB | 193,0 MB | 1128 | 859 K | 107 |

Il Guasto, che nell'8.1 era rimasto da rifare, sta sotto i tetti. La missione 2 al primo giro è rimasta 60 s su un solo fotogramma
(la finestra era finita dietro: prima e dopo 60 fps) ed è stata rifatta; in tabella c'è la seconda corsa. La missione 3 è l'unica
sotto il tetto di 25 fps per il fotogramma peggiore: 17,5 al primo giro (un fotogramma da 57 ms tra 5 e 10 s), 25,6 al secondo; i
suoi 8,7 milioni di triangoli (la folla ferma) restano la prima cosa da alleggerire nella Fase 10. Tutte le altre: medio almeno
59,8 fps, peggiore almeno 27. Heap 413,5 MB ovunque (tetto 700). Console: zero eccezioni e zero errori NavMesh; avvisi noti (shader
nascosti di URP, `INVALID_ENUM getInternalformatParameter`, AudioContext prima del gesto, "Trying to get length of sound",
`Content-Encoding`) più "N FS.syncfs operations in flight at once" (1-3 volte per scena, al salvataggio dell'avvio), innocuo.

### Bilancio per la Fase 9, aggiornato

Il bilancio dell'8.1 (20 MB: texture 8, personaggi 4, animazioni 3, dettagli 2, riserva 3) resta il piano. Adesso c'è più spazio: lo ZIP
può arrivare a 75 MB con la grafica senza avvicinarsi al tetto, e l'heap ha 286 MB di margine sotto i 700. Con Brotli, però, ogni MB
aggiunto pesa per quello che è: texture e audio già compressi non guadagnano dalla finestra lunga come le mesh.

## Bilancio grafico misurato (prompt 9.1, 14 dicembre 2026)

La guida di stile sta in `Docs/stile-grafico.md`; i tetti veri sono in `ConfigMateriali`. `MisuraBilancio` apre Bologna 1506 e i
quattro quartieri in modo additivo e misura con `GetIndexCount/3` (funziona anche sulle mesh non leggibili):

| voce | misurato | tetto |
|---|---|---|
| triangoli per casa (8079 case, 227 isolati) | 246 | 490 (il doppio, per i dettagli del 9.3) |
| triangoli per luogo (17 prefab) | 5.736 (Rocca di Galliera) | 8.700 (+50 %) |
| figura vicina / media / sagoma | 5.776 (popolano a capsule) / — / — | 3.000 / 800 / 150 (9.4) |
| texture degli edifici (18 file) | 1,25 MB stimati | 8 MB |
| ZIP Web | 56.276.376 byte | 100 MB |

Lo ZIP cresce di 1,60 MB rispetto ai 54.673.696 dell'8.2 (texture generate, atlante, trim sheet e le righe CC0 in
`Esterni`); il margine sotto il tetto resta 43,7 MB. La voce fuori bilancio è il popolano a capsule (5.776 triangoli contro i
3.000 della figura vicina), rifatto nel 9.4 (oggi al massimo 2.996). Il peso delle texture è una stima DXT1 con mipmap (`BilancioTexture`), non la
misura dello ZIP, che è quella vera.

## Dettagli degli edifici (prompt 9.3, 21 dicembre 2026)

| voce | prima (9.2) | dopo | tetto |
|---|---|---|---|
| ZIP Web | 56.267.725 byte | **66.702.907 byte** (66,7 MB) | 100 MB |
| `Generati/MeshUnite` nella build, prima di Brotli | 240,8 MB | 301,7 MB | |
| `Generati/MeshUnite` su disco | 491 MB | 631 MB | |
| Scena comune / quattro quartieri | 20,4 / 55,6 MB | 21,2 / 60,1 MB | |
| Memoria delle mesh in Editor | 483 MB | 606 MB | |

Nel browser (Brave Origin senza finestra, 1280x720, localhost, un profilo nuovo per missione, `?misura=1`). Il minimo esclude i primi
5 s, quelli del caricamento (un fotogramma da circa 2,2 s, come nell'8.2):

| | fps medio | fotogramma peggiore | heap wasm | memoria Unity | draw call max | triangoli max |
|---|---|---|---|---|---|---|
| 1, Il bando | 60 | **21,3 fps** | 412,3 MB | 201,1 MB | 1286 | 712 K |
| 2, La notte della fuga | 60 | 29,4 fps | 412,3 MB | 201,0 MB | 1335 | 706 K |
| 3, L'ingresso del papa | 60 | 27,0 fps | 412,3 MB | 201,5 MB | 907 | 8677 K |
| 4, Il lume dell'Asinelli (neve) | 60 | 27,8 fps | 412,3 MB | 201,4 MB | 1369 | 689 K |

Il peggiore della missione 1 è un solo fotogramma da 47 ms tra 5 e 10 s (70 ms nella corsa precedente), subito dopo il caricamento;
poi resta sopra 55. Rispetto all'8.2 i triangoli calano nelle missioni 1, 2 e 4 (finestre e porte sono pannelli dell'atlante da due
triangoli e i dettagli spariscono oltre 70 m), le draw call salgono. L'heap non cambia: le mesh visive non sono leggibili e stanno
sulla GPU. Le missioni 5-7 e l'epilogo non sono state rimisurate. Console: zero eccezioni, zero `Mismatch`, zero errori NavMesh; un
avviso nuovo e innocuo su `layerCullSpherical`, che URP ignora (la distanza vale lo stesso).

## Personaggi (prompt 9.4, 22 dicembre 2026)

| voce | prima (9.3) | dopo | tetto |
|---|---|---|---|
| ZIP Web | 66.702.907 byte | **52.303.682 byte** (52,3 MB) | 100 MB |
| `Generati/MeshUnite` nella build, prima di Brotli | 301,7 MB | 162,0 MB | |
| `Generati/Personaggi` nella build, prima di Brotli | non c'era | 38,4 MB | |
| figura vicina / media / sagoma | 5.776 (capsule) / — / — | 2.996 / 784 / 126 | 3.000 / 800 / 150 |

I vertici della città sono gli stessi del 9.3 (2.766.507): lo spazio risparmiato è quello delle folle ferme a capsule. Nel browser,
come nel 9.3 (Brave Origin senza finestra, un profilo nuovo per missione, `?misura=1`, primi 5 s esclusi); heap wasm 412,3 MB ovunque:

| | fps medio minimo | fotogramma peggiore | draw call max | triangoli max |
|---|---|---|---|---|
| 1, Il bando | 60 | 52,6 fps | 1284 | 716 K |
| 2, La notte della fuga | 59,6 | **21,7 fps** | 1315 | 705 K |
| 3, L'ingresso del papa | 59,7 | **21,7 fps** | 552 (9.3: 907) | 610 K (9.3: 8677 K) |
| 4, Il lume dell'Asinelli | 59,9 | 26,3 fps | 1332 | 676 K |
| 5, Il Guasto | 59,8 | 27,0 fps | 1418 | 856 K |
| 6, Il banco di Torrani | 59,8 | 25,0 fps | 1182 | 682 K |
| 7A, La rocca | 59,8 | 25,0 fps | 560 | 622 K |
| 7B, La statua | 59,8 | 27,8 fps | 1293 | 784 K |
| 8, L'epilogo | 60 | 50,0 fps | 1380 | 674 K |

Nella missione 3 i fotogrammi sotto i 25 fps stanno tutti nei primi 16 s, poi il minimo è 58,8. Console: zero eccezioni, zero
`Mismatch`, zero errori NavMesh; tre shader interni di URP non supportati (CoreCopy, StencilDitherMaskSeed, HDRDebugView), non usati
dal gioco. Visti nella pagina a 960x600, da correggere nell'11.x: il riquadro della missione copre l'inizio della bussola e le stelle
della notorietà non si disegnano (nell'Editor sì).

## Animazioni ed effetti (prompt 9.5, 22 dicembre 2026)

ZIP Web **52.883.014 byte** (52,9 MB; 9.4: 52,3), tetto 100 MB. Le clip di animazione occupano circa 4,4 MB nell'Editor (nella build Web
il contatore non c'è). Stesso metodo del 9.4; heap wasm 412,3 MB ovunque, memoria totale 229-240 MB:

| | fps medio minimo | fotogramma peggiore | draw call max | triangoli max |
|---|---|---|---|---|
| 1, Il bando (due corse) | 59,6 / 59,7 | **15,4 / 20,4 fps** | 1284 | 716 K |
| 2, La notte della fuga | 59,7 | 27,8 fps | 1315 | 705 K |
| 3, L'ingresso del papa | 59,8 | **21,7 fps** | 552 | 614 K |
| 4, Il lume dell'Asinelli | 60 | 27,8 fps | 1332 | 676 K |
| 5, Il Guasto | 60 | 27,8 fps | 1372 | 856 K |
| 6, Il banco di Torrani | 59,8 | **20,4 fps** | 1182 | 682 K |
| 7A, La rocca | 59,8 | 25,0 fps | 549 | 611 K |
| 7B, La statua | 59,8 | 25,6 fps | 1291 | 787 K |
| 8, L'epilogo | 60 | 30,3 fps | 1378 | 674 K |

I fotogrammi sotto i 25 fps sono singoli: nella missione 1 uno di 65 ms subito dopo il caricamento, insieme alla pulizia della memoria,
poi il minimo è 58,8; nella 6 uno a circa 25 s. Da guardare nella Fase 10. Console: zero eccezioni e zero errori NavMesh.
