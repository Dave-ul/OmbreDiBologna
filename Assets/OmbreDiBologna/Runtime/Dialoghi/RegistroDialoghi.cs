using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il registro dei dialoghi della scena: id (il nome del file, senza estensione) verso <see cref="TextAsset"/>, riempito
    /// dal builder. <see cref="Leggi"/> non lancia mai: un file mancante o rotto lascia il dialogo spento e dice perché.
    /// </summary>
    public sealed class RegistroDialoghi
    {
        readonly Dictionary<string, TextAsset> file = new(StringComparer.Ordinal);

        public string UltimoErrore { get; private set; } = "";

        public RegistroDialoghi(IEnumerable<TextAsset> dialoghi)
        {
            if (dialoghi == null) return;
            foreach (var dialogo in dialoghi)
            {
                if (dialogo == null || string.IsNullOrWhiteSpace(dialogo.name)) continue;
                // Il primo file con quel nome vince: il builder ne assegna uno per id.
                file.TryAdd(dialogo.name, dialogo);
            }
        }

        public bool Contiene(string id) => !string.IsNullOrWhiteSpace(id) && file.ContainsKey(id);

        public TextAsset File(string id) =>
            !string.IsNullOrWhiteSpace(id) && file.TryGetValue(id, out var asset) ? asset : null;

        /// <summary>Legge e valida il dialogo con quell'id; falso e <see cref="UltimoErrore"/> pieno se non si può.</summary>
        public bool Leggi(string id, out Dialogo dialogo)
        {
            dialogo = null;
            UltimoErrore = "";
            var asset = File(id);
            if (asset == null)
            {
                UltimoErrore = string.IsNullOrWhiteSpace(id)
                    ? "manca l'id del dialogo"
                    : $"manca il file del dialogo \"{id}\"";
                return false;
            }
            try
            {
                dialogo = LettoreDialoghi.Leggi(asset.text);
                return true;
            }
            catch (FormatException errore)
            {
                UltimoErrore = $"il dialogo \"{id}\" non si legge: {errore.Message}";
                return false;
            }
        }
    }
}
