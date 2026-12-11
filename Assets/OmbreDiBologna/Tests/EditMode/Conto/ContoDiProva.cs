using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Gli aiuti dei test del conto di Nerina: i file veri di Dati, i dialoghi letti dalla cartella e le missioni create in
    /// memoria, tolte tutte alla fine perché <see cref="MissioniDelGioco.PerId"/> crea ScriptableObject.
    /// </summary>
    public sealed class ContoDiProva : IDisposable
    {
        readonly Dictionary<string, Missione> missioni = new(StringComparer.Ordinal);
        readonly Dictionary<string, Dialogo> dialoghi = new(StringComparer.Ordinal);

        public static string CartellaDati => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati");

        public static string FileConto => Path.Combine(CartellaDati, "conto-nerina.json");

        public static string FileFinali => Path.Combine(CartellaDati, "finali-epilogo.json");

        public static string FileDialogo(string id) => Path.Combine(CartellaDati, "Dialoghi", id + ".json");

        public static string Testo(string percorso) => File.ReadAllText(percorso);

        /// <summary>La missione con quell'id, tenuta in memoria e distrutta alla fine della prova.</summary>
        public Missione Missione(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            if (missioni.TryGetValue(id, out var trovata)) return trovata;
            var missione = MissioniDelGioco.PerId(id);
            missioni[id] = missione;
            return missione;
        }

        /// <summary>Il dialogo con quell'id dal file di Dati/Dialoghi; null se il file non c'è.</summary>
        public Dialogo Dialogo(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            if (dialoghi.TryGetValue(id, out var trovato)) return trovato;
            var percorso = FileDialogo(id);
            if (!File.Exists(percorso)) return null;
            var dialogo = LettoreDialoghi.Leggi(Testo(percorso));
            dialoghi[id] = dialogo;
            return dialogo;
        }

        public void Dispose()
        {
            foreach (var missione in missioni.Values)
                if (missione != null) Object.DestroyImmediate(missione);
            missioni.Clear();
            dialoghi.Clear();
        }
    }
}
