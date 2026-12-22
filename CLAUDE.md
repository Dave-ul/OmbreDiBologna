# Ombre di Bologna

Gioco originale d'azione e furtività in terza persona, con parkour e città aperta, nella Bologna
dal 1506 al 1512. Il personaggio giocabile è Lucio Bentivoglio (classi `ControlloreLucio`, `CostruttoreLucio`,
`TelecameraLucio`, materiali `Lucio_*`); Nerina è la sua mentore. Protagonista, fazioni e grafica sono
inventati: niente nomi, simboli o storie di altri giochi. Fatti storici con fonte in `Docs/storia-1506.md`,
design in `Docs/design.md`, prompt di costruzione in `Docs/prompt.md` (uno per sessione, nell'ordine).
Il gioco è per il contest UNICAM 2026/27: requisiti in `Docs/contest-2027.md` (build giocabile nel browser,
GDD e video di 2 minuti su itch.io entro il 31 marzo 2027). Le scelte di progetto devono rispettarli.

Unity 6000.3.29f1, URP, Input System, Cinemachine 3, AI Navigation.

Arrampicata: componente `Appiglio` (posizione = punto delle mani sul bordo, asse Z locale fuori dal muro,
larghezza lungo X, `sommita` se sopra si può salire); la logica è in `Runtime/Arrampicata`.
Tra due appigli contigui lascia uno spazio: due bordi che si toccano non sono raggiungibili di lato.

Corsa libera (prompt 1.3): l'azione `CorsaLibera` (Shift, grilletto destro) tenuta fa correre e attiva il
parkour; la logica è in `Runtime/Parkour`, i raggi in `SensoriParkour`. Gli ostacoli si misurano dal terreno
davanti alla faccia, non dai piedi (sulle scale due alzate non sono un muretto). Il salto tra tetti mira al
primo appoggio dopo un vuoto (`SaltoTraTetti.Vuoto`); se nessuno è raggiungibile salta al massimo verso il
bordo per aggrapparsi. I bordi dei tetti si prendono anche senza `Appiglio`, solo in corsa libera. Si
scivola tra `PendenzaScivolata` e `PendenzaMassimaScivolata`: sopra è la faccia di testa di un blocco toccata
dal raggio su uno spigolo (un ritardo non va: correndo giù da una falda Lucio rimbalza e i contatti sono brevi).

Acqua e cadute (prompt 1.4): componenti `Acqua` (cubo senza collider: centro, scala e imbardata fanno lo
`SpecchioAcqua`; `nasconde` per le vasche dei tintori) e `PuntoTuffo` (piedi sul bordo, asse Z verso il salto,
`bersaglio` sulla superficie). Logica in `Runtime/Acqua` e `Runtime/Salute`, collegamento in
`ControlloreLucio.Acqua.cs`. Si nuota da `ProfonditaNuoto` (piedi sotto la superficie) e si esce sopra
`ProfonditaUscita`; l'acqua alta almeno `ProfonditaSicura` annulla la caduta. Dall'acqua si esce aggrappandosi
alla sponda: il bordo deve stare tra le mani a galla (superficie + 0,2 m) e mezzo metro sopra. La caduta si misura
dall'apice all'atterraggio; un appiglio, uno scavalco o l'acqua la interrompono. Tuffi da 12-13 m arrivano in acqua
a circa 24 m/s: il canale della Palestra è profondo 5,5 m perché l'acqua li fermi prima del fondo.

Città (prompt 2.1): logica pura in `Runtime/Citta` (`PianoCitta` griglia 3x3 con la piazza al centro,
`DisposizioneCitta` lotti in moduli interi, piani, tinte, comignoli e altane; `MeshTetto` e `MeshArco` danno
`DatiMesh` senza toccare `UnityEngine.Mesh`); case, tetti e unione in `Editor/Citta` (parametri in
`Generati/Config/ConfigCitta`). La città di prova a griglia (`PianoCitta`, `DisposizioneCitta.Case`) non ha più una scena:
resta come logica testata, la scena vera è Bologna 1506. Lo spazio locale di una casa ha Z verso la strada e la facciata in Z = 0. I fronti
nord e sud coprono il lato dell'isolato, est e ovest stanno tra le case d'angolo: lati e lotti devono dividersi in
moduli (`DisposizioneCitta.Valida`). Le mesh di tetti e archi sono asset in `Generati/Mesh`, una per misura; quelle
non più usate si cancellano a fine costruzione. Appigli: capitelli (~2,5 m, da terra), marcapiani, davanzali,
architravi, gronde e altane con sommità, cima dei comignoli. I fianchi delle case non hanno appigli: tra due tetti a
gradoni si passa lungo il colmo.
Ricostruire la Palestra cambia tutti gli identificativi della scena ma non il contenuto: se non l'hai toccata,
ripristinala con `git checkout`. `Appiglio.Attivi` è vuoto in Edit mode (si riempie in `OnEnable`): per contarli
usa `GetComponentsInChildren<Appiglio>()`. Per catturare dall'alto crea con `script eval` una `Camera` disattivata e
usa `capture game_view --camera <nome>`: la vista Scena non si aggiorna con l'Editor fuori fuoco.

Quartieri e mesh unite (prompt 2.4): `Scene/Citta.unity` è la scena comune (cielo, sole, selciato, Lucio e
`CaricatoreQuartieri`, che apre in modo additivo le scene mancanti); gli isolati stanno in
`Scene/Citta/Quartiere_<Quartiere>.unity`, tutte nella build. `Quartieri.Di` assegna un punto allo spicchio visto da Piazza
Maggiore tra le strade delle porte di confine (azimut in `ConfigQuartieri`, fonte BSA-Quartieri); i confini veri seguono le
strade del centro. Dopo la costruzione `UnioneIsolato` fonde tutti i renderer di un isolato in una mesh (`Generati/MeshUnite`,
una sotto-mesh per materiale, vertici `VerticeCompatto` da 20 byte) sul figlio "Aspetto" e lascia solo collider e appigli.
"Aspetto" è statico ma senza `BatchingStatic`: lo static batching di Unity rovina le normali SNorm8 e in Play mode interi
isolati diventavano neri, con raggiere chiare sotto gli archi. Le scene additive nuove si creano solo con le altre salvate.
Città di prova (prima del 2.5): scene da 15,1 MB a 5,1 MB (la più grande 1,9 MB), oggetti da 7049 a 3900, renderer da 4210 a 12, mesh
unite 7,1 MB. La telecamera legge il mouse vero anche con l'Editor fuori fuoco: nelle prove registra `TelecameraLucio.Imbardata`.

Pianta storica (prompt 2.3): `Strumenti/scarica_pianta_osm.py` (`python3 -I`) scarica una volta da Overpass strade con
nome, piazze, canali e porte nel rettangolo dei viali in `Dati/pianta-osm.geojson` (ODbL, vedi `Docs/crediti.md`); se
Overpass è saturo riprova da solo su tre server. Le relazioni (Piazza Maggiore) arrivano solo con `out geom;`: con
`out tags` i membri spariscono. Le correzioni per il 1506 sono righe di `Dati/correzioni-1506.tsv` (`mura`, `togli`,
`stringi`, `scopri`, `aggiungi_canale`, più nomi separati da `|`) con le sigle di `Docs/storia-1506.md`; `DatiPiantaTest`
controlla che ogni sigla esista e che ogni correzione trovi qualcosa. Logica in `Runtime/Pianta`: `ProiezioneLocale`
(x est, y nord, origine in Piazza Maggiore, `Scala` in `ConfigPianta`: 1 dal 6.2, prima 0,5), `ConfineCitta` (lato interno dei viali
segnati `mura`), `GrafoStrade` (aggancio, incroci, ritaglio sul confine, vicoli ciechi, facce antiorarie) e
`PiantaStorica.Costruisci`. Anche i contorni delle piazze entrano nel grafo: una piazza staccata dalle strade resta un
buco dell'isolato (`IsolatoPianta.Buchi`). "Ombre/Pianta storica/Controlla e disegna" scrive `Docs/pianta-1506.svg`
(isolati marroni, piazze chiare): guardalo dopo ogni cambio ai dati. Nella scena la y della pianta diventa la z.
Il GeoJSON si legge con Newtonsoft (`com.unity.nuget.newtonsoft-json`, dipendenza esplicita nel manifest).

Bologna 1506 (prompt 2.5): "Ombre/Ricostruisci Bologna 1506" (`Editor/Bologna/CostruttoreBologna`, in batchmode
`-executeMethod OmbreDiBologna.Editor.CostruttoreBologna.DaRigaDiComando`, circa 35 s) fa `Scene/Bologna1506.unity` (cielo,
sole, selciato, piazze, orti, Lucio in Piazza Maggiore) e `Scene/Bologna1506/Quartiere_<Quartiere>.unity`. Scene e
`Generati/MeshUnite` (circa 80 MB) sono fuori da git: dopo un clone si rigenerano col builder. Logica pura in `Runtime/Isolati`:
`Facciate` (semplifica i contorni, toglie i vicoli ciechi, `Regola` chiude i lati che rientrando si capovolgono o sono più corti
delle ugnature, smussa gli spigoli acuti e riempie le tacche), `AnelloIsolato` (file di lotti lungo i lati con le case a
sinistra del contorno, pezzi d'angolo convessi, rombi dietro gli angoli rientranti; in senso orario fa un chiostro),
`DisposizioneBologna` + `RecintiETorri` (facciata a mezza strada, profondità che scende fino a `ProfonditaMinima`, se no un
blocco unico con terrazza; lotti che cambiano dal centro alle mura, piani dalla zona di `altezze-1506.tsv` (6.2); orti, conventi con il chiostro, torri che tolgono le
case che prendono; case tolte su canali scoperti e piazze chiuse). Costanti in `Generati/Config/ConfigIsolati` (anche le
strade porticate, con la fonte); torri e conventi in `Dati/torri-1506.tsv` e `Dati/conventi-1506.tsv` (`LettoreLuoghi`).
Dopo l'unione `CompattaIsolato` porta gli appigli in un `GruppoAppigli` per isolato (registro a griglia `RegistroAppigli`,
interrogato da `Appiglio.Vicini`) e i box collider dritti sul loro pezzo: 52.000 appigli e scene sotto gli 8 MB.
Prima di toccare i dati prova `DisposizioneBologna` sulla pianta vera con `script eval` (isolati scartati, torri fuori,
sovrapposizioni): i test con piante finte non vedono i contorni OSM storti.

Mura, porte e canali (prompt 2.6): logica pura in `Runtime/Mura`, costruzione in `Editor/Mura` (`OpereBologna` calcola
tutto prima delle case, che non devono coprire le opere: `Ingombri()` passa a `DisposizioneBologna.Disponi`, poi posa le opere
nella scena comune). `CerchiaMura.Traccia` semplifica il confine e riempie le rientranze sotto `RientranzaMassima`: il confine
dai viali ha spuntoni dove mancano i viali, come davanti a Porta Saragozza. Poi toglie i vertici rientranti che si
capovolgerebbero allargando fino alla barriera; gli anelli (faccia interna ed esterna, bordi del fossato, barriera) hanno
tutti gli stessi vertici. Porte e torresotti stanno in `Dati/porte-1506.tsv` (`via:`, `canale:`, `osm:`, `incrocio:`,
`PostiPorte`). Il cassero sta sulla corda tra i capi delle due cortine (ascissa più o meno mezzo cassero): così combacia anche
dove le mura piegano. Misure da UNIBO-Mura in `Generati/Config/ConfigMura`: altezze e spessori a grandezza vera, distanze sulla
pianta per la scala. `CostruzioneCanali` fa i tratti d'acqua dei canali scoperti (fuori dalle mura solo quelli di
`ConfigCanali.OltreLeMura`), le volte dove una strada li taglia di traverso, le testate e i varchi sotto le mura (grate).
`DisposizioneOpifici` posa mulini e tintorie a regola lungo le Moline. Il suolo non è più un blocco: `RasterSuolo` (celle da
0,5 m) scava canali, fossato e vasche, e `SuoloBologna` unisce le celle in rettangoli di una mesh con MeshCollider. Le sponde,
alte 0,15 m sopra il selciato e spesse 1 m, coprono il gradino delle celle; l'acqua sta 0,45 m sotto, così si esce
aggrappandosi. Le sponde si aprono dove l'acqua di un altro tratto le attraversa (`CostruzioneCanali.Sponde`). I gruppi si
uniscono come gli isolati (`UnioneIsolato` + `CompattaIsolato`); i tuffi stanno nel gruppo "Tuffi", che non si unisce perché il
bersaglio è un oggetto vuoto.

Luoghi principali (prompt 2.7): i luoghi stanno in `Dati/luoghi-1506.tsv` (ricetta, centro lat/lon dalla sagoma OSM, azimut
della facciata, misure vere, `scala` pianta o vera) e le parti che esistono solo in certi anni in `Dati/varianti-1506.tsv`
(date AAAA, AAAA-MM o AAAA-MM-GG comprese; il giorno di un evento mostra già la città dopo). Logica pura in `Runtime/Luoghi`
(`DataStorica` e `Periodo`, `Missioni` con il giorno d'inizio di ognuna, `ImprontaLuogo`, `DisposizioneBanchi`, `FormeLuoghi`).
`Editor/Luoghi/CostruttoreLuoghi` calcola le basi prima delle case (`Ingombri()` va a `DisposizioneBologna.Disponi` con quelli delle
opere), poi fa un prefab per luogo in `Generati/Luoghi` (fuori da git) con un figlio per parte fissa e per variante, ognuno con
la sua mesh unita e il suo gruppo di appigli. `VariantiLuogo` sul prefab accende i figli del periodo; `CalendarioCitta` nella
scena comune tiene la data (prima missione) e la applica a tutti. Il Mercato di Mezzo sono banchi lungo la via, non un prefab.
La Garisenda sta 19 m a nord dell'Asinelli: da sud-ovest l'Asinelli la copre, fotografala con `-da 45`. Limiti: un isolato
fatto come blocco unico che tocca la base di un luogo sparisce tutto (il vuoto attorno a Santo Stefano); il fossato della rocca di
Galliera non è scavato.

Torri di osservazione (prompt 2.8): le torri marcate sono in `Dati/osservazione-1506.tsv` (nomi di luoghi, torri gentilizie o
campanili); i campanili del 1506 sono in `Dati/campanili-1506.tsv` (stesso formato di `torri-1506.tsv`) e si posano come le torri
gentilizie. Logica pura in `Runtime/Osservazione`: `CimaTorre` (terrazza, raggio dall'altezza), `ScoperteCitta` (i punti scoperti
dalle torri e arrivandoci a piedi, nella stessa lista del salvataggio), `GiroCitta` (giro della telecamera),
`SequenzaOsservazione` (attesa a terra in cima, poi il giro; una torre scoperta non riparte) e `Salvataggio` (`ISalvataggio`,
`SalvataggioVuoto` in memoria, `DatiSalvataggio` con versione). In scena: `TorreOsservazione` sulla cima (pennone e drappo, oggetto
"<nome> (osservazione)"), `MappaCitta` con i punti d'interesse, `OsservatoreLucio` su Lucio, che lo ferma (`ControlloreLucio.Ferma`) e
avvia `TelecameraLucio.IniziaGiro`, e ogni `IntervalloArrivo` scopre i punti entro `RaggioArrivo` senza giro e senza evento
`Osservata`. `Editor/Osservazione/CostruttoreOsservazione` scrive nel resoconto del builder i punti che nessuna torre vede: si
scoprono arrivando, non sono un errore. Prova: `ProvaBologna -prova torre` (in cima all'Asinelli).

Luce e atmosfera (prompt 2.9): logica pura in `Runtime/Atmosfera`. `CalendarioSolare` passa dal giorno giuliano (le date del gioco)
al giorno dell'anno solare con `JulianCalendar` (+10 giorni nel Cinquecento) e dà la stagione astronomica; `PosizioneSole` calcola
elevazione e azimut all'ora solare vera (12 = sole a sud); `OrologioGiorno` fa scorrere l'ora; `CalcoloAtmosfera` sfuma notte,
crepuscolo e giorno con l'elevazione (sole, luna, ambiente Trilight, nebbia esponenziale al quadrato, lumi, pesi dei Volume) e
aggiunge la nebbia del mattino secondo la stagione; `PostiLuci` mette i lumi votivi sulle case (sotto il portico se c'è, prima gli
angoli, a distanza minima) e le fiaccole ai lati del varco delle porte aperte e del portone dei palazzi in
`ConfigAtmosfera.LuoghiConFiaccole`. Nel 1506 non c'era illuminazione pubblica (dal 1801): niente lampioni. `ProfiliVolume`
compone i tre Volume globali (base, notte, alba); `Editor/Atmosfera/CostruttoreAtmosfera` salva i profili in `Generati/Atmosfera`
(fuori da git, rifatti a ogni costruzione, override con `AddObjectToAsset`) e posa luna, lumi, fiaccole e `CicloGiornoNotte`, che
legge la data da `CalendarioCitta`, muove tutto in `Update` e con `PortaAllOra`/`PortaAl` funziona anche in Edit mode.
`LuceNotturna` accende luce e fiamma e la fa tremare (`Tremolio`). Il materiale emissivo perde `_EMISSION` nel salvataggio:
`MaterialiPalestra.Emissivo` la rimette sull'asset salvato. Le fiaccole dei palazzi stanno al portone, non agli spigoli: sull'angolo
del Palazzo comunale c'è la torre dell'Orologio.

Guardie (prompt 3.1): logica pura in `Runtime/Guardie`. `CampoVisivo` dà la visibilità da 0 a 1 (cono principale che cala con la
distanza, coda dell'occhio, limiti sopra e sotto gli occhi, accovacciata, parte scoperta dai raggi; in attenzione le distanze crescono);
`Udito` e `CanaleRumori` (evento statico) portano i rumori; `RumoriPassi` li ricava dal movimento di Lucio (corsa a terra, atterraggi
dopo `VoloMinimo`; appeso non è in volo); `RondaGuardia` (tappe con sosta e imbardata); `PuntiRicerca`; `MacchinaGuardia` (stati
Tranquilla, Sospettosa, InAllerta, InCaccia, Ricerca guidati dal sospetto con isteresi, e `AzioneGuardia` per il corpo). Costanti in
`Generati/Config/ConfigGuardie`. In scena: `Guardia` (NavMeshAgent con `updateRotation` spento, raggi con i livelli `ostacoli` che
escludono "Giocatore" e "Guardie"), `BarraSospetto` (due quad Unlit girati verso la telecamera, colore con `MaterialPropertyBlock`),
`RumoriLucio` su Lucio (per ora solo nella piazza). `Editor/Guardie/CostruttorePiazzaGuardie` fa `Scene/PiazzaGuardie.unity` e la
NavMesh in `Generati/NavMesh` (`NavMeshSurface` sui collider figli, asset salvato con `CreateAsset`). Con `isStopped` l'agente frena
con la sua accelerazione: in caccia si ferma a `DistanzaCattura` più v²/2a, altrimenti finisce addosso a Lucio e lo spinge.

Folla e nascondigli (prompt 3.2): logica pura in `Runtime/Nascondigli` e `Runtime/Folla`. `RegoleOccultamento.Calcola` dà la
`Copertura` di Lucio, nell'ordine: acqua (immerso, o a galla nel colore di una vasca: `NascostoInAcqua`, usata anche da `MotoreNuoto`),
pozzo di luce (in qualsiasi posizione), tenda di un banco (solo accovacciato) e folla (almeno `MinimoGruppo` popolani entro
`RaggioGruppo` in pianta e `DislivelloGruppo` di quota, Lucio a terra, fermo o camminando fino a `VelocitaMassimaConfuso`). Tra i
popolani la camminata va al loro passo medio (`PassoInGruppo` → `IngressoMovimento.LimiteCamminata`): la camminata normale, 2,2 m/s,
non confonde. Costanti in `Generati/Config/ConfigOccultamento`. `ControlloreLucio.Occultamento.cs` la calcola a fine fotogramma
(`Copertura`, `Nascosto`, `PopolaniVicini`); la `Guardia` non vede Lucio nascosto e tiene `VisibilitaSenzaNascondigli` per le prove;
`AspettoOccultamento` scurisce la figura finché manca l'HUD. I nascondigli sono volumi `Nascondiglio` senza collider, come `Acqua`:
lo spazio dietro il piano dei banchi, chiuso dalle tende, e la parte del pozzo di luce a fianco dell'androne. Dall'androne la si vede
ancora in diagonale: lì nasconde la regola, non i muri. `GruppoFolla` muove una guida senza corpo (`PercorsoGruppo` sugli spigoli di
`NavMesh.CalculatePath`, tappe con sosta come la `RondaGuardia`) e manda ogni `Popolano` (NavMeshAgent con priorità 60, dopo le
guardie) al suo posto in cerchio (`FormazioneGruppo`, raggio 0,85 m: al centro c'è posto per Lucio); la guida aspetta chi resta
indietro. `Andatura` dà braccia, gambe e sobbalzo dalla strada fatta. Costanti in `Generati/Config/ConfigFolla`. I popolani stanno nel
livello "Folla": vista e udito delle guardie, NavMesh, telecamera e sensori del parkour ignorano guardie e popolani
(`LivelliGioco.Persone`); Lucio li urta e ha un `NavMeshObstacle` perché lo scansino. Piazza: `EdificiPiazza` (portici a sud e a ovest,
pozzo di luce a est con androne e pioli, ora `BlocchiPalestra.Pioli`), `BanchiPiazza`, `FollaPiazza` (quattro gruppi, seme fisso).
L'androne è più stretto della NavMesh (agenti di 0,5 m): le guardie non entrano nel pozzo.

Distrazioni (prompt 3.3): logica pura in `Runtime/Distrazioni`. Un `Rumore` con `Distrazione` porta il sospetto a
`ConfigGuardie.SospettoDaDistrazione` (tra sospettosa e allerta: la guardia guarda, poi va a controllare); in caccia la
`MacchinaGuardia` non ci bada, in ricerca va a vederla. Tra due rumori nello stesso fotogramma la `Guardia` tiene quello di Lucio.
`VoloLancio` (parabola esatta, `VelocitaIniziale` dall'imbardata e dal beccheggio della telecamera: più bassa, tiro più alto;
`Rimbalza` sui muri, `Appoggia` sui piani poco inclinati), `ScortaDistrazioni` (sassi, manciate, intervallo tra i lanci),
`RichiamoMonete` (chi accorre e il cerchio attorno alle monete) e `RaccoltaMonete` (accorre, raccoglie, finita), `CordaPanni`
(taglio dal gancio, caduta accelerata, `Mucchio` da muro a muro). Costanti in `Generati/Config/ConfigDistrazioni`. In scena:
`DistrazioniLucio` su Lucio (G sasso, Q monete, E taglia; solo `ATerra`), `Lanciato` (il volo cerca gli urti con un Linecast sui
livelli `ostacoli`, la primitiva non ha collider), `Popolano.Monete.cs` (il richiamato ignora il gruppo, che intanto lo aspetta, e si
china), `PanniStesi` (il rumore parte prima di accendere il mucchio, se no il mucchio fa da muro; il mucchio ha un `NavMeshObstacle`
che scava ed è spento nel builder, così non entra nella NavMesh). Piazza: `PanniPiazza` nel vicolo est, gancio girato l'angolo sulla
facciata di fuori. `TelecameraLucio.Orienta` gira la telecamera per le prove senza mouse.

Fuga e notorietà (prompt 3.4): logica pura in `Runtime/Notorieta`. `Notorieta` (punti da 0 al massimo, livelli alle `Soglie`, `Reato`
con i suoi punti, `StrappaBando` che senza testimoni abbassa e visto è un reato, `PagaCantastorie` con la `Borsa` di soldi, un bando
affisso per ogni strappo che serve per tornare a zero), `CacciaComune` (comincia con la prima guardia in caccia, si chiude dopo
`TempoFuga` secondi senza che una guardia in caccia lo veda o quando nessuna è più coinvolta), `Rinforzi` (1 + `RinforziPerLivello`
guardie, le libere più vicine in pianta) e `AffissioneBandi` (prima i mai strappati, poi i più vecchi). Costanti in
`Generati/Config/ConfigNotorieta`. In scena: `NotorietaLucio` su Lucio (testimone è una guardia con `UltimaVisibilita` almeno
`VisibilitaTestimone`, quindi i nascondigli valgono), `GestoreCaccia` in `LateUpdate`, dopo le guardie (avvistamento = reato all'inizio
della caccia, poi finché una in caccia lo vede `Guardia.Richiama` le coinvolte e i rinforzi sull'ultimo punto; chiusa, `Guardia.Calma`),
`AlboBandi` con i `Bando`, `Cantastorie`. E è comune: `Interazione` (registro statico, `Distanza` o -1, `Esegui`) per `PanniStesi`,
`Bando` e `Cantastorie`, e `InterazioniLucio` sceglie la più vicina (`SceltaInterazione`); `DistrazioniLucio` non legge più E. Reati
oggi: avvistato, sasso lanciato, corda tagliata, bando strappato; aggressione e uccisione aspettano il 4.1. Piazza: `NotorietaPiazza`
(sei bandi, cantastorie con panca e cartellone fuori dalle case sud, figura da `CostruttorePopolano.CreaFigura`).

Combattimento (prompt 4.1): logica pura in `Runtime/Combattimento`. `CombattenteLucio` (fasi Pronto, Anticipo, Recupero, Parata,
RecuperoParata, Schivata, Barcollo; le pressioni restano in memoria per `MemoriaComando`; le ricariche di attacco, parata e schivata
contano dall'inizio dell'azione; la parata ferma un colpo per la `FinestraParata` dell'arma e apre la `FinestraContrattacco`, in cui
l'attacco moltiplica il danno; la schivata è invulnerabile per `InvulnerabilitaSchivata`) e `CombattenteGuardia` (Attesa, Anticipo,
Recupero, Sbilanciata, Barcollo, Abbattuta: in attesa blocca i colpi semplici di Lucio davanti a sé nell'`AngoloDifesa`; mentre
carica non si ferma; parata da Lucio si sbilancia; colpita in attesa o in recupero barcolla, senza ripartire se già barcolla).
`TurniAttacco` dà il turno a una guardia pronta alla volta (prima chi non l'ha mai avuto o l'ha avuto meno di recente, poi la più
vicina), lo toglie quando il suo attacco finisce o lei esce, poi aspetta `PausaTraTurni`. `Colpo` e `SceltaBersaglio` (portata, arco,
dislivello, aggancio), `PoseCombattimento` (braccio, inclinazione, a terra). Costanti in `Generati/Config/ConfigCombattimento`
(pugnale rapido, il suo contrattacco abbatte una guardia sana; spada con più danno, portata e finestra di parata). In scena:
`CombattimentoLucio` su Lucio (F o clic sinistro attacca, R o clic destro para, Z schiva, X cambia arma; il clic che
riprende il cursore non attacca; si gira verso la guardia più vicina nell'arco della telecamera, se no tutto intorno; senza
direzione schiva lontano da chi attacca; reato Aggressione al primo colpo su una guardia, Uccisione all'abbattimento, visti dalle
altre), `ControlloreLucio.Combattimento.cs` (impegnato non cammina, la schivata muove il corpo, `Ferisci`, `Sconfitte`; chi combatte
non si nasconde), `Guardia.Combattimento.cs` (in caccia entro `DistanzaIngaggio` combatte: col turno si avvicina e carica, senza
resta a `DistanzaAttesa`; abbattuta spegne agente, collider e componente ed esce da `Guardia.Attive`), `GestoreCombattimento`
(ordine -50, prima di Lucio a -10 e delle guardie). Finito un attacco la guardia chiama `GestoreCombattimento.Fine` nello stesso
fotogramma: altrimenti, tornata pronta col turno, ricominciava subito e il turno non passava mai. `AspettoCombattimento` muove il
braccio con l'arma e sdraia le abbattute (`Editor/Guardie/ArmiCombattimento`). Per ora solo nella piazza di prova.

Attacchi silenziosi (prompt 4.2): logica pura in `Runtime/Combattimento`. `SceltaAttaccoFurtivo` sceglie su quale vittima `Ignara`
(non in caccia, non abbattuta) vale l'attacco e con quale dei tre tipi (`TipoAttaccoFurtivo`: vince DallAlto, poi DaNascondiglio, poi
DaDietro, e a parità di tipo la vittima più vicina in pianta): dall'alto serve `LucioFurtivo.InVolo` entro `RaggioDallAlto`, con un
dislivello tra `AltezzaMinimaDallAlto` e `AltezzaMassimaDallAlto`; da un nascondiglio `Nascosto` entro `RaggioDaNascondiglio` (4,5 m:
dal retro del banco alla ronda davanti sono 3,9); da dietro `PortataFurtiva` e `AngoloAlleSpalle`. `PostoDiLucio` lo mette a
`DistanzaDallaVittima` dietro le spalle della vittima. `ChiHaVisto` prende per ogni `Osservatore` il massimo fra la visibilità di
Lucio (nulla se nascosto) e quella della vittima, con le `ParteScoperta` date dai raggi, e fa testimone chi arriva a
`VisibilitaTestimoneFurtivo`. `SequenzaFurtiva` scande gli eventi (`Colpisce` e `Finito` una volta sola; dall'alto prima la
`DurataPiombata`), `PoseCombattimento` dà le pose (prono, chino sulla vittima). In scena `CombattimentoLucio` prova l'attacco
silenzioso prima del colpo normale (`AttacchiFurtivi`, `AttacchiVisti`, `UltimiTestimoni`, `UltimoTipo`): a `MomentoColpoFurtivo` la
vittima cade con qualunque salute, si contano i testimoni e, se ce ne sono, reato Uccisione e `Richiama` delle testimoni;
`ControlloreLucio.Combattimento.cs` ha `IniziaFurtivo` (spegne il CharacterController e fa `caduta.Interrompi`, così piombare da 9 m
non fa danno), `PortaA` e `FineFurtivo`; `Guardia.Furtivo.cs` ha `Afferra`, `AbbattiInSilenzio`, `Corpi` e `CercaCorpi`
(`VisibilitaCorpo`, `AltezzaCorpoATerra`, poi `MacchinaGuardia.TrovaCorpo` manda in ricerca e conta `CorpiTrovati`), e la vittima
afferrata non percepisce. Trappole trovate: F premuto senza una vittima a portata fa partire l'attacco normale, che ferma Lucio e gli
toglie l'accovacciata (nelle prove F si preme solo a portata); il balzo dal banco attraversa il piano del banco (nessun collider) e
lascia Lucio davanti, in piedi nella strada e non nascosto.

Attrezzi (prompt 4.3): logica pura in `Runtime/Attrezzi`. `RuotaAttrezzi` (Coltelli, Fumo, Rampino) e `ScortaAttrezzi` con
iniziali/massimi di `ConfigAttrezzi`, `Bottega` (prezzi, ricarica fino al massimo per quanto si paga). Il coltello parte con
`VoloColtello` (velocità dall'imbardata e dal beccheggio, gravità) e prende il primo busto toccato da `BersaglioColtello` (al raggio
del coltello si somma quello del corpo della guardia); `LancioBomba` dà l'alzo del fumo (più la telecamera guarda in basso, più il
tiro sale) e `BombaFumo` lascia una `NubeFumo` che acceca chi ha gli occhi dentro o la guarda attraverso. `StatoAccecamento` tiene
l'accecamento per la durata della nube più `AccecamentoResiduo`; `RegoleAccecamento` toglie vista, parata e attacco e fa rifiutare i
richiami delle compagne: così una guardia accecata passa in Ricerca dopo `TempoPerditaVista` anche con le altre in caccia. `MiraRampino`
sceglie l'`Appiglio` davanti entro `Corda.Portata` e `AngoloMiraMassimo`; `ColtelloLanciato`, `BombaFumo` e `Mercante` sono i
MonoBehaviour. In scena `AttrezziLucio` su Lucio (V usa, 1/2/3 e rotella scelgono; i coltelli partono anche in aria, il fumo solo a terra,
il rampino sale a `Corda.VelocitaSalita`), `ControlloreLucio.Rampino.cs` (corda `LineRenderer` dritta), `Mercante` con `Interazione` E;
`Editor/Guardie/AttrezziScena` monta tutto sia nella piazza sia in Bologna 1506, il mercante solo nella piazza. Prove:
`ProvaGuardie -prova attrezzo-coltello|fumo|rampino|rampino-vuoto|mercante|mercante-povero`, con scorta, soldi, accecate e
arrampicata nelle righe.

HUD (prompt 5.1): logica pura in `Runtime/Interfaccia` (`ConfigHud` con ampiezza bussola, margine e sospetto minimo,
colori delle categorie, `CalcoloBussola` con `SullaStriscia` su due file e separazione 0,17, `IndicatoreFuoriSchermo`, `TestoHud`)
e `HudLucio` sottile su `UIDocument` con pool di segni; albero e stile in `Dati/Interfaccia/Hud.uxml` e `Hud.uss` (carta,
inchiostro, capilettera, Noto Serif OFL in `Dati/Font`). `Editor/Interfaccia/CostruttoreHud` crea tema, PanelSettings e
l'oggetto "Hud" in `Generati/Interfaccia`; i builder lo chiamano prima del salvataggio. Bussola: nord = +z, est = +x,
punti da `MappaCitta` più i `SegnaleBussola` (il mercante in piazza); il segno si mostra solo dentro ampiezza e distanza.
Indicatori delle guardie solo fuori schermo, colore per `CategoriaIndicatore`.

Mappa, menu e salvataggio (prompt 5.2): la mappa è la pianta antica di `CostruttoreMappa` (`Generati/Mappa`, stile della veduta
vaticana, rosa dei venti a stella) con la nebbia ricostruita dalle torri osservate; `MappaLucio` (su `UIDocument`) la apre con M solo in
Bologna 1506 e `DisposizioneSegni` mette i nomi: ognuno largo quanto il suo testo (`LarghezzaCarattereSegni`, `AltezzaSegni`), chi non
sta su una fila scende sull'altra (`SfalsamentoSegni` più dell'altezza di un nome, se no le file si toccano), chi non sta da nessuna parte
si salta e `CentroInTela` non lo fa uscire dalla cornice. `Scene/MenuPrincipale.unity` è la prima nella build: pianta velata, Continua
attivo solo con un salvataggio che si legge (`MenuPrincipale.AggiornaContinua`, `StatoMenu`). Pausa (Esc), opzioni e mappa stanno in ogni
scena di gioco (`SchermateGioco`, `GestoreOpzioni`, `PannelloOpzioni`), i sottotitoli in `HudLucio`; UXML/USS in
`Dati/Interfaccia/{Menu,Pausa,Opzioni,Comandi,Taccuino}`. Salvataggio JSON v7 in `Runtime/Salvataggio`: `FileSalvataggio`
(migrazione del v1, del v4, del v5 e del v6, `.rotto`, `.vecchio`),
`FileOpzioni` v1, `PercorsiDati` per spostare la cartella dei dati. `GestoreOpzioni` clona il `PanelSettings` a runtime e lo
riassegna a tutti gli `UIDocument`: cambiarlo per la foto dell'HUD non deve ricostruire gli alberi, se no i riferimenti di `HudLucio`
restano stantii (la riassegnazione va fatta solo se il pannello è diverso).

Missioni (prompt 5.3): logica pura in `Runtime/Missioni`. `Missione` e `ObiettivoMissione` sono ScriptableObject (tipo Raggiungi,
Ascolta, Segui, Fuggi, Elimina, Ruba; bersaglio per id, raggio, durata, fallimenti); `AvanzamentoMissione` fa scorrere un obiettivo
alla volta e nel Segui perdere il bersaglio è `BersaglioPerso`; `GestoreMissione` legge il mondo (`Guardia`, `GestoreCaccia`,
`RegistroBersagli`, salute), manda i testi all'HUD, scrive id e indice nel `salvataggio.json` v7, con `Riprova`/`Riprendi` torna
all'obiettivo e all'inizio del Fuggi chiama `AvviaInseguimento` (tutte le guardie `Richiama`). `LuogoMissione` è un bersaglio fermo;
`PersonaggioMissione` è ser Anselmo (tappe, NavMeshAgent, sguardo); `RegolePercorso` dice che cammina solo dall'obiettivo Segui in poi,
quindi ai bandi aspetta anche dopo un Riprova o una ripresa; `LetturaMissione` con `ConfigMissioni.VisibilitaVisto` 0,25 decide
quando una guardia "lo ha visto". `PianoMissioneBologna` mette i bandi a 1,5 m dalla facciata del Podestà, l'arrivo davanti a una casa
dall'altra parte, i tetti della tintoria più vicina con Nerina, la partenza di Lucio sul colmo della casa vicina alla piazza (non
quella dell'arrivo) e il cammino di ser Anselmo lungo la facciata e giù per il lato ovest; le quattro ronde si cercano con una griglia
nel punto della piazza più lontano da bandi e cammino, a almeno `DistanzaVista` + `MargineRonde` (2 m; oggi 38,6 m), e il builder
rifiuta la scena se scendono sotto (`DistanzaMinimaRonde`). In scena `Editor/Missioni`: `CostruttoreMissioni` scrive l'asset
`Generati/Missioni/IlBando.asset`, `MissioneBologna` monta bandi (con il `Nascondiglio` dietro il cartello), ser Anselmo, Nerina,
quattro guardie, `GestoreCaccia` e `GestoreMissione` e cuoce la NavMesh della piazza in `Generati/NavMesh/Bologna1506.asset` (120×120 m).
`ControlloreLucio.PortaA` spegne il CharacterController per il teletrasporto e interrompe la misura della caduta: con il corpo acceso
lo spostamento non reggeva e il salto dal tetto contava come caduta. Prove: `unity` in batchmode con
`-executeMethod OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando -prova missione-bando|missione-avvistato|missione-perso|missione-fuga|missione-salvataggio
-uscita <file>`; la quinta vuole `-cartella-dati <cartella>`, le altre scrivono in `/tmp/ombre-prove-missioni/<prova>` (mai nel
salvataggio vero), e le foto dell'HUD vanno in /tmp/claude-1000 (`hud-missione-<prova>-<n>.png`).

Dialoghi (prompt 5.4): i testi stanno in `Dati/Dialoghi/<id>.json` (oggi `bando` e `nerina`), un oggetto con `id`, `personaggi`
(mappa id → nome mostrato), `iniziale` e `nodi`; ogni nodo ha `id`, `chi`, `testo`, `secondi` (> 0), `prossimo` (vuoto = fine) e al
massimo tre `scelte` con `testo` e `prossimo`. `LettoreDialoghi.Leggi` (Newtonsoft) lancia `FormatException` per id mancanti o doppi,
`chi` sconosciuto, `prossimo` inesistente, scelta senza uscita, nodo irraggiungibile, testo vuoto o più di tre scelte; un test legge
tutti i file della cartella e controlla che ogni `IdDialogo` di `MissioniDelGioco` abbia il suo. `Conversazione` è pura: le battute
senza scelte scorrono a tempo, `Salta` passa alla prossima, una battuta con scelte aspetta solo `Scegli`; eventi `BattutaCambiata` e
`Conclusa`. In scena `RegistaDialoghi` (`[DefaultExecutionOrder(-20)]`, così consuma E e 1/2/3 prima di `InterazioniLucio` e degli
attrezzi) prende i `TextAsset` dal builder `MissioneBologna` attraverso `RegistroDialoghi` (l'id è il nome del file; un file che non
si legge dà un `Debug.LogError` e nessun dialogo): E salta, 1/2/3 scelgono senza cambiare attrezzo, Lucio resta fermo solo sulle
scelte e il regista lo libera solo se l'ha fermato lui (non tocca la torre di osservazione). `RegoleDialoghi.SiMostra`: con i
sottotitoli spenti le battute senza scelte avanzano senza mostrarsi, le scelte e la battuta che le precede si vedono sempre. L'HUD
(`HudLucio.MostraBattuta`/`NascondiBattuta`) mette il nome in un cartiglio sopra la battuta e le scelte numerate sotto. Gli obiettivi:
`TipoObiettivo.Parla` finisce quando si conclude `IdDialogo`; un `Ascolta` con `IdDialogo` ignora la durata e finisce col dialogo,
che `GestoreMissione` avvia con Lucio nel raggio e interrompe quando esce (al rientro ricomincia); i conclusi arrivano in
`StatoMondoMissione.DialoghiConclusi` per un fotogramma (`RaccoltaDialoghi`). `ParlaCon` (E) sta su Nerina ed è attiva solo
sull'obiettivo Parla con quel dialogo (`RegoleParlaCon`). Il salvataggio è v6 (facoltativi compresi): un dialogo a metà ricomincia dall'obiettivo. Per
aggiungere un dialogo: il file `.json` in `Dati/Dialoghi`, l'`IdDialogo` nell'obiettivo, poi si ricostruiscono l'asset della missione e
la scena. Prova in più: `-prova dialogo-sottotitoli-spenti` (il bando scorre nascosto, le scelte di Nerina si vedono, missione riuscita).
Nel 5.4 `PersonaggioMissione.ImpostaOstacoli` riceve dal builder la maschera delle guardie (senza Lucio e le persone): con il default
il raggio dello sguardo colpiva la capsula di Lucio e ser Anselmo non lo vedeva mai.

Missione 2 (prompt 5.5): "La notte della fuga" (1 novembre 1506, ore 23) sta in `MissioniDelGioco.LaNotteDellaFuga`; `PianoMissioneFuga`
calcola cortile e studio davanti al Palazzo Bentivoglio, Ermes alle scuderie, il punto di tuffo sul Canale delle Moline e le vasche
dei tintori venti metri più avanti. Sette obiettivi: cortile, congedo da Ermes, furto del registro (novanta secondi), lettura,
fuga al canale con `InseguimentoAlFuggi = false`, tuffo e nuoto, dialogo con Nerina. `MissioneFuga` monta cortile, studio, tavolo,
`InterazioneFurto` sul registro, `ComparsaAllObiettivo` che accende gli uomini dell'Ordine all'obiettivo del furto, Nerina, cinque
guardie, lanterne (`Atmosfera_Fiamma` e `LuceNotturna`) e la NavMesh in `Generati/NavMesh/Bologna1506_Fuga.asset`. `AvvioMissione`
sceglie con `SceltaMissione` (`-missione <id>`, poi `Richiesta` del menu, poi il salvataggio, poi la prima), accende solo l'allestimento
della missione (radice, partenza, imbardata) e a missione riuscita salva la successiva a indice zero e ricarica dopo
`ConfigMissioni.DurataMessaggio` (4 s). `Missione.TempoLimite` vale per tutta la missione, `ObiettivoMissione.TempoLimite` per il
singolo obiettivo (nel furto 90 s, non serve elencare `TempoScaduto`); `Riprova`/`Riprendi` ripartono dall'obiettivo. Prove 5.5:
`~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando -prova fuga-furtiva|fuga-tempo|fuga-rumorosa|fuga-tuffo
-missione la-notte-della-fuga -cartella-dati <temp> -uscita <file>`; `-prova passaggio -cartella-dati <temp> -uscita <file>`
(parte dalla missione 1 e verifica il passaggio); `-prova fuga-foto -missione la-notte-della-fuga -cartella-dati <temp>
-foto /tmp/claude-1000/foto-fuga -uscita <file>` (scrive `01-strada-palazzo` ... `06-vasche-nerina`).

Missione 3 (prompt 5.5): "L'ingresso del papa" (11 novembre 1506, mattina) sta in `MissioniDelGioco.LIngressoDelPapa`;
`PianoMissioneIngresso` mette la partenza di Lucio davanti a Porta Maggiore, la folla, l'accoglienza sulla via, il vicolo della fuga e
Nerina, lungo il ramo di Strada Maggiore che entra dalla porta. Sei obiettivi: la folla (raggio 10 m), l'accoglienza (Ascolta con il
dialogo `accoglienza`), il pedinamento di Sassoferri (Segui, raggio 28 m), l'eliminazione dello stesso senza farlo vedere, la fuga nel
vicolo e il dialogo con Nerina (`nerina-papa`). Segui ed Elimina falliscono con `CondizioneFallimento.CorteoDisturbato` quando una
guardia insegue entro `RaggioCorteo` (25 m) dal papa: `DistanzaInseguitoriDalPapa` la riempie `GestoreMissione.LeggiMondo` dalla
minima sui `cercatori` (le guardie `Coinvolta`, non solo quella addosso a Lucio), e il papa glielo dà `GestoreMissione.ImpostaPapa`.
`MissioneIngresso` monta il corteo (il papa su una mula bianca, quattro figure avanti e quattro dietro che partono alla fine
dell'accoglienza con `AspettaIlSegui` e il passo lento di `PersonaggioMissione.ImpostaPasso`), Sassoferri che aspetta alla porta e poi
cammina su `PercorsoSassoferri`, la folla fitta e le cinque guardie del papa. La folla ferma sono 735 figure in 11 mesh (11 draw
call, senza collider né NavMeshAgent): restano `Popolano` perché `RegoleOccultamento` conta quei componenti entro 2,5 m. Le ombre del
portico sono un `Nascondiglio` ogni dodici metri; la NavMesh è `Generati/NavMesh/Bologna1506_Ingresso.asset`. Prove 5.5:
`~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando -prova papa-furtiva|papa-corteo|papa-rumorosa|papa-perso
-missione l-ingresso-del-papa -cartella-dati <temp> -uscita <file>`; `-prova papa-foto -missione l-ingresso-del-papa
-cartella-dati <temp> -foto /tmp/claude-1000/foto-papa -uscita <file>` (scrive `01-porta-folla`, `02-accoglienza`,
`03-corteo-strada`, `04-vicolo-nerina`, `05-corteo-dallalto`).

Missione 4 (prompt 5.7): "Il lume dell'Asinelli" (7 gennaio 1507, notte) sta in `MissioniDelGioco.IlLumeDellAsinelli`;
`PianoMissioneAsinelli` mette il cortile dietro San Petronio, Michelangelo alla bottega, Nerina oltre la rocchetta e la
cima a 97,2 m. Otto obiettivi: il cortile (Raggiungi, 5 m), l'ascolto di Michelangelo (Ascolta, 6 m, dialogo
`michelangelo`), Nerina alle Due Torri (4 m), la lezione degli attrezzi (Parla, dialogo `nerina-attrezzi`), la salita
(3 m), l'eliminazione di Gherardo, la fuga dalla cima e il dialogo dopo la discesa (`nerina-asinelli`).
`MissioneAsinelli` monta Michelangelo alla statua del papa abbozzata (materiale `Missione_Cera`, bottega e statua senza
collider), Nerina con le lanterne, la rocchetta e la salita a tratti: la torre è un blocco pieno, senza vano scala,
quindi si sale per tratti con la porta della rocchetta e tre pianerottoli fuori dal muro, ognuno aperto con E solo dopo
le guardie del tratto (`InterazioneScala`). Gherardo è una `Guardia` con `BersaglioGuardia` sulla cima; le lanterne di
ronda sono `LanternaDiRonda`/`LanternaRonda`/`SpegniLanterna`, con `ConfigLanterne`; i segnali di Gherardo (lanterne
grosse, raggio 28 m, intensità 5) non si spengono con la ronda. `SuggerimentiLucio` dice una volta sola i tasti degli
attrezzi (`SuggerimentiAttrezzi`) su `HudLucio`. In `Bologna 1506` Lucio ha `CombattimentoLucio` (F attacca, R para, Z
schiva, X cambia arma; la rumorosa è lecita). La notte è più leggibile in `ConfigAtmosfera` (luna 0,9 e lanterne 4,5/12 m,
vale anche per la missione 2). La NavMesh è `Generati/NavMesh/Bologna1506_Asinelli.asset`. Prove 5.7:
`~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando -prova asinelli-furtiva|asinelli-rumorosa|asinelli-perso -missione
il-lume-dell-asinelli -cartella-dati <temp> -uscita <file>`; `-prova asinelli-foto -missione il-lume-dell-asinelli
-cartella-dati <temp> -foto /tmp/claude-1000/foto-asinelli -uscita <file>` (scrive `01-cortile-michelangelo` ...
`06-dallalto`). I glifi del font si preriscaldano all'avvio (`CaratteriHud`, `HudLucio`) e la misura scrive le righe
`[Misura] lento`/`gc` (`DatiLento`).

Missione 5 (prompt 5.8): "Il Guasto" (5 maggio 1507, sera, ore 18) sta in `MissioniDelGioco.IlGuasto`;
`PianoMissioneGuasto` mette la folla e Marescotti in Strada San Donato davanti alla facciata (4 e 3 m), la partenza
10 m fuori e 6 m di lato, il cortile e lo studio della missione 2, cappella e serva a ±7 m nel cortile, le carte nello
studio, l'uscita sui tetti in fondo al palazzo e Nerina 8 m oltre, sul tetto della casa dopo; Ferracane esce 60 m dal
lato opposto. Sei obiettivi: la folla (Raggiungi, 10 m), l'arringa di Marescotti (Ascolta, 8 m, dialogo `marescotti`),
il cortile (15 m), "Salva ciò che puoi" (Raggiungi l'uscita, 6 m, `TempoLimite` 150 s), il Fuggi con
`NotorietaMassima` e Nerina (Parla, 3 m, `nerina-guasto`). I tre facoltativi (`cappella`, `serva`, `carte`, tipo
Ruba) valgono solo durante l'obiettivo del salvataggio e finiscono in `DatiSalvataggio.Facoltativi` (v4, per il conto
di Nerina del 5.11). `CrolliPalazzo` (puro) dà i quattro tratti: facciata 35 s, cortile 80, cappella 115, finale
150, con `Preavviso` 5 s e `DannoDaCrollo` 45; `ConfigGuasto` tiene anche polvere, fuoco e fumo leggeri per il Web,
che `CrolliPalazzoScena` accende in scena. `MissioneGuasto` (+ `.Aspetto`) monta folla (224 figure in una mesh sola),
Marescotti sul rialzo, i demolitori, i tre uomini di Ferracane, fuochi e fumo, le macerie della cappella, il
reliquiario dorato, la serva, il forziere, la salita con i pioli e il cammino dei tetti; la NavMesh è
`Generati/NavMesh/Bologna1506_Guasto.asset` (82×82 m). Trappole: il palazzo generato dalla città è un blocco pieno,
senza stanze, quindi cappella, serva e carte stanno nel cortile e non dentro il corpo del palazzo; `CalendarioCitta`
restava al 20 ottobre 1506 (la prima missione) e alle 18 di ottobre il sole era già sotto l'orizzonte, per cui ora
`Missione.Giorno` lo imposta `AvvioMissione` e la prova foto ferma l'orologio alle 18 (con `MinutiPerSecondo` 1
arrivava alle 19:55); `AvvioMissione` consuma `-missione` al primo caricamento, quindi `passaggio-guasto` lo passa
una volta sola e deve vedere la scena ricaricata partire dal salvataggio; la prova della salita mette Lucio a 0,55 m
dal primo piolo, dentro `RaggioPresa` (0,6 m), altrimenti il salto non prende. Prove 5.8:
`~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando -prova guasto-tutto|guasto-nessuno|guasto-crollo|guasto-tempo
-missione il-guasto -cartella-dati <temp> -uscita <file>`; `-prova passaggio-guasto -missione il-lume-dell-asinelli
-cartella-dati <temp> -uscita <file>`; `-prova guasto-foto -missione il-guasto -cartella-dati <temp> -foto
/tmp/claude-1000/foto-guasto -uscita <file>` (sette foto, `00-facciata` ... `06-nerina`).

Missione 6 (prompt 5.9): "Il banco di Torrani" (15 giugno 1510, mattina, ore 10) sta in `MissioniDelGioco.IlBancoDiTorrani`;
`PianoMissioneTorrani` mette Bice 6,5 m davanti alla facciata di San Petronio (il canto 3 m di lato), il banco a metà del Mercato
di Mezzo (al massimo 12 m dalla metà), Lucio in piazza ad almeno 20 m, Guarnaschi due banchi più avanti e Nerina sul colmo della
casa più vicina. Sei obiettivi: parlare a Bice (`bice-lettere`), la folla (Raggiungi, 8 m), rubare le lettere, portarle a Bice
(Raggiungi, 4 m, `SenzaInseguitori`: aspetta che nessuna guardia insegua e l'HUD mostra l'avviso), il canto (Ascolta, 6 m,
`bice-canto`, `CantoDiBice`) e Nerina sul tetto (`nerina-torrani`). Il facoltativo `guarnaschi` (Elimina, dal secondo al terzo
obiettivo) conta in `StatoMondoMissione.BersagliAbbattuti`, che `FacoltativiMissione` legge. `MissioneTorrani` monta Bice e il
gradino del canto, il banco con le tende e il nascondiglio dietro il piano, Torrani, Guarnaschi come `Guardia` con
`BersaglioGuardia`, 19 popolani mobili in gruppi e 22 figure ferme in 10 mesh, quattro guardie (una al banco, tre di ronda),
Nerina, le distrazioni e la NavMesh `Generati/NavMesh/Bologna1506_Torrani.asset` (116 vertici). `CantoDiBice` lega
`AvanzamentoMissione` e `Notorieta`: a obiettivo concluso cala i punti una volta sola, anche dopo un Riprova o una ripresa.
Trappole: il banco della città lì è contro la casa e non ha il retro, quindi `MissioneTorrani` toglie lo stallo e mette il suo
un metro più avanti nella strada; la guardia del banco sta di lato (di faccia coprirebbe Torrani); le figure ferme restano
`Popolano` perché è contando quei componenti che Lucio si confonde nella folla; senza `GestoreCombattimento` le guardie in
caccia non attaccano; le prove stanno ad almeno 6 m dal banco perché le lettere non si prendano da fuori. Rilanciate dopo le
modifiche a `GestoreMissione` e `ProvaMissione.cs`: `missione-bando`, `fuga-furtiva`, `papa-furtiva` e `asinelli-furtiva`,
tutte `ESITO ok`. Prove 5.9: `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log>
-executeMethod OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando -prova torrani-furtiva|torrani-rumorosa|torrani-sconfitta
|torrani-salvataggio -missione il-banco-di-torrani -cartella-dati <temp> -uscita <file>`; `-prova passaggio-torrani -missione
il-guasto -cartella-dati <temp> -uscita <file>`; `-prova torrani-foto -missione il-banco-di-torrani -cartella-dati <temp>
-foto /tmp/claude-1000/foto-torrani -uscita <file>` (sette foto, `01-piazza-bice` ... `07-dallalto`).

Missione 7 (prompt 5.10): "Il ritorno" in due parti salvate a parte, `MissioniDelGioco.IlRitornoRocca` (`il-ritorno-rocca`,
27 maggio 1511, ore 15) e `IlRitornoStatua` (`il-ritorno-statua`, 30 dicembre 1511, ore 13), in `MissioniDelGioco.Ritorno.cs`.
Parte A: folla ai ruderi della rocca di Galliera, capopopolo (`ritorno-rocca`), duello di Ferracane, fuga e Nerina
(`nerina-ritorno-rocca`); parte B: piazza piena, caduta della statua (`caduta-statua`), ponteggi, Torrani, fuga e Nerina
(`nerina-ritorno-statua`). `RegoleDuello` è il duello puro (Ferracane para tutto fuori dall'apertura, si sbilancia quando Lucio
gli para un colpo per `AperturaDuellante`, cade dopo `ContrattacchiPerVincerlo` contrattacchi, rifiuta il furtivo); in scena
`DuellanteFerracane` è una `Guardia` dietro `IDuellante`, che la guardia consulta al posto delle sue regole. `CadutaStatua`
oscilla, si stacca, scende ruotando e dà `Impatto` una volta sola; `StatuaCheCade` la posa e fa la polvere. `PonteggiSanPetronio`
dà pianerottoli a passi non più alti di `PassoPonteggi`, traverse a metà dove il salto non arriverebbe e appigli sul bordo esterno
delle assi, con la sommità solo in cima. `MissioneRitornoRocca`/`MissioneRitornoStatua` (pezzi comuni in `MissioniRitorno`) li
montano con le NavMesh `Bologna1506_RitornoRocca` e `Bologna1506_RitornoStatua`; li chiama `CostruttoreBologna`. `GestoreCombattimento`
ora sta in tutte le missioni, non solo nella piazza. Trappole: senza `ObiettivoMissione.DislivelloMassimo` il `Raggiungi` dei
ponteggi si chiudeva già da terra; l'appiglio in cima sta sul bordo dell'asse, non al centro; le foto delle prove vanno scattate
prima della caduta della statua, e la `06` chiude l'obiettivo dei ponteggi appena arrivati in cima. Prove 5.10:
`~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando -prova ritorno-rocca|ritorno-furtivo-rifiutato|ritorno-sconfitta
-missione il-ritorno-rocca -cartella-dati <temp> -uscita <file>`; `-prova ritorno-statua|ritorno-salvataggio -missione
il-ritorno-statua -cartella-dati <temp> -uscita <file>`; `-prova passaggio-ritorno -missione il-banco-di-torrani -cartella-dati
<temp> -uscita <file>` (6 → 7A → 7B); `-prova ritorno-foto -missione il-ritorno-rocca -cartella-dati <temp> -foto
/tmp/claude-1000/foto-ritorno -uscita <file>` (otto foto, le prime due della rocca, poi passa da sola alla 7B).

Conto di Nerina ed epilogo (prompt 5.11): `Dati/conto-nerina.json` ha una regola per ognuna delle nove voci di
`MissioniDelGioco.Ordine`, con momenti `scelta`, `facoltativo`, `senza-caccia` e `solo-bersaglio` (in italiano nei dati, tradotti da
`ConvertitoreTipoMomento`) e i loro pesi interi; `LettoreConto` lo valida tutto prima della partita (missioni fuori ordine o doppie,
dialoghi e nodi che non esistono, facoltativi che la missione non ha, obiettivi fuori intervallo, battute vuote). Logica pura in
`Runtime/Conto`: `FattiMissione` raccoglie i nodi raggiunti, i facoltativi, gli obiettivi con una guardia in caccia e le guardie
abbattute non bersaglio, ognuno con l'obiettivo in cui è successo; `ContoNerina` valuta (`scelta`/`facoltativo` valgono il peso solo se
presi, `senza-caccia` e `solo-bersaglio` valgono +peso o −peso), somma le missioni e sceglie la battuta con le soglie di
`ConfigConto` (totale alto da 8, basso fino a 0; momento alto da 2, basso fino a −1, `DurataBattutaConto` 8 s). In scena
`GestoreMissione.ImpostaConto` legge e valida una volta sola, `AggiornaFatti` legge il mondo (`SuNodo` da `RegistaDialoghi.NodoRaggiunto`,
`SuFacoltativo`, `EraBersaglio` dai bersagli `Elimina` della missione), a riuscita mostra la battuta di Nerina all'HUD e allunga la
riuscita (`SecondiRiuscita`, che `AvvioMissione` aspetta prima di ricaricare). Il salvataggio è v6: `Conto` in `DatiSalvataggio`
(missione → momento → valore), `ContoUniti` sostituisce intero il conto di una missione rigiocata e `RipulisciConto` scarta id vuoti o
doppi; dalla v4 i momenti `facoltativo` si ricavano dai facoltativi salvati (`ContoNerina.DaFacoltativi`), gli altri no. Trappole: un
file v4 letto senza le regole del conto non si riscrive (`FileSalvataggio` lo lascia migrare al gestore, che le regole le ha), se no i
pesi dei facoltativi si perdono per sempre; `ParlaCon` ha `dalObiettivo` perché nell'epilogo il dialogo lo sceglie il conto e non il
file della missione (con l'id fisso `RegoleParlaCon.Attiva` diceva di no, `Distanza` dava -1 e E non faceva partire niente);
`TieniFinoA` scarta i fatti dell'obiettivo ripreso, così un Riprova non conta due volte.

L'epilogo, missione 8 (prompt 5.11): `MissioniDelGioco.Epilogo()` (`l-epilogo`, 13 giugno 1512, sera, ore 20, `InseguimentoAlFuggi`
spento) con tre obiettivi: le vasche dei tintori (8 m), Nerina (Parla, 3 m, dialogo deciso dal giudizio) e il bersaglio "destino" (4 m).
`RegoleEpilogo` sceglie `epilogo-alto`/`epilogo-basso` dal giudizio (pari = alto), l'esito dai nodi `parti`/`resta` del dialogo, e dà la
Compagnia (solo con giudizio alto) e i cavalli (due o uno); i quattro testi finali stanno in `Dati/finali-epilogo.json`
(`LettoreFinali`), e `GestoreMissione.PreparaFinale` aggiunge il conto dell'epilogo ai dati prima di calcolare il giudizio. Senza
successiva, `AvvioMissione.FineDelGioco` salva l'epilogo a indice zero (Continua lo rigioca) e apre i titoli. In scena
`PianoMissioneEpilogo` calcola vasche, Nerina, Compagnia, fratelli, cavalli, insegne e i due destini; `MissioneEpilogo` monta la
Compagnia del Portico in una mesh sola e spenta, i fratelli Annibale ed Ermes con i cavalli, le lanterne se è sera (ore 20 ≥
`ConfigEpilogo.OraSera`), `CompagniaEpilogo` (accende Compagnia e cavalli secondo il conto) e `DestinoEpilogo` (sposta il bersaglio).
Nessuna guardia e nessuna NavMesh. Titoli di coda: logica pura in `Runtime/Conto/TitoliDiCoda.cs` (`TitoliDiCoda.Righe` dal markdown,
`Scorrimento`, `FasiTitoli` con testo finale, dissolvenza e inizio dei crediti), scena in `Runtime/Interfaccia/TitoliCoda.cs` con
`Dati/Interfaccia/Titoli.uxml` e `Titoli.uss`; `Editor/Interfaccia/CostruttoreTitoli` copia `Docs/crediti.md` in
`Generati/Titoli/Crediti.txt` (fuori da git) e monta il documento nella scena comune, con i tempi da `ConfigEpilogo`. Trappole: il
testo finale sta in un velo assoluto a tutto schermo (`-unity-text-align: middle-center`), non nella colonna dei crediti, se no i
crediti gli salgono sopra; Esc/E durante il testo passa ai crediti e durante i crediti va al menu, e il testo sparisce (`display:
none`) appena partono; la finestra dei crediti resta `visibility: hidden` durante il testo per avere l'altezza già misurata, se no il
primo fotogramma dei crediti salta.
Prove 5.11: `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando -prova epilogo-parti|epilogo-resta|epilogo-salvataggio -missione l-epilogo
-cartella-dati <temp> -uscita <file>`; `-prova epilogo-conto-alto|epilogo-conto-basso -missione il-ritorno-statua -cartella-dati
<temp> -uscita <file>` (il conto nasce dalla 7B giocata con caccia o senza); `-prova epilogo-foto -missione l-epilogo -cartella-dati
<temp> -foto /tmp/claude-1000/foto-epilogo -uscita <file>` (sei foto, `01-partenza` ... `06-titoli-coda`).

Capitoli, comandi e prima ora (prompt 5.12): logica pura in `Runtime/Missioni/Capitoli.cs` (`Sbloccate` dà la prima missione sempre e
quelle fino alla missione in corso più `MissioniSbloccate`; `Sblocca` aggiunge senza mai togliere; `IndiceDiPartenza` zero dal menu,
l'indice salvato per Continua) e in `Runtime/Comandi`: `ElencoComandi` legge i tasti dalla mappa vera dell'Input System (un'azione senza
etichetta è un errore), `SuggerimentiTasti` tiene la maschera degli `Abilita` visti e la coda con l'intervallo di
`ConfigHud.IntervalloTraSuggerimenti`, `RegoleSuggerimenti.PrimaNonVista` decide l'ordine. Menu: `MenuPrincipale.ApriCapitoli` (la voce è
"apri-capitoli", il velo "capitoli"), `ScegliCapitolo` mette `AvvioMissione.Richiesta` e `DallInizio`; l'interruttore "sblocca tutto"
scrive `DatiOpzioni.SbloccaTutto` (in `opzioni.json`, non nel salvataggio). Pausa e menu hanno `PannelloComandi` (UXML `Comandi`, due
colonne per stare in 1280x720); `SchermateGioco.ApriComandi` lo apre sopra la pausa e Indietro torna alla pausa. Salvataggio v6:
`MissioniSbloccate` e `SuggerimentiVisti` in `DatiSalvataggio`, migrazione dalla 5 (capitoli fino alla missione in corso, nessun
suggerimento visto) e fusione in `CodiceSalvataggio` (suggerimenti in OR). `SuggerimentiScena` su Lucio legge il mondo e mostra il primo
non visto: Muoversi e Guardarsi dopo `AttesaIniziale` 2 s, guardia sospettosa → Accovacciata e Nascondersi, tetto o ostacolo davanti →
CorsaLibera e Salto, nascondiglio vicino o obiettivo Ascolta/Segui → Accovacciata e Nascondersi, Interagisci, Distrazioni (guardia
tranquilla e sassi), Mappa a 60 s o dopo una torre, Attrezzi solo da `DaMissioneConAttrezzi` (dalla 4) o in caccia con la scorta.
Bussola e mappa indicano l'obiettivo (`CalcoloBussola.CalcolaObiettivo` senza tetto di distanza, `ObiettivoMissione.MostraSullaBussola`,
`GestoreMissione.PosizioneObiettivo`). `AvvioMissione` orienta la telecamera all'imbardata (`ImbardataDiPartenza` punta bandi e centro
piazza) e sblocca il capitolo al primo `Update`, quando il gestore ha già letto le regole del conto, così non riscrive un v4 senza conto.
Trappole: nella missione 4 Lucio parte dentro i raggi dei primi due obiettivi, quindi le prove leggono `GestoreMissione.IndiceDiAvvio` e
non l'indice corrente; Z schiva (non più Alt sinistro). Prove 5.12: `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath .
-logFile <log> -executeMethod OmbreDiBologna.Editor.ProvaGuardie.DaRigaDiComando -prova capitoli|comandi -cartella-dati <temp> -uscita
<file>` (menu e pausa, foto in /tmp/claude-1000) e `... ProvaMissione.DaRigaDiComando -prova prima-ora -missione il-bando -cartella-dati
<temp> -foto /tmp/claude-1000/foto-prima-ora -uscita <file>` (otto foto, `01-primo-fotogramma` ... `08-missione-riuscita`).

Taccuino dei luoghi (prompt 7.1): logica pura in `Runtime/Taccuino` (`SchedaLuogo` con `EpocaLuogo` e `FattoLuogo`,
`ScoperteTaccuino` che scopre una volta sola e si esporta in ordine alfabetico, `RegoleTaccuino.SecondiConRiga`/`RigaOggi`,
`RiferimentiTaccuino.Risolvi` dai nomi ai posti in pianta, `SegniTaccuino.DaMostrare` per i rombi sulla mappa,
`TestiTaccuino.Voci`/`Componi` per l'elenco e la scheda). I testi stanno in `Dati/Luoghi/<id>.json` (tredici schede, una per luogo di
`Docs/design.md`), un oggetto con `id` uguale al nome del file, `nome`, `riferimenti` (nomi esatti di luoghi, torri, campanili,
porte, piazze, strade e canali, "Mercato di Mezzo" compreso), `raggioScoperta`, `epoche` (`dal`/`al` in AAAA, AAAA-MM o AAAA-MM-GG e
`testo`), `fatti` (`testo` e `fonte`, sigla di `Docs/storia-1506.md`), `oggi`, `oggiBreve` (al massimo
`LettoreTaccuino.MassimoOggiBreve` 140 caratteri: la riga "Oggi puoi vedere ..."), `inventato` e `principaleDi` (id delle missioni).
`LettoreTaccuino.Leggi` ferma con `FormatException` id, nome, riferimenti, raggio, epoche, fatti, oggi, inventato o `oggiBreve`
mancanti, date illeggibili o rovesciate e testi troppo lunghi; `ControllaFonti` vuole ogni sigla citata nel testo di
`Docs/storia-1506.md`, e `DatiTaccuinoTest` legge tutti i file della cartella (nome = id, fonti esistenti, i tredici luoghi di design,
un solo luogo principale per missione, un'epoca per il 1506). Costanti in `Generati/Config/ConfigTaccuino` (`IntervalloScoperta`
0,5 s, `DurataAvviso` 3 s, `SecondiRigaOggi` 6 s). In scena `Editor/Taccuino/CostruttoreTaccuino` legge e valida le schede una volta
sola, risolve i riferimenti con i posti che gli dà il builder e monta `TaccuinoLucio` su Lucio: i `PostiTaccuino` di
`CostruttoreBologna` sono luoghi, torri, campanili, porte e il baricentro del pezzo più lungo di piazze, strade e canali, e i nomi
che la pianta non conosce finiscono nel resoconto (devono essere zero); nelle scene di prova i posti sono vuoti. `TaccuinoLucio`
ogni mezzo secondo scopre i luoghi nel cui raggio sta Lucio e, ascoltando `MappaCitta.Osservata`, quelli entro il raggio della cima
di una torre osservata; ogni nuova scoperta mostra all'HUD "Nel taccuino: <nome>" (`HudLucio.MostraAvviso`, avviso
`.fila-avviso`/`.avviso` in `Hud.uxml`), manda l'evento `Scoperto` e salva. `PannelloTaccuino` (`Dati/Interfaccia/Taccuino.uxml` e
`.uss`) sta su un `UIDocument` e mostra a sinistra l'elenco — i luoghi non visitati senza nome (`TestiTaccuino.NonScoperto`), con la
voce scelta segnata — e a destra la scheda con "Com'era" alla data di `CalendarioCitta`, i fatti, "Oggi a Bologna", "Nel gioco è
inventato" e le fonti in fondo; `SchermateGioco.ApriTaccuino` lo apre dalla pausa e dalla mappa (`MappaLucio.TaccuinoRichiesto`,
pulsante "Taccuino" in `Pausa.uxml` e `Mappa.uxml`) e Indietro torna da dove si è arrivati. `MappaLucio` disegna i rombi
`.segno--taccuino` dei soli luoghi scoperti. A missione riuscita `GestoreMissione` legge `TaccuinoLucio.RigaOggi`
(`RegoleTaccuino.RigaOggi`), aspetta la battuta del conto e mostra la riga "Oggi puoi vedere ..." per `SecondiRigaOggi`;
`SecondiRiuscita` comprende anche quella, se no `AvvioMissione` ricaricherebbe la scena prima che si legga. Il salvataggio è v7 con
`LuoghiScoperti` (in ordine alfabetico, fusi con `Unione` in `CodiceSalvataggio` e scritti anche da `SalvataggioGioco` a ogni
scoperta), migrazione dalla 6 senza luoghi. Trappole: l'avviso sta sotto la bussola dentro `.fila-avviso` (con `left: 50%` e
`translate: -50%` restava spostato a sinistra quando il testo cambiava lunghezza), e a 118 px la riga "Oggi puoi vedere ..." copriva
la bussola; l'Asinelli in scena ha il raggio massimo della config (1200 m) e da lassù scopre tutti i luoghi, quindi `taccuino-pianta`
prova la regola con un'osservazione simulata da 250 m e solo dopo quella vera. Prove 7.1:
`~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
OmbreDiBologna.Editor.ProvaGuardie.DaRigaDiComando -prova taccuino|taccuino-pianta -cartella-dati <temp> -foto <cartella> -uscita
<file>` (pausa e taccuino, mappa e rombi) e la riga "Oggi puoi vedere ..." controllata da `missione-bando`
(`Editor/Missioni/ProvaMissione.Taccuino.cs`).
Prove 8.2: `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod OmbreDiBologna.Editor.ProvaGuardie.DaRigaDiComando -prova caricamento -cartella-dati <temp> [-foto <cartella>] -uscita <file>` (velo di caricamento dal menu a Bologna 1506, foto con il velo e a scena pronta).

Build Web (prompt 5.6): `Editor/Build/BuildGioco` ha il menu "Ombre/Build/Web" e "Ombre/Build/Linux" e i metodi per il batchmode
(`CostruisciWeb`, `CostruisciLinux`); la Web comprime in Brotli con Decompression Fallback (dall'8.2; `Decompression Fallback` perché
itch.io non manda gli header), esce in `Build/Web` e lascia in `Build/OmbreDiBologna-Web.zip` lo ZIP con `index.html` alla radice
(`ImpostazioniBuild`). Il modulo Web dell'Editor si installa con `unity install-modules --editor-version 6000.3.29f1 -m webgl`. In
`Runtime/Web`: `Piattaforma` (sul Web il pulsante Esci sparisce, `Application.Quit` non fa nulla), `ParametriUrl`/`RichiestaUrl`
(`?missione=<id>` letto una volta sola al caricamento), `MisuraRichiesta`/`MisuraPrestazioni` (con `?misura=1`, o `-misura`, righe
`[Misura]` in console ogni 5 s per 60 s con la telecamera che gira), `PersistenzaMisura` e `MemoriaBrowser`; i file di
`persistentDataPath` stanno in IndexedDB e `SincronizzaFile.jslib` (`SincronizzazioneFile`) chiama `FS.syncfs` dopo ogni scrittura di
`FileJson`, se no spariscono al ricaricamento della pagina. Nel browser Esc toglie il blocco del puntatore senza che il gioco riceva
il tasto: `RegoleCursore.ApriPausa` apre la pausa se il blocco cade da solo, e un clic lo riprende. Nella build l'agente nativo
nasceva prima che la `NavMeshSurface` dell'allestimento registrasse i dati ("Failed to create agent", guardie ferme): i builder
salvano gli agenti spenti e `AgenteNavMesh.Riaggancia` li accende nello `Start` (`Prepara` nell'`Awake` è la rete di sicurezza). I
numeri della misura, i tetti per le prossime missioni e i problemi aperti stanno in `Docs/contest-2027.md` (sezione "Build Web").

Peso e caricamento (prompt 8.2): `BuildGioco.ApplicaImpostazioniWeb` imposta prima di ogni build Web, dalle costanti di
`ImpostazioniBuild`, Brotli col fallback, cache dei dati, stripping gestito High, IL2CPP `OptimizeSize`, eccezioni lanciate a mano e
stripping del motore, più la pagina `PROJECT:OmbreDiBologna` (`Assets/WebGLTemplates/OmbreDiBologna`: carta, barra e "Scarico la
città… / Preparo la città…"; `misura-web.sh` cerca la finestra col titolo "Ombre di Bologna"). Con lo stripping High il gioco vive di
`Assets/OmbreDiBologna/link.xml`, che preserva gli assembly OmbreDiBologna, Newtonsoft.Json e Unity.InputSystem: i DTO di salvataggio,
opzioni, dialoghi, conto e taccuino si riempiono per riflessione e le prove in Editor non vedono lo stripping (si vede solo nella
console del browser). Tolti visualscripting, timeline, collab-proxy e multiplayer.center. Le mesh unite solo visive si salvano non
leggibili (`ArchivioMeshUnite.Salva(..., leggibile)`, `UploadMeshData(true)`, `m_IsReadable: 0`); restano leggibili le `_Collisioni` e
il suolo, che è anche MeshCollider. `PiantaBologna` è DXT5 a 2048 senza copia per la CPU. Abbassare la qualità Vorbis o passare la
musica a mono non cambia il peso nel Web (provato e tolto). In gioco i cambi di scena passano da `SchermataCaricamento.Carica` (velo
`Caricamento.uxml`, barra da `AvanzamentoCaricamento`, `LoadSceneAsync`; l'oggetto "Caricamento" sta in MenuPrincipale e Bologna 1506
e si porta dietro con `DontDestroyOnLoad`); senza l'oggetto, nelle scene di prova, carica in modo sincrono. `Strumenti/servi-build.py
[--mbit 20]` serve `Build/Web` su localhost:8765 con la banda limitata e scrive byte e secondi di ogni file.
Trappola delle misure: con un profilo nuovo Brave Origin apre la sua schermata di benvenuto e non carica l'indirizzo (anche in
headless): prima di aprirlo scrivi `{"brave":{"origin":{"free_tier_accepted":true}}}` nel `Local State` del profilo e passalo con
`PROFILO=<cartella>` a `misura-web.sh`; un profilo nuovo per ogni misura, se no la cache di Unity salta lo scaricamento.

Profilo e bilancio (prompt 8.1): logica in `Runtime/Web`. `ContatoriProfilo` dà i tredici contatori (draw call, SetPass, batch,
triangoli in migliaia, vertici, ombre, GC in kB, memoria totale e riservata, texture, mesh, audio, animazioni); `LettoreContatori`
li legge a ogni fotogramma con `ProfilerRecorder` e chi non c'è resta `nd`. `ProfiloFotogrammi` fa la riga TSV di ogni secondo (fps,
ms, tempi CPU e GPU, `gpuSyncMs`); `QualitaProfilo` legge `ProjectSettings/QualitySettings.asset` come testo; `ConfigProfilo` dà
durata 30 s, attesa 3 s, 20 gradi al secondo, RenderTexture 1280x720. La riga `[Misura]` della build Web porta i contatori coi
massimi di 5 s (`dc= dcMax= triK= …`); nella build di rilascio GC, texture e mesh danno `nd`. `?missione=menu` e `-missione menu`
(`MisuraRichiesta.Menu`) misurano il `MenuPrincipale`, senza telecamera da girare. La prova `-prova profilo -missione <id|menu>
[-larghezza -altezza -qualita <nome>]` (`ProvaMissione.Profilo.cs` e `.Renderer.cs`) usa il livello del Web, «Mobile», mentre
l'Editor da solo sta su «PC» con quattro cascate; in batchmode la telecamera non disegna e la prova rende in una RenderTexture
(l'HUD nella sua), così draw call e triangoli sono veri; i tempi CPU e GPU vengono da FrameTimingManager (per questo `enableFrameTimingStats` resta acceso nel progetto: sul Web non ha effetto), poi da `gpuSyncMs` (stima), se
no `nd`. Scrive il TSV in `-uscita` e a metà misura `<uscita>.renderer.tsv` (luci, pipeline e qualità, famiglie e renderer con
triangoli e ombre); l'ESITO è `no` se draw call e triangoli sono a zero. `ResocontoRenderer` e `PesoPerCartella` sono puri; il
secondo scrive `Build/peso-per-cartella.tsv` a fine build Web, e il menu "Ombre/Build/Peso per cartella dall'ultima build" lo rifà
da `Library/LastBuild.buildreport`. `Strumenti/misura-web.sh` apre la build su localhost:8765 in Brave e salva la console; con
`--finestra` riporta davanti la finestra con `hyprctl dispatch focuswindow` ogni 5 s (su Hyprland restava su un altro workspace a 1
fps), e la misura non vale se intanto si usa il PC o un'altra sessione pilota Brave; `Strumenti/riassumi-misura.py` riduce i log a
fps, heap, contatori e righe `[Misura] lento`/`gc`. `ControlloNavMesh` ferma i builder e con lui è stato corretto il Guasto:
`PianoMissioneGuasto.AreaNavMesh` prende il riquadro dai punti (un riquadro fisso lasciava fuori Ferracane), `CamminoDeiTetti` e
`RondaSuiTetti` mettono alla stessa quota l'uomo di ronda sui tetti; trappola: il piano invisibile da cui si cuoce la NavMesh va
tolto dopo la cottura, se no resta un pavimento invisibile a 18 m (`ColliderInvisibili`).

Altezze (prompt 6.1): `Dati/altezze-1506.tsv` ha altezza nel 1506 e di oggi, piani, fonte e certezza per luoghi, torri,
campanili, porte e categorie di edificio (stessi nomi degli altri .tsv); `Docs/altezze-1506.md` spiega fonti, incertezze e la scala.
`Editor/Altezze/MisuraScala` (`-executeMethod OmbreDiBologna.Editor.MisuraScala.DaRigaDiComando -uscita <file.tsv>`) misura nella
scena costruita larghezza tra facciate e altezza delle gronde lungo le strade e Piazza Maggiore; logica in `Runtime/Altezze`.

Altezze nel gioco (prompt 6.2, fatto l'8 dicembre 2026: scene ricostruite, 1417 test, 18 prove di missione con `ESITO ok`,
foto prima/dopo; restano la misura Web nel browser con l'utente presente, le prove di parkour/tuffi/torri in `ProvaBologna`
e il sottotetto nelle scene di prova, elenco in `Docs/altezze-1506.md`): pianta a grandezza vera (`ConfigPianta.Scala` = 1)
e altezze vere. `Dati/altezze-1506.tsv` è l'unica fonte: `LettoreAltezze` lo
valida, `ControlloAltezze` (`EdificiDaFile`) lo confronta con luoghi, torri, campanili e porte (riga, tipo, stessa altezza dove
l'altro file la ripete). `AltezzeCase` dà piano terra, piano alto e sottotetto (nuovo `ConfigCitta.AltezzaSottotetto`, con il
suo marcapiano e appiglio) e i piani per `ZonaAltezza` (canali entro 15 m, strade maggiori di `ConfigAltezze.StradeMaggiori`,
mura da `SogliaMura`, centro); `ContestoBologna.ZonaDi` la sceglie e `DisposizioneBologna.Disponi` vuole `AltezzeCase` e
`ConfigAltezze` e rifiuta una `ConfigCitta` senza `Applica`. `AltezzeOpere` (casseri, torresotti, mulini, casotti, mura, Grada),
`AltezzeLuoghi` (altezza dalla riga; San Petronio ha i muri sotto il colmo) e `ConfrontoAltezze` (ogni casa, angolo e torre
contro la riga, tolleranza per certezza in `ConfigAltezze`). Nel builder `Editor/Altezze/AltezzeBologna` legge e controlla il file
all'avvio e dà copie di `ConfigCitta`, `ConfigMura` e `ConfigCanali` con le altezze (gli asset non cambiano); dopo la
disposizione `Confronta` lancia se un edificio esce dalla tolleranza. Ritarati per la scala 1: `DistanzaMassimaPorta` 100,
raggi di osservazione 15/300/900, `DistanzaDalleMura` 8, `MargineCanale` 5, `PassoOpifici` 90. Sulla pianta vera 8079 case
(prima 2736), 397,63 MB di mesh unite (401 MB su disco) e ZIP Web 82,2 MB, sotto il tetto di 100 MB; la misura nel browser
dopo il 6.2 resta da rifare con l'utente (`Docs/contest-2027.md`).

Audio (anticipo dell'11.1, 8 dicembre 2026): 49 file OGG (4,9 MB) in `Assets/OmbreDiBologna/Audio` (Effetti, Ambienti,
Musica), importati mono 44,1 kHz da `ImportazioneAudio`; logica in `Runtime/Audio`: `BancaAudio` (i clip), `ConfigAudio`
(volumi, raggi, distanze dei passi), `AudioLucio` (passi su pietra e terra, atterraggi, colpi, spade, coltelli, corda,
fumo, monete), `CampaneCitta`/`RintocchiCampane` (Campana_Ora e Campana_Lontana sulle ore del `CicloGiornoNotte`, uno
ogni `RitardoTraRintocchi`), `AmbientiCitta`/`MiscelaAmbienti` (folla, acqua dei canali, mulini, grilli di notte) e
`MusicaGioco`/`MusicaPerStato` (menu, esplorazione giorno e notte, caccia, con isteresi e dissolvenza).
`Editor/Audio/CostruttoreAudio` (`Prepara` per gli import, `PerLucio`, `PerMenu`) lo monta e i builder lo chiamano prima
del salvataggio. Il volume generale resta sull'`AudioListener` da `GestoreOpzioni`; fonti e licenze (Freesound e Kenney
CC0, Mutopia e GeneralUser GS) in `Docs/crediti.md`. Suoni importati ma senza evento: porte, piccioni, taglio della
corda, `Tuffo_2`, `Fruscio_Mantello_2`.

Guida di stile e materiali (prompt 9.1): `Docs/stile-grafico.md` è la direzione artistica ("Bologna dipinta": low poly a
colori pieni, texture dipinte da codice con seme fisso, coerente con l'HUD da stampa) con palette, scelte per superficie,
bilancio e foto; i dati sono in `Generati/Config/ConfigMateriali` (palette, `VoceSuperficie` per superficie, fasce del trim
sheet, riquadri dell'atlante, tetti) e la logica pura in `Runtime/Materiali`: `PaletteStile`, `GeneratoreTexture`,
`ProiezioneUv`/`ProiezioneAtlante`/`TrimSheet`, `SceltaUv` (quale proiezione per un materiale, dal nome), `SpazioProiezione`,
`BilancioTexture`, `BilancioGrafico` (misurato contro tetto, dentro/fuori). `Editor/Materiali/TextureMateriali` scrive le PNG e
gli import (256 px, 512 per selciato, trim sheet e atlante), `ImportaCc0` importa i candidati di `Esterni` (solo il macigno
`sandstone_blocks_05` entra nella config vera); `UnioneIsolato` applica le UV e la mesh unita. Mura, porte, torresotti, mulini e
luoghi prendono le texture da `MaterialiStile` (mattone, mattone grezzo più scuro, macigno per marmo e pietra, intonaco per la tinta),
e l'acqua di canali, fossato e vasche ha la texture Acqua e resta trasparente (le tinture tengono il loro colore). Trappole: la configurazione letta da
`TextureMateriali.Configura` va ricaricata dopo gli import, se no le voci nuove non si vedono; le case sono ruotate verso la strada,
quindi si proietta nello spazio del corpo (`SpazioProiezione.Matrice`) e non in quello dell'isolato, se no i mattoni si stirano; una
primitiva figlia diretta (il corpo di un mulino, un tratto d'acqua) ha nella scala la sua misura e vuole `MatricePrimitiva`, se no i
mattoni diventano giganti; i UV
restano in ripetizioni intere per stare in Float16 (`VerticeCompatto`); dopo una ricostruzione i materiali rigenerati si riscrivono
a ogni salvataggio, quindi se non è cambiato niente oltre alla riserializzazione si ripristinano con `git checkout` (le `Citta_*`
sono quelle della città e si guardano a parte). Misura: `unity run . --no-tail --log-file <log> -- -executeMethod
OmbreDiBologna.Editor.MisuraBilancio.DaRigaDiComando -uscita <file.tsv>` (scene e quartieri additivi, triangoli con
`GetIndexCount/3` anche sulle mesh non leggibili, righe fuori in fondo); il confronto generate/CC0 si rifà col builder e
`-fonte-materiali cc0|generate|config`. I pezzi delle missioni non si uniscono: `UvPezziSciolti.Applica` (con `ProiezionePezzo`,
la stessa logica di `UnioneIsolato.UvDi`) dà agli UV dei cubi con materiali vestiti una copia della mesh condivisa per primitiva, scala
e materiale; `CostruttoreBologna` la chiama sulla radice di ogni missione. Senza, i ciottoli del cortile del Guasto erano lastre da
un metro e mezzo. I materiali vestiti di mura, luoghi e canali (`Luoghi_*`, `Mura_Mattone`, `Canali_*`) cambiano davvero: non
ripristinarli con gli altri riserializzati.

Asset esterni (prompt 9.2): l'elenco unico è `Dati/esterni-1506.tsv` (130 righe: fonte, zip, percorso, destinazione, tipo,
licenza, autore, url), letto e validato da `LettoreEsterni`; ogni file ha la sua riga in `Docs/crediti.md`. L'importatore
ripetibile è `Editor/Esterni/ImportaEsterni` (menu "Ombre/Esterni/Importa" e in batchmode `unity run . --no-tail --log-file <log>
-- -executeMethod OmbreDiBologna.Editor.ImportaEsterni.DaRigaDiComando [-sorgente <cartella>]`, sorgente predefinita "Asset
scaricati" fuori dal repo): copia in `Assets/OmbreDiBologna/Esterni/<fonte>/`, converte in PNG, si ferma se il contenuto non cambia
(la seconda esecuzione non tocca nulla) e rigenera i prefab solo se mancano. Tutte le costanti stanno in `ConfigEsterni`
(`Generati/Config`). Impostazioni da codice in `ImpostazioniEsterni` (nessun ritocco a mano): texture a 256-512 px con override
WebGL compresso (`Limite(tipo,destinazione)`: superfici del 9.1 a 256, selciato a 512, texture comuni a 512), tre cieli HDRI a 1024
in cubemap DXT1 a 256 per faccia nel Web (`LatoCieliWeb`, stimati 0,75 MB in tutto nel Web, 1 MB l'uno misurati dalla vetrina in Editor, sotto il tetto di 3 MB: il sorgente è 1024 a
faccia e sul Web il formato automatico non comprime), modelli con LOD generati e rig Humanoid con Avatar automatico (mappa ossa
Quaternius a mano in `ApplicaOssaUmanoidi`), animazioni ridotte a `ConfigEsterni.ClipAnimazioni` (48 clip su 49 richieste, manca
quella del tuffo), materiali URP Simple Lit rimappati sugli FBX e ripassati dai `.mat` in `Generati/Esterni/Materiali` (texture
Quaternius se c'è, altrimenti colori pieni della palette; `AggiornaMateriali` serve dopo il remap perché i materiali incorporati non
si caricano più). I prefab alleggeriti stanno in `Generati/Esterni/Alleggeriti` (fuori da git): `AlleggeritiEsterni.Crea` copia le
mesh in `Alleggeriti/Mesh/<destinazione>/`, taglia i LOD della mesh dal primo livello in cui la somma dei pezzi sta nel tetto della
categoria (`TettoLod0`: figura 3000, oggetto 1500, dettaglio 800) e monta un `LODGroup`; `LivelloDiPartenza` è pubblico e la
vetrina misura i prefab. I personaggi sono composti da `PersonaggiEsterni` (riusato dal 9.4): corpo base di Universal Base
Characters più abiti e acconciature sullo stesso scheletro (ossa rimappate per nome). Gli abiti modulari di Quaternius
SOSTITUISCONO le zone del corpo, non vanno sopra: del corpo base entrano testa e collo (mesh filtrata per osso dominante, con gli
stessi vertici e LOD), occhi e sopracciglia; se l'abito non copre le mani entra tutto il braccio scoperto dal corpo base
(avambraccio, mano, dita e braccio se serve), se non copre i piedi entra tutta la gamba. Tutti i pezzi stanno allo stesso indice di
LOD, così un pezzo grezzo non buca uno fine. Quaternius è fuori da git per la licenza QAL: dopo un clone si rimettono gli ZIP in
"Asset scaricati" e si rilancia l'importazione. Vetrina fotografica: `unity run . --no-tail --log-file <log> -- -executeMethod
OmbreDiBologna.Editor.VetrinaEsterni.DaRigaDiComando -foto <cartella> -uscita <file.tsv>` scrive 11 PNG 1280x720 (personaggi,
azione, cavallo, due foto oggetti con figura di scala, dettagli, particelle, tre cieli, LOD) e il bilancio per categoria di
`BilancioEsterni` (figura 3000/800/150, oggetto 1500, dettaglio 800, texture 8 MB): misura i personaggi composti interi, mentre le
parti singole e i corpi base restano nel TSV solo come informazione (`SoloInformazione`, senza "fuori"). Oggi sono 1972 test
EditMode verdi (`EsterniTest`: righe, crediti, texture e WebGL, materiali URP, Humanoid, animazioni, prefab, composizione, bilancio),
e restano 8 voci fuori: le 4 figure composte ai LOD medio e ultimo. Trappole: l'importatore riportava le texture del 9.1 a 512 px
(ora c'è il tetto per piattaforma e il selciato resta l'unico a 512); in vetrina le figure erano sagome nere senza luce ambiente
(`DynamicGI.UpdateEnvironment`, luce di riempimento di tre quarti e doppio render in `VetrinaScena.Scatta`, se no la prima foto
resta in controluce); gli abiti messi sopra il corpo facevano uscire la pelle a chiazze (vanno al posto delle zone); con le maniche
corte restavano mani staccate finché si prendevano solo le ossa della mano (ora entra tutto l'arto scoperto); le parti singole
misurate col tetto del personaggio intero davano 29 voci fuori che ora sono solo informazione.

Dettagli degli edifici (prompt 9.3): logica pura in `Runtime/Dettagli`. `SceltaStileCasa` dà a ogni casa e corpo d'angolo uno
`StileCasa` dal seme (isolato, fronte, lotto: uguale a ogni build), `DettagliCasa`/`DettagliCorpo`/`SostegnoPortico` fanno la
geometria delle case, `PezziComuni` e `FinestreInFila` i pezzi dei luoghi (`DettagliPiazza`, `DettagliSanPetronio`, `DettagliOpere`
per mura, torri, chiese, rocca, mulini e stemmi). Tutto esce come `DettaglioMesh` (ruolo del materiale, riquadro dell'atlante) e
`Editor/Citta/PezziDettaglio.Crea` ne fa il GameObject con `AspettoPezzo`: `UnioneIsolato` lascia in "Aspetto" quello che fa la
sagoma e mette i pezzi con `Dettaglio` in mesh a celle di `ConfigDettagli.LatoCella` ("Dettagli x-z", livello "Dettagli", senza
ombre né collider) che `CullingDettagli` nasconde oltre `DistanzaDettagli` (70 m). Costanti in `Generati/Config/ConfigDettagli`; ogni
tipo di dettaglio ha la sua riga con la fonte in `Docs/stile-grafico.md`. Finestre e porte sono pannelli dell'atlante da due
triangoli con il riquadro esplicito (`AspettoPezzo.Riquadro`): lasciato al seme, la Porta Magna diventava una bifora gigante. Le
cornici degli appigli si interrompono davanti a finestre e portoni (`CorniceAppiglio`), gli appigli no. `Stemmi.png` ha quattro stemmi
inventati. Suolo: UV Float32 (`VerticeUv32`), perché in Float16 lontano dal centro il selciato diventava a strisce; `UvSuolo` toglie
le ripetizioni intere; gli orti si ritagliano sulle celle scavate del `RasterSuolo`, se no il prato copre i canali. Canali:
`DisposizioneDettagliCanali` posa gradini, lavatoi e ponticelli dove le sponde sono libere. Neve: `Dati/neve-1506.tsv`,
`PeriodoNeve` e `NeveCitta` (il testo del file lo salva il builder nel componente: nella build `Application.dataPath` non ha i dati,
e le prove in Editor non se ne accorgono), che al cambio di data di `CalendarioCitta` scambia i materiali (coppi, orti, selciato) senza toccare gli
asset; foto con `-data 1507-01-07`.
Arredo delle strade: `DisposizioneArredo` (pura, al massimo 1200 oggetti, lontani da missioni e NavMesh) usa `ApertureCasa`, le stesse misure
con cui `DettagliCasa` disegna porte e finestre, così niente sta davanti a una porta o copre una finestra; le corde dei panni vanno da
muro a muro. `Editor/Bologna/ArredoBologna` lo costruisce con `FormeArredo` e `FormeTornite`, o con i prefab di Quaternius per panche,
casse e secchi (se mancano, forma da codice), e scrive i posti in `Generati/MeshUnite/PostiArredo.tsv` per le foto (`-soggetti "Arredo
Carro 3"`, nomi di `TipoArredo`). Costanti in `Generati/Config/ConfigArredo`.
Trappole: i livelli di dettaglio dei prefab stanno dentro la mesh (`GetIndices(sotto, livello)`, `mesh.triangles` dà solo il primo) e
vanno letti con la matrice del nodo, se no gli oggetti sono coricati; quelli leggeri di botti e vasi hanno la forma rovinata;
un piano visivo posato a filo su una lastra sfarfalla, va alzato di qualche centimetro; le texture con chiazze (intonaco,
neve) si giudicano solo in foto su un tetto intero, perché la ripetizione si vede da lontano.

Personaggi (prompt 9.4): logica pura in `Runtime/Personaggi`. `RuoloFigura` (ruoli, capi, zone di colore, pose, cavalli),
`SceltaFigura.Di` sceglie dal ruolo e da un seme fisso corpo, pelle, capelli, capi, colori (solo dalla palette di
`ConfigFigure`) e altezza; `SartoriaFigura`/`ArtiFigura`/`CopricapiFigura`/`FaldeFigura`/`TestaMedia` cuciono la veste e i
capi sul corpo, `SagomaLontana` fa l'ultimo LOD, `SemplificaMesh.Riduci` (QEM a collasso di spigoli) riduce il corpo,
`AtlanteFigura` dà i riquadri dell'atlante (UV originali nel loro riquadro, riquadro bianco per i capi da codice).
`ConfigFigure` tiene tetti dei LOD (presi da `ConfigMateriali`: 3000/800/150), soglie del `LODGroup`, atlante (1024, 512
nel Web), misure e palette; `VersioneCorrente` si alza a ogni cambio del costruttore (i prefab con versione diversa si
rifanno). Costruisce `CostruttoreFigure.Crea` (riusa il prefab se la versione combacia, se no lo rifà; `Istanzia` lo mette
in scena); in `Editor/Personaggi` stanno `FigureInScena.Metti`, `FiguraPosa` (riposo e pose ferme), `CostruttoreCavalli`
(cavallo e mula da `Horse.fbx`, due LOD, sella e gualdrappa, il papa in sella è una mesh in posa), `FollaFerma` e
`VetrinaFigure`. Una figura è una mesh skinnata per livello, un solo materiale `Figura` (shader `Ombre/Figura`: colore di
vertice per zona più atlante di dettaglio) e tre LOD: piena (3000), media (800, con testa di `TestaMedia` e mani di
`ArtiFigura`) e sagoma (150, senza ombre). Dal corpo base di Quaternius vengono viso, collo, mani, occhi e capelli/barba;
gli abiti Quaternius non si usano, veste e copricapi li fa codice sull'involucro del corpo. Contratti con il resto del
gioco: figlio "Figura" (lo cerca chi la scala, la inclina o la sdraia); perni "Spalla sinistra/destra" e "Anca
sinistra/destra" (più "Braccio" e "Avambraccio" delle armi); `OssaDaPerni` copia a fine fotogramma la rotazione dei
perni sulle ossa (`PernoOsso.Scarto`/`Ruota`); l'arma sta sotto il perno "Braccio", nel figlio "Mano"
(`ArmiCombattimento`). Le folle ferme di `FollaFerma` sono figure in posa fuse a blocchi di `LatoBloccoFolla` (10 m), due
livelli (media da vicino, sagoma oltre `DistanzaFollaSemplice`, 18 m); per ogni figura resta un `Popolano` vuoto perché è
contando quei componenti che `RegoleOccultamento` confonde Lucio nella folla. Vetrina in batchmode (Editor diretto, mai la
CLI `unity`): `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
OmbreDiBologna.Editor.VetrinaFigure.DaRigaDiComando -foto <cartella> [-uscita <file.tsv>] [-ruoli "Lucio,Nerina"]`; scrive
le foto di ogni ruolo fronte e dietro, i busti, la fila di 24 popolani, i tre LOD affiancati e alla loro distanza, Lucio a
40 m, un TSV con triangoli per LOD, vertici, ossa, MB e "fuori", e controlla coi numeri che ogni figura stia in piedi,
intera nell'inquadratura e rivolta alla telecamera (riga "ESITO ok/no"). `Generati/Personaggi` è fuori da git per la
licenza QAL di Quaternius: dopo un clone si rimettono gli ZIP in "Asset scaricati", si importa e si ricostruiscono le
scene. Trappole: le mesh delle folle stanno in `Generati/Personaggi/Folle` e non in `Generati/MeshUnite`, che il builder della
città svuota di tutto quello che non ha salvato lui (le folle sparivano, con test e prove verdi: si è visto solo nelle foto);
riscrivere una mesh nella stessa sessione lascia i vertici vecchi sulla GPU (`SalvaMesh` cancella e
ricrea l'asset); un `LODGroup` con soglie uguali non è accettato; i prefab si istanziano con `PrefabUtility.InstantiatePrefab`,
se no la scena contiene tutto lo scheletro; le clip di Quaternius sono pose da combattimento, quindi le pose sono scritte
nel codice; una divisione per zero nei drappi del livello medio dava posizioni NaN. Limiti: le gonne seguono molto le
gambe (pesi su cosce e polpacci in `FaldeFigura.PesiGonna`), i cavalli sono fermi.

Animazioni ed effetti (prompt 9.5): logica pura in `Runtime/Animazioni`. `SceltaAnimazioneLucio|Guardia|Popolano|Personaggio.Di` danno
dallo stato (struct di sola lettura) un `ComandoAnimazione` (stato, velocità, progresso, `SegmentoAnimazione`); `PassoLocomozione` lega
il ritmo dei piedi alla velocità; `TenutaArrampicata` e `RegoleAnimazioneFigura` tengono l'ultimo movimento fra due appigli, decidono
atterraggio, lancio e quota in acqua. Nessuna logica nell'Animator: il controller ha soli stati, due blend tree 1D (passo e
accovacciata) e un parametro di Motion Time per ogni stato guidato dal progresso della macchina pura, così un attacco dura quanto dice
`ConfigCombattimento`. In scena `AnimatoreFigura` (sul prefab, `Mostra` senza allocazioni) e un ponte sottile sul figlio "Figura":
`AnimaLucio`, `AnimaGuardia`, `AnimaPopolano`, `AnimaPersonaggio` (chi parla in un dialogo fa Parla: l'id è quello di `chi` nel JSON, lo
dà `FigureMissione.Animato`). Costanti e una `VoceAnimazione` per stato in `Generati/Config/ConfigAnimazioni`. Le clip le fa
`Editor/Personaggi/CostruttoreAnimazioni` (`-executeMethod OmbreDiBologna.Editor.CostruttoreAnimazioni.DaRigaDiComando`): quelle di
Quaternius estratte con la radice nella posa, le quindici che mancano da codice (`PoseFigura`: pose chiave in metri e gradi, IK a due
ossa, `HumanPoseHandler`, curve dei muscoli). Le armi stanno sull'osso della mano (`ManoFigura.Attacca`). Non ci sono più perni,
`OssaDaPerni`, `Andatura`, `PoseCombattimento` né la scala Y dell'accovacciata: la descrizione del 9.4 vale per il resto. Effetti:
logica in `Runtime/Effetti` (`CrescitaNube`, `CordaOscillante`, `Schizzi`, `PolvereCaduta`, `PuntoParata`), piscina di particelle
`EffettiScena` con un tetto (`ConfigEffetti.MassimoParticelleVive`); la nube che acceca resta la sfera di `NubeFumo`.
Vetrina: `... -batchmode -projectPath . -logFile <log> -executeMethod OmbreDiBologna.Editor.VetrinaAnimazioni.DaRigaDiComando -foto
<cartella> -uscita <tsv> [-solo Tosse,Parla]` (strisce di fotogrammi, scivolamento dei piedi, memoria, `ESITO`), poi
`Strumenti/gif-animazioni.sh <cartella>` fa una GIF per animazione. Trappole: `HumanPoseHandler` vuole come radice il padre di
"Armature", se no dà sempre la posa neutra; la clip di una caduta va estratta con la quota nella posa (`CurveAnimazione.RadiceNellaPosa`),
se no il corpo resta a mezz'aria; la velocità naturale si misura sulla punta del piede, non sulla caviglia; la vittima di un attacco
silenzioso risulta `Abbattuta` già a metà sequenza, quindi `VittimaFurtiva` va prima; dopo un cambio al prefab delle figure si alza
`ConfigFigure.VersioneCorrente`. Unity in batchmode a volte si blocca all'avvio con la CPU a zero: le prove in fila vogliono una scadenza
e un secondo tentativo. Foto di fianco a Lucio in gioco: `ProvaGuardie`/`ProvaBologna` con `-foto <cartella> -momenti 1.2,2.5`. Le clip
del nuoto hanno lo zero al pelo dell'acqua, non ai piedi: `ScostamentoGalleggiamento` vale `ConfigAcqua.ProfonditaGalleggiamento`.

Fotografie e prove senza finestre (Editor chiuso):
- `unity run . --no-tail --log-file <log> -- -executeMethod OmbreDiBologna.Editor.FotografieBologna.DaRigaDiComando -uscita <cartella>
  [-soggetti "Porta Maggiore|Mulino 0"] [-dallalto] [-data AAAA-MM-GG] [-da <azimut>] [-ora <ore>] [-vicino]` scrive un PNG per
  opera (cercata per nome) più la veduta. `-data` sceglie le varianti dei luoghi (senza, la prima missione), `-da` il lato (senza,
  sud-ovest), `-ora` l'ora del ciclo giorno-notte (es. 7.1 per la nebbia dell'alba, 21 per la notte), `-vicino` guarda l'opera da
  12 m davanti ad altezza d'occhi (per "Lume 3", "Fiaccola di Porta Maggiore 0").
- Play mode in batchmode: `unity run` passa `-quit`, quindi si lancia l'Editor direttamente:
  `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath . -logFile <log> -executeMethod
  OmbreDiBologna.Editor.ProvaBologna.DaRigaDiComando -prova fossato|mulino|vasca|porta|torre|ciclo -cartella-dati <temp> -uscita <file>`, con la riga `ESITO` in fondo (stessa cosa per la
  piazza delle guardie con `OmbreDiBologna.Editor.ProvaGuardie.DaRigaDiComando -prova
  ronda|vista|corsa|folla|tenda|tenda-in-piedi|pozzo|pozzo-androne|sasso|monete|panni|fuga|bando|cantastorie|duello|parata|spada|schivata|turni|sconfitta|
  furtivo-dietro|furtivo-alto|furtivo-nascondiglio|furtivo-visto|menu|pausa|opzioni|mappa|salvataggio|sottotitoli [-foto <cartella>]
  [-cartella-dati <cartella>]`, che scrive ogni 0,25 s
  copertura e popolani vicini di Lucio, stato, sospetto, azione e visibilità delle guardie, anche quella senza nascondigli, i gruppi
  della folla, notorietà, soldi, bandi e caccia comune e, nelle prove delle distrazioni, scorta, ultimo lancio, popolani alle monete, corda e cammino nel vicolo est; con
  `-foto` scatta dalla telecamera di gioco e dall'alto ai secondi della prova). `ciclo` va
  dalle 16:30 a notte fonda con il tempo accelerato e scrive sole, lumi accesi e nebbia. Servono tre accorgimenti,
  tutti in `ProvaBologna`: `EditorApplication.QueuePlayerLoopUpdate()` a ogni aggiornamento (altrimenti il gioco non avanza),
  `Time.captureDeltaTime` a 1/60 (altrimenti migliaia di fotogrammi con dt quasi nullo) e i tasti accodati in
  `InputSystem.onBeforeUpdate` solo per l'aggiornamento `Dynamic`. Accodati dall'aggiornamento dell'Editor, o con
  `InputState.Change`, finiscono nei buffer dell'Editor e il gioco non li vede. La telecamera parte con imbardata zero: W
  spinge sempre verso nord.

## Struttura

- `Assets/OmbreDiBologna/Runtime`: asmdef `OmbreDiBologna`, namespace `OmbreDiBologna`.
- `Assets/OmbreDiBologna/Editor`: asmdef `OmbreDiBologna.Editor` (builder di scene e asset).
- `Assets/OmbreDiBologna/Tests/EditMode`: asmdef `OmbreDiBologna.Tests.EditMode`.
- Asset generati dai builder in `Assets/OmbreDiBologna/Generati`, scene in `Assets/OmbreDiBologna/Scene`.

## Regole

- Logica pura (senza MonoBehaviour) in classi testabili; i MonoBehaviour sono sottili e la usano.
- Test EditMode scritti prima del codice, visti fallire, poi eseguiti dopo ogni modifica.
  I fallimenti si riportano così come escono.
- Le scene si generano da un builder Editor (menu "Ombre/Ricostruisci ..."), mai a mano.
  Il builder rigenera la scena da zero e la salva.
- Costanti nominate in ScriptableObject di configurazione, niente numeri magici.
- File sotto le 800 righe, funzioni piccole, poca nidificazione, nomi in italiano.
- HUD e menu con `UIDocument` (UXML/USS): `PanelRenderer` in Unity 6000.3 non esiste. Ogni schermata ha il suo
  `sortingOrder` (costanti in `CostruttoreSchermate`): a pari valore l'ordine di disegno cambia a ogni ricostruzione.
- Override dei Volume URP aggiunti con `AssetDatabase.AddObjectToAsset`, altrimenti non si salvano.
- A fine prompt, commit `<tipo>: <descrizione>` (feat, fix, refactor, docs, test, chore, perf, ci)
  e push su `origin main`. Mai `--no-verify`.

## Comandi

- **La CLI `unity` (`unity test`, `unity run`) dal 21 dicembre 2026 apre a ogni avvio una finestra che chiede la password**
  (`systemd-creds`). Al suo posto l'Editor diretto: i test con `~/Unity/Hub/Editor/6000.3.29f1/Editor/Unity -batchmode -projectPath .
  -runTests -testPlatform EditMode -testResults <file.xml> -logFile <log>` (senza `-quit`), i builder e le foto con `... -batchmode
  -quit -projectPath . -logFile <log> -executeMethod <Classe.Metodo> ...`. I comandi `unity` di questo file valgono con questa sostituzione.
- Test EditMode headless (Editor chiuso): `unity test . --mode EditMode -o <file.xml>`;
  l'esito è nel tag `<test-run ... result=...>` del file XML. Non lasciare il report nel repo.
- Con l'Editor aperto: `unity status`, poi `unity command ...`. Dopo una ricompilazione il
  dominio si ricarica: usa `--until-ready` e verifica l'esito, rilancia se manca.
- `script eval` esegue C# con i permessi dell'Editor: prima un `git status` pulito.
- Builder in batchmode (Editor chiuso):
  `unity run . --no-tail --log-file <log> -- -executeMethod OmbreDiBologna.Editor.CostruttorePalestra.DaRigaDiComando`;
  l'esito è la riga "Scena salvata" nel log. Le configurazioni in `Generati/Config` si creano solo se
  mancano, così le regolazioni fatte a mano restano.
- Prova in Play mode con l'Editor non a fuoco: prima `unity command editor set_auto_tick`, alla fine
  `-- --enabled false`. Le posizioni si leggono senza `script eval` con `unity command job wait`
  e `find-type` (es. `transform.position.z` di `OmbreDiBologna.ControlloreLucio`).
- `runtime simulate_key` sostituisce lo stato di tutta la tastiera: premere un tasto rilascia quelli
  tenuti. Per questo, e perché fuori fuoco gli eventi arrivano tra due fotogrammi, le pressioni singole
  (salto, accovacciata) si leggono con `performed` e restano in attesa finché il controller le consuma:
  `WasPressedThisFrame` le perde.
- Con l'Editor aperto i file nuovi entrano solo dopo `unity command editor invoke_menu --path "Assets/Refresh"`
  (`script recompile` da solo non li vede); poi attendi `script recompile_status` = completed.
  Test: `unity command test run --mode editor --result-only` (elenco JSON; se qualcosa fallisce torna solo
  l'errore, i dettagli con `--filter <nome>` senza `--result-only`).
- `test run` con la scena modificata e non salvata si blocca sulla finestra "Scene(s) Have Been Modified";
  dopo i test l'Editor resta su una scena "Untitled": riapri con `unity command scene open --path OmbreDiBologna/Scene/Palestra`.
- Per tenere premuti più tasti insieme (es. Shift+D) `simulate_key` non basta: con `script eval` registra in
  `EditorApplication.update` una callback che chiama `InputSystem.QueueStateEvent(Keyboard.current,
  new KeyboardState(Key.LeftShift, Key.D))` secondo un programma a tempi e scrive posizione e stati su file
  ogni fotogramma; la callback muore all'uscita dal Play mode. Prima del `script eval` salva un backup con
  `git stash store $(git stash create)` se il repo non è pulito.
- Per provare in un punto preciso: `gameobject set_transform` su Lucio in Edit mode (in Play è vietato), Play,
  e alla fine "Ombre/Ricostruisci Palestra" per ripulire la scena. Il `--timeout` di `job wait` vuole un intero.
- Una finestra modale si chiude con `ydotool` (socket `/run/user/1000/.ydotool_socket`): gli spostamenti assoluti
  non funzionano, usa quelli relativi e leggi la posizione con uno script KWin (`print(workspace.cursorPos)`
  nel journal); il clic va come `click 0x40` e poi `click 0x80`.
- Per le prove in Play mode con un programma di tasti e un registro su file: `script eval --file` con una callback
  in `EditorApplication.update` (vedi sopra). `gameobject set_transform` resta salvato nella scena: alla fine
  ricostruisci la Palestra. La rotazione data a Lucio nella scena vale come imbardata iniziale.
- L'USS non si applica da solo: l'UXML deve agganciarlo con `<Style src="Hud.uss" />`. In 6000.3 `-unity-font` è
  ignorato: i TTF si danno con `-unity-font-definition: url("../Font/NotoSerif-Regular.ttf")`.
- Le prove delle schermate (`-prova menu|pausa|opzioni|mappa|salvataggio|sottotitoli`) aprono `MenuPrincipale`, la Palestra o
  Bologna 1506 e vogliono `-cartella-dati /tmp/claude-1000/prova-dati` (rifatta a ogni prova): senza, scriverebbero sul salvataggio
  vero. Guidano i comandi pubblici (`SchermateGioco.ApriPausa/ApriMappa/ApriOpzioni/Indietro`, `MenuPrincipale.AggiornaContinua`,
  `PannelloOpzioni.Imposta*`) e non i clic dell'interfaccia. La foto va scattata un passo DOPO il cambio di stato: presa nello stesso
  aggiornamento mostra ancora il disegno di prima (menu con Continua grigio mentre `enabledSelf` è già True). La sensibilità si misura in
  gioco (`ComandiGiocatore.ImpostaSguardoDiProva`), perché col tempo fermo la telecamera non gira; in batchmode `Cursor.lockState` resta
  None, quindi la liberazione del cursore in pausa non si può verificare.
- Foto in Play mode con l'HUD: `ProvaGuardie -prova hud-base|hud-bussola|hud-sospetto|hud-bologna [-scena <percorso>]`
  scrive `hud-<prova>-<n>.png` in /tmp/claude-1000; camera e pannello rendono in due RenderTexture
  (`PanelSettings.targetTexture` in Play) e il PNG le unisce. `hud-bologna` apre Bologna 1506.
- `MaterialiPalestra.Salva` riserializza i materiali esistenti a ogni ricostruzione (perdono `RenderType`):
  se l'unica modifica è quella, ripristinali con `git checkout` prima del commit
  (anche quelli trasparenti delle vasche, che perdono le parole chiave aggiunte da Unity).
