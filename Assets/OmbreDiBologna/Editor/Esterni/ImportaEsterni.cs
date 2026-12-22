using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Importatore ripetibile degli asset esterni scelti (prompt 9.2): legge Dati/esterni-1506.tsv, prende i file dagli
    /// ZIP originali della cartella sorgente, li mette in Esterni/&lt;fonte&gt;/ e applica le impostazioni da codice.
    /// Una seconda esecuzione non cambia nulla. Menu "Ombre/Esterni/Importa".
    /// </summary>
    public static class ImportaEsterni
    {
        public const string FileTsv = "Assets/OmbreDiBologna/Dati/esterni-1506.tsv";
        public const string CartellaEsterni = "Assets/OmbreDiBologna/Esterni";
        public const string Titolo = "Importa asset esterni (9.2)";

        [MenuItem("Ombre/Esterni/Importa")]
        public static void DaMenu() => Importa(SorgenteEsterni.CartellaPredefinita);

        public static void DaRigaDiComando()
        {
            try
            {
                var sorgente = Argomento("-sorgente") ?? SorgenteEsterni.CartellaPredefinita;
                Importa(sorgente);
            }
            catch (Exception errore)
            {
                Debug.LogError($"Importazione esterni fallita: {errore}");
                EditorApplication.Exit(1);
            }
        }

        public static void Importa(string sorgente)
        {
            if (string.IsNullOrWhiteSpace(sorgente)) sorgente = SorgenteEsterni.CartellaPredefinita;
            Debug.Log($"[Esterni] Sorgente: {sorgente}");
            var config = AssetGenerati.Configurazione<ConfigEsterni>("ConfigEsterni");
            AssetGenerati.AssicuraCartella(CartellaEsterni);
            var righe = LettoreEsterni.LeggiFile(FileTsv);
            var stile = TextureMateriali.Configura();
            ImportaCc0.Prepara(stile);

            var copiati = 0;
            foreach (var riga in righe)
            {
                var destinazione = $"{CartellaEsterni}/{riga.Destinazione}";
                if (ConverteInPng(riga))
                {
                    if (!File.Exists(destinazione))
                        throw new InvalidDataException($"Manca la texture convertita {destinazione}: ImportaCc0 non l'ha scritta.");
                }
                else
                {
                    var byteFile = SorgenteEsterni.Leggi(sorgente, riga);
                    if (IsTexture(riga) && riga.Destinazione.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        byteFile = RidimensionaTexture.Se(byteFile, config.Limite(riga.Tipo, riga.Destinazione), riga.Destinazione);
                    if (riga.Tipo == LettoreEsterni.TipoParticella) byteFile = TrasparenzaParticelle.Se(byteFile);
                    if (Scrivi(destinazione, byteFile)) copiati++;
                }
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(destinazione) == null)
                    AssetDatabase.ImportAsset(destinazione, ImportAssetOptions.ForceUpdate);
            }

            var texturePerNome = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var riga in righe.Where(r => r.Tipo == LettoreEsterni.TipoTexture))
                texturePerNome[Path.GetFileNameWithoutExtension(riga.Destinazione)] = $"{CartellaEsterni}/{riga.Destinazione}";

            foreach (var riga in righe.Where(IsTexture))
                ImpostazioniEsterni.Texture($"{CartellaEsterni}/{riga.Destinazione}", riga.Tipo,
                    config.Limite(riga.Tipo, riga.Destinazione), config);

            foreach (var riga in righe.Where(IsModello))
                ImpostazioniEsterni.Modello($"{CartellaEsterni}/{riga.Destinazione}", riga.Tipo, riga.Fonte, config,
                    texturePerNome);
            ImpostazioniEsterni.AggiornaMateriali(config, texturePerNome);

            PersonaggiEsterni.Prepara(righe, TettiEsterni.Da(stile, config));
            AssetDatabase.SaveAssets();
            Resoconto(righe, copiati);
        }

        static bool IsTexture(RigaEsterno riga) =>
            riga.Tipo is LettoreEsterni.TipoTexture or LettoreEsterni.TipoParticella or LettoreEsterni.TipoCielo;

        static bool IsModello(RigaEsterno riga) =>
            riga.Tipo is LettoreEsterni.TipoPersonaggio or LettoreEsterni.TipoAnimazione
                or LettoreEsterni.TipoOggetto or LettoreEsterni.TipoDettaglio;

        static bool ConverteInPng(RigaEsterno riga) =>
            riga.Destinazione.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
            (riga.Percorso.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
             riga.Percorso.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase));

        static bool Scrivi(string destinazione, byte[] byteFile)
        {
            if (File.Exists(destinazione) && File.ReadAllBytes(destinazione).AsSpan().SequenceEqual(byteFile))
                return false;
            var cartella = Path.GetDirectoryName(destinazione);
            if (!string.IsNullOrEmpty(cartella)) AssetGenerati.AssicuraCartella(cartella);
            File.WriteAllBytes(destinazione, byteFile);
            AssetDatabase.ImportAsset(destinazione, ImportAssetOptions.ForceUpdate);
            return true;
        }

        static void Resoconto(IReadOnlyList<RigaEsterno> righe, int copiati)
        {
            var byteTotali = Directory.GetFiles(CartellaEsterni, "*", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                .Sum(f => new FileInfo(f).Length);
            var conteggi = righe.GroupBy(r => r.Tipo).OrderBy(g => g.Key)
                .Select(g => $"{g.Key}={g.Count()}");
            var materiali = Directory.Exists(ImpostazioniEsterni.CartellaMateriali)
                ? Directory.GetFiles(ImpostazioniEsterni.CartellaMateriali, "*.mat").Length
                : 0;
            Debug.Log($"[Esterni] Finito: {righe.Count} righe ({string.Join(", ", conteggi)}), copiati ora {copiati}, " +
                      $"materiali {materiali}, Esterni {byteTotali / (1024f * 1024f):0.00} MB.");
        }

        static string Argomento(string nome)
        {
            var argomenti = Environment.GetCommandLineArgs();
            for (var i = 0; i < argomenti.Length - 1; i++)
                if (argomenti[i] == nome) return argomenti[i + 1];
            return null;
        }
    }
}
