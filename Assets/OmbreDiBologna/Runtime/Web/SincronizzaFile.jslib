// Nel browser i file scritti in persistentDataPath restano in memoria finché non si chiama FS.syncfs: questa funzione
// spinge IndexedDB al passo dopo ogni salvataggio, così i dati sopravvivono al ricaricamento della pagina.
mergeInto(LibraryManager.library, {
  OmbreSincronizzaFile: function () {
    if (typeof FS === 'undefined' || !FS.syncfs) return;
    FS.syncfs(false, function (errore) {
      if (errore) console.warn('Ombre di Bologna: sincronizzazione dei dati fallita', errore);
    });
  },

  // Byte dell'heap wasm: è la memoria che il gioco occupa nella pagina (misura delle prestazioni).
  OmbreHeapWasm: function () {
    return HEAPU8.length;
  }
});
