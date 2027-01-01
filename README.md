# Ombre di Bologna

Gioco d'azione e furtività in terza persona, con parkour sui tetti e una città aperta: la Bologna del Cinquecento,
dalla caduta dei Bentivoglio nell'autunno del 1506 al giugno del 1512.

![La folla davanti alla rocca di Galliera, con l'interfaccia di gioco](Docs/stile-grafico/figure-folla-dopo.jpg)

> **In sviluppo.** Le sette missioni e l'epilogo si giocano dall'inizio alla fine; restano l'ottimizzazione e la
> rifinitura. Il gioco è pensato per il browser e per il contest UNICAM "Informatica x Gioco = Fantasia + Regole"
> 2026/27. La prima versione di prova si scarica dalla pagina
> [Ombre di Bologna 0.1.0](https://github.com/Dave-ul/OmbreDiBologna/releases/tag/v0.1.0), con le istruzioni per avviarla.

## La storia

Lucio Bentivoglio, 22 anni, è il figlio naturale del signore di Bologna. Quando papa Giulio II caccia la sua famiglia,
lui resta in città, nascosto tra i tintori del Canale delle Moline. Nerina, tintora e voce della Compagnia del Portico,
gli insegna a muoversi sui tetti e a sparire nella folla. Lucio vuole vendicarsi dell'Ordine del Torrione, che ha
venduto Bologna al papa; Nerina gli chiede se combatte per sé o per la città, e tiene il conto delle sue scelte.

Lucio, Nerina, le due fazioni e tutti i bersagli sono inventati. I personaggi storici fanno solo ciò che dicono le fonti.

## Che cosa si fa

- **Correre sui tetti**: arrampicata su portici, davanzali e gronde, salti, scivolate, nuoto e tuffi nei canali.
- **Non farsi vedere**: guardie con vista e udito, folla in cui confondersi, nascondigli, sassi e monete per distrarre.
- **Colpire e fuggire**: attacchi silenziosi, spada e pugnale, coltelli da lancio, fumo e rampino. La notorietà sale se
  Lucio viene riconosciuto e si abbassa strappando i bandi o pagando un cantastorie.
- **Esplorare**: le torri scoprono la mappa e un taccuino racconta i luoghi, com'erano allora e come sono oggi.

| | |
|---|---|
| ![Banchi del mercato](Docs/stile-grafico/dettagli-mercato-dopo.jpg) | ![La folla al palazzo Bentivoglio](Docs/stile-grafico/figure-guasto.jpg) |
| Il mercato | La folla contro il palazzo Bentivoglio, 1507 |
| ![Bologna sotto la neve, di notte](Docs/stile-grafico/dettagli-neve.jpg) | ![Un cantastorie e chi lo ascolta](Docs/stile-grafico/figure-canto.jpg) |
| Le torri in una notte di neve | Il cantastorie |

## La città

Strade, piazze, canali e porte partono dai dati di OpenStreetMap, corretti per il 1506 con fonti storiche, in scala 1:1.
Case, portici, mura, torri e chiese sono costruiti dal codice su quella pianta. La città cambia con gli anni: palazzi
abbattuti, una statua che compare e poi cade, la rocca distrutta.

- [Storia e fonti](Docs/storia-1506.md)
- [Altezze degli edifici](Docs/altezze-1506.md)
- [Pianta del 1506](Docs/pianta-1506.svg)
- [Documento di design](Docs/design.md) (racconta tutta la trama)
- [Guida di stile](Docs/stile-grafico.md)

## Comandi

| Azione | Tastiera e mouse | Gamepad (nomi Xbox) |
|---|---|---|
| Muoversi | W A S D | Levetta sinistra |
| Guardarsi intorno | Mouse | Levetta destra |
| Correre e fare parkour (tenere premuto) | Maiusc sinistro | RT |
| Saltare | Spazio | A |
| Accovacciarsi, nascondersi | C | B |
| Parlare, afferrare, usare | E | Y |
| Attaccare | Clic sinistro o F | X |
| Parare e contrattaccare | Clic destro o R | LT |
| Schivare | Z | Pressione levetta sinistra |
| Cambiare arma | X | Croce su |
| Scegliere coltelli, fumo, rampino | 1, 2, 3 o rotella | Croce sinistra, giù, destra |
| Usare l'attrezzo | V | Pressione levetta destra |
| Lanciare un sasso | G | RB |
| Gettare monete | Q | LB |
| Mappa | M | Start |
| Pausa | Esc | |

Dal menu si possono sbloccare subito tutti i capitoli.

## Aprire il progetto

Serve **Unity 6000.3.29f1** con il modulo Web Build Support. Il progetto usa URP, Input System, Cinemachine 3 e AI
Navigation.

Un clone da solo non basta per giocare. Le scene di Bologna si generano dal codice, e i modelli di Quaternius non sono nel
repo perché la loro licenza vieta di ridistribuire i file sorgente. Dopo il clone:

1. Scarica da [Quaternius](https://quaternius.com) i pacchetti elencati in [`Docs/crediti.md`](Docs/crediti.md) e mettili
   nella cartella `Asset scaricati`. I dettagli e l'opzione `-sorgente` sono in [`CLAUDE.md`](CLAUDE.md).
2. Apri il progetto e usa, dal menu dell'Editor, **Ombre/Esterni/Importa**.
3. Costruisci le animazioni con **Ombre/Animazioni/Costruisci**.
4. Costruisci la città, con tutte le missioni, da **Ombre/Ricostruisci Bologna 1506**.
5. Per la versione da browser usa **Ombre/Build/Web**, poi prova la cartella `Build/Web` con:

   ```sh
   python3 -I Strumenti/servi-build.py
   ```

   e apri <http://localhost:8765>.

I test sono EditMode e si lanciano dal Test Runner di Unity o da riga di comando, con l'Editor chiuso:

```sh
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults /tmp/test.xml -logFile /tmp/test.log
```

## Struttura

| Cartella | Contenuto |
|---|---|
| `Assets/OmbreDiBologna/Runtime` | Codice del gioco: logica pura e componenti sottili |
| `Assets/OmbreDiBologna/Editor` | Costruttori di scene e asset, build, prove automatiche |
| `Assets/OmbreDiBologna/Tests/EditMode` | Test |
| `Assets/OmbreDiBologna/Dati` | Pianta, luoghi, altezze, dialoghi, interfaccia |
| `Docs` | Design, storia con le fonti, stile, crediti, piano di lavoro |
| `Strumenti` | Script per la pianta, le misure e la prova della build Web |

## Crediti e licenze

- Pianta della città basata su dati © contributori di [OpenStreetMap](https://www.openstreetmap.org/copyright) (ODbL).
- Modelli e animazioni di [Quaternius](https://quaternius.com).
- Texture e cieli di [Poly Haven](https://polyhaven.com) e [ambientCG](https://ambientcg.com), particelle e suoni di
  [Kenney](https://kenney.nl), altri effetti da [Freesound](https://freesound.org) (CC0).
- Musiche di pubblico dominio da [Mutopia](https://www.mutopiaproject.org), suonate con il soundfont GeneralUser GS.

L'elenco completo, file per file, è in [`Docs/crediti.md`](Docs/crediti.md). Per il codice non è ancora stata scelta una
licenza: finché manca, tutti i diritti sono riservati.
