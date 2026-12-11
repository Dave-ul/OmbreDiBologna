using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I riferimenti delle schede diventano i posti in pianta del taccuino: ogni nome trovato dà un <see cref="PostoLettura"/>
    /// per la sua scheda, così un luogo con più riferimenti si scopre da ognuno di essi. I nomi che la pianta non conosce non
    /// si perdono: tornano al builder, che li scrive nel resoconto.
    /// </summary>
    public static class RiferimentiTaccuino
    {
        public static List<PostoLettura> Risolvi(IEnumerable<SchedaLuogo> schede, IReadOnlyDictionary<string, Vector2> posti,
            out List<string> nonTrovati)
        {
            var risultato = new List<PostoLettura>();
            nonTrovati = new List<string>();
            foreach (var scheda in schede ?? Array.Empty<SchedaLuogo>())
            {
                if (scheda == null) continue;
                foreach (var riferimento in scheda.Riferimenti ?? new List<string>())
                {
                    var nome = riferimento?.Trim();
                    if (string.IsNullOrEmpty(nome)) continue;
                    if (posti != null && posti.TryGetValue(nome, out var centro))
                        risultato.Add(new PostoLettura(scheda.Id, centro));
                    else
                        nonTrovati.Add($"{scheda.Id}: {nome}");
                }
            }
            return risultato;
        }
    }
}
