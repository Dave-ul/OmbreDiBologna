using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// I dialoghi finiti da consegnare alla missione per un fotogramma: <see cref="Prendi"/> li dà tutti e svuota la raccolta,
    /// così un dialogo concluso non completa due obiettivi né resta per i fotogrammi dopo.
    /// </summary>
    public sealed class RaccoltaDialoghi
    {
        readonly List<string> conclusi = new();

        public void Aggiungi(string id)
        {
            if (!string.IsNullOrWhiteSpace(id)) conclusi.Add(id);
        }

        public IReadOnlyCollection<string> Prendi()
        {
            if (conclusi.Count == 0) return Array.Empty<string>();
            var copia = conclusi.ToArray();
            conclusi.Clear();
            return copia;
        }
    }
}
