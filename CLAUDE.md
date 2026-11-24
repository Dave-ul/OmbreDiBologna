# Ombre di Bologna

Gioco originale d'azione e furtività in terza persona, con parkour e città aperta, nella Bologna
del 1506. Nomi, fazioni, personaggi e grafica sono inventati: niente nomi, simboli o storie di
altri giochi. Design in `Docs/design.md`, prompt di costruzione in `Docs/prompt.md` (uno per
sessione, nell'ordine).

Unity 6000.3.29f1, URP, Input System, Cinemachine 3, AI Navigation.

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
- HUD e menu con `UIDocument` (UXML/USS): `PanelRenderer` in Unity 6000.3 non esiste.
- Override dei Volume URP aggiunti con `AssetDatabase.AddObjectToAsset`, altrimenti non si salvano.
- A fine prompt, commit `<tipo>: <descrizione>` (feat, fix, refactor, docs, test, chore, perf, ci)
  e push su `origin main`. Mai `--no-verify`.

## Comandi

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
  e `find-type` (es. `transform.position.z` di `OmbreDiBologna.ControlloreNerina`).
- `runtime simulate_key` sostituisce lo stato di tutta la tastiera: premere un tasto rilascia quelli
  tenuti. Per questo, e perché fuori fuoco gli eventi arrivano tra due fotogrammi, le pressioni singole
  (salto, accovacciata) si leggono con `performed` e restano in attesa finché il controller le consuma:
  `WasPressedThisFrame` le perde.
