using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il taccuino dei luoghi in scena: legge e valida le schede di <c>Dati/Luoghi</c> una volta sola, risolve i loro
    /// riferimenti nei posti della pianta con <see cref="RiferimentiTaccuino"/> e monta <see cref="TaccuinoLucio"/> su Lucio.
    /// I riferimenti che nessun nome conosce finiscono nel resoconto del builder: devono essere zero.
    /// </summary>
    public static class CostruttoreTaccuino
    {
        public const string CartellaSchede = "Assets/OmbreDiBologna/Dati/Luoghi";

        /// <summary>
        /// Monta il taccuino con le schede della cartella e i posti già risolti (vuoti nelle scene di prova); il resoconto
        /// dice quante schede sono lette e quali riferimenti non si sono trovati.
        /// </summary>
        public static TaccuinoLucio Monta(ControlloreLucio lucio, IReadOnlyDictionary<string, Vector2> riferimenti,
            out string resoconto)
        {
            if (lucio == null) throw new ArgumentNullException(nameof(lucio));
            var file = Schede();
            var lette = new List<SchedaLuogo>();
            foreach (var scheda in file)
            {
                try
                {
                    lette.Add(LettoreTaccuino.Leggi(scheda.text));
                }
                catch (FormatException errore)
                {
                    Debug.LogError($"Taccuino: la scheda \"{scheda.name}\" non si legge: {errore.Message}");
                }
            }
            var posti = RiferimentiTaccuino.Risolvi(lette, riferimenti, out var mancanti);
            var taccuino = lucio.gameObject.AddComponent<TaccuinoLucio>();
            taccuino.Imposta(file.ToArray(), posti, AssetGenerati.Configurazione<ConfigTaccuino>("ConfigTaccuino"));
            resoconto = $"{lette.Count} schede, {posti.Count} posti" +
                        (mancanti.Count == 0
                            ? ", nessun riferimento mancante"
                            : $", riferimenti non trovati ({mancanti.Count}): {string.Join("; ", mancanti)}");
            return taccuino;
        }

        /// <summary>Le schede come TextAsset, in ordine di percorso: lo stesso stato dà sempre la stessa scena.</summary>
        public static TextAsset[] Schede() =>
            AssetDatabase.FindAssets("t:TextAsset", new[] { CartellaSchede })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(percorso => percorso.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(percorso => percorso, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .Where(asset => asset != null)
                .ToArray();
    }
}
