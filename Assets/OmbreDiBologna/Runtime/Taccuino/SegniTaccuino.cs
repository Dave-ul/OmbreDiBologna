using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I segni dei luoghi scoperti sulla pianta: uno solo per scheda, nel posto del suo primo riferimento risolto. I luoghi
    /// non ancora visitati non hanno segno, così la pianta non svela i nomi prima del tempo.
    /// </summary>
    public static class SegniTaccuino
    {
        public static List<Vector2> DaMostrare(IEnumerable<PostoLettura> posti, Func<string, bool> scoperto)
        {
            var segni = new List<Vector2>();
            var visti = new HashSet<string>(StringComparer.Ordinal);
            foreach (var posto in posti ?? Array.Empty<PostoLettura>())
            {
                if (posto == null) continue;
                var id = posto.Id?.Trim();
                if (string.IsNullOrEmpty(id) || visti.Contains(id)) continue;
                if (scoperto == null || !scoperto(id)) continue;
                visti.Add(id);
                segni.Add(posto.Centro);
            }
            return segni;
        }
    }
}
