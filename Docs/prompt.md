# Ombre di Bologna: prompt per costruirlo pezzo per pezzo

Gioco originale d'azione e furtività in terza persona, con parkour e città aperta.
Ambientazione: Bologna dal 1506 al 1512, dalla caduta dei Bentivoglio al loro breve ritorno. Il protagonista
è un Bentivoglio inventato che si vendica nell'ombra. Fatti e personaggi storici seguono le fonti di
`Docs/storia-1506.md`; protagonista, fazioni e grafica sono inventati: non si usano nomi, simboli o storie di
altri giochi.

Come usarli: un prompt per sessione di Claude Code, nell'ordine. Lancia il successivo solo
quando i test del precedente passano e il commit è fatto. Il testo tra `<...>` puoi cambiarlo.

Il gioco va consegnato al contest UNICAM "Informatica x Gioco" 2026/27 (requisiti e fonti in `Docs/contest-2027.md`):
**build giocabile nel browser**, Game Design Document e video di circa 2 minuti su itch.io entro il **31 marzo 2027
alle 23:59**. Criteri: originalità (anche grafica e suono), complessità, correttezza (niente stalli né errori),
attinenza al tema "promozione del territorio e dei beni culturali", cura della documentazione. Ogni prompt da qui in
poi deve funzionare anche nella build Web e non deve lasciare stalli.

Calendario, sulla roadmap della Lezione 4 (riordinato l'11 dicembre 2026):

| Periodo | Prompt | Traguardo |
|---|---|---|
| fino all'11 dicembre 2026 | 0.1-5.11, 6.1-6.2 (fatti) | città, sistemi, missioni 1-7 ed epilogo, altezze vere, prima build Web |
| dicembre 2026 | 5.12 | capitoli, comandi, prima ora di gioco |
| gennaio 2027 | 7.1, 8.1, 8.2 | taccuino dei luoghi, misure nel browser, 20 MB liberi nello ZIP: alpha entro il 31 gennaio |
| febbraio 2027 | 9.1-9.5, 10.1-10.3 | primo playtest esterno sull'alpha a inizio mese; grafica di edifici e personaggi, poi ottimizzazioni misurate |
| 1-24 marzo 2027 | 11.1-11.3, 12.1-12.3 | audio, correttezza e secondo playtest, build finale entro il 24, GDD, pagina itch.io, video |
| entro il 31 marzo 2027 | 12.4 | invio alla jam e verifica in incognito |

Le fasi 7-12 sono numerate nell'ordine in cui si lanciano. L'11 dicembre 2026 il taccuino è passato prima della
grafica (pesa su un criterio e costa poco) e la riduzione dello ZIP prima della grafica (lo ZIP era a 97,8 MB su 100).
La Fase 6 (altezze) fu lanciata dopo il 5.7 e prima del 5.8.

Da fare con l'utente al PC, perché da soli non si può (senza una finestra visibile il browser scende a 1 fps):
- misure nel browser di fps, heap e console di tutte le missioni (8.1 e Fase 10);
- prove a mano di parkour, tuffi e torri a scala 1, e del blocco del puntatore nel browser;
- playtest esterni (11.2), nomi e ruoli del gruppo (12.1), account, pagina e invio su itch.io (12.2, 12.4).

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

La città ricalca la Bologna vera del 1506: pianta da OpenStreetMap corretta con le fonti storiche raccolte in
`Docs/storia-1506.md`. La storia segue la caduta dei Bentivoglio vista da uno di loro.

### 2.1 Generatore di isolati (fatto)
```
Crea un generatore Editor di isolati bolognesi stilizzati a primitive e mesh semplici:
case a schiera in mattone rosso e ocra di 2-4 piani, portici continui ad archi lungo le strade,
tetti in coppi con falde, comignoli e altane usabili come appigli. Parametri in un
ScriptableObject. La logica di disposizione (lotti, altezze, archi) è pura e testata.
Scena "Città" con 3x3 isolati attorno a una piazza.
```

### 2.2 La caduta dei Bentivoglio (fatto)
```
Leggi Docs/storia-1506.md e cerca su Internet per controllare i punti "da verificare" e completarlo
(Treccani, Storia e Memoria di Bologna, Centro Gina Fasoli, Salaborsa, INGV), con la fonte accanto a ogni fatto.
Riscrivi Docs/design.md: il protagonista è <Lucio Bentivoglio, 22 anni, figlio naturale di Giovanni II,
inventato>, cresciuto a palazzo ma tenuto in disparte. Nella notte della fuga la famiglia parte e lui resta:
i seguaci dei Bentivoglio sono banditi, così vive nascosto da popolano e combatte nell'ombra per vendicare
la sua casa contro chi l'ha venduta al papa. L'arco va dalla bolla dell'ottobre 1506 al ritorno dei Bentivoglio
del maggio 1511, alla statua di Giulio II abbattuta e alla nuova cacciata del giugno 1512: una vendetta che
riesce e una signoria che cade di nuovo. La mentore è <Nerina, 40 anni, tintora del Canale delle Moline e
voce della Compagnia del Portico>: conosce tetti, canali e vasche, lo nasconde tra i tintori e gli insegna a
muoversi senza farsi vedere. Non ama i Bentivoglio, ma ama la città; il suo dubbio ("vendetta o difesa di
Bologna?") pesa sulle scelte di Lucio fino all'epilogo. Le sue lezioni sono il tutorial delle prime missioni e
ogni nuova abilità (arrampicata, corsa sui tetti, tuffo, furtività, attrezzi) arriva da lei.
La Compagnia del Portico e l'Ordine del Torrione restano inventati. I personaggi storici
(Giovanni II, Ginevra Sforza, Annibale, Ermes, Giulio II, Ercole Marescotti, Michelangelo) fanno solo ciò che
dicono le fonti e muoiono solo quando e come dicono le fonti: i bersagli della vendetta sono inventati.
Gioco originale: niente confraternite di assassini, lame nascoste nel polso, reliquie o cornici fantascientifiche
né trame prese da altre saghe; il genere (vendetta, furtività, parkour) è libero, le idee no.
Sette missioni in ordine di data:
<1. Il bando (ottobre 1506: la bolla e la taglia affisse in piazza; prime lezioni di Nerina sui tetti);
2. La notte della fuga (1-2 novembre 1506, palazzo di Strada San Donato);
3. L'ingresso del papa (11 novembre 1506, da Porta Maggiore a Piazza Maggiore: chi lo accoglie è un traditore);
4. Il lume dell'Asinelli (inverno 1506-1507);
5. Il Guasto (primavera 1507: il ritorno fallito dei fratelli e la distruzione del palazzo, fuga sui tetti);
6. Il banco di Torrani (1510, Mercato di Mezzo);
7. Il ritorno (maggio-dicembre 1511: la famiglia rientra, la statua cade, resa dei conti)>,
con un epilogo nel giugno 1512. Rinomina nel codice, nelle scene e nei test il personaggio giocabile
(ControlloreNerina, CostruttoreNerina, materiali "Nerina_*") con il nome del protagonista, test verdi prima e
dopo. Aggiorna la tabella dei luoghi con lo stato di ciascuno negli anni delle missioni.
```

### 2.3 Pianta storica (fatto)
```
Con uno script in Strumenti/, scarica una volta da OpenStreetMap (Overpass) strade, piazze e canali dentro i
viali di Bologna e salvali in Assets/OmbreDiBologna/Dati come GeoJSON; attribuzione ODbL in Docs/crediti.md.
Correggi la pianta per il 1506 con Docs/storia-1506.md e la veduta vaticana del 1575: togli le strade e le
piazze aperte dopo (via dell'Indipendenza, piazza del Nettuno, piazza Galvani...), stringi via Rizzoli nel
Mercato di Mezzo, rimetti i canali scoperti (Reno dalla Grada, Cavaticcio, Moline, Aposa, Savena, porto del
Navile). Ogni correzione è una riga di un file dati con la sua fonte. Logica pura e testata: proiezione in
metri, scala della città in configurazione (<0,5>), poligoni degli isolati ricavati dal grafo delle strade.
```
Nota dopo l'esecuzione: il porto del Navile dentro le mura è del 1548-1550 (OB-PortoNaviglio) e non è stato
aggiunto; nel 1506 si imbarcava al porto del Macagnano, un miglio fuori città.

### 2.4 Città leggera a quartieri (fatto)
```
Prima di estendere la città alleggerisci le scene: oggi 160 case pesano 15 MB. Unisci le parti decorative di
ogni isolato in mesh combinate salvate come asset, tieni come oggetti solo collider e appigli, e dividi la
città in quattro scene additive, una per quartiere storico (verifica i nomi in Docs/storia-1506.md), più una
scena comune con il protagonista e la luce. Ogni scena sotto i 50 MB: misura e riporta le dimensioni prima e dopo.
```
Nota dopo l'esecuzione: sulla città di prova le scene passano da 15,1 MB (una) a 5,1 MB (cinque, la più grande 1,9 MB) e i
renderer da 4210 a 12; le mesh unite pesano 7,1 MB in testo. Sulla pianta intera il peso si sposta nelle mesh: nel 2.5
misura `Generati/MeshUnite` e valuta se tenerla fuori da git e rigenerarla dal builder.

### 2.5 Isolati sulla pianta vera (fatto)
```
Generalizza il generatore di isolati ai poligoni della pianta storica: fronti lungo i lati, angoli concavi e
convessi, lotti stretti al centro e più larghi verso le mura, orti e conventi dove la veduta del 1575 li
mostra. Portici solo lungo le strade che li avevano, da un elenco in configurazione con le fonti. Le torri
gentilizie note nel 1506 come torri alte e strette, scalabili. Scena "Bologna 1506" al posto della Città di
prova, generata dal builder con le scene dei quartieri.
```
Nota dopo l'esecuzione: 225 isolati su 231 (123 di case, 43 orti, 5 conventi, 54 blocchi unici con terrazza), 2736 case,
1145 corpi d'angolo, 1745 muri di cinta, 12 torri. Scene dei quartieri tra 3,5 e 7,4 MB; mesh unite 82 MB, tenute fuori da
git e rigenerate dal builder. Le Due Torri, l'Arengo e la torre dell'Orologio restano al 2.7. A San Giovanni in Monte non
c'è il chiostro (quelli attuali sono del 1543-1549); a San Domenico e ai Servi il chiostro non entra nello spazio libero
dell'isolato.

### 2.6 Mura, porte e canali (fatto)
```
Aggiungi la terza cerchia: mura merlate con fossato e le 12 porte medievali con ponte levatoio (Porta Galliera
nella forma di prima del 1659), che fanno da confine della città giocabile. Aggiungi i torresotti della
cerchia del Mille ancora in piedi nel 1506, il canale di Reno dalla Grada, il Cavaticcio, le Moline con mulini
e tintorie e il Navile che esce verso il porto del Macagnano (il porto dentro le mura è del 1548). I canali usano i componenti Acqua e PuntoTuffo del prompt 1.4.
```

Nota dopo l'esecuzione: nel 1506 Porta Sant'Isaia non c'era (è del 1568). Al suo posto c'è Porta Peradelli, murata nel
1445, quindi le porte sono undici aperte più una murata. I torresotti posati sono cinque: i quattro rimasti e il Poggiale.
Degli altri in piedi nel 1506 (San Procolo, Val d'Aposa, Borgo delle Casse, San Martino dell'Aposa) manca la posizione.
Le misure di mura e fossato vengono dal rilievo UNIBO-Mura; quelle di casseri e torresotti sono stime. Il Navile esce sotto le
mura e continua fino alla barriera; il porto del Macagnano resta fuori dalla città giocabile. Ci sono 4 mulini e 3 tintorie,
posati a regola lungo le Moline. Le prove in Play mode sono fatte in batchmode con `ProvaBologna`: tuffi dalle mura, dal
mulino e dal casotto, nuoto, uscita sulla riva, passaggio da Porta Galliera e arresto alla barriera. La rocca di Galliera
(1507-1511) resta alle varianti del 2.7.

### 2.7 Luoghi principali (fatto)
```
Aggiungi i luoghi riconoscibili com'erano nel 1506, ognuno come prefab generato dal builder e posato sulla
pianta storica, con le varianti degli anni delle missioni (macerie del Guasto dal 1507, statua di Giulio II
sopra la Porta Magna dal 1508 al 1511): Piazza Maggiore con San Petronio (facciata in mattone grezzo, Porta Magna incompiuta di Jacopo
della Quercia, senza il Sant'Ambrogio del 1510), il Palazzo comunale merlato, il Palazzo del Podestà e il
Palazzo Re Enzo; il Mercato di Mezzo; le Due Torri (Garisenda pendente e mozza, Asinelli scalabile fino in
cima, con la cupoletta danneggiata dal terremoto del 1505); il palazzo dei Bentivoglio in Strada San Donato
con cortili, giardino, scuderie e la torre abbassata; San Giacomo Maggiore con il portico dei Bentivoglio;
Santo Stefano; i mulini delle Moline. Controlla ogni dettaglio in Docs/storia-1506.md.
```

Nota dopo l'esecuzione: i luoghi sono 15 prefab (San Petronio, Palazzo comunale con la torre dell'Orologio, Podestà con l'Arengo,
Re Enzo, le Due Torri, palazzo Bentivoglio con le scuderie, San Giacomo con il portico, tre chiese di Santo Stefano, rocca di
Galliera) più i 72 banchi del Mercato di Mezzo. Varianti: Guasto dal 6 maggio 1507, statua di Giulio II dal 21 febbraio 1508 al
29 dicembre 1511, Sant'Ambrogio dal 1510 (le fonti danno solo l'anno), rocca di Galliera dal 1507 e rovine dal 27 maggio 1511.
I mulini delle Moline sono quelli del 2.6. Basi e posizioni vengono dalle sagome OSM; per gli edifici scomparsi la nota del dato
dice da dove vengono. Restano da fare il vuoto attorno a Santo Stefano (l'isolato a blocco unico sparisce intero) e il fossato
della rocca.

### 2.8 Torri di osservazione (fatto)
```
Aggiungi le torri di osservazione: in cima a torri e campanili marcati, il protagonista si ferma, la
telecamera fa un giro della città e si scoprono sulla mappa i punti d'interesse vicini.
Stato delle torri scoperte nel salvataggio (prepara un'interfaccia di salvataggio vuota).
```

Nota dopo l'esecuzione: le torri marcate sono sette (Asinelli, Arengo, Azzoguidi e i campanili di San Francesco, San Domenico,
dei Servi e di San Giacomo Maggiore), con un pennone e un drappo che cambia colore quando la torre è scoperta. I campanili non
c'erano: ne sono stati aggiunti cinque in piedi nel 1506 (anche San Petronio), costruiti come le torri gentilizie, senza cella
campanaria né cuspide. I punti d'interesse sono 54: luoghi, porte, torresotti, torri, campanili e conventi. La mappa da guardare
arriva con il 5.2. Il raggio di scoperta cresce con l'altezza (10 m di gioco per metro, al massimo 600): così ogni punto si vede
da almeno una torre, ma dall'Asinelli se ne scoprono 49. Il salvataggio è l'interfaccia `ISalvataggio` con `SalvataggioVuoto`,
che tiene le scoperte in memoria.

### 2.9 Luce e atmosfera (fatto)
```
Ciclo giorno-notte con le stagioni delle missioni (autunno 1506, primavera 1507, 1511), con luce calda del mattone di giorno, lanterne e fiaccole di notte,
nebbia leggera della pianura all'alba. Volume URP con post-processing (aggiungi gli override
con AssetDatabase.AddObjectToAsset). Il ciclo è logica pura con orario testato.
```

Nota dopo l'esecuzione: le date del gioco sono giuliane e il sole segue il giorno solare (+10 giorni), quindi la missione 6
(15 giugno 1510) cade già d'estate e la 4 (gennaio 1507) d'inverno; il ciclo copre tutte e quattro le stagioni. Il sole è
calcolato per la latitudine di Piazza Maggiore all'ora solare vera. Nel 1506 Bologna non aveva illuminazione pubblica (arriva nel
1801): di notte ci sono 220 lumi votivi sulle case, sotto i portici, e 26 fiaccole, ai varchi delle undici porte aperte e ai portoni
dei palazzi del Comune e del Podestà, più la luna. La nebbia del mattino è piena col sole a 1° e si scioglie verso i 14°, più fitta
in autunno e inverno. Tre Volume globali: base (tonemapping Neutral, bloom, filtro caldo, vignetta), notte e alba pesati dal ciclo;
ACES saturava troppo il mattone. Ora di partenza e ritmo (1 minuto di gioco al secondo) sono in `ConfigAtmosfera`: l'ora di ogni
missione arriva con il 5.3. Provato con foto a 7.1, 12 e 21 e in Play mode con `ProvaBologna -prova ciclo`.

---

## Fase 3: furtività

### 3.1 Guardie (fatto)
```
Crea le guardie dell'Ordine con NavMesh: ronda su percorsi, campo visivo a cono con
raycast, udito per corsa e salti, stati Tranquilla, Sospettosa, In allerta, In caccia,
Ricerca. Barra del sospetto sopra la testa. Macchina a stati e calcolo della visibilità puri
e testati. Una piazza di prova con 4 guardie.
```

Nota dopo l'esecuzione: la piazza di prova (`Scene/PiazzaGuardie.unity`, "Ombre/Ricostruisci Piazza delle guardie") è di 50 m,
chiusa da case con un vicolo per lato, con loggia, pozzo, banchi, casse e carro; le guardie sono quella del perimetro, della loggia,
del mercato e la sentinella del vicolo est. La vista è un cono di 110° per 22 m (piena fino a 6 m, poi cala) più la coda dell'occhio
(200°, 7 m, al 40%); non guarda più di 30° sopra gli occhi, quindi chi sta sui tetti vicini non si vede. Tre raggi su piedi, busto e
testa dicono quanto di Lucio è scoperto; accovacciato vale la metà, immerso o nelle vasche è invisibile. Si sentono i passi di corsa
(12 m) e gli atterraggi dopo almeno 0,35 s in volo (10 m), dimezzati da un muro in mezzo; camminare non fa rumore. Il sospetto sale con
la visibilità e scende solo da tranquilla o arrivata al punto da controllare; in caccia si ferma a 1,4 m da Lucio contando la
frenata (il combattimento arriva con il 4.1). Provato in Play mode con `ProvaGuardie -prova ronda|vista|corsa`: da 6 m in caccia in
0,75 s; due passi di corsa alle spalle la fanno girare e uscire dal vicolo. La ricerca è coperta solo dai test EditMode. Le guardie
non sono ancora in Bologna 1506 e la vista non dipende dalla luce del ciclo giorno-notte.

### 3.2 Folla e nascondigli (fatto)
```
Aggiungi la folla: popolani che camminano sotto i portici con NavMesh e animazioni semplici.
Il protagonista si confonde in un gruppo di almeno 3 persone camminando piano; si nasconde anche
nelle tende dei banchi del mercato, nei pozzi di luce e nell'acqua. Le guardie non lo
vedono mentre è nascosto. Regole di occultamento testate.
```

Nota dopo l'esecuzione: folla e nascondigli sono nella piazza di prova delle guardie, che ora ha portici a sud e a ovest, sei banchi con
le tende e un pozzo di luce a est con l'androne e i pioli per il tetto. Tredici popolani in quattro gruppi: uno va e viene sotto il
portico sud, una coppia sotto quello ovest, uno gira per il mercato e sosta ai banchi, uno attraversa la piazza fino alla sentinella.
Ogni gruppo sta in cerchio attorno a una guida senza corpo che segue la NavMesh. Le figure sono di primitive (uomini con calze e berretta,
donne con gonna e velo, vesti nei colori delle tinture) e muovono braccia, gambe e corpo col passo. Lucio si confonde con almeno 3
popolani entro 2,5 m, a terra, fermo o camminando fino a 1,6 m/s: tra loro la camminata va al passo del gruppo, perché quella normale
(2,2 m/s) non confonde. Nella tenda è nascosto solo accovacciato dietro il piano del banco; nel pozzo di luce, nella parte a fianco
dell'androne, in qualsiasi posizione; nell'acqua immerso o nel colore di una vasca. Le guardie non lo vedono e la figura si scurisce.
Provato in Play mode con `ProvaGuardie -prova folla|tenda|tenda-in-piedi|pozzo|pozzo-androne`: in mezzo al gruppo la sentinella lo
vedrebbe al 30% ma resta tranquilla; quando il gruppo se ne va è in caccia in 2 s; accovacciato nella tenda le guardie passano
tranquille, in piedi la guardia del mercato lo caccia in 3 s; nel pozzo la guardia lo vedrebbe in diagonale dall'androne, ma la regola
lo nasconde. Le guardie non entrano nel pozzo (l'androne è più stretto della NavMesh). Folla, guardie e nascondigli non sono ancora in
Bologna 1506 e la piazza non ha acqua: lì l'occultamento è coperto solo dai test EditMode.

### 3.3 Distrazioni (fatto)
```
Aggiungi le distrazioni: lancio di sassi che crea un rumore, monete gettate che radunano
i popolani, tagliare le corde dei panni stesi per bloccare un vicolo. Le guardie reagiscono
con lo stato Sospettosa e vanno a controllare.
```

Nota dopo l'esecuzione: G lancia un sasso, Q getta una manciata di monete, E taglia la corda dei panni; Lucio parte con 6 sassi e 3
manciate, un lancio ogni 0,8 s, solo con i piedi a terra. Il lancio va dove guarda la telecamera: il sasso a 13 m/s con 30° di alzo
(circa 15 m), le monete a 7 m/s con 35° (circa 5 m); abbassando la telecamera il tiro sale. Sui muri rimbalza e ricade. Dove si ferma
fa un rumore di distrazione (sasso 16 m, monete 11 m, panni 14 m, dimezzati da un muro): la guardia arriva a sospettosa, guarda 1,2 s,
va a controllare, si guarda intorno e torna tranquilla; in caccia non ci bada. Alle monete accorrono fino a 6 popolani entro 9 m, si
chinano 7 s in cerchio e tornano al gruppo, che li aspetta; tra loro Lucio resta confuso. I panni stesi sono nel vicolo est della piazza
di prova, con il gancio girato l'angolo; tagliati, cadono in un mucchio alto 1,1 m che chiude il vicolo alle guardie (lo scava nella
NavMesh); Lucio dovrebbe scavalcarlo in corsa libera, ma non è provato. Provato in Play mode con `ProvaGuardie -prova sasso|monete|panni`: il sasso cade a 17 m da Lucio, 10 m oltre la sentinella,
lei va a vedere e torna al posto senza vedere Lucio; le monete radunano i 4 popolani del gruppo davanti alla sentinella, lei va lì e
Lucio, in mezzo a loro, non lo vede (finita la raccolta se ne vanno e lo caccia); il mucchio fa passare il cammino dalla piazza a fuori
del vicolo da 13 a 98 m e la sentinella si ferma davanti. Limiti: i lanci passano attraverso guardie e popolani; i sassi non si
raccolgono; le monete in acqua richiamano lo stesso; non c'è ancora un segno di mira né un conteggio a schermo (HUD nel 5.1); come il
resto della furtività, le distrazioni sono solo nella piazza di prova.

### 3.4 Fuga e notorietà (fatto)
```
Aggiungi la notorietà: cresce se il protagonista viene visto fare cose illegali, sale il numero di
guardie che lo cercano. Si abbassa strappando bandi dai muri o pagando un cantastorie.
Una fuga riuscita (fuori vista per N secondi) chiude la caccia. Valori in configurazione,
logica testata.
```

Nota dopo l'esecuzione: la notorietà va da 0 a 100 punti, con livelli a 25, 50 e 80 (sconosciuto, notato, ricercato, famigerato).
Alzano i punti, solo se una guardia lo vede almeno al 25% (nascondigli compresi): la caccia che comincia (15), un sasso lanciato (8;
le monete no), la corda dei panni tagliata (12) e un bando strappato davanti a una guardia (6); aggressione (25) e uccisione (40) sono
pronte per il 4.1. Il livello dice quante guardie lo cercano: quella che l'ha scoperto più 0, 1, 2 o 3 rinforzi, le libere più vicine
entro 60 m; finché una guardia in caccia lo vede, le altre sanno dov'è. La caccia si chiude dopo 10 s senza che una guardia in caccia lo
veda, e tutte tornano in ronda. Un bando strappato senza testimoni toglie 15 punti; sui muri ce n'è uno per ogni strappo che serve per
tornare a zero, e uno appena strappato non ricompare subito. Il cantastorie, pagato 12 soldi (Lucio ne ha 30), toglie 50 punti e canta
6 s, gesticolando; chi non è noto non paga. E ora serve a tutto: taglia la corda, strappa il bando o paga il cantastorie, il più vicino.
Nella piazza di prova ci sono sei bandi (due dietro le case sud, due sulle facciate della piazza, uno dietro le case ovest e uno dietro
quelle nord) e il cantastorie con la panca e il cartellone fuori dalle case sud. Provato in Play mode con `ProvaGuardie -prova
fuga|bando|cantastorie`: a 60 punti la sentinella lo caccia a 5 s (75 punti) e chiama le guardie del mercato e della loggia; Lucio entra
nel pozzo di luce, a 9,5 s cercano, a 17 s la fuga riesce e tornano in ronda; i due bandi dietro le case sud portano da 30 a 15 e a 0;
il cantastorie da 60 a 10 e, finito il canto, a 0 (soldi da 30 a 6), mentre canta non prende soldi. Limiti: la notorietà non si salva
ancora e non si vede (HUD nel 5.1); nessuno strappa un bando davanti a una guardia nelle prove (solo test EditMode); i popolani non fanno
da testimoni; come il resto della furtività, tutto sta nella piazza di prova.

---

## Fase 4: combattimento

### 4.1 Combattimento ravvicinato (fatto)
```
Combattimento con pugnale e spada corta: attacco, parata con finestra di tempo, schivata,
contrattacco dopo una parata riuscita. Le guardie attaccano una alla volta con un gestore
dei turni. Danni, finestre e cooldown in configurazione e testati.
```

Nota dopo l'esecuzione: F (o clic sinistro) attacca, R (o clic destro) para, Alt sinistro schiva, X passa dal pugnale alla spada corta.
Pugnale: 18 di danno, 1,7 m, carica 0,15 s, un attacco ogni 0,45 s, parata utile 0,2 s, contrattacco ×3,5 (63: abbatte una guardia
sana, che ha 60). Spada: 28, 2,1 m, carica 0,3 s, ogni 0,7 s, parata 0,3 s, contrattacco ×2 (56). Dopo una parata riuscita il
contrattacco vale per 1 s; finita la finestra senza colpi Lucio resta scoperto 0,35 s e non ripara prima di 0,6 s. La schivata dura
0,35 s, sposta di 3 m (senza direzione, lontano da chi attacca), è invulnerabile per 0,3 s e si ripete ogni 0,8 s; colpito, Lucio
barcolla 0,45 s. Le guardie (spada, 20 di danno, carica 0,6 s ben visibile col braccio alzato, recupero 0,6 s) combattono in caccia
entro 6 m: una sola ha il turno, si avvicina e carica, le altre aspettano a 3,5 m; finito l'attacco il turno passa dopo 0,8 s a chi
l'ha avuto meno di recente. In attesa bloccano i colpi semplici davanti a loro; caricando non si fermano; parate restano sbilanciate
1,2 s. Lucio con 100 di salute regge 5 colpi, poi torna alla partenza. Aggressione e uccisione alzano la notorietà se un'altra guardia
vede; chi combatte non si nasconde nella folla. Provato in Play mode con `ProvaGuardie -prova duello|parata|spada|schivata|turni|
sconfitta`: con le parate e il contrattacco del pugnale Lucio abbatte le quattro guardie in 13,5 s senza essere toccato (con la spada
servono due parate per guardia, 18 s); schivando non viene mai colpito; in turni para 26 attacchi in 40 s di sentinella, mercato e
perimetro e mai due attaccano insieme; senza difendersi in 25 s prende 11 colpi e cade due volte; a colpi semplici 12 sono bloccati e
10 vanno a segno. Le prove hanno trovato due difetti che i test EditMode non vedevano: il turno non passava mai (la guardia ricominciava
a caricare nel fotogramma in cui finiva) e Lucio colpiva a vuoto una guardia arrivata di lato. Limiti: niente animazioni vere (figure di
primitive che alzano il braccio e cadono sulla schiena), salute e armi non si vedono a schermo (HUD nel 5.1), le guardie non parano
né schivano, i popolani non reagiscono al combattimento, i corpi restano a terra senza che nessuno li trovi (attacchi silenziosi nel
4.2), dopo una sconfitta Lucio torna alla partenza della scena; tutto sta ancora nella piazza di prova.

### 4.2 Attacchi silenziosi (fatto)
```
Attacco furtivo da dietro, dall'alto (saltando giù da un tetto) e da un nascondiglio, con
animazione dedicata e nessun allarme se nessuno vede. La regola "chi ha visto?" usa il campo
visivo delle guardie ed è testata.
```

Nota dopo l'esecuzione: F (o clic sinistro) prova prima l'attacco silenzioso e, se non c'è nessuno da cogliere, fa il colpo normale. Le
portate sono da centro a centro in pianta: da dietro 1,6 m con Lucio nell'arco di 140° dietro le spalle, da un nascondiglio 4,5 m da
qualunque lato (dal retro di un banco alla ronda davanti sono 3,9 m: con i 2,2 m di prima non si arrivava mai), dall'alto 3 m con un
dislivello fra 1,5 e 10 m, e la vittima deve essere ignara (non in caccia, non a terra). L'animazione dura 1,1 s e la vittima cade a
0,45 s (dall'alto prima 0,4 s di piombata, poi la stessa animazione); Lucio si mette a 0,7 m dietro la vittima, che cade con qualunque
salute. Piombando la caduta è interrotta: da 9 m non si prende danno. Testimone è chi vede Lucio o la vittima che cade almeno al 25%
(durante l'attacco Lucio non è mai nascosto); con almeno un testimone scatta il reato di uccisione (40 punti) e le testimoni lo
richiamano. Chi vede il corpo di una compagna a terra (25%, guardando a 0,3 m dal suolo) la va a cercare e conta i corpi trovati.
Provato in Play mode con `ProvaGuardie -prova furtivo-dietro|furtivo-alto|furtivo-nascondiglio|furtivo-visto`: da dietro la sentinella
cade a 2,25 s senza testimoni e con 0 di notorietà, ma a 5,50 s la mercato trova il corpo a 19 m e a 5,75 è in caccia per
l'avvistamento (15 punti); dal tetto delle case est la sequenza dall'alto parte a 1 s e la vittima cade a 2 s con salute piena (9 m di
caduta interrotti), poi la mercato lo vede e lo uccide una volta; dal banco, con F a 7,2 s e la mercato a 4,1 m, la sequenza
`DaNascondiglio` parte a 7,25 e il colpo arriva a 7,75 senza testimoni e con notorietà 0, ma Lucio finisce a (10,9, 0, -9,5), 3,9 m
fuori dal banco nella strada, e a 8,50 la sentinella lo inquadra e lo caccia; rifacendola con F a 8,15 il colpo a 8,75 ha la sentinella
ancora tranquilla (vedeva 0,17) che passa in caccia dopo il colpo: un testimone e notorietà 55, cioè i 40 dell'uccisione più i 15
dell'avvistamento nello stesso fotogramma. Limiti: niente animazioni vere (figure di primitive che si chinano e cadono prone), il balzo
dal banco attraversa il piano del banco invece di scavalcarlo, i popolani non fanno da testimoni né trovano corpi, i corpi restano a
terra per sempre (nessuno li sposta e Lucio non li nasconde), l'avvistamento si somma all'uccisione quando il testimone vede anche
Lucio, e tutto sta ancora nella piazza di prova.

### 4.3 Attrezzi (fatto)
```
Ruota degli attrezzi: coltelli da lancio, bombe di fumo (fanno perdere la vista alle
guardie nel raggio), corda con rampino per salire in fretta. Munizioni limitate, si
ricaricano dai mercanti.
```

Nota dopo l'esecuzione: V usa l'attrezzo scelto, 1/2/3 e la rotella lo cambiano (i coltelli partono anche in aria, la bomba solo con i
piedi a terra, il rampino solo se c'è un appiglio davanti). Si parte con 4 coltelli, 2 bombe e 3 rampini e la scorta non si rigenera.
Coltello: velocità dall'imbardata e dal beccheggio della telecamera, 30 di danno, 20 m di portata; il primo busto toccato lo prende,
un muro lo ferma e lo lascia conficcato 10 s. Fumo: la bomba parte con l'alzo di 40° più il beccheggio (più guardi in basso, più il
tiro sale), la nube dura 8 s e acceca chi ha gli occhi dentro o la guarda attraverso; usciti resta un residuo di 3 s, e la guardia
accecata non para, non attacca e non accetta i richiami delle compagne, quindi passa in Ricerca dopo 2,5 s senza vista. Rampino:
appiglio entro 15 m e 35° dalla mira, salita a 6 m/s lungo la corda (a mano si sale a 2,5 m/s). Mercante: E davanti a lui ricarica
fino ai massimi per quanto si può pagare (coltello 5, fumo 14, rampino 9). Prove in Play mode con `ProvaGuardie -prova
attrezzo-coltello|fumo|rampino|rampino-vuoto|mercante|mercante-povero` (righe ogni 0,25 s con scelta, scorta, soldi, guardie
accecate, arrampicata e ultimo coltello): il coltello lanciato a 6 m ferisce la guardia (60→30) e porta i coltelli 4→3, il secondo
lancio si conficca in un muro a 7,5 m senza colpire nessuno (3→2); la bomba acceca la sentinella da 2,25 s a 12,0 s con visibilità 0 e
la manda in Ricerca a 5,0 s, l'accecamento finisce a 13,0 s (8 di nube più 3 di residuo) e a 16,0 s torna a vederlo (0,98); il rampino
aggancia il bordo del tetto nord e arriva in 1,75 s a 7,45 m (a mano sarebbero circa 3 s), poi si sale in cima a 9,03 m, con la scorta
di rampini 3→2; mirando al cielo vuoto non aggancia e la scorta resta 3; dal mercante con due coltelli usati la scorta torna 8/2/3 e i
soldi scendono da 30 a 0 (costo 85, 6 coltelli aggiunti per 30), con soldi a zero non aggiunge niente. La prova ha trovato un difetto
che i test EditMode non vedevano: il coltello passava a mezzo metro dal centro del busto e mancava la guardia, perché contava solo il
raggio del coltello; ora al raggio si somma quello del corpo. Limiti: niente ruota visibile né HUD (nel 5.1), la scelta si fa solo a
tasti; il fumo è una sfera statica che non si gonfia e non si dissolve; la corda è dritta, senza fisica né oscillazione; i coltelli
conficcati spariscono dopo 10 s e non si raccolgono; il mercante sta solo nella piazza di prova (Bologna 1506 ha gli attrezzi ma non
un mercante) e soldi e scorte non si salvano; le guardie accecate non tossiscono, non si coprono gli occhi e non reagiscono in modo
visibile (solo visibilità 0 e niente combattimento), la barra del sospetto resta piena; il rampino prende solo gli `Appiglio`, non
grondaie o cornicioni qualunque; colpire una guardia non distingue le parti del corpo e fa sempre 30 di danno.

---

## Fase 5: interfaccia e missioni

### 5.1 HUD (fatto)
```
HUD con UIDocument (UXML/USS): salute, notorietà, attrezzo scelto, bussola con i punti
d'interesse, indicatori di sospetto delle guardie fuori schermo. Stile da stampa del
Cinquecento: carta, inchiostro, capilettera.
```

Nota dopo l'esecuzione: l'HUD c'è in tutte e tre le scene (Palestra, piazza delle guardie, Bologna 1506) e lo crea `CostruttoreHud`:
PanelSettings e tema in `Generati/Interfaccia` (`TemaHud.tss` importa il tema runtime di default), `HudLucio` sull'oggetto con
`UIDocument`. In alto al centro la bussola (120°, N/E/S/O e tacche NE ecc., segni dei punti su due file con nomi corti); in basso a
sinistra la salute a barra d'inchiostro e la notorietà (stelle del livello, soldi); in basso a destra l'attrezzo scelto con la scorta e
la ruota con la voce evidenziata; un livello a tutto schermo che non prende il mouse porta i triangoli delle guardie fuori schermo.
Stile da stampa: carta #e8dcc0, inchiostro #2b2118, rubrica #8b1e1e, capilettera di due righe, Noto Serif Regolare/Bold/Corsivo in
`Dati/Font` (SIL OFL 1.1, `LEGGIMI.txt`). Logica pura in `Runtime/Interfaccia` (`ConfigHud`, `CalcoloBussola` con `SullaStriscia`,
`IndicatoreFuoriSchermo`, `TestoHud`, 23 test EditMode); `HudLucio` legge salute, notorietà, attrezzi, `MappaCitta.Punti` e i
`SegnaleBussola` (il mercante della piazza) e riusa i segni senza allocare per fotogramma. Prove, coi valori letti DAL PANNELLO:
`hud-base` barra 222 px piena, stelle vuote (livello 0), 30 soldi, Coltelli 4/8 → Fumo 2/4 → Rampino 3/6 → dopo un coltello Coltelli
3/8; `hud-bussola` con imbardata 0 → −45° → −90° N 50,0 → 87,5 → fuori e Mercante 15,7 → 53,2 → 90,7; `hud-sospetto` in caccia
indicatori sul bordo colore #8C1F1F, in ricerca #B5661C, spariti a 21 s, barra da 222 a 144 px dopo 35 di danno; `hud-bologna` tre
segni su due file (Palazzo comunale, Torre dell'Aren…, Palazzo del Pod…). Le prove hanno trovato quattro difetti: l'USS non era
agganciato all'UXML (pannello senza stile e barra larga quanto lo schermo), i punti fuori dall'ampiezza si disegnavano lo stesso,
`-unity-font` è ignorato in 6000.3 (serve `-unity-font-definition` con il .ttf) e a Bologna i nomi si accavallavano (ora 6 punti, 16
caratteri e separazione 0,17 per fila). Limiti: niente scala né posizione dell'HUD configurabili; i punti non si filtrano per scoperta
dalle torri e non mostrano la distanza; i nomi si troncano a 16 caratteri e i gruppi fitti perdono segni; i punti fuori dai ±60° non
hanno un segno di direzione; notorietà e attrezzi compaiono solo dove ci sono i componenti (in Bologna la riga della notorietà è
nascosta); il mercante è segnato solo nella piazza; l'HUD non ha menu, pausa o sottotitoli e i testi non sono localizzati.

### 5.2 Mappa e menu (fatto)
```
Mappa della città disegnata come una pianta antica, nello stile della veduta vaticana del 1575, con nebbia sulle zone non scoperte
dalle torri. Menu principale, pausa e opzioni (sensibilità, volume, sottotitoli,
dimensione dei testi). Salvataggio su file JSON con versione, validato al caricamento.
```

Nota dopo l'esecuzione: la mappa è la pianta antica di `CostruttoreMappa` (PNG in `Generati/Mappa`, stile della veduta vaticana: carta,
ocra e coppi, rubrica, rosa dei venti a stella) e la nebbia si ricostruisce dalle torri osservate; `MappaLucio` la apre con M nella
sola Bologna 1506, `DisposizioneSegni` mette i nomi dei punti scoperti (ognuno largo quanto il suo testo, chi non entra in una fila
scende sull'altra, chi non entra da nessuna parte si salta, `CentroInTela` non lo fa uscire dalla cornice). `Scene/MenuPrincipale.unity`
è la prima nella build: pianta velata, titolo col capolettera, Continua (`AggiornaContinua`, `StatoMenu`) attivo solo con un salvataggio
che si legge, Nuova partita che sopra un salvataggio chiede conferma e lo mette da parte. Pausa, opzioni e mappa stanno in ogni scena di
gioco (`SchermateGioco` con Esc, `GestoreOpzioni`, `PannelloOpzioni`, `Sottotitoli` in `HudLucio`); albero e stile in
`Dati/Interfaccia/{Menu,Pausa,Opzioni}.uxml/.uss`. Salvataggio JSON v2 in `Runtime/Salvataggio` (`FileSalvataggio` con migrazione del v1,
`.rotto` per i file illeggibili, `.vecchio` per la partita messa da parte, `FileOpzioni` v1, `PercorsiDati` per spostare la cartella dei
dati: le prove usano `-cartella-dati /tmp/claude-1000/prova-dati` e non toccano il salvataggio vero). Prove in Play, coi valori letti dal
gioco e dal pannello (foto in /tmp/claude-1000): `menu` Continua False → True con un salvataggio valido → False con il file rotto
diventato `.rotto`; `pausa` timeScale 0,00 con l'HUD nascosto e 1,00 dopo, schermata Gioco; `opzioni` scala 1,00 → 1,60 (la barra salute
resta 222,0 px logici, 221,3 a scala 1,60: la scala ingrandisce il disegno, si vede in `hud-prima`/`hud-dopo`), volume 0,30,
sensibilità 1,00 → 1,20° e 2,00 → 2,40° per gli stessi 10 px di mouse, Esc da Opzioni torna alla Pausa, `opzioni.json` riletto con
2,00/0,30/1,60 e sottotitoli accesi; `mappa` nebbia 100,0% → 69,0% dopo il Campanile dei Servi (41 punti nuovi), M chiude e riporta
timeScale 1,00; `salvataggio` 321 soldi e 2 coltelli ritrovati dopo la ricarica della scena, v1 vecchio migrato a versione 2; `sottotitoli`
etichetta Flex col testo, spenta dopo i secondi e mai con l'opzione chiusa. `hud-base` e `hud-bologna` rifatte col pannello clonato: barra
222,0 px, scorta che scende 4/8 → 3/8, bussola N 50,0 con i tre punti di Bologna. Le prove hanno trovato sette difetti: il velo del menu
era opaco (alpha 150 → 0,62), gli slider delle opzioni restavano grigi del tema di default, i nomi della mappa si accavallavano e
uscivano dalla tela, i riferimenti dell'HUD restavano stantii dopo il cambio di `PanelSettings.targetTexture`, in Bologna mancava
`NotorietaLucio` (soldi e notorietà non entravano nel salvataggio), la sensibilità non si misura col tempo fermo (si prova in gioco) e la
foto del menu era indietro di un fotogramma (difetto della prova: ora si scatta un passo dopo il cambio di stato). Limiti: il volume non
si sente finché il gioco non ha sorgenti audio (`AudioListener.volume` 0,30 ma nessun suono), i sottotitoli non hanno ancora dialoghi da
mostrare, la mappa esiste solo in Bologna 1506 e la nebbia si apre solo dalle torri osservate; il salvataggio non ricorda dove sta Lucio
né la data del calendario; in batchmode `Cursor.lockState` resta None, quindi il cursore libero in pausa non si verifica; il menu non ha
lingua, audio né voci per le missioni.

### 5.3 Sistema di missioni (fatto)
```
Sistema di missioni data-driven: ogni missione è uno ScriptableObject con obiettivi in
sequenza (raggiungi, ascolta, segui senza farti vedere, elimina, ruba, fuggi) e condizioni
di fallimento. Logica dei passaggi tra obiettivi pura e testata. Crea la prima missione
del design come esempio.
```

Nota dopo l'esecuzione: la logica sta in `Runtime/Missioni` (`Missione` e `ObiettivoMissione` in ScriptableObject, con tipo,
bersaglio per id, raggio, durata e fallimenti; `AvanzamentoMissione` puro, un obiettivo alla volta; `GestoreMissione` in scena che
legge il mondo, manda i testi all'HUD, salva id e indice nel `salvataggio.json` v3 e con `Riprova`/`Riprendi` torna all'obiettivo;
`LuogoMissione` per i bersagli fermi; `PersonaggioMissione` per ser Anselmo, che aspetta ai bandi finché l'obiettivo attivo non è il
Segui, anche dopo un Riprova o una ripresa, come dice `RegolePercorso`; `LetturaMissione` con la soglia `VisibilitaVisto` 0,25).
`PianoMissioneBologna` mette i bandi davanti al Podestà e il nascondiglio dietro il cartello, l'arrivo davanti a una casa dall'altra
parte, i tetti dei tintori con Nerina, la partenza sul colmo di una casa e il cammino di ser Anselmo lungo il lato ovest della piazza;
le quattro ronde si cercano nel punto della piazza più lontano da bandi e cammino, a almeno `DistanzaVista` + 2 m, e il builder
rifiuta la scena se scendono sotto. `CostruttoreMissioni` scrive l'asset `Generati/Missioni/IlBando.asset`, `MissioneBologna` monta
bandi, ser Anselmo, Nerina, quattro guardie, `GestoreCaccia`, `GestoreMissione` e la NavMesh della piazza (`Generati/NavMesh`,
120×120 m), e `ControlloreLucio.PortaA` spegne il CharacterController per il teletrasporto e interrompe la misura della caduta (chi
sposta Lucio con il corpo acceso lo vedeva tornare al via, e il salto dal tetto contava come caduta). Prove in Play, con l'Editor
lanciato direttamente: `ProvaMissione -prova missione-bando|missione-avvistato|missione-perso|missione-fuga|missione-salvataggio`
(l'ultima vuole `-cartella-dati`; le altre usano `/tmp/ombre-prove-missioni/<prova>`), che scrivono una riga ogni 0,25 s in `-uscita`
e la foto dell'HUD con la riga della missione in /tmp/claude-1000. `missione-bando`: Ascolta finita a 8,52 s, Segui fino a 61,87,
Riuscita a 61,90 s; `missione-avvistato`: Avvistato a 19,02 s con "Missione fallita: Lucio è stato visto", Riprova all'indice 2
(Segui, InCorso); `missione-perso`: BersaglioPerso restando ai bandi; `missione-fuga`: 4 guardie InCaccia alla ripresa, caccia
comune in corso a 0,10 s, completata sui tetti; `missione-salvataggio`: `il-bando` indice 2 nel file, e dopo il rientro in Play
riparte dall'indice 2 col Segui. Le prove hanno trovato quattro difetti: ser Anselmo camminava durante l'Ascolta (ora aspetta),
le guardie vedevano Lucio ai bandi (visto 0,46, Allarme: ora ronde a 38,6 m da bandi e cammino e nascondiglio dietro il cartello),
`PortaA` che non spostava il CharacterController e contava la caduta, e il riquadro della missione dell'HUD (intestazione
"MIl bando", messaggi fuori dal riquadro: ora intestazione "Missione", titolo su una riga sotto e testi a capo dentro). Limiti: con
le ronde lontane dal cammino, durante il Segui può vedere Lucio solo ser Anselmo (la prova dell'Avvistato usa lui); la NavMesh copre
solo i 120×120 m della piazza e le guardie non inseguono oltre; in Bologna le guardie non combattono (manca `CombattimentoLucio`),
in caccia inseguono e basta; il Fuggi fino ai tetti dei tintori è una traversata di circa 590 m e la prova teletrasporta Lucio; la
missione non si sceglie dal menu e parte da sola in Bologna 1506; la pianta (M) non segna i luoghi della missione; il salvataggio
ricorda id e indice ma non dove sta Lucio né lo stato dei personaggi; il riquadro della missione ha larghezza fissa (330 px) e i
testi vanno a capo lì; niente folla, dialoghi (5.4) né missioni 2-7 (5.5).

### 5.4 Dialoghi (fatto)
```
Dialoghi a scelte semplici da file JSON, con sottotitoli e nomi dei personaggi. Scrivi i
testi della prima missione in italiano, con qualche parola in bolognese per i popolani.
```

Fatto: dialoghi da `Dati/Dialoghi/*.json` validati all'avvio, con nome del personaggio in un cartiglio sopra la battuta e fino a tre
scelte numerate (tasti 1/2/3, E salta). Nella missione 1 l'Ascolta ai bandi è il dialogo `bando` (il banditore legge la bolla di
Giulio II con la taglia, ser Anselmo prende i nomi, due popolani commentano con "dai mò" e "burdèl") e finisce con lui; dopo
"Raggiungi Nerina" c'è "Parla con Nerina" (E), con due scelte di Lucio (vendetta, nascondiglio o bando; poi che cosa vuole per Bologna)
che cambiano la risposta e riconvergono. Con i sottotitoli spenti il bando scorre senza mostrarsi, le scelte si vedono sempre. Fuori:
un dialogo a metà non si salva (riparte dall'obiettivo); le scelte non cambiano la missione e Nerina non ne tiene ancora il conto;
niente voci; scelte solo da tastiera, niente clic; ser Anselmo e i popolani non hanno battute fuori dal bando.

### 5.5 Le altre missioni (fatto per le missioni 2 e 3)
```
Leggi Docs/design.md e Docs/storia-1506.md e costruisci le missioni 2-7 e l'epilogo con il sistema esistente. Una per
prompt se diventa lungo. Per ognuna: quartiere e luoghi di Bologna nell'anno della missione, data e ora, obiettivi, dialoghi,
una via furtiva e una via rumorosa.
```

Fatto (5.5, missione 2): "La notte della fuga", 1 novembre 1506 alle 23, al Palazzo Bentivoglio, con sette obiettivi (cortile,
congedo da Ermes, furto del registro in 90 s, lettura, fuga al Canale delle Moline, tuffo e nuoto, dialogo con Nerina). La fuga non
fa scattare l'allarme da sola (`InseguimentoAlFuggi = false`), gli uomini dell'Ordine compaiono col furto, il registro si prende
con E (`InterazioneFurto`) e il tuffo porta davvero in acqua. `AvvioMissione` sceglie la missione da `-missione`, menu o salvataggio,
accende il suo allestimento e a missione riuscita salva e ricarica la successiva. Prove: `fuga-furtiva`, `fuga-tempo`,
`fuga-rumorosa`, `fuga-tuffo`, `passaggio`, `fuga-foto` (le prove `fuga-*` vogliono `-missione la-notte-della-fuga`; tutte vogliono
`-cartella-dati <cartella temporanea>` e `-uscita <file>`, `fuga-foto` anche `-foto /tmp/claude-1000/foto-fuga`).

Fatto (5.5, missione 3): "L'ingresso del papa", 11 novembre 1506 di mattina, a Porta Maggiore e lungo Strada Maggiore, con sei
obiettivi (folla, accoglienza, pedinamento di Sassoferri, eliminazione dello stesso, fuga nel vicolo, Nerina). Il corteo del papa con
otto figure parte alla fine del dialogo dell'accoglienza, Sassoferri aspetta alla porta e poi cammina; Segui ed Elimina falliscono con
`CorteoDisturbato` se una guardia insegue entro 25 m dal papa. La via è piena di popolani fermi (375 figure in una mesh sola, senza
collider) e le ombre dei portici sono un nascondiglio ogni dodici metri. Prove: `papa-furtiva`, `papa-corteo`, `papa-rumorosa`,
`papa-perso`, `papa-foto` (le prove `papa-*` vogliono `-missione l-ingresso-del-papa`; tutte vogliono `-cartella-dati <cartella
temporanea>` e `-uscita <file>`, `papa-foto` anche `-foto /tmp/claude-1000/foto-papa`).
Fuori: missioni 4-7 ed epilogo, il conto di Nerina, la scelta delle missioni dal menu (si parte da `-missione` o dopo la
precedente), le vasche dei tintori sono un tratto d'acqua del canale oltre la tintoria e la NavMesh della fuga copre solo il cortile;
per la missione 3 il luogo della folla alla porta sta 5 m fuori dalla strada (funziona col raggio di 10 m), la foto della porta non
inquadra l'arco, la folla è ferma e pesa circa 27 MB di mesh, le distanze dal papa contano tutti i cercatori e il Segui dura circa
5 minuti.

Le missioni 4-7 e l'epilogo continuano nei prompt 5.7-5.11, dopo la prova nel browser del 5.6.

### 5.6 Prima build Web di prova
```
Leggi Docs/contest-2027.md. Il contest vuole il gioco giocabile nel browser e finora c'è solo la build Linux.
Restiamo su Unity 6000.3.29f1 (il regolamento non impone la versione). Se manca il modulo Web per questo Editor,
dammi un unico script per installarlo da Unity Hub e fermati finché non c'è.
Poi:
- script di build in Editor/Build (menu "Ombre/Build/Web" e metodo per il batchmode) con tutte le scene della
  build, compressione Gzip con Decompression Fallback (itch.io non manda gli header di compressione) e uscita
  in Build/Web, più uno ZIP con index.html alla radice, pronto per itch.io;
- nel browser il pulsante Esci del menu principale sparisce (Application.Quit non fa nulla);
- Esc nel browser toglie il blocco del puntatore: la pausa si apre anche quando lo toglie il browser e un clic
  sul gioco lo riprende;
- salvataggio.json e opzioni.json devono restare dopo aver ricaricato la pagina (persistentDataPath sta in
  IndexedDB); se non restano, sincronizza con una piccola .jslib o passa a un altro archivio, con test;
- servi la build in locale e misurala nel browser: tempo di caricamento, dimensione dello ZIP, memoria, fps in
  Piazza Maggiore, nella fuga dal palazzo e lungo Strada Maggiore con la folla, errori in console.
Scrivi i numeri e i problemi in Docs/contest-2027.md (sezione "Build Web") con un tetto per le prossime missioni
(fps minimi, memoria, MB dello ZIP). Se qualcosa non regge, proponi le correzioni prima di andare avanti.
```

Fatto il 1° dicembre 2026: numeri, adattamenti al browser, tetti delle prossime missioni e problemi aperti in `Docs/contest-2027.md`
(sezione "Build Web").

### 5.7 Missione 4: Il lume dell'Asinelli (fatto)
```
Leggi Docs/design.md, Docs/storia-1506.md e i tetti Web in Docs/contest-2027.md. Costruisci la missione 4 col
sistema esistente: inverno 1506-1507, notte, Due Torri. Mastro Gherardo manda segnali con le lanterne dalla cima
dell'Asinelli; Lucio scala la torre (appigli sulla torre vera, cupoletta rifatta dopo il 1505, Garisenda mozzata e
pendente) ed elimina il segnalatore. È la lezione degli attrezzi: Nerina li insegna (coltelli, fumo, rampino) con
dialoghi e suggerimenti dei tasti alla prima volta. Via furtiva (rampino e tetti, spegnere le lanterne di ronda)
e via rumorosa (salita dalla scala interna tra le guardie). Nel cortile dietro San Petronio Michelangelo lavora
alla statua del papa: si vede e si ascolta, non si tocca. Prove `-prova asinelli-*` come per le missioni 2 e 3,
foto comprese, e verifica che la missione giri nella build Web.
```

Fatto il 2 dicembre 2026: prove `asinelli-furtiva`, `asinelli-rumorosa`, `asinelli-perso` e `asinelli-foto` (sei foto in
`/tmp/claude-1000/foto-asinelli`), tutte verdi; la missione gira nella build Web al tetto dei fotogrammi. Fuori: la salita è
la via rumorosa a tratti con E (la torre è un blocco pieno, niente scala percorribile), i pianerottoli stanno fuori dalla torre, le
prove usano teletrasporti tra punti raggiunti dalla meccanica e la rumorosa richiama le guardie per l'allarme, `asinelli-perso`
fallisce per `LucioSconfitto` (l'avvistamento non fa più fallire la salita), la Garisenda è poco leggibile nella foto dall'alto, la
statua di Michelangelo è abbozzata con blocchi e non c'è neve.

### 5.8 Missione 5: Il Guasto
```
Come il 5.7, con le altezze di Docs/altezze-1506.md (vale anche per i prompt che seguono), missione 5: maggio 1507, Strada San Donato. Il ritorno dei fratelli fallisce fuori dalle mura e Lucio
non può cambiarlo. Ercole Marescotti guida la folla contro il palazzo Bentivoglio; uomini pagati dal capitano
Ferracane cercano ciò che resta. Lucio salva tre cose a scelta tra cappella, serva e carte (obiettivi facoltativi
che contano per il conto di Nerina) mentre il palazzo crolla a tratti, poi fugge sui tetti con la notorietà al
massimo. Ferracane si salva. Riusa la scena del palazzo della missione 2 trasformata (crolli a tempo, fuoco e fumo
leggeri per il Web), estendi la NavMesh della fuga oltre il cortile. Prove `-prova guasto-*`.
```

Fatto l'8 dicembre 2026: `MissioniDelGioco.IlGuasto` (5 maggio 1507, sera, ore 18) con sei obiettivi (folla, arringa di
Marescotti, cortile, salvataggio a tempo, Fuggi con notorietà al massimo, Nerina) e tre facoltativi (cappella, serva, carte) che
finiscono nel salvataggio v4; `PianoMissioneGuasto` sistema tutto sulla pianta vera del palazzo,
`CrolliPalazzo`/`CrolliPalazzoScena` fanno crollare facciata, cortile, cappella e uscita a 35/80/115/150 s, `MissioneGuasto`
(+ `.Aspetto`) monta 224 figure, fuochi e fumo leggeri, il reliquiario dorato, la salita sui pioli e la NavMesh
`Bologna1506_Guasto`. Prove `guasto-tutto` (3/3, salvataggio), `guasto-nessuno` (0), `guasto-crollo` (`LucioSconfitto`),
`guasto-tempo` (`TempoScaduto`), `passaggio-guasto` e `guasto-foto` (sette foto in `/tmp/claude-1000/foto-guasto`): tutte
verdi. Il cielo nero delle foto era la data: `CalendarioCitta` restava al 20 ottobre 1506 e ora `Missione.Giorno` lo imposta
`AvvioMissione` (la prova foto ferma l'orologio alle 18). Build Web rifatta: ZIP 91,3 MB, sotto il tetto di 100 MB; nel browser heap 590,8 MB come la missione 4,
nessun errore nuovo, fps da misurare con l'utente presente. Fuori: il conto di Nerina (5.11), i facoltativi contano ma non cambiano il dialogo, il palazzo non si
gira dentro (cappella, serva e carte stanno nel cortile), Ferracane si salva senza un incontro, fuoco e fumo sono leggeri per
il Web, la folla è ferma e i tetti hanno un solo inseguitore sul cammino.

### 5.9 Missione 6: Il banco di Torrani
```
Come il 5.7, missione 6: 1510, giorno, Mercato di Mezzo e Piazza Maggiore, con la statua di Giulio II sopra la
Porta Magna di San Petronio. Lucio ruba le lettere dal banco di Torrani nella folla del mercato (tende come
nascondigli, distrazioni) e le porta a Bice, cantastorie di Piazza Maggiore, che le canta in piazza: la notorietà
cala come quando si paga un cantastorie. Bersaglio secondario facoltativo: ser Anselmo Guarnaschi, scoperto.
I popolani del mercato si muovono (non solo figure ferme) entro i tetti Web. Prove `-prova torrani-*`.
```

Fatto il 9 dicembre 2026: `MissioniDelGioco.IlBancoDiTorrani` (15 giugno 1510, mattina, ore 10) con sei obiettivi — Bice davanti
a San Petronio (`bice-lettere`), la folla del mercato (8 m), il furto delle lettere dal banco di Torrani, il ritorno da Bice (4 m,
`SenzaInseguitori`), il canto (Ascolta 6 m, `bice-canto`, `CantoDiBice`) e Nerina sul tetto (`nerina-torrani`) — e il facoltativo
Guarnaschi (Elimina, dal secondo al terzo obiettivo, conta in `BersagliAbbattuti`). `PianoMissioneTorrani` mette Bice 6,5 m davanti
alla facciata, il canto 3 m di lato, il banco a metà del Mercato di Mezzo (al massimo 12 m dalla metà), la partenza in piazza ad
almeno 20 m, Guarnaschi due banchi più avanti e Nerina sul colmo della casa più vicina. `MissioneTorrani` monta Bice e il gradino
del canto, il banco con le tende e il nascondiglio dietro il piano, Torrani, Guarnaschi come guardia, 19 popolani mobili in gruppi,
22 figure ferme in 10 mesh, quattro guardie (una al banco, tre di ronda), Nerina e la NavMesh `Bologna1506_Torrani` (116 vertici).
`CantoDiBice` abbassa la notorietà una volta sola per obiettivo, anche dopo un Riprova o una ripresa; `SenzaInseguitori` aspetta
che nessuna guardia insegua. Prove del passo C tutte verdi: `torrani-furtiva` (Guarnaschi True, notorietà 50 dopo il canto da 100,
salvataggio), `torrani-rumorosa` (visto, avviso, Bice bloccata, nella folla), `torrani-sconfitta` (`LucioSconfitto`),
`torrani-salvataggio` (ripreso all'obiettivo 4, notorietà 10), `passaggio-torrani` (id `il-banco-di-torrani`, ore 10) e
`torrani-foto` (7/7 in `/tmp/claude-1000/foto-torrani`); le prove complete delle missioni 1-4 rifatte dopo le modifiche a
`GestoreMissione` e `ProvaMissione.cs`: `missione-bando`, `fuga-furtiva`, `papa-furtiva`, `asinelli-furtiva`, tutte `ESITO ok`.
Build Web: ZIP 92,3 MB (era 91,3 MB dopo il 5.8), sotto il tetto di 100 MB; heap, console e fps delle sei missioni misurati
con l'utente presente e la finestra visibile (`Strumenti/misura-web.sh ... --finestra`: brave-origin senza finestra non carica
nemmeno una pagina vuota), numeri in `Docs/contest-2027.md`. Limiti noti: personaggi a capsule fino alla fase 7, inquadrature di `01-piazza-bice` e `03-banco-tenda` migliorabili,
Guarnaschi solo facoltativo e senza effetto sul dialogo fino al 5.11, `ProvaMissione.cs` oltre le 800 righe già prima del 5.9.

### 5.10 Missione 7: Il ritorno
```
Come il 5.7, missione 7, in due parti salvate a parte. Parte A, 27 maggio 1511: la folla distrugge la rocca di
Galliera e nel caos Lucio affronta il capitano Ferracane tra le rovine, in combattimento aperto: porta in Bologna
il combattimento delle guardie (oggi in Bologna inseguono e basta) e dai a Ferracane un duello con parate.
Parte B, 30 dicembre 1511: la statua del papa viene tirata giù dalla facciata davanti alla piazza piena e Lucio
chiude i conti con Torrani sui ponteggi di San Petronio, scalabili. Torrani ha già cambiato bandiera. Prove
`-prova ritorno-*`.
```

Fatto il 10 dicembre 2026: la missione 7 in due parti salvate a parte, `MissioniDelGioco.IlRitornoRocca` (`il-ritorno-rocca`,
27 maggio 1511, pomeriggio, ore 15) e `IlRitornoStatua` (`il-ritorno-statua`, 30 dicembre 1511, ore 13), in
`MissioniDelGioco.Ritorno.cs`. Parte A, cinque obiettivi: la folla ai ruderi della rocca di Galliera (Raggiungi, 10 m),
l'ascolto del capopopolo (`ritorno-rocca`), il duello di Ferracane (Elimina), la fuga e Nerina (`nerina-ritorno-rocca`). Il
duello è `RegoleDuello`: Ferracane para ogni colpo semplice fuori dall'apertura e si sbilancia solo quando Lucio gli para un
colpo, restando scoperto `AperturaDuellante` secondi; servono `ContrattacchiPerVincerlo` contrattacchi per abbatterlo. In scena
`DuellanteFerracane` è una `Guardia` dietro l'interfaccia `IDuellante` (che la guardia consulta al posto delle sue regole: colpo,
parata, furtivo rifiutato) e lo provoca quando Lucio gli arriva vicino. Parte B, sei obiettivi: la piazza piena davanti a San
Petronio, la caduta della statua (`caduta-statua`), la salita sui ponteggi, Torrani (Elimina), la fuga e Nerina
(`nerina-ritorno-statua`). `CadutaStatua` oscilla, si stacca dalla facciata, scende ruotando e dà `Impatto` una volta sola;
`StatuaCheCade` la posa in scena con la base sulla facciata e il punto a terra, e la polvere all'impatto. `PonteggiSanPetronio`
calcola pianerottoli a passi non più alti di `PassoPonteggi`, traverse a metà dove il salto non arriverebbe e appigli sul bordo
esterno delle assi, con solo quello in cima dotato di sommità; `MissioneRitornoStatua` li monta con pali, assi e Torrani in cima.
`GestoreCombattimento` ora sta in tutte le missioni (prima solo nella piazza di prova), così in Bologna le guardie in caccia
attaccano davvero; `ObiettivoMissione.DislivelloMassimo` limita il `Raggiungi` anche in quota, perché senza quello l'obiettivo dei
ponteggi si chiudeva già da terra. Prove del passo C tutte verdi: `ritorno-rocca`, `ritorno-furtivo-rifiutato`,
`ritorno-sconfitta`, `ritorno-statua`, `ritorno-salvataggio`, `passaggio-ritorno` e `ritorno-foto` (8/8 in
`/tmp/claude-1000/foto-ritorno`); 1559 test EditMode verdi. Rifatte il 10 dicembre le prove complete delle missioni 1-4 dopo le
modifiche a `GestoreCombattimento`, al `Raggiungi` e a `CombattimentoLucio`: `missione-bando`, `fuga-furtiva`, `papa-furtiva` e
`asinelli-furtiva`, tutte `ESITO ok`. Build Web rifatta dopo aver ridotto le figure ferme di `ConfigRitorno` (48 alla rocca,
60 in piazza: la prima build era 100,4 MB, sopra il tetto): ZIP 97,4 MB (97.436.939 byte), sotto il tetto di 100 MB; dopo la
riduzione `ritorno-rocca` e `ritorno-statua` sono state rifatte, ancora `ESITO ok`. Limiti
noti: personaggi a capsule fino alla fase 7, la statua attraversa i ponteggi mentre cade, la foto `06` chiude l'obiettivo dei
ponteggi appena arrivati in cima, la misura nel browser resta da fare con l'utente presente.

### 5.11 Conto di Nerina ed epilogo
```
Il conto di Nerina: ogni missione ha almeno un momento "solo il bersaglio o anche la gente attorno" (ostaggio,
rogo, folla da non mettere in pericolo, obiettivi facoltativi del Guasto, scelte dei dialoghi). Logica pura
testata, salvata nel salvataggio, detta da Nerina dopo ogni missione. Epilogo, giugno 1512: i Francesi si ritirano,
i Bentivoglio ripartono, il 13 giugno il duca di Urbino riprende la città per la Chiesa. Lucio sceglie se partire
con i fratelli o restare con Nerina e la Compagnia; la scena e le battute cambiano col conto. Titoli di coda con
crediti.md. Prove `-prova epilogo-*` per i due esiti e per un conto alto e uno basso.
```

Fatto l'11 dicembre 2026: il conto di Nerina in `Dati/conto-nerina.json`, una regola per ognuna delle nove tappe (la 7 in due parti,
l'epilogo compreso) con i momenti `scelta`, `facoltativo`, `senza-caccia` e `solo-bersaglio` e i loro pesi (senza-caccia +2 dove
pesa, solo-bersaglio +2 o +1, scelte ±1, facoltativi del Guasto +2/+1/−1), letto e validato tutto prima della partita da
`LettoreConto`. `ContoNerina` valuta i fatti raccolti da `FattiMissione` (nodi raggiunti da `RegistaDialoghi.NodoRaggiunto`,
facoltativi, obiettivi con una guardia in caccia, guardie abbattute non bersaglio; `Riprova`/`Riprendi` tengono solo i fatti degli
obiettivi chiusi), somma le missioni e sceglie la battuta con le soglie di `ConfigConto` (totale alto da 8, basso fino a 0; singolo
momento alto da 2, basso fino a −1). `GestoreMissione` mostra la battuta di Nerina a missione riuscita per `DurataBattutaConto`
secondi e `AvvioMissione` aspetta quei secondi prima di ricaricare; il salvataggio è v5 con `Conto` (missione → momento → valore, la
missione rigiocata lo sostituisce intero) e migrazione dalla v4 (solo i momenti facoltativo si ricavano dai facoltativi già salvati).
Epilogo `l-epilogo` (13 giugno 1512, sera, ore 20): le vasche dei tintori, Nerina con `epilogo-alto` o `epilogo-basso` secondo il
giudizio, la scelta parti/resta nei nodi del dialogo (il bersaglio "destino" va alla porta o sui tetti dei tintori), la Compagnia del
Portico e i cavalli (due o uno) secondo il giudizio, il testo finale da `finali-epilogo.json` e i titoli di coda dai `Docs/crediti.md`
(testo finale da solo e centrato con dissolvenza, poi i crediti che salgono dal basso, poi il menu). Prove tutte `ESITO ok`:
`epilogo-parti`, `epilogo-resta`, `epilogo-conto-alto` (conto 2), `epilogo-conto-basso`
(conto −2), `epilogo-salvataggio`, `epilogo-foto` (6/6 in `/tmp/claude-1000/foto-epilogo`) e le prove complete delle missioni 1-7
(`missione-bando`, `fuga-furtiva`, `papa-furtiva`, `asinelli-furtiva`, `guasto-tutto`, `torrani-furtiva`, `ritorno-rocca`,
`ritorno-statua`); 1649 test EditMode verdi. Build Web: ZIP 97,8 MB (97.787.580 byte, +0,35 MB dal 5.10), sotto il tetto di 100 MB. Limiti noti: personaggi a capsule fino
alla fase 7, cavalli a blocchi, misura nel browser da fare con l'utente presente, `ProvaMissione.cs` oltre le 800 righe (le prove
dell'epilogo stanno in `ProvaMissione.Epilogo*.cs`), la migrazione v4 non ricostruisce i momenti scelta, senza-caccia e solo-bersaglio
delle missioni già giocate, e l'epilogo non ha guardie né NavMesh (è una camminata con due personaggi).

### 5.12 Capitoli, comandi e prima ora di gioco
```
La giuria gioca nel browser e ha poco tempo. Nel menu principale aggiungi "Capitoli": le missioni già sbloccate si
scelgono e partono dall'inizio (da Nuova partita si sbloccano in ordine; un'opzione "sblocca tutto" per la giuria,
spiegata sulla pagina itch.io). Schermata dei comandi in pausa e nel menu, suggerimento dei tasti la prima volta che
serve un'abilità, nessun tasto in conflitto col browser. Gioca la missione 1 da capo come un giocatore nuovo e
correggi tutto ciò che blocca o confonde nei primi 10 minuti. Prove `-prova capitoli|comandi`.
```

Fatto l'11 dicembre 2026: "Capitoli" nel menu (`Runtime/Missioni/Capitoli.cs`: la prima missione c'è sempre, poi quelle fino alla missione
in corso più `MissioniSbloccate`, uno sblocco non toglie mai niente; il capitolo scelto riparte dall'obiettivo zero anche se il salvataggio
ha la stessa missione a metà) e l'interruttore "sblocca tutto" per la giuria in `opzioni.json` (`DatiOpzioni.SbloccaTutto`), senza toccare
il salvataggio. Salvataggio v6 con `MissioniSbloccate` e `SuggerimentiVisti` e migrazione dalla 5 (capitoli fino alla missione in corso,
nessun suggerimento visto; la maschera si fonde in OR e un file v4 senza conto non si riscrive). Schermata dei comandi in menu e pausa
(`PannelloComandi`, due colonne in 1280x720) con i tasti letti dalla mappa vera dell'Input System (`ElencoComandi`), e suggerimenti che
compaiono una volta sola (`SuggerimentiScena` + `RegoleSuggerimenti`): movimento e sguardo dopo 2 s, guardia sospettosa → accovacciata e
nascondersi, tetto o ostacolo → corsa libera e salto, nascondiglio o obiettivo Ascolta/Segui → accovacciata, interagisci, distrazioni,
mappa a 60 s o dopo una torre, attrezzi solo dalla missione 4 o in caccia con la scorta. Bussola e mappa hanno il segno dell'obiettivo
(`CalcoloBussola.CalcolaObiettivo`, `ObiettivoMissione.MostraSullaBussola`); `AvvioMissione` orienta la telecamera verso il primo obiettivo
e sblocca il capitolo al primo fotogramma; Z schiva. Prove `capitoli`, `comandi` e `prima-ora` `ESITO ok` (8/8 foto), 1713 test EditMode verdi, prove complete delle missioni 1-7 ed epilogo, `passaggio` e `missione-salvataggio` ok.
Limiti noti: la facciata del Podestà è piatta finché mancano le texture (fase 9), le foto `04` e `05` della prima-ora coincidono perché la
prova teletrasporta Lucio, la missione 4 chiude da sola i primi due obiettivi (Lucio parte dentro i raggi), misura nel browser da rifare con
l'utente presente.

---

## Fase 6: altezze degli edifici

Oggi la pianta è in scala 0,5 (`ConfigPianta.Scala`) ma le altezze sono in metri veri: le strade sono larghe la metà
mentre case, palazzi e chiese restano alti uguali, e i luoghi in scala "pianta" di `luoghi-1506.tsv` hanno la base
dimezzata e l'altezza piena (San Petronio: base di circa 33x67 m, 45 m di altezza). Le torri e i campanili hanno
l'altezza di oggi, non quella del 1506 (lo dice la nota di `torri-1506.tsv`), e le case hanno 2-4 piani da
`ConfigIsolati` senza fonte. Questa fase va lanciata dopo il 5.7 e prima del 5.8: cambiare le altezze dopo le missioni
5-7 romperebbe percorsi, appigli e prove di sette missioni invece che di quattro.

### 6.1 Accertamento delle altezze (fatto)
```
Leggi Docs/storia-1506.md, i file Dati/*-1506.tsv, ConfigPianta, ConfigIsolati, ConfigCitta e ConfigLuoghi.
Questo prompt accerta e propone: non toccare ancora builder e scene.
Scrivi Dati/altezze-1506.tsv (una riga per luogo, torre, campanile, porta o categoria di edificio, con altezza
nel 1506, altezza di oggi, piani, fonte e certezza: misurata, da fonte storica o stimata con la ragione) e
Docs/altezze-1506.md che lo spiega. Cerca su Internet e metti la fonte accanto a ogni numero:
- luoghi, torri e campanili com'erano nel 1506, non oggi: chi è stato abbassato, mozzato, rialzato o finito
  dopo (San Petronio: quanto era lunga la chiesa nel 1506 e come era coperta la navata prima delle volte del
  Seicento; torri gentilizie abbassate o cadute; Asinelli con la cupoletta; torre dei Bentivoglio; campanili
  e loro celle);
- case: piani e altezze tipiche nel 1506 per zona (centro, strade maggiori, vicino alle mura, lungo i canali),
  altezza dei portici dagli statuti (il minimo di 7 piedi bolognesi del 1288 e ciò che si costruiva davvero),
  altezza di piano terra, piani alti e sottotetti; molte case sono state sopraelevate dopo il Cinquecento,
  quindi l'altezza di oggi è un massimo, non il valore del 1506;
- mura, porte, torresotti, casseri, conventi, chiostri, mulini e tintorie;
- fonti utili: Docs/storia-1506.md, veduta vaticana del 1575 (contando i piani delle case nelle vie note),
  dati aperti sulle altezze di oggi (OpenStreetMap height e building:levels, Comune di Bologna, DBTR della
  Regione Emilia-Romagna) se esistono e la licenza lo permette, studi sull'edilizia medievale bolognese.
Poi il problema della scala: misura nel gioco il rapporto tra altezza delle facciate e larghezza della strada in
<Strada Maggiore, Strada San Donato, il Mercato di Mezzo, un vicolo stretto> e in Piazza Maggiore, confrontalo con
quello vero e proponi in una tabella due o tre soluzioni (per esempio pianta a scala più alta, altezze ridotte
con un minimo umano per piani e portici, scale diverse per strade e isolati), con pro e contro per parkour e
salti tra tetti, vista delle guardie (30° sopra gli occhi), raggio delle torri di osservazione, resa visiva e
peso nel Web. Lucio resta alto 1,8 m e gli appigli restano a misura d'uomo. Fermati e chiedimi quale scegliere.
```

Fatto il 4 dicembre 2026: `Dati/altezze-1506.tsv` (66 righe: 4 misurate, 3 storiche, 59 stimate con la ragione) e
`Docs/altezze-1506.md`, 15 fonti nuove in `Docs/storia-1506.md`, altezze di oggi da OSM (ODbL) in `Docs/crediti.md`. La misura
nella scena (`Editor/Altezze/MisuraScala`, logica in `Runtime/Altezze`) dà rapporti altezza/larghezza circa doppi del vero
(Mercato di Mezzo 3,71 contro 1,83) e Piazza Maggiore esattamente metà. Tre soluzioni con pro e contro in
`Docs/altezze-1506.md` ("Scala nel gioco"); la scelta spetta all'utente e va scritta nel 6.2.

### 6.2 Altezze nel gioco (fatto l'8 dicembre 2026)
```
Leggi Docs/altezze-1506.md. Soluzione scelta per la scala: <soluzione>. Porta le altezze nel gioco:
- i builder leggono piani e altezze da Dati/altezze-1506.tsv (per luogo, torre, campanile, porta, categoria e
  zona) invece che da intervalli senza fonte; validazione del file all'avvio del builder come gli altri .tsv;
- la scala scelta vale in modo coerente per pianta, luoghi e torri: niente più basi in scala con altezze piene;
- logica pura testata, più un test che confronta ogni edificio generato con la sua riga e la sua tolleranza.
Ricostruisci tutte le scene e rifai le prove che dipendono dalle altezze: arrampicata e appigli, corsa sui
tetti e salti tra case, tuffi e danni da caduta, attacco dall'alto, vista delle guardie, raggio delle torri di
osservazione e nebbia della pianta, NavMesh, le prove delle missioni 1-4 (missione-*, fuga-*, papa-*, asinelli-*) e la
misura Web delle quattro missioni. Correggi le posizioni fisse rotte dal cambio (tetti dei tintori, partenze sui colmi,
nascondigli). Foto prima e dopo dalle stesse inquadrature (Piazza Maggiore, Due Torri, Strada Maggiore, vista
dall'Asinelli) in Docs/altezze-1506.md, accanto a un ritaglio della veduta del 1575 se la licenza lo permette.
Aggiorna le note dei prompt già fatti che citano altezze cambiate.
```

Fatto in parte il 5 dicembre 2026, in una sessione senza Unity. Soluzione scelta: pianta a 1,0 e altezze vere. Fatti
lettore e validazione di `Dati/altezze-1506.tsv`, zone e piani delle case, sottotetto con il suo marcapiano, altezze di
luoghi, torri, campanili, mura e porte dalla tabella, confronto di ogni edificio con la sua riga, configurazioni ritarate
per la scala 1,0 e builder collegati (`AltezzeBologna`).

Completato l'8 dicembre 2026 con Unity: 1417 test EditMode passati, scene ricostruite (227 isolati, 8079 case, 397,63 MB
di mesh unite, 9868 altezze nella tolleranza), 18 prove di missione tutte con `ESITO ok`, ZIP Web 82,2 MB (sotto il tetto
di 100 MB) e foto prima/dopo. Restano la misura Web delle quattro missioni (da fare con l'utente presente: headless non
disegna), le prove di parkour, tuffi e torri in `ProvaBologna` e il sottotetto nelle scene di prova; elenco in
`Docs/altezze-1506.md` ("Fatto e da fare").

---

## Fase 7: territorio e beni culturali

L'attinenza al tema "promozione del territorio e dei beni culturali" è un criterio del contest e oggi il gioco la mostra
solo con la città e le missioni. Il taccuino è leggero (testi e interfaccia, niente mesh) e chiude l'alpha di gennaio.

### 7.1 Taccuino dei luoghi
```
Un taccuino dei luoghi, nello stile da stampa dell'HUD, aperto dalla pausa e dalla pianta (M). Ogni luogo di
Docs/design.md ha una scheda che si sblocca quando Lucio ci arriva o lo scopre da una torre: com'era nell'anno della
missione, cosa è successo lì (solo fatti con fonte in Docs/storia-1506.md, citata in fondo alla scheda) e cosa se ne
vede oggi a Bologna, con la differenza tra storico e inventato detta chiaramente. I luoghi scoperti si segnano sulla
pianta e restano nel salvataggio. Testi in Dati/Luoghi/*.json validati come i dialoghi (un test legge tutti i file).
Alla fine di ogni missione, una riga "Oggi puoi vedere ..." sul luogo principale, dopo la battuta del conto di Nerina.
Il taccuino pesa quasi niente nello ZIP: misuralo. Prove `-prova taccuino|taccuino-pianta`, con foto.
```

Fatto l'11 dicembre 2026: tredici schede in `Dati/Luoghi/<id>.json`, una per luogo di `Docs/design.md`, lette e validate da
`LettoreTaccuino` (id uguale al nome del file, nome, riferimenti, `raggioScoperta`, epoche con date leggibili, fatti con la sigla
della fonte che esiste in `Docs/storia-1506.md` via `ControllaFonti`, riga `oggiBreve` entro 140 caratteri, cosa è inventato), con
`DatiTaccuinoTest` che legge tutti i file della cartella e vuole un solo luogo principale per missione. Logica pura in
`Runtime/Taccuino`: `ScoperteTaccuino` (una volta sola, in ordine alfabetico nel salvataggio), `RegoleTaccuino` per la riga "Oggi
puoi vedere ...", `RiferimentiTaccuino` che risolve i nomi nei posti della pianta, `SegniTaccuino` per i rombi sulla mappa e
`TestiTaccuino` per elenco e scheda. In scena `Editor/Taccuino/CostruttoreTaccuino` legge e valida le schede una volta sola,
risolve i riferimenti (i nomi che la pianta non conosce finiscono nel resoconto: devono essere zero) e monta `TaccuinoLucio` su
Lucio, che scopre i luoghi arrivandoci ogni mezzo secondo e dalle torri osservate col loro raggio, mostra "Nel taccuino: ..."
sull'HUD e salva; `PannelloTaccuino` (UXML/USS `Taccuino`) si apre dalla pausa e dalla mappa e Indietro torna da dove si è
arrivati, e `MappaLucio` segna sulla pianta i luoghi scoperti. A missione riuscita, dopo la battuta del conto, `GestoreMissione`
mostra la riga "Oggi puoi vedere ..." del luogo principale e la comprende nell'attesa prima del ricaricamento (`SecondiRiuscita`).
Salvataggio v7 con `LuoghiScoperti` e migrazione dalla 6 senza luoghi. Prove `taccuino` e `taccuino-pianta` `ESITO ok` (pausa,
taccuino, mappa, rombi, salvataggio v7) e la riga controllata in `missione-bando`; 1770 test EditMode verdi, `prima-ora` e le 11
prove complete delle missioni 1-7 ed epilogo (salvataggi compresi) `ESITO ok`, ZIP Web 97.820.348 byte (97,8 MB: 5.12 e 7.1 insieme
aggiungono 33 KB). Limiti noti: i testi "oggi" sono prudenti e vanno riletti con l'utente; l'Asinelli vede tutta la città, quindi da lassù si scoprono quasi tutti i luoghi e la prova della
regola usa un'osservazione simulata da 250 m; il taccuino non ha immagini.

---

## Fase 8: misure e spazio

Lo ZIP Web è a 97,8 MB su un tetto di 100 (5.11): la grafica della Fase 9 non ci sta se prima non si libera spazio.
Qui si misura e si fa posto; le ottimizzazioni del rendering, che dipendono dalla grafica nuova, stanno nella Fase 10.
I tetti sono quelli di Docs/contest-2027.md (sezione "Build Web"). Il prompt 8.1 va fatto con l'utente al PC: senza
una finestra visibile il browser scende a 1 fps e i numeri non valgono.

### 8.1 Profilo e bilancio (fatto)
```
Con l'utente al PC: misura nel browser (`Strumenti/misura-web.sh`, `?misura=1&missione=<id>`) il menu, le missioni 1-7
e l'epilogo: fps medio e peggiore, heap, tempo di caricamento, errori in console. Poi profila in Play e in una
development build Web col Profiler collegato: frame time di CPU e GPU, draw call, SetPass, batch dello SRP Batcher,
triangoli, ombre, GC Alloc per fotogramma, memoria per categoria (mesh, texture, audio, animazioni) e MB dello ZIP per
cartella. Aggiungi a MisuraPrestazioni draw call e triangoli se servono. Scrivi in Docs/contest-2027.md la tabella
delle dieci cause di costo più grandi con il guadagno stimato di ognuna, un bilancio di MB per la Fase 9 (texture,
mesh, personaggi, animazioni) e un tetto per una GPU integrata, misurato a risoluzione ridotta.
```

Fatto il 12 dicembre 2026 (la misura del Guasto nel browser, e tutte le altre con la build dell'8.2, fatte il 13 dicembre: `Docs/contest-2027.md`). Strumenti: i contatori di rendering e memoria nella riga
`[Misura]` (`ContatoriProfilo`, `LettoreContatori`), `?missione=menu` per misurare il menu, la prova `-prova profilo` in Play
(RenderTexture, qualità del Web "Mobile", `-larghezza/-altezza/-qualita`, resoconto per famiglia di oggetti) e
`Build/peso-per-cartella.tsv` dopo ogni build Web; `misura-web.sh` riporta davanti la finestra con `hyprctl`. Nel browser menu e
missioni 1-4, 6, 7A, 7B ed epilogo fanno 60 fps medi con heap 591 MB e avvio in 3,3 s; il fotogramma peggiore della missione 3
è 24,4 fps, sotto il tetto di 25 (folla ferma: 3,9 M triangoli visibili, 8,5 M con le ombre). Il menu pesa 166 MB di heap. Le
misure hanno trovato due difetti, corretti: quattro "Failed to create agent" nel Guasto (NavMesh fissa che lasciava fuori
Ferracane e l'uomo sui tetti; ora `ControlloNavMesh` ferma il builder) e 36 nell'epilogo con il conto alto (`Popolano` chiedeva
un NavMeshAgent con `RequireComponent`, ora le figure ferme non ne hanno: la missione 3 scende da 4,8 a 3,9 ms per fotogramma).
In `Docs/contest-2027.md` ("Profilo e bilancio") ci sono le tabelle del browser e di Play, il peso per cartella (mesh unite
240,7 MB impacchettati su 265,6), le dieci cause di costo con il guadagno stimato, il bilancio di 20 MB per la Fase 9 e il tetto
stimato per una GPU integrata (600 draw call, 1,5 M triangoli, 120 oggetti che fanno ombra a 960x540). 1835 test EditMode
verdi, prove complete di tutte le missioni ed epilogo `ESITO ok`, ZIP 97.911.516 byte (97,9 MB). Limiti noti: il Guasto nel
browser è da rifare con il PC libero (tre corse a 1 fps perché un'altra sessione usava Brave); il tempo GPU non si legge né in
batchmode né nel browser; nella build di rilascio GC, texture e mesh danno `nd`; il tetto per la GPU integrata è una stima da
verificare su un portatile vero (11.2).

### 8.2 Peso e caricamento (fatto)
```
Libera almeno 20 MB dello ZIP per la grafica della Fase 9, con i numeri dell'8.1. Prima voce da valutare: generare
le mesh della città nel browser dai dati invece di scaricarle (oggi le mesh unite sono quasi 400 MB su disco): misura
tempo di generazione, memoria e ZIP e scegli coi numeri. Poi compressione delle mesh, texture compresse per il Web
con dimensioni massime per categoria, audio Vorbis mono dove basta, shader inutili tolti (anche quelli degli avvisi
URP in console), managed stripping e IL2CPP ottimizzato per la dimensione, scene caricate solo quando servono,
schermata di caricamento con avanzamento. Misura il caricamento con la rete del browser limitata a <20> Mbit/s.
Tutte le prove complete delle missioni restano `ESITO ok`; il nuovo ZIP e il margine vanno in Docs/contest-2027.md.
```

Fatto il 13 dicembre 2026. ZIP da 97,9 a **54,7 MB** (margine 45,3 MB), heap nel browser da 591 a 413,5 MB. Generare la città nel
browser è stato scartato coi numeri: il builder impiega 77-80 s nell'Editor nativo, il codice è di Editor e Brotli da solo libera più
di quanto farebbe la generazione (dati in `Docs/contest-2027.md`, "Peso e caricamento"). Fatti: Brotli col Decompression Fallback,
stripping High con `link.xml`, IL2CPP `OptimizeSize`, quattro pacchetti inutili tolti, mesh unite visive non leggibili, pianta DXT5,
pagina Web nostra con la barra, `SchermataCaricamento` per i cambi di scena e `Strumenti/servi-build.py` per servire la build con la
banda limitata. A 20 Mbit/s il menu è pronto in 27,4 s (file in 22,7 s). 1853 test EditMode verdi; prove complete di tutte le missioni,
epilogo, passaggi, capitoli e la nuova `caricamento` `ESITO ok` (foto guardate). Limiti noti: Vorbis più basso e mono non cambiano il
peso nel Web (tolti); scene a richiesta non fatte (servirebbero Addressables); fps del browser misurati con l'utente al PC e la
finestra in un riquadro, quindi indicativi (peggiore missione 3 a 26,3 fps); il velo in gioco salta da 0 a 90 % perché
`LoadSceneAsync` resta al 90 % fino all'attivazione, che è la parte lunga.

---

## Fase 9: dettagli grafici

L'originalità della grafica conta nel giudizio, e oggi città e persone sono fatte di primitive: case a scatola, figure
di capsule senza animazioni vere, cavalli a blocchi (limiti scritti nei prompt 3.2-4.3, 5.10 e 5.11). Regole per tutti
i prompt: stile unico e riconoscibile, niente preso da altri giochi; ogni dettaglio storico verificato in
Docs/storia-1506.md o con una fonte nuova, quello inventato detto come tale; asset esterni solo dalla cartella degli
asset scaricati (licenze nel suo LEGGIMI.md) o con licenza libera, sempre scritti in crediti.md; bilancio di MB
dell'8.1 rispettato e misurato alla fine di ogni prompt; collider e appigli invariati, salvo quelli nuovi aggiunti di
proposito; foto prima e dopo di tutte le missioni.

### 9.1 Guida di stile e materiali (fatto)
```
Scrivi Docs/stile-grafico.md (al massimo 2 pagine, con immagini dalle prove foto): una direzione artistica unica per
Ombre di Bologna, coerente con l'HUD da stampa del Cinquecento (per esempio low poly con colori pieni e texture
dipinte, non realismo), palette di mattone, ocra, cotto, macigno, legno e colori delle tinture, resa con la luce del
ciclo giorno-notte. Fissa il bilancio per categoria (triangoli e materiali per casa, luogo e figura, MB di texture)
dentro i MB liberati dall'8.2. Poi la base comune: UV coerenti sulle case, mura e luoghi generati (oggi mancano), un
trim sheet per cornici e marcapiani e un atlante per gli edifici, materiali URP compatibili con lo SRP Batcher.
Per ogni superficie (mattone a vista con i corsi, intonaco, cotto, coppi, legno, macigno, selciato, terra battuta,
acqua) scegli tra le texture CC0 già scaricate (Poly Haven, ambientCG) e una texture generata da codice, con un seme,
quella che regge meglio lo stile nelle foto.
```

Fatto il 14 dicembre 2026. `Docs/stile-grafico.md` fissa lo stile "Bologna dipinta" (low poly a colori pieni, texture dipinte da
codice con un seme), la palette, la scelta per superficie e il bilancio misurato (`MisuraBilancio`: 246 triangoli per casa su un tetto
di 490, Rocca di Galliera 5.736 su 8.700, texture 1,25 MB stimati su 8, popolano a capsule 5.776 fuori dal tetto di 3.000 del 9.4).
Logica in `Runtime/Materiali` (proiezione a scatola nello spazio del corpo, trim sheet, atlante di finestre e porte, generatore di
texture, `ConfigMateriali`), UV ricalcolati nell'unione degli isolati e, per i pezzi delle missioni, da `UvPezziSciolti`; mura,
porte, mulini, luoghi e canali vestiti con mattone, macigno, coppi, legno, intonaco e acqua. Confronto nelle foto: generate tutte
tranne il macigno (CC0 `sandstone_blocks_05`); coppi CC0 in ardesia grigia e legno CC0 fangoso scartati, selciato rifatto a
ciottoli di Voronoi dopo una prima versione a rombi. Correzioni trovate solo nelle foto: mattoni stirati sulle case ruotate,
mattoni a griglia e giganti, macchie dell'intonaco a "occhi", finestre col fondo chiaro, ciottoli da un metro e mezzo nei cortili
delle missioni. 1946 test EditMode verdi; prove complete di tutte le missioni ed epilogo e otto prove foto `ESITO ok`, foto prima e
dopo di tutte le missioni; ZIP Web da 54.673.696 a 56.276.376 byte. Limiti noti: le case sono ancora tutte intonacate (mattone a
vista, intonaci scrostati e tipi di finestra per piano al 9.3); un solo tipo di finestra per casa; scuri, portone e bottega
dell'atlante e la texture del cotto non sono usati da nessun pezzo; il marmo del basamento di San Petronio usa il macigno; l'acqua a
8 m per ripetizione sembra piatta; la foto `01-strada-palazzo` della missione 2 inquadra un muro (già prima del 9.1); heap e fps
nel browser non rimisurati (servono l'utente al PC e la finestra a fuoco).

### 9.2 Integra gli asset (fatto)
```
Leggi Docs/stile-grafico.md, Docs/asset-candidati.md e il LEGGIMI.md di ~/Unity/Progetti/Ombre di Bologna/Asset scaricati
(circa 980 MB fuori dal repo: Poly Haven, ambientCG, Kenney, Quaternius, KayKit, Craftpix, OpenGameArt, con le licenze).
Scegli con la guida di stile cosa entra nel gioco e importa solo quello in Assets/OmbreDiBologna/Esterni/<fonte>/,
alleggerito: texture da 256-512 px compresse per il Web, mesh nel bilancio di triangoli per categoria, un solo stile di
personaggi (Quaternius o KayKit, non mescolati), animazioni riadattate al rig umanoide e ridotte a quelle che servono al
9.5, cieli HDRI a 1k da sfumare col ciclo giorno-notte, particelle per il 9.5. L'importazione è uno script ripetibile
in Editor/Esterni (impostazioni di import da codice, niente ritocchi a mano) e ogni asset ha la sua riga in
Docs/crediti.md con autore, fonte e licenza; per la QAL di Quaternius e per Craftpix nessun file sorgente fuori dalla
build. Test: ogni file di Esterni ha la riga nei crediti, nessuna texture oltre il limite, tutti i materiali
compatibili con lo SRP Batcher. Misura lo ZIP Web prima e dopo, dentro il bilancio dell'8.1.
```

Fatto il 20 dicembre 2026. `Dati/esterni-1506.tsv` elenca 130 file (32 personaggi tra corpi base, abiti, parti e acconciature; 2
librerie di animazioni; cavallo; 34 oggetti; 24 dettagli; 10 particelle; 3 cieli; 25 texture), tutti con la riga in
`Docs/crediti.md`; l'importatore ripetibile in `Editor/Esterni` (impostazioni da codice, 85,16 MB in `Esterni/`) riporta texture,
cieli a 1024 in cubemap DXT1 a 256 per faccia nel Web, modelli Humanoid e 48 clip su 49 richieste, con la configurazione in
`ConfigEsterni`. Prefab alleggeriti in `Generati/Esterni/Alleggeriti` con LODGroup dal primo LOD nel tetto; personaggi modulari
composti da `PersonaggiEsterni` (corpo base solo per testa, occhi, sopracciglia e arto scoperto; abiti al posto delle zone del
corpo, stesso indice di LOD); Quaternius fuori da git per la licenza QAL. La vetrina (`VetrinaEsterni`) scrive 11 foto e il
bilancio: 8 voci fuori, le 4 figure composte ai LOD medio e ultimo. 1972 test EditMode verdi; ZIP Web da 56,28 a 56,27 MB
(gli asset non sono ancora nelle scene). Limiti noti: LOD medio 1250-1574 contro 800 e ultimo 534-846 contro 150 nei personaggi composti; cieli a 256 per faccia
sfocati di notte; nessun asset ancora usato nelle scene (lo fanno 9.3-9.5); personaggi KayKit e Craftpix esclusi per non mescolare
gli stili; una clip di animazione su 49 mancante (quella del tuffo, `Dive`, non è presente nelle due Universal Animation Library).

### 9.3 Dettagli degli edifici (fatto)
```
Leggi Docs/stile-grafico.md, Docs/altezze-1506.md e Docs/storia-1506.md. Arricchisci il generatore di isolati, le
mura e i luoghi con dettagli del 1506, usando gli oggetti integrati al 9.2 dove servono; per ogni tipo di dettaglio
una riga in Docs/stile-grafico.md con la fonte o "tipico, stimato":
- facciate: finestre di più tipi (ad arco acuto e ribassato, bifore, con inferriate, scuri di legno), cornici
  e marcapiani in cotto, davanzali, buche pontaie, porte di bottega col banco, insegne, intonaci scrostati e
  mattone a vista, case con lo sporto su mensole di legno;
- portici: colonne di legno, mattone o macigno secondo la via, capitelli semplici, volte o soffitti a travi;
- tetti: coppi in file irregolari, comignoli di più forme, altane, abbaini, grondaie;
- palazzi e luoghi: merli, beccatelli, finestre crociate, stemmi dipinti (inventati per l'Ordine e la Compagnia,
  storici solo con fonte), il cantiere di San Petronio con ponteggi, argani e pietre in attesa;
- strade e canali: selciato e terra battuta, lavatoi, ponticelli, gradini sull'acqua, vasche e stenditoi dei
  tintori, panni stesi, botti, carri, pozzi, edicole votive con i lumi del 2.9;
- varianti per stagione e anno (neve sui tetti d'inverno, macerie del Guasto, statua di Giulio II dal 1508).
Varietà da semi per isolato, uguale a ogni build. I dettagli piccoli stanno nelle mesh unite d'isolato e solo nel
LOD vicino. Misura prima e dopo: MB delle scene e dello ZIP, fps e heap con ?misura=1 nelle missioni 1-3.
```

Fatto il 21 dicembre 2026. Case, corpi d'angolo, portici e tetti con lo stile scelto da un seme (`Runtime/Dettagli`): finestre di più
tipi, inferriate, scuri, cornici, botteghe con banco e insegna, intonaci scrostati, mattone a vista, sporti, sostegni di legno, mattone
e macigno, coppi, comignoli, abbaini. Palazzi, San Petronio col cantiere, chiese, torri, mura, porte e mulini con i loro dettagli e
quattro stemmi inventati; gradini, lavatoi e ponticelli sui canali; orti a filari; neve secondo la data (`Dati/neve-1506.tsv`); 1200
oggetti nelle strade (botti, casse, carri, panni, pozzi, edicole, stenditoi dei tintori). I pezzi piccoli stanno in mesh a celle
nascoste oltre 70 m. Una riga con la fonte per ogni tipo in `Docs/stile-grafico.md`. 2086 test EditMode verdi; 10 prove di missione
e 5 di città `ESITO ok`; 54 foto prima e dopo guardate; ZIP Web da 56,27 a 66,70 MB, 60 fps medi e heap 412 MB nelle missioni 1-4
(`Docs/contest-2027.md`). Difetti trovati solo nelle foto o nel browser: oggetti coricati e davanti alle porte, corde nel vuoto, Porta
Magna come una bifora, orti sopra i canali; titoli di coda sotto l'HUD (stesso ordine di disegno); la neve che nella build Web non
arrivava, perché le date si leggevano dalla cartella del progetto. Limiti noti: quasi tutti i dettagli sono "tipico, stimato"; edicole
su 23 lumi di 220 (altrove il muro non ha posto); botti, sacchi e carri con forme da codice, perché i livelli leggeri dei modelli
Quaternius perdono la forma; un fotogramma a 21 fps nella missione 1 appena caricata; missioni 5-7 ed epilogo non rimisurati nel
browser; `Missione_Oro` ha due definizioni (missioni 5 e 7B) e vince l'ultima costruita, quindi dopo il builder va ripristinato.

### 9.4 Personaggi
```
Rifai le figure di tutti i personaggi, oggi capsule, con un unico costruttore di figure, così il cambio vale in
ogni scena e missione. Basi e abiti dagli asset integrati al 9.2, con scheletro umanoide, e vesti del 1506-1512
verificate con fonti (per esempio le pale di Lorenzo Costa e Francesco Francia per i Bentivoglio, scritte in
Docs/stile-grafico.md):
- Lucio riconoscibile anche da lontano per sagoma e colore, con veste da popolano, mantello corto e berretta:
  niente cappucci, lame al polso o altri richiami a saghe esistenti;
- Nerina da tintora, con grembiule e mani macchiati dei colori delle vasche;
- guardie dell'Ordine del Torrione con divisa e stemma inventati, il capitano Ferracane distinguibile, gli uomini
  pagati diversi dalle guardie;
- personaggi storici solo come li descrivono le fonti (Giulio II, Michelangelo, Ercole Marescotti, i Bentivoglio):
  per esempio controlla da quando Giulio II porta la barba;
- popolani con varianti di corpo, viso, veste, copricapo e colori da semi: uomini, donne, anziani, mestieri del
  mercato e dei canali; le folle ferme delle missioni 3, 5 e 7 con le figure leggere (Craftpix o figure in posa);
- cavalli e la mula del papa dagli animali di Quaternius.
LOD: figura piena vicino, semplice a media distanza, sagoma lontana pronta per le istanze del 10.2. Test sul
costruttore (stesso seme, stessa figura; bilancio di triangoli e materiali rispettato) e foto di tutti i tipi.
```

Fatto il 22 dicembre 2026. Un solo costruttore (`Editor/Personaggi/CostruttoreFigure`) per tutti: dal ruolo e da un seme sceglie corpo,
viso, capi e colori; vesti cucite da codice sul corpo base di Quaternius, un solo materiale, scheletro umanoide, tre livelli (2.996,
784 e 126 triangoli al massimo). Lucio, Nerina, guardie dell'Ordine, Ferracane, uomini pagati, Giulio II senza barba, Michelangelo,
Marescotti, i Bentivoglio, mestieri, popolani, cavalli e mula del papa; vesti e fonti in `Docs/stile-grafico.md`. Le folle ferme sono
figure in posa fuse a blocchi (`FollaFerma`). 2160 test EditMode verdi; prove di tutte le missioni `ESITO ok`; foto prima e dopo
guardate; ZIP Web da 66,70 a 52,30 MB, 60 fps medi in tutte le missioni, la 3 da 8,7 milioni a 610 mila triangoli
(`Docs/contest-2027.md`). Difetti trovati solo nelle foto: le folle sparite, perché il builder svuotava la cartella delle loro mesh; il
gradino del canto di Bice al centro della piazza invece che sotto di lei (vecchio, corretto). Limiti noti: le gonne seguono molto le
gambe, cavalli fermi e accovacciata ancora in scala Y (9.5); un fotogramma a 21,7 fps nei primi secondi delle missioni 2 e 3;
`Generati/Personaggi` è fuori da git per la licenza, quindi dopo un clone si importano gli asset e si ricostruiscono le scene; nella
pagina Web a 960x600 il riquadro della missione copre la bussola e mancano le stelle della notorietà (11.x).

### 9.5 Animazioni ed effetti
```
Animazioni vere per le figure del 9.4, dalle librerie integrate al 9.2: camminata, corsa, accovacciata, arrampicata
e salita sui bordi, salti, tuffo e nuoto, attacco, parata, schivata, colpito, caduta, attacchi silenziosi, lancio,
chinarsi a raccogliere monete, gesti dei dialoghi e del cantastorie, guardie accecate che tossiscono e si coprono gli
occhi. Animator guidato dagli stati delle macchine pure già testate, senza logica dentro l'Animator, con il passo dei
piedi legato alla velocità. Effetti leggeri per il Web: fumo che si gonfia e si dissolve, corda del rampino che
oscilla, schizzi nell'acqua, scintille della parata, polvere delle cadute, fuoco e fumo del Guasto, la statua di
Giulio II che non attraversa più i ponteggi. Correggi i limiti scritti nei prompt 3.2-4.3, 5.10 e 5.11 che riguardano
l'aspetto. Rifai tutte le prove Play (stessi tempi e stessi esiti) e fai una GIF per ogni animazione; misura la
memoria delle animazioni e gli fps con la folla.
```

Fatto il 22 dicembre 2026. Trentatré animazioni con un solo controller di soli stati: le clip di Quaternius dove c'erano, quindici fatte da
codice dove mancavano (appeso, pioli, salita del bordo, scavalco, tuffo, corda, parata, pugnale, tosse, parlare, raccontare, chinarsi).
Quattro componenti sottili (`AnimaLucio`, `AnimaGuardia`, `AnimaPopolano`, `AnimaPersonaggio`) leggono le macchine pure e mostrano lo
stato; attacchi, parate e attacchi silenziosi seguono il progresso vero, i passi la velocità. Tolti perni, andatura a codice,
braccio e corpo ruotati a mano e la scala Y dell'accovacciata; armi sull'osso della mano. Effetti: fumo che si gonfia e svanisce,
corda che oscilla, schizzi e cerchi, scintille, polvere, fuoco e fumo del Guasto; la statua cade in un varco dei ponteggi. 2196 test
EditMode verdi; le 39 prove Play con gli stessi esiti di prima (le differenze nelle righe sono di un fotogramma, 1/60 di secondo,
nella partenza della registrazione). Una GIF per animazione con `VetrinaAnimazioni` e `Strumenti/gif-animazioni.sh` (non in git).
ZIP Web da 52,30 a 52,88 MB; tutte le clip occupano circa 4,4 MB nell'Editor; nel browser 60 fps medi in tutte le missioni, folla del
papa compresa, e heap invariato (`Docs/contest-2027.md`).
Difetti trovati solo nelle foto: Lucio nuotava un metro sotto il pelo dell'acqua, polvere e fumo tagliati a riga dal pavimento, una
spina alla caviglia col piede flesso, chi moriva restava a mezz'aria. Limiti noti: accovacciato il piede scivola di 21-29 cm per passo
(la clip striscia; in piedi 11-17 cm); la guardia accecata tossisce solo da ferma; i cavalli non hanno animazioni e le gonne lunghe
seguono molto le gambe; nuotando e nei dialoghi il pugnale resta in mano.

---

## Fase 10: ottimizzazioni del rendering

Dopo la grafica, che cambia i costi, e prima dei playtest. Ogni prompt riporta i numeri prima e dopo con `?misura=1`
nelle stesse missioni e inquadrature dell'8.1, con l'utente al PC, e se un'ottimizzazione cambia ciò che si vede o come
si gioca, foto e prove lo mostrano. L'obiettivo in più è un portatile con GPU integrata, problema aperto dal 5.6.

### 10.1 Città
```
LOD sulle mesh d'isolato e sui luoghi (dettagli fini solo vicino, isolati lontani come blocchi semplici con il colore
giusto), occlusion culling cotto nelle scene dei quartieri, distanza di vista legata alla nebbia, GPU instancing o
Graphics.RenderMeshInstanced per coppi, comignoli, lumi votivi, banchi e oggetti ripetuti, ombre con distanza delle
cascate e proiettori scelti, poche luci vere vicino a Lucio e gli altri lumi come sola emissione. Materiali condivisi
e compatibili con lo SRP Batcher. Numeri prima e dopo per ogni voce; scarta le voci che non guadagnano.
```

### 10.2 Personaggi e logica
```
Folla lontana in istanze senza Animator (Graphics.RenderMeshInstanced con pose o animazione nel vertex shader),
Animator con culling fuori vista, LOD delle figure del 9.4. Logica: raycast di vista delle guardie distribuiti su più
fotogrammi con un budget, agenti NavMesh fermi lontano da Lucio, zero allocazioni per fotogramma nel gioco normale
(una prova che misura il GC Alloc), Update raggruppati dove servono. Le prove di guardie, folla e missioni restano
verdi con gli stessi tempi.
```

### 10.3 Qualità adattiva
```
Livelli di qualità Basso, Medio e Alto (ombre, distanza di vista, LOD, densità della folla, post-processing,
risoluzione di rendering) nelle opzioni, salvati in opzioni.json. Al primo avvio il livello si sceglie da solo con
una misura breve; in gioco scende di uno se gli fps restano sotto <45> per <5> s, con un avviso nei sottotitoli.
Logica pura testata. Rimisura tutte le missioni a ogni livello e aggiorna tabella e tetti in Docs/contest-2027.md.
```

---

## Fase 11: rifinitura

### 11.1 Audio
```
Completa l'audio, già in gran parte fatto l'8 dicembre 2026 (49 suoni in `Assets/OmbreDiBologna/Audio`, logica in
`Runtime/Audio`): eventi per i suoni importati senza uso (porte, piccioni, taglio della corda, `Tuffo_2`,
`Fruscio_Mantello_2`), passi su coppi e legno oltre a pietra e terra, voci e brusio della folla nelle missioni 3, 5 e 7,
suoni delle animazioni del 9.5, un tema per l'epilogo e i titoli. Suoni nuovi solo con licenza libera, scritti in
crediti.md, dentro il bilancio di MB. Nel browser l'audio parte solo dopo un gesto: verifica che il menu lo ottenga
senza perdere la musica, nella build Web e con l'utente al PC.
```

In parte anticipato l'8 dicembre 2026: 49 suoni (4,9 MB, OGG) per passi su pietra e terra, atterraggi, colpi, spade,
coltelli, corda, rampino, fumo, monete, campane delle ore, ambienti (folla, acqua, mulini, grilli) e quattro brani
(menu, esplorazione giorno e notte, caccia), con la logica in `Runtime/Audio` (`ConfigAudio`, `BancaAudio`,
`AudioLucio`, `CampaneCitta`, `AmbientiCitta`, `MusicaGioco`) montata da `Editor/Audio/CostruttoreAudio`; crediti e
licenze in `Docs/crediti.md`.

### 11.2 Correttezza e playtest
```
La correttezza pesa quanto l'originalità. Una prova che gioca tutte le missioni in fila, da Nuova partita
all'epilogo, nella build Web dove si può e in Play altrimenti, e si ferma al primo stallo (obiettivo che non avanza,
Lucio bloccato, dialogo senza uscita, salvataggio che riparte male). Rileggi i limiti scritti in questo documento e
correggi tutti quelli che il giocatore vede o che bloccano. Spezza `Editor/Missioni/ProvaMissione.cs` (oltre 2000
righe) in file parziali sotto le 800. Prepara un modulo di playtest di una pagina per persone esterne (cosa provare,
cosa annotare); con i loro appunti correggi i bug in ordine di gravità. Due giri: il primo sull'alpha a inizio
febbraio (solo appunti, raccolti in Docs/playtest.md), il secondo a inizio marzo sulla build con la grafica nuova.
```

### 11.3 Build finale
```
Entro il 24 marzo 2027 (7 giorni prima della scadenza): build Web finale e build Linux con lo script di
Editor/Build, numero di versione nel menu, ZIP per itch.io controllato (index.html alla radice, nessuna cartella in
mezzo, sotto i 100 MB). Riprova nel browser in finestra in incognito: avvio, una missione intera, salvataggio dopo il
ricaricamento, Capitoli con "sblocca tutto".
```

---

## Fase 12: consegna al contest

### 12.1 Game Design Document
```
Scrivi Docs/GDD.md (poi esportato in PDF) partendo da Docs/design.md e rispondendo a tutte le domande guida della
Lezione 3 (elenco in Docs/contest-2027.md): tema in una frase, tre pilastri, genere, pubblico e classificazione,
caratteristiche uniche, meccaniche, progressione dal tutorial all'epilogo, punto di vista del giocatore, comandi,
stile artistico con immagini dalle prove foto, suono, storia, monetizzazione (nessuna: gioco gratuito per il
contest), piattaforme e tecnologie, team e ruoli (il gruppo è di <3-5 persone: nomi e ruoli>), piano di sviluppo
e rischi, titolo. Aggiungi una sezione sul territorio: luoghi, fonti storiche, cosa è inventato, il taccuino del 7.1.
Dichiara l'uso di strumenti di AI (codice e testi) come chiede itch.io, e gli asset esterni con le licenze.
```

### 12.2 Pagina itch.io
```
Prepara i materiali della pagina itch.io: copertina e 5-6 screenshot dalle prove foto, descrizione breve con
genere, piattaforma, pubblico e tema, comandi, come usare "Capitoli" e "sblocca tutto", crediti e dichiarazione
dell'uso di AI. Dammi in un unico elenco i passi da fare a mano su itch.io (tipo HTML, ZIP, gioco nel browser,
GDD, video, pagina pubblica) secondo la Lezione 4.
```

### 12.3 Video di presentazione
```
Video di circa 2 minuti con la struttura del pitch della Lezione 3: titolo e slogan, poi piattaforma, pubblico e
genere, concetto, gameplay mostrato (furtività, tetti, una missione), Bologna 1506 e il taccuino dei luoghi, team.
Mostrare più che dire. Scrivi il copione con i tempi, registra le inquadrature in Play con Unity Recorder e prove
pilotate, monta con ffmpeg con sottotitoli e musica del gioco. Caricalo dove si apre senza permessi.
```

### 12.4 Invio
```
Dal 1° marzo 2027: Join jam e "Submit your game" su https://itch.io/jam/informatica-x-gioco-2027 col progetto
pubblico. Controlla in finestra in incognito che gioco, GDD e video si aprano e che il progetto compaia tra le
submission. Da quel momento si aggiorna solo lo ZIP in Edit game → Uploads, senza un nuovo invio. Facoltativo il
premio social: foto del team con immagini del gioco su Instagram con @unicamente_informatica e
#informaticaxgiocounicam2027 #<nomegruppo>, entro il 31 marzo.
```
