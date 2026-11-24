# Ombre di Bologna: prompt per costruirlo pezzo per pezzo

Gioco originale d'azione e furtività in terza persona, con parkour e città aperta.
Ambientazione: Bologna nel 1506, quando papa Giulio II entra in città e i Bentivoglio fuggono.
Nomi, fazioni, personaggi e grafica sono inventati: non si usano nomi, simboli o storie di altri giochi.

Come usarli: un prompt per sessione di Claude Code, nell'ordine. Lancia il successivo solo
quando i test del precedente passano e il commit è fatto. Il testo tra `<...>` puoi cambiarlo.

---

## Fase 0: progetto

### 0.1 Creazione
```
Crea un progetto Unity 6 LTS URP in ~/Unity/Progetti/OmbreDiBologna con la Unity CLI,
come ProvaClaude. Inizializza git su main con il .gitignore di ProvaClaude, imposta in locale
l'identità git di claude-build e crea un repo GitHub privato "OmbreDiBologna".
Struttura: Assets/OmbreDiBologna/{Runtime,Editor,Tests/EditMode} con tre asmdef
(OmbreDiBologna, OmbreDiBologna.Editor, OmbreDiBologna.Tests.EditMode).
Scrivi un CLAUDE.md di progetto con queste regole:
- logica pura (senza MonoBehaviour) in classi testabili, MonoBehaviour sottili che la usano;
- test EditMode scritti prima del codice, eseguiti dopo ogni modifica;
- le scene si generano da un builder Editor (menu "Ombre/Ricostruisci ..."), mai a mano;
- costanti nominate in ScriptableObject di configurazione, niente numeri magici;
- file sotto le 800 righe, commit "<tipo>: <descrizione>" alla fine di ogni prompt.
```

### 0.2 Documento di design
```
Scrivi Docs/design.md (al massimo 2 pagine) per Ombre di Bologna: la protagonista
<Nerina, tintora del Canale delle Moline>, le due fazioni inventate (<la Compagnia del Portico>,
che protegge la città, e <l'Ordine del Torrione>, che vuole venderla al miglior offerente),
il ciclo di gioco (esplora, osserva, infiltra, colpisci, fuggi) e le 5 missioni della storia.
Niente richiami a saghe esistenti. Elenca i luoghi del 1506 che useremo
(Piazza Maggiore, San Petronio con la facciata incompiuta, Due Torri, portici di Strada Maggiore,
Canale delle Moline, Santo Stefano) e scarta quelli che nel 1506 non c'erano ancora.
```

---

## Fase 1: movimento

### 1.1 Personaggio e telecamera
```
Leggi Docs/design.md. Crea il controller in terza persona di Nerina con CharacterController:
camminata, corsa, accovacciata, salto, gravità e telecamera orbitale (Cinemachine se c'è,
altrimenti la tua) che non attraversa i muri. Input System con una mappa "Giocatore".
Prima i test EditMode sulla logica di velocità e stati. Scena di prova "Palestra" generata
dal builder, con blocchi grigi di altezze diverse.
```

### 1.2 Arrampicata
```
Aggiungi l'arrampicata: Nerina si aggrappa a superfici marcate con un componente "Appiglio"
(cornici, finestre, travi), sale, scende, si sposta di lato e salta da un appiglio all'altro.
Macchina a stati pura testata (A terra, Aggrappata, In salita, In caduta). Aggiungi alla
Palestra un muro con appigli in griglia e uno con appigli sparsi.
```

### 1.3 Corsa sui tetti
```
Aggiungi il parkour sui tetti: scavalcare ostacoli bassi, saltare tra tetti con l'aiuto di un
raycast che corregge la traiettoria, aggrapparsi al bordo se il salto è corto, scivolare sulle
falde inclinate. Tasto unico "corsa libera" tenuto premuto. Testa i calcoli di traiettoria.
```

### 1.4 Tuffo nel canale
```
Aggiungi il tuffo: dai punti alti marcati "Tuffo" Nerina salta e atterra illesa nell'acqua
del canale o nelle vasche dei tintori, dove si nasconde. Danni da caduta altrove, con soglie
in configurazione e testati.
```

---

## Fase 2: la città

### 2.1 Generatore di isolati
```
Crea un generatore Editor di isolati bolognesi stilizzati a primitive e mesh semplici:
case a schiera in mattone rosso e ocra di 2-4 piani, portici continui ad archi lungo le strade,
tetti in coppi con falde, comignoli e altane usabili come appigli. Parametri in un
ScriptableObject. La logica di disposizione (lotti, altezze, archi) è pura e testata.
Scena "Città" con 3x3 isolati attorno a una piazza.
```

### 2.2 Luoghi principali
```
Aggiungi alla Città i luoghi riconoscibili, stilizzati e in scala ridotta: Due Torri
(la Garisenda pendente e mozza, l'Asinelli scalabile fino in cima), Piazza Maggiore con
San Petronio dalla facciata a metà marmo e metà mattone, il Palazzo comunale merlato e un
tratto del Canale delle Moline con mulini. Ogni luogo è un prefab generato dal builder.
```

### 2.3 Torri di osservazione
```
Aggiungi le torri di osservazione: in cima a torri e campanili marcati, Nerina si ferma, la
telecamera fa un giro della città e si scoprono sulla mappa i punti d'interesse vicini.
Stato delle torri scoperte nel salvataggio (prepara un'interfaccia di salvataggio vuota).
```

### 2.4 Luce e atmosfera
```
Ciclo giorno-notte con luce calda del mattone di giorno, lanterne e fiaccole di notte,
nebbia leggera della pianura all'alba. Volume URP con post-processing (aggiungi gli override
con AssetDatabase.AddObjectToAsset). Il ciclo è logica pura con orario testato.
```

---

## Fase 3: furtività

### 3.1 Guardie
```
Crea le guardie dell'Ordine con NavMesh: ronda su percorsi, campo visivo a cono con
raycast, udito per corsa e salti, stati Tranquilla, Sospettosa, In allerta, In caccia,
Ricerca. Barra del sospetto sopra la testa. Macchina a stati e calcolo della visibilità puri
e testati. Una piazza di prova con 4 guardie.
```

### 3.2 Folla e nascondigli
```
Aggiungi la folla: popolani che camminano sotto i portici con NavMesh e animazioni semplici.
Nerina si confonde in un gruppo di almeno 3 persone camminando piano; si nasconde anche
nelle tende dei banchi del mercato, nei pozzi di luce e nell'acqua. Le guardie non la
vedono mentre è nascosta. Regole di occultamento testate.
```

### 3.3 Distrazioni
```
Aggiungi le distrazioni: lancio di sassi che crea un rumore, monete gettate che radunano
i popolani, tagliare le corde dei panni stesi per bloccare un vicolo. Le guardie reagiscono
con lo stato Sospettosa e vanno a controllare.
```

### 3.4 Fuga e notorietà
```
Aggiungi la notorietà: cresce se Nerina viene vista fare cose illegali, sale il numero di
guardie che la cercano. Si abbassa strappando bandi dai muri o pagando un cantastorie.
Una fuga riuscita (fuori vista per N secondi) chiude la caccia. Valori in configurazione,
logica testata.
```

---

## Fase 4: combattimento

### 4.1 Combattimento ravvicinato
```
Combattimento con pugnale e spada corta: attacco, parata con finestra di tempo, schivata,
contrattacco dopo una parata riuscita. Le guardie attaccano una alla volta con un gestore
dei turni. Danni, finestre e cooldown in configurazione e testati.
```

### 4.2 Attacchi silenziosi
```
Attacco furtivo da dietro, dall'alto (saltando giù da un tetto) e da un nascondiglio, con
animazione dedicata e nessun allarme se nessuno vede. La regola "chi ha visto?" usa il campo
visivo delle guardie ed è testata.
```

### 4.3 Attrezzi
```
Ruota degli attrezzi: coltelli da lancio, bombe di fumo (fanno perdere la vista alle
guardie nel raggio), corda con rampino per salire in fretta. Munizioni limitate, si
ricaricano dai mercanti.
```

---

## Fase 5: interfaccia e missioni

### 5.1 HUD
```
HUD con UIDocument (UXML/USS): salute, notorietà, attrezzo scelto, bussola con i punti
d'interesse, indicatori di sospetto delle guardie fuori schermo. Stile da stampa del
Cinquecento: carta, inchiostro, capilettera.
```

### 5.2 Mappa e menu
```
Mappa della città disegnata come una pianta antica, con nebbia sulle zone non scoperte
dalle torri. Menu principale, pausa e opzioni (sensibilità, volume, sottotitoli,
dimensione dei testi). Salvataggio su file JSON con versione, validato al caricamento.
```

### 5.3 Sistema di missioni
```
Sistema di missioni data-driven: ogni missione è uno ScriptableObject con obiettivi in
sequenza (raggiungi, ascolta, segui senza farti vedere, elimina, ruba, fuggi) e condizioni
di fallimento. Logica dei passaggi tra obiettivi pura e testata. Crea la prima missione
del design come esempio.
```

### 5.4 Dialoghi
```
Dialoghi a scelte semplici da file JSON, con sottotitoli e nomi dei personaggi. Scrivi i
testi della prima missione in italiano, con qualche parola in bolognese per i popolani.
```

### 5.5 Le cinque missioni
```
Leggi Docs/design.md e costruisci le missioni 2-5 con il sistema esistente. Una per
prompt se diventa lungo. Per ognuna: scena o zona della Città, obiettivi, dialoghi,
una via furtiva e una via rumorosa.
```

---

## Fase 6: rifinitura

### 6.1 Audio
```
Audio: campane di San Petronio sulle ore del ciclo giorno-notte, voci della folla, acqua
del canale, passi diversi su mattone, coppi e legno, musica che cambia con lo stato delle
guardie. Suoni sintetizzati da codice dove possibile, come in ProvaClaude.
```

### 6.2 Prestazioni
```
Profila la scena Città: misura frame time e draw call, usa LOD, occlusion culling,
GPU instancing per coppi e comignoli e Graphics.RenderMeshInstanced per la folla lontana.
Riporta i numeri prima e dopo.
```

### 6.3 Build
```
Build Linux in batchmode della scena di avvio e della Città, script di build in
Editor/Build. Elenca i bug trovati giocando la prima missione da capo a fine.
```
